using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Hands;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.XR.OpenXR.Features.Meta;
#endif

namespace Aurora
{
    public sealed class AuroraQuest : MonoBehaviour
    {
        enum RepairPhase { Idle, Scanning, Anchoring, Repairing }

        const string ScenePermission = "com.oculus.permission.USE_SCENE";
        static readonly string[] Names = { "ПИТАНИЕ", "ЧАСТОТА", "АНТЕННА" };
        readonly Material[] colors = new Material[3];
        readonly Transform[] modules = new Transform[3], sockets = new Transform[3];
        readonly Vector3[] home = new Vector3[3];
        readonly List<XRHandSubsystem> hands = new();
        Camera view;
        XROrigin origin;
        ARSession session;
        ARPlaneManager planes;
        ARBoundingBoxManager boxes;
        ARAnchorManager anchors;
        ARAnchor anchor;
        Transform board, marker, emitter, pointer, panelAnchor;
        Text status, counter, soundLabel;
        SpatialPanel panel;
        AudioSource soundtrack;
        AudioClip click, correct, wrong, complete, ping, grab;
        RepairPhase phase;
        bool muted, mouseHeld, pinchHeld, capturePending;
        bool popupInitialized, previewPermission;
        int version, step, held = -1;
        float reportUntil;
        Vector3 dragPoint;
        Material ink, glow, amber, panels, brushed;

        void Start()
        {
            Application.targetFrameRate = 72;
            var rig = Stage.Group("MR / XR Origin", transform, Vector3.zero);
            rig.gameObject.SetActive(false);
            origin = rig.gameObject.AddComponent<XROrigin>();
            var offset = Stage.Group("Tracking Space", rig, Vector3.zero);
            origin.CameraFloorOffsetObject = offset.gameObject;
            view = Stage.Camera(offset, true);
            origin.Camera = view;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
#if UNITY_ANDROID && !UNITY_EDITOR
            view.gameObject.AddComponent<ARCameraManager>();

#endif
            planes = rig.gameObject.AddComponent<ARPlaneManager>();
            planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            boxes = rig.gameObject.AddComponent<ARBoundingBoxManager>();
            anchors = rig.gameObject.AddComponent<ARAnchorManager>();
            planes.enabled = boxes.enabled = false;
            session = Stage.Group("AR Session", transform, Vector3.zero).gameObject.AddComponent<ARSession>();
            rig.gameObject.SetActive(true);
            ink = Stage.Textured(new Color(.12f, .20f, .27f), "Metal", 3.8f, .42f);
            panels = Stage.Textured(new Color(.30f, .41f, .47f), "Metal", 7.5f, .52f);
            brushed = Stage.Material(new Color(.42f, .52f, .57f));
            glow = Stage.Material(Stage.Cyan, true);
            amber = Stage.Material(Stage.Amber, true);
            colors[0] = glow;
            colors[1] = amber;
            colors[2] = Stage.Material(new Color(.65f, .52f, 1), true);
            var light = Stage.Group("Bench light", transform, Vector3.zero).gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(52, -30, 0);
            light.intensity = 1.4f;
            RenderSettings.ambientLight = new Color(.40f, .45f, .56f);

            soundtrack = gameObject.AddComponent<AudioSource>();
            click = Stage.Clip("interface-sounds", "select_005");
            correct = Stage.Clip("interface-sounds", "pluck_001");
            wrong = Stage.Clip("interface-sounds", "back_002");
            complete = Stage.Clip("interface-sounds", "glass_003");
            ping = Stage.Clip("sci-fi-sounds", "computerNoise_000");
            grab = Stage.Clip("interface-sounds", "click_003");
            MakePanel();
            pointer = Stage.Shape("Aim dot", PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * .010f, glow);
            marker = Stage.Ring(transform, Vector3.zero, .27f, glow, 32);
            marker.gameObject.SetActive(false);
#if !UNITY_ANDROID || UNITY_EDITOR
            previewPermission = true;
            view.backgroundColor = new Color(.05f, .10f, .16f);
            MakePreviewRoom();
#endif
        }

