using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aurora
{
    internal static class Stage
    {
        public static readonly Color Ink = new(.035f, .075f, .12f);
        public static readonly Color Cyan = new(.22f, .93f, .90f);
        public static readonly Color Amber = new(1, .61f, .26f);
        public static readonly Color Red = new(1, .30f, .32f);
        public static readonly Color White = new(.89f, .95f, 1);
        static Font regular, bold;

        public static Transform Group(string name, Transform parent, Vector3 position)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = position;
            return node;
        }

        public static Material Material(Color color, bool glow = false)
        {
            var material = new Material(Resources.Load<Shader>("Aurora/Surface"));
            material.color = color;
            material.SetFloat("_Glow", glow ? 1f : 0f);
            return material;
        }

        public static Material Textured(Color color, string texture, float tiles, float strength, string shaderName = "Surface")
        {
            var material = new Material(Resources.Load<Shader>($"Aurora/{shaderName}"));
            material.color = color;
            var image = Resources.Load<Texture2D>($"Aurora/Art/{texture}");
            if (!image) return material;
            material.mainTexture = image;
            material.SetFloat("_WorldScale", tiles);
            material.SetFloat("_TextureMix", strength);
            return material;
        }

        public static Transform Shape(string name, PrimitiveType type, Transform parent, Vector3 position,
            Vector3 scale, Material material, bool solid = false)
        {
            var node = GameObject.CreatePrimitive(type);
            node.name = name;
            node.transform.SetParent(parent, false);
            node.transform.localPosition = position;
            node.transform.localScale = scale;
            var renderer = node.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (!solid) UnityEngine.Object.Destroy(node.GetComponent<Collider>());
            return node.transform;
        }

        public static Transform Model(string pack, string asset, Transform parent, Vector3 position, float size, Material surface = null)
        {
            var prefab = Resources.Load<GameObject>($"Aurora/{pack}/{asset}");
            if (!prefab) throw new InvalidOperationException($"Missing model: {pack}/{asset}");
            var holder = Group(asset, parent, position);
            var model = UnityEngine.Object.Instantiate(prefab, holder).transform;
            model.localPosition = Vector3.zero;
            var renderers = model.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                if (surface)
                {
                    var materials = renderer.sharedMaterials;
                    for (var i = 0; i < materials.Length; i++) materials[i] = surface;
                    renderer.sharedMaterials = materials;
                }
            }
            var widest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            // Normalize to world meters, including props parented to scaled scenery.
            var scale = size * Mathf.Abs(holder.lossyScale.x) / Mathf.Max(.0001f, widest);
            model.localScale *= scale;
            model.localPosition -= holder.InverseTransformPoint(bounds.center) * scale;
            return holder;
        }

        public static Transform Ring(Transform parent, Vector3 center, float radius, Material material, int segments = 28)
        {
            var holder = Group("Ring", parent, center);
            // Single mesh keeps large sets of approach lights cheap to render.
            var vertices = new Vector3[segments * 4];
            var triangles = new int[segments * 12];
            var width = radius * .024f;
            var indices = new[] {0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2};
            for (var i = 0; i < segments; i++)
            {
                var a = Point(i + .075f);
                var b = Point(i + .925f);
                var index = i * 4;
                vertices[index] = a * (radius - width);
                vertices[index + 1] = a * (radius + width);
                vertices[index + 2] = b * (radius + width);
                vertices[index + 3] = b * (radius - width);
                // Both sides are visible in case the pilot looks back.
                for (var t = 0; t < indices.Length; t++) triangles[i * 12 + t] = index + indices[t];
            }
            var mesh = new Mesh { name = "Approach lights", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            holder.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = holder.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            Vector3 Point(float step)
            {
                var angle = step * Mathf.PI * 2 / segments;
                return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            }
            return holder;
        }

        public static Canvas Panel(Transform parent, string name, Vector3 position, Vector2 size, float scale)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            panel.transform.SetParent(parent, false);
            panel.transform.localPosition = position;
            panel.transform.localScale = Vector3.one * scale;
            var canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)panel.transform).sizeDelta = size;
            return canvas;
        }

        public static Image Image(Transform parent, string name, Vector2 center, Vector2 size, Color tint)
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(Image));
            Place(item.GetComponent<RectTransform>(), parent, center, size);
            var image = item.GetComponent<Image>();
            image.color = tint;
            return image;
        }

        public static Text Text(Transform parent, string name, string value, Vector2 center, Vector2 size,
            int fontSize, Color tint, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(Text));
            Place(item.GetComponent<RectTransform>(), parent, center, size);
            var text = item.GetComponent<Text>();
            text.font = regular ? regular : regular = Resources.Load<Font>("Aurora/Fonts/Manrope-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = fontSize;
            text.color = tint;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        public static void Bold(Text text)
        {
            bold = bold ? bold : Resources.Load<Font>("Aurora/Fonts/Manrope-Bold");
            if (bold) text.font = bold;
            else text.fontStyle = FontStyle.Bold;
        }

        static void Place(RectTransform item, Transform parent, Vector2 center, Vector2 size)
        {
            item.SetParent(parent, false);
            item.anchorMin = item.anchorMax = new Vector2(.5f, .5f);
            item.anchoredPosition = center;
            item.sizeDelta = size;
        }

        public static AudioClip Clip(string pack, string name) =>
            Resources.Load<AudioClip>($"Aurora/{pack}/{name}");

        public static Camera Camera(Transform parent, bool passthrough)
        {
            var node = Group("View", parent, Vector3.zero);
            node.gameObject.tag = "MainCamera";
            var camera = node.gameObject.AddComponent<Camera>();
            node.gameObject.AddComponent<AudioListener>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = passthrough ? Color.clear : new Color(.014f, .025f, .066f);
            camera.nearClipPlane = .045f;
            camera.farClipPlane = 1100;
            camera.fieldOfView = 66;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            QualitySettings.antiAliasing = 4;
            return camera;
        }
    }

    internal sealed class SpatialPanel
    {
        readonly (Image image, Action action)[] buttons;
        readonly Canvas panel;
        readonly Color[] original;
        int hover = -1;

        public SpatialPanel(Canvas canvas, params (Image image, Action action)[] buttons)
        {
            panel = canvas;
            this.buttons = buttons;
            original = new Color[buttons.Length];
            for (var i = 0; i < buttons.Length; i++) original[i] = buttons[i].image.color;
        }

        public void Point(Ray ray, bool pressed)
        {
            hover = -1;
            if (panel.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                if (Mouse.current != null)
                {
                    var screenPoint = Mouse.current.position.ReadValue();
                    for (var i = 0; i < buttons.Length; i++)
                    {
                        var button = buttons[i].image;
                        if (button.gameObject.activeInHierarchy &&
                            RectTransformUtility.RectangleContainsScreenPoint(button.rectTransform, screenPoint)) hover = i;
                    }
                }
            }
            else
            {
                var plane = new Plane(panel.transform.forward, panel.transform.position);
                if (plane.Raycast(ray, out var distance) && distance < 8)
                {
                    var hit = ray.GetPoint(distance);
                    for (var i = 0; i < buttons.Length; i++)
                    {
                        var button = buttons[i].image;
                        if (button.gameObject.activeInHierarchy &&
                            button.rectTransform.rect.Contains(button.rectTransform.InverseTransformPoint(hit))) hover = i;
                    }
                }
            }

            for (var i = 0; i < buttons.Length; i++)
                buttons[i].image.color = i == hover ? Color.Lerp(original[i], Stage.Cyan, .28f) : original[i];
            if (pressed && hover >= 0) buttons[hover].action();
        }

        public static Image Button(Canvas panel, string label, float x, float y, float width)
        {
            var button = Stage.Image(panel.transform, label, new Vector2(x, y), new Vector2(width, 52), new Color(.09f, .20f, .28f));
            Stage.Text(button.transform, "Label", label, Vector2.zero, new Vector2(width - 10, 52), 22, Stage.White, TextAnchor.MiddleCenter);
            return button;
        }
    }
}







