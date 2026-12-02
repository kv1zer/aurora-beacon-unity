using System;
using UnityEngine;
using UnityEngine.UI;

namespace Aurora
{
    internal sealed class StationInterface : IDisposable
    {
        static readonly Vector2 Design = new(1280, 720);
        static readonly Color Panel = new(.024f, .057f, .091f, .96f);
        readonly Transform head;
        readonly Canvas hud, pause;
        readonly SpatialPanel buttons;
        readonly Material visor;
        readonly Text objective, prompt, dispatch, controls;
        readonly Image aimDot, dispatchBackground;
        bool headset;

        public StationInterface(Transform head, Action resume, Action leave)
        {
            this.head = head;
            visor = new Material(Resources.Load<Shader>("Aurora/StationOverlay"));
            hud = CreateCanvas("Station instruments", out var canvas);
            Stage.Image(canvas, "Objective backing", new(0, 252), new(810, 85), Panel);
            Stage.Image(canvas, "Hull ident", new(-335, 295), new(140, 3), Stage.Cyan);
            Label(canvas, "ГЛАВА 2   /   ПОСЛЕДНИЙ СИГНАЛ", 275, 16, Stage.Cyan);
            objective = Label(canvas, "", 240, 24, Stage.White);
            aimDot = Stage.Image(canvas, "Aim", Vector2.zero, new(5, 5), Stage.White);
            prompt = Label(canvas, "", -39, 25, Stage.Cyan);
            Stage.Bold(prompt);
            dispatchBackground = Stage.Image(canvas, "Radio backing", new(0, -241), new(855, 110), Panel);
            dispatch = Label(canvas, "", -241, 23, Stage.White, 810, 104);
            controls = Label(canvas, "", -320, 16, new Color(.72f, .84f, .9f));

            pause = CreateCanvas("Station pause", out var menu);
            Stage.Image(menu, "Dim", Vector2.zero, Design, new Color(.01f, .025f, .042f, .69f));
            Stage.Image(menu, "Menu backing", Vector2.zero, new(689, 283), Panel);
            Stage.Image(menu, "Accent", new(-249, 140), new(190, 3), Stage.Cyan);
            Label(menu, "ЭХО–7   /   БОРТОВОЙ ТЕРМИНАЛ", 92, 15, Stage.Cyan);
            var heading = Label(menu, "СТАНЦИЯ НА ПАУЗЕ", 43, 41, Stage.White, 615, 69);
            Stage.Bold(heading);
            var resumeButton = Button(menu, "Продолжить", -143);
            var leaveButton = Button(menu, "В главное меню", 143);
            buttons = new SpatialPanel(pause, (resumeButton, resume), (leaveButton, leave));
            Configure(hud, false, 40);
            Configure(pause, false, 41);
            SetPaused(false);
        }

        public void SetTracking(bool tracked)
        {
            if (headset == tracked) return;
            headset = tracked;
            Configure(hud, tracked, 40);
            Configure(pause, tracked, 41);
        }

        public void SetPaused(bool paused)
        {
            hud.gameObject.SetActive(!paused);
            pause.gameObject.SetActive(paused);
        }

        public void Point(Ray ray, bool pressed) => buttons.Point(ray, pressed);

        public void Refresh(string currentObjective, string action, string radio, bool aimed)
        {
            objective.text = currentObjective;
            prompt.text = action;
            dispatch.text = radio;
            dispatchBackground.gameObject.SetActive(radio.Length > 0);
            aimDot.color = aimed ? Stage.Cyan : Stage.White;
            controls.text = headset ? "СТИК: ШАГ / ПОВОРОТ   •   ТРИГГЕР: ДЕЙСТВИЕ" :
                "WASD: ХОДЬБА   •   МЫШЬ: ОБЗОР   •   E: ДЕЙСТВИЕ   •   ESC: ПАУЗА";
        }

        void Configure(Canvas canvas, bool tracked, int order)
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            canvas.sortingOrder = order;
            if (tracked)
            {
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.transform.SetParent(head, false);
                canvas.transform.localPosition = Vector3.forward * 1.45f;
                canvas.transform.localScale = Vector3.one * .00165f;
                ((RectTransform)canvas.transform).sizeDelta = Design;
                scaler.dynamicPixelsPerUnit = 2;
            }
            else
            {
                canvas.transform.SetParent(null, false);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = Design;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Shrink;
            }

            foreach (var graphic in canvas.GetComponentsInChildren<Graphic>(true))
                graphic.material = tracked ? visor : null;
        }

        static Canvas CreateCanvas(string name, out RectTransform content)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            content = new GameObject("Layout", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(root.transform, false);
            content.sizeDelta = Design;
            return root.GetComponent<Canvas>();
        }

        static Text Label(Transform root, string value, float y, int size, Color color,
            float width = 788, float height = 45) =>
            Stage.Text(root, "Text", value, new(0, y), new(width, height), size, color, TextAnchor.MiddleCenter);

        static Image Button(Transform root, string title, int x)
        {
            var button = Stage.Image(root, title, new(x, -62), new(268, 62), new Color(.085f, .206f, .285f));
            Stage.Bold(Stage.Text(button.transform, "Label", title, Vector2.zero, new(247, 56),
                22, Stage.White, TextAnchor.MiddleCenter));
            return button;
        }

        public void Dispose()
        {
            if (hud) UnityEngine.Object.Destroy(hud.gameObject);
            if (pause) UnityEngine.Object.Destroy(pause.gameObject);
            UnityEngine.Object.Destroy(visor);
        }
    }
}

