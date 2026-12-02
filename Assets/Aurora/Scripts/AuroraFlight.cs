using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aurora
{
    public sealed class AuroraFlight : MonoBehaviour
    {
        enum Phase { Menu, Flying, Paused, Report }
        readonly FlightModel flight = new();
        readonly CapsuleLink capsule = new();
        readonly Transform[] targets = new Transform[FlightModel.Route.Length];
        Transform ship, menuAnchor;
        Camera view;
        FlightTerminal terminal;
        FlightDisplay instruments;
        CueAudio soundtrack;
        Phase phase;
        bool selectHeld, pauseHeld, capsuleAllowed, trackingWasPresent;
        float reportUntil, echoDue, messageUntil;
        string host = "127.0.0.1";
        int port = 6065;
        Material cyan, amber, red, blue;
        string message;
        FlightScenery scenery;

        void Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 90;
            ReadCapsuleArguments();
            scenery = new FlightScenery();
            cyan = Stage.Material(Stage.Cyan, true);
            amber = Stage.Material(Stage.Amber, true);
            red = Stage.Material(Stage.Red, true);
            blue = Stage.Material(new Color(.25f, .40f, 1f), true);
            ship = Stage.Group("ECHO-7 / shuttle", transform, Vector3.zero);
            view = Stage.Camera(ship, false);
            view.clearFlags = CameraClearFlags.Skybox;
            view.farClipPlane = 1600;
            RenderSettings.skybox = new Material(Resources.Load<Shader>("Aurora/PolarSky"));
            soundtrack = new CueAudio(gameObject);
            flight.Feedback += OnFeedback;
            MakeWorld();
            scenery.Cockpit(ship);
            MakePanels();
            Change(Phase.Menu);
        }

        void ReadCapsuleArguments()
        {
            foreach (var argument in Environment.GetCommandLineArgs())
            {
                if (argument.StartsWith("-futurift-host=", StringComparison.Ordinal)) host = argument.Substring(15);
                if (argument.StartsWith("-futurift-port=", StringComparison.Ordinal) &&
                    int.TryParse(argument.Substring(15), out var value)) port = value;
            }
        }

        void Update()
        {
            if (!view || terminal == null) return;
            var tracked = AuroraInput.Head(view, Vector3.zero);
            if (trackingWasPresent && !tracked && phase == Phase.Flying) Change(Phase.Paused);
            if (trackingWasPresent != tracked) terminal.SetHeadset(tracked);
            trackingWasPresent = tracked;
            var input = AuroraInput.Read(view);
            var pausePressed = input.pause && !pauseHeld;
            var selectPressed = input.select && !selectHeld;
            pauseHeld = input.pause;
            selectHeld = input.select;

            if (pausePressed)
            {
                if (phase == Phase.Flying) Change(Phase.Paused);
                else if (phase == Phase.Paused) Resume();
                else if (phase == Phase.Report) Change(Phase.Menu);
            }

            if (phase == Phase.Report && !flight.Success && Time.unscaledTime >= reportUntil) Change(Phase.Menu);
            if (UnityEngine.InputSystem.Keyboard.current?.f10Key.wasPressedThisFrame == true)
            {
                capsule.Dispose();
                Application.Quit();
            }
            if (phase != Phase.Flying)
            {
                terminal.Update(input.ray, selectPressed);
                return;
            }

            instruments.Point(input.ray, selectPressed);
            if (phase == Phase.Flying) Fly(input.steer, input.boost, input.brake);
        }

        void Fly(Vector2 steer, bool boost, bool brake)
        {
            flight.Step(Time.deltaTime, steer, boost, brake);
            scenery.Tick(Time.deltaTime);
            ship.SetLocalPositionAndRotation(flight.Position, Quaternion.Euler(flight.Attitude.x, 0, flight.Attitude.y));
            capsule.Tick(Time.unscaledTime, flight.Motion);
            soundtrack.Update(flight, true);
            if (flight.Done)
            {
                Change(Phase.Report);
                return;
            }

            var gate = FlightModel.Route[flight.Next];
            var remaining = Mathf.CeilToInt(gate.Center.z - flight.Position.z);
            for (var i = 0; i < targets.Length; i++)
            {
                var visible = i >= flight.Next && (i <= flight.Next + 1 || i == targets.Length - 1);
                targets[i].gameObject.SetActive(visible);
                if (visible && FlightModel.Route[i].Drift > 0)
                    targets[i].localPosition = FlightModel.GatePosition(FlightModel.Route[i], flight.Elapsed);
            }
            instruments.Refresh(flight, remaining);
            if (Time.unscaledTime >= messageUntil)
            {
                var instruction = gate.Kind switch
                {
                    GateType.Core => "ЗАХВАТИ МОДУЛЬ ВНУТРИ КОЛЬЦА",
                    GateType.Debris => gate.Drift > 0 ? "ОБЛОМОК ДВИЖЕТСЯ • ОБОЙДИ ЕГО" : "ОБОЙДИ КРАСНУЮ ЗОНУ",
                    GateType.Storm => "ПОМЕХИ • СЛУШАЙ ЭХО МАЯКА",
                    _ => "СТЫКОВКА • СНИЗЬ СКОРОСТЬ ДО 15 м/с"
                };
                instruments.Suggest(instruction, gate.Kind is GateType.Debris or GateType.Dock ? Stage.Amber : Stage.Cyan);
            }

            if (flight.Storm > .15f && Time.unscaledTime >= echoDue)
            {
                var next = FlightModel.Route[gate.Kind == GateType.Storm ? flight.Next + 1 : flight.Next];
                soundtrack.Echo((next.Center.x - flight.Position.x) / 8);
                echoDue = Time.unscaledTime + .95f;
            }
        }

        void OnFeedback(Pulse pulse)
        {
            soundtrack.Emit(pulse);
            message = pulse switch
            {
                Pulse.Core => flight.BonusCores > 0 ? "МОДУЛЬ ОТПРАВЛЕН В РЕЗЕРВ" : "МОДУЛЬ В ГРУЗОВОМ ОТСЕКЕ",
                Pulse.Miss => "СИГНАЛ ПОТЕРЯН",
                Pulse.Impact => "УДАР ПО КОРПУСУ",
                Pulse.Turbulence => "ПРОХОЖУ ЗОНУ ПОМЕХ",
                _ => null
            };
            if (message == null) return;
            instruments.Suggest(message, pulse == Pulse.Impact ? Stage.Red : Stage.Cyan);
            messageUntil = Time.unscaledTime + 1.15f;
        }

        void Begin()
        {
            if (phase == Phase.Paused) { Resume(); return; }
            if (phase != Phase.Menu) return;
            ship.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            messageUntil = echoDue = 0;
            foreach (var target in targets) target.gameObject.SetActive(true);
            soundtrack.Begin();
            flight.Start();
            Change(Phase.Flying);
            OpenCapsule();
        }

        void Resume()
        {
            if (phase != Phase.Paused) return;
            soundtrack.Begin();
            Change(Phase.Flying);
            OpenCapsule();
        }

        void OpenCapsule()
        {
#if !UNITY_ANDROID
            if (capsuleAllowed && !capsule.Open(host, port))
            {
                instruments.Suggest("КАНАЛ FUTURIFT НЕДОСТУПЕН", Stage.Red);
                messageUntil = Time.unscaledTime + 3;
            }
#endif
        }

        void Change(Phase next)
        {
            phase = next;
            var flying = phase == Phase.Flying;
            terminal.Show(!flying);
            instruments.Show(flying);
            if (flying) return;

            capsule.Dispose();
            soundtrack.Stop(phase != Phase.Report);
            if (phase == Phase.Menu) ship.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var gaze = view.transform.forward;
            gaze.y = 0;
            if (gaze.sqrMagnitude < .0001f) gaze = ship.forward;
            menuAnchor.SetPositionAndRotation(view.transform.position + gaze.normalized * 2.2f,
                Quaternion.LookRotation(gaze, Vector3.up));
            var section = phase == Phase.Menu ? "АВАРИЙНОЕ ВОССТАНОВЛЕНИЕ" :
                phase == Phase.Paused ? "ТЕКУЩАЯ МИССИЯ" : $"МОДУЛИ  {flight.Cores}/{FlightModel.RequiredCores}    •    РЕЗЕРВ +{flight.BonusCores}    •    КОРПУС  {flight.Hull}/{FlightModel.FullHull}";
            var heading = phase == Phase.Menu ? "МАЯК АВРОРЫ" : phase == Phase.Paused ? "ПОЛЁТ НА ПАУЗЕ" :
                flight.Success ? "СТЫКОВКА ПОДТВЕРЖДЕНА" : "ПОЛЁТ ПРЕРВАН";
            var body = phase == Phase.Menu
                ? "Собери три энергомодуля и доставь их к маяку.\nОбходи обломки, снизь скорость перед стыковкой."
                : phase == Phase.Paused ? "Возобнови полёт или вернись в ангар."
                : flight.Success ? "Шлюз уравнял давление. Выйди из шаттла, найди экипаж и восстанови маяк."
                : ExplainFailure() + "\nВозврат в ангар через 6 секунд.";
            var action = phase == Phase.Menu ? "Начать полёт" : phase == Phase.Paused ? "Продолжить" :
                flight.Success ? "Выйти на станцию" : "В ангар";
            terminal.SetScreen(section, heading, body, action, phase != Phase.Menu);
            terminal.SetCapsule(capsuleAllowed);
            if (phase == Phase.Report) reportUntil = Time.unscaledTime + 6;
        }

        string ExplainFailure() => flight.Failure switch
        {
            FlightFailure.Hull => "Корпус потерял обе секции. Обходи красные зоны по бокам.",
            FlightFailure.Ring => "Шаттл прошёл мимо кольца. Совмести прицел с его центром.",
            FlightFailure.Modules => $"Собрано модулей: {flight.Cores} из {FlightModel.RequiredCores}.",
            FlightFailure.Speed => $"Скорость на входе: {flight.Speed:0} м/с. Снизь её до 15 м/с и удерживай тормоз до стыковки.",
            _ => "Прервана процедура стыковки."
        };

        void ToggleCapsule()
        {
#if !UNITY_ANDROID
            capsuleAllowed = !capsuleAllowed;
            terminal.SetCapsule(capsuleAllowed);
#endif
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && phase == Phase.Flying && view) Change(Phase.Paused);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && phase == Phase.Flying && view) Change(Phase.Paused);
        }

        void OnDestroy()
        {
            capsule.Dispose();
            soundtrack?.Dispose();
        }
        void OnApplicationQuit() => capsule.Dispose();

        void MakePanels()
        {
            menuAnchor = Stage.Group("Flight Terminal Anchor", transform, Vector3.zero);
            terminal = new FlightTerminal(menuAnchor,
                () =>
                {
                    if (phase == Phase.Report && flight.Success) { BoardStation(); return; }
                    if (phase == Phase.Report) Change(Phase.Menu);
                    else Begin();
                    soundtrack.Click();
                },
                BoardStation,
                () => { ToggleCapsule(); soundtrack.Click(); },
                () => { Change(Phase.Menu); soundtrack.Click(); },
                () => { capsule.Dispose(); Application.Quit(); });
            instruments = new FlightDisplay(ship, () => { Change(Phase.Paused); soundtrack.Click(); });
        }

        void BoardStation()
        {
            capsule.Dispose();
            soundtrack.Stop();
            SceneManager.LoadScene("AuroraStation");
        }

        void MakeWorld()
        {
            var world = Stage.Group("Aurora route", transform, Vector3.zero);
            var sun = Stage.Group("Distant sun", world, Vector3.zero).gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(.67f, .79f, 1);
            sun.intensity = 1.7f;
            sun.transform.rotation = Quaternion.Euler(33, -29, 0);
            RenderSettings.ambientLight = new Color(.36f, .38f, .49f);
            MakeStarfield(world);
            var planet = Stage.Shape("Ice giant", PrimitiveType.Sphere, world, new Vector3(-520, 311, 1710),
                Vector3.one * 610, new Material(Resources.Load<Shader>("Aurora/IceGiant")));
            var ringStone = Stage.Material(new Color(.37f, .52f, .63f), true);
            var band = Stage.Ring(planet, Vector3.zero, .68f, ringStone, 72);
            Stage.Ring(band, Vector3.zero, .649f, Stage.Material(new Color(.23f, .36f, .46f), true), 72);
            Stage.Ring(band, Vector3.zero, .710f, Stage.Material(new Color(.21f, .31f, .37f), true), 72);
            band.localRotation = Quaternion.Euler(63, 12, -24);

            scenery.Course(world);
            var moduleHousing = Stage.Textured(new Color(.29f, .39f, .47f), "Metal", 3.1f, .54f);

            for (var i = 0; i < targets.Length; i++)
            {
                var gate = FlightModel.Route[i];
                var target = Stage.Group($"Signal {i + 1} / {gate.Kind}", world, gate.Center);
                targets[i] = target;
                if (gate.Kind == GateType.Storm)
                {
                    for (var arc = 0; arc < 3; arc++)
                    {
                        var ring = Stage.Ring(target, new Vector3(0, 0, arc * 10 - 10), 18 + arc * 4, blue, 20);
                        ring.localRotation = Quaternion.Euler(6 * arc, 12 * arc, 0);
                    }
                    continue;
                }

                var material = gate.Kind == GateType.Core ? cyan : gate.Kind == GateType.Dock ? amber : red;
                Stage.Ring(target, Vector3.zero, gate.Radius, material);
                if (gate.Kind == GateType.Debris)
                {
                    scenery.Asteroid(target, Vector3.zero, gate.Radius * 1.75f, i);
                    Stage.Model("space-kit", i == 2 ? "meteor" : "meteor_detailed", target,
                        new Vector3(gate.Radius + 2, gate.Radius, 2), 1.8f);
                }
                else if (gate.Kind == GateType.Core)
                {
                    var core = Stage.Group("Suspended power module", target, Vector3.zero);
                    core.localRotation = Quaternion.Euler(33, 40, 37);
                    Stage.Shape("Core vessel", PrimitiveType.Cylinder, core, Vector3.zero,
                        new Vector3(1.16f, .71f, 1.16f), moduleHousing);
                    for (var ring = -1; ring <= 1; ring += 2)
                        Stage.Shape("Contact collar", PrimitiveType.Cylinder, core, Vector3.up * (ring * .64f),
                            new Vector3(1.31f, .075f, 1.31f), cyan);
                    for (var rail = 0; rail < 4; rail++)
                    {
                        var angle = rail * 90f;
                        var pos = Quaternion.Euler(0, angle, 0) * Vector3.forward * .59f;
                        var charge = Stage.Shape("Charge indicator", PrimitiveType.Cube, core, pos,
                            new Vector3(.19f, .82f, .045f), cyan);
                        charge.localRotation = Quaternion.Euler(0, angle, 0);
                    }
                }
                else
                {
                    for (var stripe = -2; stripe <= 2; stripe++)
                        Stage.Shape("Docking markers", PrimitiveType.Cube, target, new Vector3(stripe * 2.3f, -5.3f, 0),
                            new Vector3(.30f, .20f, 9), amber);
                }
            }
        }

        void MakeStarfield(Transform world)
        {
            var stars = Stage.Group("Stars", world, Vector3.zero).gameObject;
            var mesh = new Mesh { name = "Aurora starfield" };
            const int count = 2300;
            var positions = new Vector3[count * 3];
            var indices = new int[positions.Length];
            var random = new System.Random(957);
            for (var i = 0; i < count; i++)
            {
                var p = new Vector3(random.Next(-880, 881), random.Next(-520, 521), random.Next(160, 2900));
                var radius = .28f + (float)random.NextDouble() * .65f;
                positions[i * 3] = p + Vector3.up * radius;
                positions[i * 3 + 1] = p + new Vector3(radius, -radius, 0);
                positions[i * 3 + 2] = p + new Vector3(-radius, -radius, 0);
            }
            for (var i = 0; i < indices.Length; i++) indices[i] = i;
            mesh.vertices = positions;
            mesh.triangles = indices;
            stars.AddComponent<MeshFilter>().sharedMesh = mesh;
            stars.AddComponent<MeshRenderer>().sharedMaterial = Stage.Material(new Color(.62f, .75f, 1), true);
        }
    }
}