        void MakePreviewRoom()
        {
            var room = Stage.Group("MR preview lab", transform, Vector3.zero);
            Stage.Shape("Back wall", PrimitiveType.Cube, room, new Vector3(0, .54f, 2.45f),
                new Vector3(3.2f, 2.37f, .13f), ink);
            Stage.Shape("Window surround", PrimitiveType.Cube, room, new Vector3(0, .86f, 2.35f),
                new Vector3(2.46f, .98f, .10f), panels);

            var window = Stage.Shape("Observation window", PrimitiveType.Quad, room,
                new Vector3(0, .86f, 2.286f), new Vector3(2.32f, .89f, 1), glow);
            var poster = new Material(Resources.Load<Shader>("Aurora/PreviewWindow"));
            poster.mainTexture = Resources.Load<Texture2D>("Aurora/Art/Approach");
            window.GetComponent<MeshRenderer>().sharedMaterial = poster;

            Stage.Shape("Preview workbench", PrimitiveType.Cube, room, new Vector3(0, -.065f, .94f),
                new Vector3(1.4f, .11f, .98f), panels);
            for (var side = -1; side <= 1; side += 2)
            {
                Stage.Shape("Work surface edge light", PrimitiveType.Cube, room,
                    new Vector3(side * .652f, -.004f, .94f), new Vector3(.012f, .009f, .84f), amber);
                Stage.Shape("Work surface support", PrimitiveType.Cube, room,
                    new Vector3(side * .60f, -.25f, .96f), new Vector3(.095f, .42f, .78f), ink);
                Stage.Model("space-station-kit", "structure-panel", room, new Vector3(side * 1.16f, .53f, 1.85f),
                    .62f, panels);
            }
        }

        void Update()
        {
            if (!view || panel == null) return;
            var trackedView = AuroraInput.Head(view, new Vector3(0, .51f, -.11f));
            if (!trackedView) view.transform.localRotation = Quaternion.Euler(13, 0, 0);
            if (!popupInitialized && (trackedView || previewPermission))
            {
                CenterPanel();
                popupInitialized = true;
            }

            var input = AuroraInput.Read(view);
            var ray = input.ray;
            var pressed = input.select && !mouseHeld;
            var released = !input.select && mouseHeld;
            mouseHeld = input.select;
            var handTracked = TryHand(out var handRay, out var palm, out var gap);
            if (handTracked)
            {
                ray = handRay;
                var closed = gap < (pinchHeld ? .038f : .024f);
                pressed = closed && !pinchHeld;
                released = !closed && pinchHeld;
                pinchHeld = closed;
                dragPoint = palm;
            }
            else
            {
                if (pinchHeld) CancelGrab();
                pinchHeld = false;
                dragPoint = PointAtBoard(ray);
            }

            var uiPlane = new Plane(panelAnchor.forward, panelAnchor.position);
            var hitPanel = uiPlane.Raycast(ray, out var panelDistance) && panelDistance < 2;
            pointer.gameObject.SetActive(trackedView && hitPanel);
            if (hitPanel) pointer.position = ray.GetPoint(panelDistance - .012f);
            if (held < 0) panel.Point(ray, pressed);

            if (phase == RepairPhase.Scanning)
            {
                UpdateScan(ray, pressed);
                return;
            }
            if (phase == RepairPhase.Repairing && RestoreBoardTracking())
                UpdateRepair(ray, handTracked, pressed, released);
        }

        void UpdateScan(Ray ray, bool pressed)
        {
            var found = FindSurface(ray, out var pose);
            marker.gameObject.SetActive(found);
            if (!found) return;
            marker.SetPositionAndRotation(pose.position + Vector3.up * .01f,
                pose.rotation * Quaternion.Euler(90, 0, 0));
            if (held < 0 && pressed && !IsOverPanel(ray)) Place(pose);
        }

        bool RestoreBoardTracking()
        {
            if (!previewPermission && !anchor)
            {
                End();
                status.text = "ЯКОРЬ ПОТЕРЯН • ПЕРЕНАСТРОЙ ПЛОЩАДКУ";
                return false;
            }
            if (!board) return false;
            if (anchor && anchor.trackingState != TrackingState.Tracking)
            {
                CancelGrab();
                board.gameObject.SetActive(false);
                status.text = "ОТСЛЕЖИВАНИЕ ПОТЕРЯНО • ПОСМОТРИ НА СТОЛ";
                return false;
            }
            if (!board.gameObject.activeSelf)
            {
                board.gameObject.SetActive(true);
                RefreshInstructions();
            }
            return true;
        }

