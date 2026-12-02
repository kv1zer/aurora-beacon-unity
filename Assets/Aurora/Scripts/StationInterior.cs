using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aurora
{
    internal sealed class StationInterior
    {
        const string Props = "space-station-kit";
        readonly Transform root;
        readonly Material metal = Stage.Textured(new Color(.38f, .41f, .43f), "Metal", 2.25f, .72f, "StationMetal");
        readonly Material deck = Stage.Textured(new Color(.19f, .23f, .25f), "Metal", 2.75f, .64f, "StationMetal");
        readonly Material black = Stage.Textured(new(.12f, .16f, .20f), "Metal", 3.1f, .48f, "StationMetal");
        readonly Material amber = Stage.Material(Stage.Amber, true);
        readonly Material cyan = Stage.Material(Stage.Cyan, true);
        readonly Material pale = Stage.Material(Stage.White, true);
        readonly Dictionary<Collider, StationTask> targets = new();
        readonly Transform airlock, engineering, communications, observatory, spare, socketCell;
        readonly StationDecor decor;
        readonly Transform[] controls = new Transform[3];
        readonly Text frequency;
        readonly Material status;
        readonly Transform antenna;

        public StationInterior(Transform parent)
        {
            root = Stage.Group("Aurora relay | interior", parent, Vector3.zero);
            RenderSettings.ambientLight = new Color(.32f, .39f, .49f);
            var light = Stage.Group("Interior lighting", root, Vector3.zero).gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(.64f, .80f, 1f);
            light.intensity = .75f;
            light.transform.rotation = Quaternion.Euler(44, -30, 0);
            status = Stage.Material(Stage.Amber, true);

            Block("Floor", new(0, -.14f, 11.7f), new(5f, .28f, 26.4f), deck, true);
            Block("Ceiling", new(0, 3.12f, 11.7f), new(5f, .28f, 26.4f), black, true);
            Block("Port wall", new(-2.44f, 1.52f, 11.7f), new(.32f, 3.04f, 26.4f), metal, true);
            Block("Starboard wall", new(2.44f, 1.52f, 11.7f), new(.32f, 3.04f, 26.4f), metal, true);
            Block("Dock wall", new(0, 1.52f, -1.35f), new(5f, 3.04f, .3f), metal, true);
            Block("End wall", new(0, 1.52f, 24.86f), new(5f, 3.04f, .30f), metal, true);

            for (var bay = 0; bay < 13; bay++)
            {
                var z = 2 * bay + .2f;
                Block("Ceiling rib", new(0, 2.92f, z), new(4.6f, .15f, .14f), metal);
                Block("Diffused lamp", new(0, 2.833f, z), new(1.35f, .025f, .12f), pale);
                for (var side = -1; side <= 1; side += 2)
                {
                    Block("Wall rib", new(side * 2.25f, 1.51f, z), new(.14f, 2.96f, .13f), black);
                    Block("Emergency line", new(side * 2.22f, .56f, z + .68f), new(.07f, .035f, 1.47f), status);
                    Block("Deck strip", new(side * 1.84f, .012f, z + .68f), new(.045f, .025f, 1.62f), cyan);
                }
            }

            airlock = Door(2.45f, "01  /  ШЛЮЗ");
            engineering = Door(7.5f, "02  /  МАШИННЫЙ ЗАЛ");
            communications = Door(14f, "03  /  РУБКА СВЯЗИ");
            observatory = Door(19.75f, "04  /  НАБЛЮДЕНИЕ");
            Fixture(StationTask.Airlock, new(1.28f, 1.32f, 2.26f), "ШЛЮЗ", "wall-switch");
            Fixture(StationTask.LogOne, new(-1.40f, 1.34f, 5.55f), "ЖУРНАЛ 01", "computer");
            Fixture(StationTask.Locker, new(1.38f, 1.36f, 5.55f), "ЗАПЧАСТИ", "container-tall");
            spare = Block("Spare cell", new(1.39f, 1.01f, 5.2f), new(.26f, .13f, .2f), cyan);
            Fixture(StationTask.Socket, new(-1.35f, 1.36f, 10.1f), "ПИТАНИЕ", "computer-system");
            Fixture(StationTask.LogTwo, new(1.38f, 1.36f, 9.1f), "ЖУРНАЛ 02", "computer");
            socketCell = Block("Installed cell", new(-1.35f, 1.08f, 9.69f), new(.34f, .12f, .2f), cyan);
            Fixture(StationTask.ReturnValve, new(-1.65f, 1.36f, 12.62f), "ОБРАТКА", "pipe-ring-colored");
            Fixture(StationTask.IntakeValve, new(-.65f, 1.36f, 12.62f), "ПОДАЧА", "pipe-ring-colored");
            Fixture(StationTask.Pump, new(.35f, 1.36f, 12.62f), "НАСОС", "wall-switch");
            for (var i = 0; i < controls.Length; i++)
                controls[i] = Block("Valve handle", new(-1.65f + i, 1.12f, 12.19f), new(.40f, .09f, .07f), amber);

            Fixture(StationTask.Dial, new(-1.4f, 1.36f, 18.42f), "ЧАСТОТА", "computer-system");
            Fixture(StationTask.Transmit, new(1.40f, 1.36f, 18.42f), "ПЕРЕДАЧА", "wall-switch");
            Fixture(StationTask.LogThree, new(-1.68f, 1.36f, 16.8f), "ЖУРНАЛ 03", "computer");
            Fixture(StationTask.LogFour, new(1.43f, 1.36f, 21.3f), "СВЯЗЬ С БУКСИРОМ", "computer");
            Fixture(StationTask.Survey, new(0, 1.36f, 22.48f), "КАРТА МАРШРУТОВ", "computer-wide");
            Fixture(StationTask.OuterRoute, new(-1.42f, 1.36f, 23.61f), "ВНЕШНИЙ", "wall-switch");
            Fixture(StationTask.InnerRoute, new(1.42f, 1.36f, 23.61f), "ВНУТРЕННИЙ", "wall-switch");
            frequency = Sign(root, new(0, 1.45f, 18.21f), "112 МГц", 40);
            antenna = Stage.Ring(root, new(0, 2.12f, 18.60f), .46f, cyan, 36);

            for (var side = -1; side <= 1; side += 2)
            {
                Stage.Model(Props, "structure-panel", root, new(side * 2.16f, 1.90f, 4.12f), .92f, metal)
                    .localRotation = Quaternion.Euler(0, side * 90, 0);
                Stage.Model(Props, "container-flat", root, new(side * 1.84f, .35f, 16.4f), .66f, metal);
            }
            decor = new StationDecor(root);
            Show(new StationStory(), true);
        }

        public bool Aim(Ray ray, out StationTask task)
        {
            task = default;
            return Physics.Raycast(ray, out var hit, 2.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                targets.TryGetValue(hit.collider, out task);
        }

        public void Show(StationStory story, bool immediately = false)
        {
            var step = immediately ? 10f : Time.deltaTime * 2.15f;
            Lift(airlock, story.Boarded, step);
            Lift(engineering, story.CarryingCell || story.Powered, step);
            Lift(communications, story.Cooled, step);
            Lift(observatory, story.Contacted, step);
            decor.Show(story);
            spare.gameObject.SetActive(!story.CarryingCell && !story.Powered);
            socketCell.gameObject.SetActive(story.Powered);
            for (var i = 0; i < controls.Length; i++)
            {
                controls[i].localRotation = Quaternion.Euler(0, 0, story.CoolingStep > i ? 78 : 0);
                controls[i].GetComponentInChildren<MeshRenderer>().sharedMaterial = story.CoolingStep > i ? cyan : amber;
            }
            status.color = story.Done ? Stage.Cyan : story.Powered ? new Color(.34f, .76f, .87f) : Stage.Amber;
            frequency.text = $"{story.Frequency} МГц";
            frequency.color = story.Frequency == StationStory.TargetFrequency ? Stage.Cyan : Stage.White;
            if (story.Done) antenna.Rotate(0, 35 * Time.deltaTime, 0);
        }

        static void Lift(Transform door, bool open, float step)
        {
            var pos = door.localPosition;
            pos.y = Mathf.MoveTowards(pos.y, open ? 4.2f : 1.16f, step);
            door.localPosition = pos;
        }

        Transform Door(float z, string title)
        {
            for (var side = -1; side <= 1; side += 2)
                Block("Bulkhead", new(side * 1.72f, 1.50f, z), new(1.2f, 3f, .27f), metal, true);
            Block("Bulkhead lintel", new(0, 2.69f, z), new(2.25f, .60f, .28f), metal, true);
            Sign(root, new(0, 2.68f, z - .17f), title, 26);
            var door = Block("Sliding hatch", new(0, 1.16f, z), new(2.27f, 2.32f, .20f), black, true);
            Stage.Shape("Hatch warning", PrimitiveType.Cube, door, new(0, .30f, -.115f), new(1.70f, .065f, .02f), status);
            Stage.Shape("Hatch panel upper", PrimitiveType.Cube, door, new(0, .66f, -.115f), new(1.78f, .49f, .042f), metal);
            Stage.Shape("Hatch panel lower", PrimitiveType.Cube, door, new(0, -.66f, -.115f), new(1.78f, .44f, .042f), metal);
            Stage.Shape("Hatch seam", PrimitiveType.Cube, door, new(0, 0, -.147f), new(.018f, 1.63f, .012f), black);
            for (var edge = -1; edge <= 1; edge += 2)
            {
                Stage.Shape("Hatch lock rail", PrimitiveType.Cube, door, new(edge * .99f, -.03f, -.12f),
                    new(.11f, 1.92f, .07f), metal);
                Stage.Shape("Door strip", PrimitiveType.Cube, door, new(edge * .99f, .73f, -.162f),
                    new(.04f, .25f, .02f), status);
            }
            return door;
        }

        void Fixture(StationTask task, Vector3 at, string label, string model)
        {
            var terminal = Stage.Group(label, root, at);
            Stage.Model(Props, model, terminal, new(0, -.14f, 0), .69f, metal);
            Stage.Shape("Console frame", PrimitiveType.Cube, terminal, new(0, -.18f, .10f), new(.83f, .64f, .27f), black);
            Stage.Shape("Terminal pedestal", PrimitiveType.Cube, terminal, new(0, -.85f, .13f),
                new(.49f, 1.04f, .42f), deck, solid: true);
            Stage.Shape("Activity light", PrimitiveType.Cube, terminal, new(-.31f, .02f, -.407f),
                new(.095f, .021f, .014f), cyan);
            Sign(terminal, new(0, .18f, -.34f), label, label.Length > 11 ? 21 : 28);
            var hit = Stage.Group("Interaction volume", terminal, new(0, -.13f, -.06f)).gameObject.AddComponent<BoxCollider>();
            hit.size = new(.85f, .87f, .67f);
            targets.Add(hit, task);
        }

        static Text Sign(Transform parent, Vector3 position, string value, int size)
        {
            var panel = Stage.Panel(parent, "Panel", position, new Vector2(260, 63), .0031f);
            Stage.Image(panel.transform, "Panel backing", Vector2.zero, new(260, 63), new Color(.022f, .061f, .091f, .96f));
            var text = Stage.Text(panel.transform, "Label", value, Vector2.zero, new(250, 58), size, Stage.White, TextAnchor.MiddleCenter);
            Stage.Bold(text);
            return text;
        }

        Transform Block(string name, Vector3 position, Vector3 scale, Material material, bool solid = false)
        {
            var body = Stage.Group(name, root, position);
            Stage.Shape("Surface", PrimitiveType.Cube, body, Vector3.zero, scale, material);
            if (solid) body.gameObject.AddComponent<BoxCollider>().size = scale;
            return body;
        }
    }
}



