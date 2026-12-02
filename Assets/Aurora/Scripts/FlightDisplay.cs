using System;
using UnityEngine;
using UnityEngine.UI;

namespace Aurora
{
    internal sealed class FlightDisplay
    {
        static readonly Color Fill = new(.028f, .059f, .096f, .96f);
        static readonly Color Rule = new(.16f, .32f, .39f, .85f);
        static readonly Color Quiet = new(.39f, .54f, .63f);
        static readonly Color Empty = new(.11f, .20f, .26f);
        readonly Canvas display;
        readonly SpatialPanel controls;
        readonly Text modules, reserve, hull, speed, hint, range, status, route;
        readonly Image[] charges = new Image[FlightModel.RequiredCores];
        readonly Image[] plates = new Image[FlightModel.FullHull];
        readonly Image[] throttle = new Image[12];

        public FlightDisplay(Transform ship, Action pause)
        {
            display = Stage.Panel(ship, "ECHO-7 / Flight instruments", new Vector3(0, -.365f, 1.15f),
                new Vector2(1020, 217), .00115f);
            var t = display.transform;
            Stage.Image(t, "Instrument bezel", Vector2.zero, new Vector2(1032, 229), Stage.Ink);
            Stage.Image(t, "Dark antireflection glass", Vector2.zero, new Vector2(1016, 213), Fill);
            Stage.Image(t, "Accent stripe", new Vector2(-393, 104), new Vector2(226, 3), Stage.Cyan);
            Stage.Image(t, "Top rule", new Vector2(113, 104), new Vector2(787, 1), Rule);
            Stage.Image(t, "Message divider", new Vector2(0, -43), new Vector2(979, 1), Rule);

            Label(t, "ЭНЕРГОМОДУЛИ", -363);
            Label(t, "КОРПУС", -111);
            Label(t, "СКОРОСТЬ", 127);
            modules = Metric(t, -363);
            hull = Metric(t, -111);
            speed = Metric(t, 127);
            Stage.Text(t, "Unit", "м/с", new Vector2(107, 28), new Vector2(65, 36), 21, Quiet);
            reserve = Stage.Text(t, "Reserve modules", "", new Vector2(-311, 28), new Vector2(126, 35), 16, Stage.Amber);

            for (var i = 0; i < charges.Length; i++)
                charges[i] = Bar(t, "Core charge", -441 + 72 * i, 64);
            for (var i = 0; i < plates.Length; i++)
                plates[i] = Bar(t, "Hull plating", -164 + 103 * i, 94);
            for (var i = 0; i < throttle.Length; i++)
                throttle[i] = Bar(t, "Throttle mark", 20 + 20 * i, 13);

            foreach (var x in new[] {-248, -10, 271})
                Stage.Image(t, "Instrument divider", new Vector2(x, 28), new Vector2(1, 119), Rule);

            route = Stage.Text(t, "Route stage", "", new Vector2(385, 69), new Vector2(204, 39), 17, Quiet, TextAnchor.MiddleCenter);
            var pauseButton = SpatialPanel.Button(display, "Пауза  Ⅱ", 381, 23, 167);
            controls = new SpatialPanel(display, (pauseButton, pause));
            status = Stage.Text(t, "Alert", "", new Vector2(385, -17), new Vector2(180, 33), 15,
                Stage.Red, TextAnchor.MiddleCenter);
            hint = Stage.Text(t, "Navigation", "", new Vector2(-118, -72), new Vector2(713, 48), 25, Stage.Cyan);
            range = Stage.Text(t, "Remaining distance", "", new Vector2(405, -72), new Vector2(166, 48), 24,
                Stage.White, TextAnchor.MiddleRight);
        }

        public void Show(bool visible) => display.gameObject.SetActive(visible);
        public void Point(Ray ray, bool pressed) => controls.Point(ray, pressed);

        public void Suggest(string text, Color color)
        {
            hint.text = text;
            hint.color = color;
        }

        public void Refresh(FlightModel flight, int meters)
        {
            modules.text = $"{flight.Cores}/{FlightModel.RequiredCores}";
            reserve.text = flight.BonusCores > 0 ? $"РЕЗЕРВ +{flight.BonusCores}" : "";
            hull.text = $"{flight.Hull}/{FlightModel.FullHull}";
            speed.text = $"{flight.Speed:00}";
            var seconds = (int)flight.Elapsed;
            route.text = $"СЕКТОР {flight.Sector}/3   {seconds / 60:00}:{seconds % 60:00}";
            range.text = $"{meters} м";
            var damaged = flight.Hull < FlightModel.FullHull;
            status.text = damaged ? "ПОВРЕЖДЕНИЕ" : "";
            hull.color = damaged ? Stage.Amber : Stage.White;

            for (var i = 0; i < charges.Length; i++)
                charges[i].color = i < flight.Cores ? Stage.Cyan : Empty;
            for (var i = 0; i < plates.Length; i++)
                plates[i].color = i < flight.Hull ? damaged ? Stage.Amber : Stage.Cyan : Stage.Red;

            var bars = Mathf.CeilToInt(Mathf.InverseLerp(6, 37, flight.Speed) * throttle.Length);
            for (var i = 0; i < throttle.Length; i++)
                throttle[i].color = i < bars ? i >= 9 ? Stage.Amber : Stage.Cyan : Empty;
        }

        static void Label(Transform root, string caption, int x) =>
            Stage.Text(root, caption, caption, new Vector2(x, 70), new Vector2(221, 36), 17, Quiet);

        static Text Metric(Transform root, int x)
        {
            var value = Stage.Text(root, "Reading", "", new Vector2(x, 27), new Vector2(221, 62), 37, Stage.White);
            value.verticalOverflow = VerticalWrapMode.Overflow;
            Stage.Bold(value);
            return value;
        }

        static Image Bar(Transform root, string name, float x, float width) =>
            Stage.Image(root, name, new Vector2(x, -19), new Vector2(width, 7), Empty);
    }
}