        void UpdateRepair(Ray ray, bool handTracked, bool pressed, bool released)
        {
            emitter.Rotate(0, 70 * Time.deltaTime, 0, Space.Self);
            if (step == 3)
            {
                if (Time.unscaledTime >= reportUntil) End();
                return;
            }
            if (held < 0 && pressed && !IsOverPanel(ray))
            {
                for (var i = 0; i < modules.Length; i++)
                {
                    if (i < step || !Hits(ray, modules[i].position, .071f) &&
                        (!pinchHeld || Vector3.Distance(dragPoint, modules[i].position) > .085f)) continue;
                    held = i;
                    Play(grab);
                    break;
                }
            }

            if (held < 0) return;
            var local = board.InverseTransformPoint(dragPoint);
            modules[held].localPosition = new Vector3(Mathf.Clamp(local.x, -.38f, .38f),
                Mathf.Clamp(local.y, .075f, .34f), Mathf.Clamp(local.z, -.33f, .33f));
            if (!released) return;
            var socketDistance = Vector2.Distance(new Vector2(local.x, local.z),
                new Vector2(sockets[held].localPosition.x, sockets[held].localPosition.z));
            var aimMatchesSocket = !handTracked && Hits(ray, sockets[held].position + board.up * .016f, .066f);
            if (held == step && (socketDistance < .11f || aimMatchesSocket))
            {
                modules[held].localPosition = sockets[held].localPosition + Vector3.up * .043f;
                step++;
                Play(step == 3 ? complete : correct);
                RefreshInstructions();
                if (step == 3)
                {
                    emitter.localScale = Vector3.one * 1.75f;
                    reportUntil = Time.unscaledTime + 10;
                }
                else Play(ping);
            }
            else
            {
                modules[held].localPosition = home[held];
                Play(wrong);
                status.text = $"СНАЧАЛА {Names[step]} • СОВМЕСТИ ЦВЕТ МОДУЛЯ И ГНЕЗДА";
            }
            held = -1;
        }

