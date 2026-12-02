using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aurora
{
    internal sealed class FlightTerminal
    {
        static readonly Vector2 DesignSize = new(1600, 900);
        static readonly Color Caption = new(.69f, .80f, .87f);
        static readonly Color Accent = new(.49f, .92f, .98f);
        static readonly Color Panel = new(.058f, .112f, .153f, .97f);
        readonly GameObject page;
        readonly Canvas canvas;
        readonly CanvasScaler scaler;
        readonly Transform anchor;
        readonly Text title, information, sections, capsule, launchLabel, secondaryLabel;
        readonly Image capsuleLight;
        readonly SpatialPanel controls;
        readonly Action confirm;
        bool headsetLayout, canReturn;

        public FlightTerminal(Transform anchor, Action start, Action station, Action toggle, Action back, Action exit)
        {
            this.anchor = anchor;
            confirm = start;
            page = new GameObject("Flight terminal", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvas = page.GetComponent<Canvas>();
            scaler = page.GetComponent<CanvasScaler>();
            var content = new GameObject("Menu layout", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(page.transform, false);
            content.sizeDelta = DesignSize;

            Stage.Image(content, "Base", Vector2.zero, DesignSize, new Color(.014f, .029f, .051f));
            var image = new GameObject("Station approach", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(content, false);
            image.rectTransform.sizeDelta = DesignSize;
            image.texture = Resources.Load<Texture2D>("Aurora/Art/Approach");
            image.color = image.texture ? Color.white : new Color(.035f, .085f, .14f);
            image.raycastTarget = false;
            AddShade(content);

            for (var i = 0; i < 3; i++)
                Stage.Image(content, "Emblem stripe", new Vector2(-703 + i * 10, 399), new Vector2(5, 23 - i * 5), Accent);
            Stage.Bold(Stage.Text(content, "Shuttle registry", "ЭХО–7", new Vector2(-616, 398), new Vector2(100, 40),
                26, Stage.White));
            Stage.Image(content, "Telemetry background", new Vector2(569, 398), new Vector2(310, 38),
                new Color(.026f, .063f, .09f, .93f));
            capsuleLight = Stage.Image(content, "Telemetry lamp", new Vector2(427, 398), new Vector2(10, 10), Accent);
            capsule = Stage.Text(content, "Futurift status", "", new Vector2(574, 398), new Vector2(255, 38), 17,
                Caption, TextAnchor.MiddleRight);

            sections = Stage.Text(content, "Activity", "", new Vector2(0, 78), new Vector2(1150, 44),
                22, Accent, TextAnchor.MiddleCenter);
            title = Stage.Text(content, "Title", "", new Vector2(0, -4), new Vector2(1370, 133),
                86, Stage.White, TextAnchor.MiddleCenter);
            Stage.Bold(title);
            title.verticalOverflow = VerticalWrapMode.Overflow;
            information = Stage.Text(content, "Briefing", "", new Vector2(0, -108), new Vector2(1060, 94),
                25, Caption, TextAnchor.MiddleCenter);

            Stage.Image(content, "Action bar", new Vector2(0, -248), new Vector2(1210, 122), new Color(.022f, .049f, .071f, .94f));
            Stage.Image(content, "Action bar rule", new Vector2(0, -187), new Vector2(1210, 2), new Color(.31f, .73f, .81f, .68f));
            var launch = Button(content, "Начать полёт", -404, -248, 340, Accent, new Color(.04f, .10f, .14f));
            launchLabel = launch.GetComponentInChildren<Text>();
            var secondary = Button(content, "Глава 2 / Станция", -86, -248, 265, Panel, Stage.White);
            secondaryLabel = secondary.GetComponentInChildren<Text>();
            var capsuleButton = Button(content, "Futurift", 188, -248, 260, Panel, Stage.White);
            var exitButton = Button(content, "Выход", 446, -248, 226, Panel, Stage.White);
            controls = new SpatialPanel(canvas, (launch, start),
                (secondary, () => { if (canReturn) back(); else station(); }), (capsuleButton, toggle), (exitButton, exit));
            Stage.Text(content, "Controls", "КУРС  WASD / СТИК        ТЯГА  SHIFT / A        ТОРМОЗ  ПРОБЕЛ / ХВАТ        ПАУЗА  ESC / MENU",
                new Vector2(0, -389), new Vector2(1260, 50), 18, Caption, TextAnchor.MiddleCenter);
            SetHeadset(false);
        }

        public void SetHeadset(bool tracked)
        {
            headsetLayout = tracked;
            if (tracked)
            {
                page.transform.SetParent(anchor, false);
                page.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                page.transform.localScale = Vector3.one * .00132f;
                ((RectTransform)page.transform).sizeDelta = DesignSize;
                canvas.renderMode = RenderMode.WorldSpace;
                scaler.dynamicPixelsPerUnit = 2;
            }
            else
            {
                page.transform.SetParent(null, false);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 20;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = DesignSize;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Shrink;
            }
        }

        public void Show(bool visible) => page.SetActive(visible);

        public void Update(Ray ray, bool pressed)
        {
            if (!headsetLayout && Keyboard.current?.enterKey.wasPressedThisFrame == true)
                confirm();
            else
                controls.Point(ray, pressed);
        }

        public void SetCapsule(bool enabled)
        {
            capsule.text = enabled ? "КАПСУЛА   ВКЛЮЧЕНА" : "КАПСУЛА   ВЫКЛЮЧЕНА";
            capsuleLight.color = enabled ? Accent : new Color(.48f, .57f, .63f);
        }

        public void SetScreen(string section, string heading, string body, string action, bool canReturn)
        {
            this.canReturn = canReturn;
            sections.text = section;
            title.text = heading;
            information.text = body;
            launchLabel.text = action;
            secondaryLabel.text = canReturn ? "В ангар" : "Глава 2 / Станция";
        }

        static Image Button(Transform parent, string label, int x, int y, int width, Color fill, Color text)
        {
            var item = Stage.Image(parent, label, new Vector2(x, y), new Vector2(width, 70), fill);
            var name = Stage.Text(item.transform, "Label", label, Vector2.zero, new Vector2(width - 22, 70),
                25, text, TextAnchor.MiddleCenter);
            Stage.Bold(name);
            return item;
        }

        static void AddShade(Transform parent)
        {
            var strip = new Texture2D(1, 128, TextureFormat.RGBA32, false);
            strip.wrapMode = TextureWrapMode.Clamp;
            for (var y = 0; y < strip.height; y++)
            {
                var t = (float)y / (strip.height - 1);
                var lower = 1 - Mathf.SmoothStep(0, 1, (t - .12f) / .62f);
                var upper = Mathf.SmoothStep(0, 1, (t - .75f) / .25f) * .63f;
                strip.SetPixel(0, y, new Color(.015f, .032f, .058f, Mathf.Min(.98f, lower + upper)));
            }
            strip.Apply();
            var shade = new GameObject("Text contrast", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            shade.transform.SetParent(parent, false);
            shade.rectTransform.sizeDelta = DesignSize;
            shade.texture = strip;
            shade.raycastTarget = false;
        }
    }
}