        bool TryHand(out Ray ray, out Vector3 point, out float gap)
        {
            ray = default;
            point = default;
            gap = 0;
            SubsystemManager.GetSubsystems(hands);
            foreach (var subsystem in hands)
            {
                if (!subsystem.running) continue;
                if (Read(subsystem.rightHand, out ray, out point, out gap) ||
                    Read(subsystem.leftHand, out ray, out point, out gap)) return true;
            }
            return false;

            bool Read(XRHand hand, out Ray aim, out Vector3 center, out float separation)
            {
                aim = default;
                center = default;
                separation = 0;
                if (!hand.isTracked || !hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var index) ||
                    !hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var thumb)) return false;
                center = view.transform.parent.TransformPoint((index.position + thumb.position) * .5f);
                separation = Vector3.Distance(index.position, thumb.position);
                aim = new Ray(view.transform.position, (center - view.transform.position).normalized);
                return true;
            }
        }

        bool IsOverPanel(Ray ray)
        {
            var plane = new Plane(panelAnchor.forward, panelAnchor.position);
            if (!plane.Raycast(ray, out var distance)) return false;
            var p = panelAnchor.InverseTransformPoint(ray.GetPoint(distance));
            return Mathf.Abs(p.x) < .51f && Mathf.Abs(p.y) < .17f;
        }

        Vector3 PointAtBoard(Ray ray)
        {
            if (!board) return ray.GetPoint(.8f);
            var work = new Plane(board.up, board.position + board.up * .105f);
            return work.Raycast(ray, out var distance) ? ray.GetPoint(distance) : ray.GetPoint(1);
        }

        static bool Hits(Ray ray, Vector3 point, float radius)
        {
            var length = Vector3.Dot(point - ray.origin, ray.direction);
            return length > 0 && (ray.GetPoint(length) - point).sqrMagnitude <= radius * radius;
        }

        bool FindSurface(Ray ray, out Pose pose)
        {
            pose = default;
            var best = 2.8f;
            var found = false;
            if (previewPermission) return Candidate(new Vector3(0, 0, .94f), Quaternion.identity, new Vector2(.64f, .44f), ref best, ref pose);
            if (!planes.enabled) return false;
            foreach (var detected in planes.trackables)
            {
                if (detected.trackingState != TrackingState.Tracking || detected.alignment != PlaneAlignment.HorizontalUp) continue;
                found |= Candidate(detected.center, detected.transform.rotation, detected.extents, ref best, ref pose);
            }
            foreach (var box in boxes.trackables)
            {
                if (box.trackingState != TrackingState.Tracking || Vector3.Dot(box.transform.up, Vector3.up) < .93f) continue;
                var top = box.transform.position + box.transform.up * (box.size.y * .5f);
                found |= Candidate(top, box.transform.rotation, new Vector2(box.size.x, box.size.z) * .5f, ref best, ref pose);
            }
            return found;

            bool Candidate(Vector3 center, Quaternion rotation, Vector2 extent, ref float nearest, ref Pose result)
            {
                // Turn the long edge of the workbench along the long edge of the table.
                var sideways = extent.y > extent.x;
                var marginX = sideways ? .25f : .34f;
                var marginZ = sideways ? .34f : .25f;
                if (extent.x < marginX || extent.y < marginZ) return false;
                var surface = new Plane(rotation * Vector3.up, center);
                if (!surface.Raycast(ray, out var distance) || distance >= nearest) return false;
                var local = Quaternion.Inverse(rotation) * (ray.GetPoint(distance) - center);
                if (Mathf.Abs(local.x) > extent.x || Mathf.Abs(local.z) > extent.y) return false;
                local.x = Mathf.Clamp(local.x, marginX - extent.x, extent.x - marginX);
                local.z = Mathf.Clamp(local.z, marginZ - extent.y, extent.y - marginZ);
                var pos = center + rotation * local;
                var heading = rotation * (sideways ? Vector3.right : Vector3.forward);
                heading.y = 0;
                if (Vector3.Dot(heading, pos - view.transform.position) < 0) heading = -heading;
                result = new Pose(pos, Quaternion.LookRotation(heading, Vector3.up));
                nearest = distance;
                return true;
            }
        }

        async void Place(Pose pose)
        {
            if (phase != RepairPhase.Scanning) return;
            phase = RepairPhase.Anchoring;
            marker.gameObject.SetActive(false);
            var request = version;
            if (previewPermission) BuildBoard(transform, pose);
            else if (anchors.subsystem != null && anchors.subsystem.running)
            {
                status.text = "ЗАКРЕПЛЯЮ ПЛОЩАДКУ…";
                var result = await anchors.TryAddAnchorAsync(pose);
                if (!this) return;
                if (request != version)
                {
                    if (result.status.IsSuccess() && result.value) Destroy(result.value.gameObject);
                    return;
                }
                if (result.status.IsSuccess() && result.value)
                {
                    anchor = result.value;
                    BuildBoard(anchor.transform, new Pose(anchor.transform.position, anchor.transform.rotation));
                }
            }
            if (phase == RepairPhase.Anchoring)
            {
                status.text = "ЯКОРЬ НЕДОСТУПЕН • ПОПРОБУЙ ЕЩЁ РАЗ";
                phase = RepairPhase.Scanning;
            }
        }

        void BuildBoard(Transform parent, Pose pose)
        {
            board = Stage.Group("Relay workbench", parent, Vector3.zero);
            board.SetPositionAndRotation(pose.position, pose.rotation);
            Stage.Shape("Workbench", PrimitiveType.Cube, board, new Vector3(0, .027f, 0), new Vector3(.65f, .054f, .48f), ink);
            Stage.Shape("Frame inlay", PrimitiveType.Cube, board, new Vector3(0, .051f, .009f),
                new Vector3(.595f, .012f, .411f), panels);
            for (var side = -1; side <= 1; side += 2)
            {
                Stage.Shape("Edge runner", PrimitiveType.Cube, board, new Vector3(side * .309f, .039f, 0),
                    new Vector3(.027f, .036f, .463f), panels);
                for (var foot = -1; foot <= 1; foot += 2)
                    Stage.Shape("Bench fastener", PrimitiveType.Cylinder, board, new Vector3(side * .289f, .058f, foot * .196f),
                        new Vector3(.019f, .006f, .019f), brushed);
            }
            Stage.Shape("Signal strip", PrimitiveType.Cube, board, new Vector3(0, .054f, -.222f), new Vector3(.60f, .008f, .008f), glow);
            Stage.Model("space-station-kit", "table-display-planet", board, new Vector3(0, .091f, .155f), .17f, panels);
            emitter = Stage.Group("Beacon rotor", board, new Vector3(0, .160f, .155f));
            var antenna = Stage.Ring(emitter, Vector3.up * .016f, .057f, amber, 24);
            antenna.localRotation = Quaternion.Euler(25, 0, 0);
            Stage.Shape("Resonator", PrimitiveType.Sphere, emitter, Vector3.up * .014f, Vector3.one * .047f, glow);
            Stage.Model("modular-space-kit", "template-floor-layer-raised", board,
                new Vector3(.153f, .061f, .139f), .12f, brushed);
            Stage.Model("space-station-kit", "computer", board, new Vector3(-.25f, .097f, .17f), .13f);
            Stage.Model("space-station-kit", "wall-switch", board, new Vector3(.25f, .075f, .17f), .10f);
            Stage.Model("space-station-kit", "container-flat", board, new Vector3(-.27f, .067f, -.17f), .09f);
            Stage.Model("space-station-kit", "container-tall", board, new Vector3(.27f, .095f, -.17f), .095f);
            Stage.Model("space-station-kit", "structure-panel", board, new Vector3(.11f, .061f, .16f), .12f);
            Stage.Model("space-station-kit", "wall-pillar", board, new Vector3(-.115f, .080f, .16f), .09f);
            Stage.Model("space-station-kit", "pipe-ring-colored", board, new Vector3(.25f, .06f, .035f), .096f);
            for (var i = 0; i < 3; i++)
            {
                var x = (i - 1) * .15f;
                home[i] = new Vector3(x, .102f, -.17f);
                modules[i] = Stage.Group(Names[i], board, home[i]);
                Stage.Shape("Module housing", PrimitiveType.Cube, modules[i], Vector3.zero,
                    new Vector3(.068f, .057f, .062f), ink);
                Stage.Shape("Power cell", PrimitiveType.Cube, modules[i], Vector3.up * .029f,
                    new Vector3(.052f, .013f, .044f), colors[i]);
                for (var pin = 0; pin < 3; pin++)
                    Stage.Shape("Connector", PrimitiveType.Cube, modules[i], new Vector3((pin - 1) * .016f, 0, -.033f),
                        new Vector3(.008f, .016f, .007f), brushed);
                sockets[i] = Stage.Shape("Socket", PrimitiveType.Cylinder, board, new Vector3(x, .061f, .026f),
                    new Vector3(.095f, .009f, .095f), colors[i]);
                var ring = Stage.Ring(board, new Vector3(x, .075f, .026f), .056f, colors[i], 20);
                ring.localRotation = Quaternion.Euler(90, 0, 0);
                Stage.Shape("Socket center", PrimitiveType.Cylinder, sockets[i], new Vector3(0, 1.02f, 0),
                    new Vector3(.66f, .20f, .66f), ink);
            }
            phase = RepairPhase.Repairing;
            step = 0;
            Play(ping);
            RefreshInstructions();
        }

        void Begin()
        {
            End();
            EnableScanning();
            phase = RepairPhase.Scanning;
            status.text = previewPermission ? "ЩЁЛКНИ ПО ЦЕНТРУ СТОЛА" :
                "НАВЕДИСЬ НА СТОЛ И СОЕДИНИ БОЛЬШОЙ И УКАЗАТЕЛЬНЫЙ ПАЛЬЦЫ";
            CenterPanel();
            Play(click);
        }

        void EnableScanning()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (UnityEngine.Android.Permission.HasUserAuthorizedPermission(ScenePermission))
            {
                planes.enabled = boxes.enabled = true;
                return;
            }
            var callbacks = new UnityEngine.Android.PermissionCallbacks();
            callbacks.PermissionGranted += _ => { if (this) planes.enabled = boxes.enabled = true; };
            callbacks.PermissionDenied += _ => { if (this) status.text = "РАЗРЕШИ ДОСТУП К ПРОСТРАНСТВУ В НАСТРОЙКАХ QUEST"; };
            UnityEngine.Android.Permission.RequestUserPermission(ScenePermission, callbacks);
#endif
        }

        void ScanRoom()
        {
            Begin();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (session.subsystem is not MetaOpenXRSessionSubsystem meta) return;
            if (!meta.TryRequestSceneCapture())
            {
                status.text = "ОТКРОЙ НАСТРОЙКУ ПРОСТРАНСТВА QUEST И СОХРАНИ СТОЛ";
                return;
            }
            capturePending = true;
#endif
        }

        void OnApplicationPause(bool paused)
        {
            if (paused || !capturePending) return;
            capturePending = false;
            planes.enabled = boxes.enabled = false;
            EnableScanning();
        }

        void End()
        {
            version++;
            phase = RepairPhase.Idle;
            step = 0;
            held = -1;
            if (marker) marker.gameObject.SetActive(false);
            if (board) Destroy(board.gameObject);
            if (anchor) Destroy(anchor.gameObject);
            board = null;
            anchor = null;
            counter.text = "МОДУЛИ  0/3";
            status.text = "ПОСТАВЬ МАЯК НА СТОЛ И ВОССТАНОВИ СИГНАЛ";
        }

        void CancelGrab()
        {
            if (held < 0) return;
            modules[held].localPosition = home[held];
            held = -1;
        }

        void RefreshInstructions()
        {
            counter.text = $"МОДУЛИ  {step}/3";
            status.text = step == 3 ? "СИГНАЛ ВОССТАНОВЛЕН" : $"ПЕРЕНЕСИ МОДУЛЬ «{Names[step]}» В ГНЕЗДО ЕГО ЦВЕТА";
        }

        void Play(AudioClip clip)
        {
            if (!muted) soundtrack.PlayOneShot(clip, .55f);
        }

        void CenterPanel()
        {
            var forward = view.transform.forward;
            forward.y = 0;
            if (forward.sqrMagnitude < .001f) forward = Vector3.forward;
            panelAnchor.SetPositionAndRotation(view.transform.position + forward.normalized * 1.04f + Vector3.up * .12f,
                Quaternion.LookRotation(forward, Vector3.up));
        }

        void MakePanel()
        {
            panelAnchor = Stage.Group("Repair terminal", transform, Vector3.zero);
            var canvas = Stage.Panel(panelAnchor, "Repair controls", Vector3.zero, new Vector2(860, 290), .00116f);
            var t = canvas.transform;
            Stage.Image(t, "Panel", Vector2.zero, new Vector2(860, 290), new Color(.025f, .057f, .090f, .98f));
            Stage.Image(t, "Top strip", new Vector2(0, 142), new Vector2(860, 4), Stage.Amber);
            var heading = Stage.Text(t, "Title", "Ремонт маяка", new Vector2(0, 106), new Vector2(800, 62), 37, Stage.White);
            heading.verticalOverflow = VerticalWrapMode.Overflow;
            Stage.Bold(heading);
            Stage.Image(t, "Status rule", new Vector2(0, 76), new Vector2(800, 1), new Color(.26f, .40f, .49f));
            counter = Stage.Text(t, "Modules", "МОДУЛИ  0/3", new Vector2(0, 55), new Vector2(800, 31), 22, Stage.Cyan);
            status = Stage.Text(t, "Hint", "ПОСТАВЬ МАЯК НА СТОЛ И ВОССТАНОВИ СИГНАЛ", new Vector2(0, 9), new Vector2(800, 61), 22, Stage.White);
            var sound = SpatialPanel.Button(canvas, "Звук вкл", 198, -108, 181);
            soundLabel = sound.GetComponentInChildren<Text>();
            panel = new SpatialPanel(canvas,
                (SpatialPanel.Button(canvas, "Старт / Настроить", -295, -51, 247), Begin),
                (SpatialPanel.Button(canvas, "Скан комнаты", -35, -51, 247), ScanRoom),
                (SpatialPanel.Button(canvas, "Стоп", 228, -51, 247), () => { End(); Play(click); }),
                (SpatialPanel.Button(canvas, "К себе", -295, -108, 247), () => { CenterPanel(); Play(click); }),
                (sound, () => { muted = !muted; soundLabel.text = muted ? "Звук выкл" : "Звук вкл"; Play(click); }),
                (SpatialPanel.Button(canvas, "Выход", 348, -108, 113), () =>
                {
                    End();
                    if (previewPermission) SceneManager.LoadScene("AuroraFlight");
                    else Application.Quit();
                }));
        }
    }
}









