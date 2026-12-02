using UnityEngine;

namespace Aurora
{
    internal sealed class StationDecor
    {
        const string SurveyPack = "quaternius-ultimate-space";
        readonly Transform root;
        readonly Material steel = Stage.Textured(new(.32f, .40f, .45f), "Metal", 2f, .78f, "StationMetal");
        readonly Material tile = Stage.Textured(new(.19f, .26f, .31f), "Metal", 2.4f, .64f, "StationMetal");
        readonly Material dark = Stage.Material(new(.077f, .12f, .16f));
        readonly Material amber = Stage.Material(new(.79f, .48f, .19f), true);
        readonly Material blue = Stage.Material(new(.08f, .51f, .64f), true);
        readonly Material green = Stage.Material(new(.22f, .78f, .53f), true);
        readonly Material outerRoute, innerRoute;
        Transform scanner;

        public StationDecor(Transform parent)
        {
            root = Stage.Group("Station details", parent, Vector3.zero);
            outerRoute = Stage.Material(new(.13f, .22f, .27f), true);
            innerRoute = Stage.Material(new(.13f, .22f, .27f), true);
            WallPanels();
            DressDock();
            DressEngineBay();
            DressRadioRoom();
            DressObservatory();
            _ = new StationDetails(root);
        }

        public void Show(StationStory story)
        {
            if (story.Contacted && scanner) scanner.Rotate(0, 0, Time.deltaTime * 28f);
            if (!story.Done) return;
            var selected = story.ChoseOuterRoute ? outerRoute : innerRoute;
            selected.color = Stage.Cyan;
        }

        void WallPanels()
        {
            for (var bay = 0; bay < 12; bay++)
            {
                var z = .8f + bay * 2f;
                Panel("Central deck tile", new(0, .003f, z), new(1.35f, .012f, 1.94f), tile);
                Panel("Deck junction", new(0, .012f, z + .93f), new(1.57f, .009f, .041f), steel);
                foreach (var side in new[] {-1f, 1f})
                {
                    Panel("Double skin", new(side * 2.254f, 1.70f, z), new(.073f, 1.89f, 1.81f), dark);
                    Panel("Wall plate high", new(side * 2.20f, 2.36f, z), new(.048f, .51f, 1.71f), steel);
                    Panel("Wall plate low", new(side * 2.20f, .83f, z), new(.049f, .38f, 1.71f), tile);
                    Panel("Wall bracket", new(side * 2.17f, 2.10f, z - .70f), new(.084f, .23f, .085f), steel);
                    Panel("Wall bracket", new(side * 2.17f, 2.10f, z + .70f), new(.084f, .23f, .085f), steel);
                    Panel("Ceiling conduit", new(side * 1.65f, 2.76f, z), new(.19f, .15f, 1.98f), dark);
                    Panel("Emergency conduit", new(side * 1.58f, 2.682f, z), new(.02f, .018f, 1.92f), bay < 4 ? amber : blue);
                    Panel("Louver surround", new(side * 2.20f, 1.48f, z), new(.052f, .60f, .71f), steel);
                    for (var slat = 0; slat < 4; slat++)
                        Panel("Louver", new(side * 2.167f, 1.27f + slat * .13f, z), new(.023f, .047f, .54f), dark);
                }
            }

            foreach (var z in new[] {2.15f, 7.18f, 13.66f, 19.40f})
            {
                Panel("Threshold channel", new(0, .018f, z), new(2.26f, .019f, .22f), dark);
                for (var stripe = -5; stripe <= 5; stripe++)
                    Panel("Threshold warning", new(stripe * .196f, .031f, z), new(.085f, .011f, .185f), amber)
                        .localRotation = Quaternion.Euler(0, 36, 0);
            }
        }

        void DressDock()
        {
            Prop("Pickup_Crate", new(1.91f, .27f, 5.1f), .48f, steel, -12, true, SurveyPack);
            Prop("House_Door", new(2.17f, 1.24f, 4.63f), 1.35f, tile, -90, pack: SurveyPack);
            Prop("container", new(-1.85f, .34f, 3.03f), .72f, steel, solid: true);
            Prop("structure-barrier", new(1.97f, .33f, 3.08f), .65f, tile, 90, solid: true);
            Prop("floor-panel-straight", new(0, .009f, 3.5f), .89f, steel);
            Prop("container-wide", new(-1.77f, .43f, 3.74f), 1.04f, steel, solid: true);
            Prop("container-flat-open", new(1.69f, .45f, 4.0f), .92f, tile, solid: true);
            Prop("chair", new(-1.87f, .61f, 6.56f), .92f, dark, 55, solid: true);
            Prop("wall-banner", new(-2.10f, 1.91f, 1.71f), .92f, blue, 85);
            Prop("floor-detail", new(1.70f, .014f, 6.12f), .80f, steel);
            Panel("Marked locker housing", new(1.43f, .50f, 5.57f), new(.89f, .97f, .69f), tile, solid: true);
            Panel("Locker drawer seam", new(1.43f, .77f, 5.20f), new(.73f, .025f, .051f), dark);
            Panel("Spare cell backlight", new(1.40f, .99f, 5.44f), new(.43f, .049f, .023f), green);
        }

        void DressEngineBay()
        {
            Prop("Connector", new(-1.92f, 2.45f, 9.71f), .47f, steel, 90, pack: SurveyPack);
            Prop("MetalSupport", new(-2.01f, 1.56f, 11.65f), .94f, steel, 90, true, SurveyPack);
            Prop("Roof_VentL", new(1.60f, 2.54f, 10.77f), .61f, tile, 90, pack: SurveyPack);
            Prop("metal_toolbox", new(-1.80f, .31f, 8.53f), .42f, steel, 12, true, "poly-haven-workshop");
            foreach (var side in new[] {-1f, 1f})
            {
                var x = side * 1.89f;
                for (var run = 0; run < 3; run++)
                {
                    Stage.Shape("Coolant duct", PrimitiveType.Cylinder, root, new(x + side * run * .095f, 2.35f - run * .20f, 10.77f),
                        new(.13f, 1.62f, .13f), steel, solid: true).localRotation = Quaternion.Euler(90, 0, 0);
                    Panel("Conduit clamp", new(x, 2.35f - run * .2f, 10.03f), new(.28f, .17f, .11f), dark);
                }
                Prop("pipe-bend-diagonal", new(x, 2.45f, 9.18f), .66f, steel, 90);
                Prop("pipe-end", new(x, 2.36f, 12.34f), .39f, tile, 90);
                Prop("pipe-ring", new(x, 2.28f, 10.77f), .33f, steel, 90);
                Prop("pipe-bend", new(x, 1.71f, 11.46f), .52f, steel, 90, solid: true);
                Prop("pipe", new(x, .64f, 10.82f), .92f, tile, 90, solid: true);
                Prop("rail-narrow", new(x, .47f, 12.02f), .79f, dark, 90, solid: true);
            }
            Stage.Model("modular-space-kit", "template-detail", root, new(-2.16f, 2.35f, 11.6f), .46f, steel)
                .localRotation = Quaternion.Euler(0, 90, 0);
            Stage.Model("modular-space-kit", "template-floor-layer-hole", root, new(1.70f, .011f, 10.1f), .74f, tile);
            Panel("Pump skid", new(-.65f, .22f, 12.77f), new(2.78f, .43f, .69f), dark, solid: true);
            Panel("Cooling manifold", new(-.65f, .68f, 12.65f), new(2.54f, .26f, .27f), steel, solid: true);
            for (var joint = -3; joint <= 3; joint++)
                Panel("Manifold collar", new(-.65f + joint * .35f, .68f, 12.49f), new(.09f, .25f, .10f), amber);
        }

        void DressRadioRoom()
        {
            Prop("Pickup_Jar", new(-1.92f, 1.03f, 16.65f), .27f, blue, pack: SurveyPack);
            Prop("table-display-small", new(-1.87f, .69f, 16.56f), .75f, steel, 90, solid: true);
            Prop("display-wall-wide", new(-1.62f, 2.30f, 17.59f), 1.09f, steel);
            Prop("computer-screen", new(-1.65f, .94f, 15.58f), .56f, tile, solid: true);
            Prop("computer-wide", new(1.65f, .92f, 15.57f), .79f, steel, solid: true);
            Prop("chair", new(1.74f, .56f, 17.38f), .83f, dark, 44, solid: true);
            Panel("Data bus", new(1.88f, .91f, 18.18f), new(.24f, .17f, 1.45f), dark, solid: true);
            for (var i = 0; i < 6; i++)
                Panel("Status light", new(1.75f, .975f, 17.66f + i * .17f), new(.031f, .03f, .068f), i % 2 == 0 ? blue : green);
        }

        void DressObservatory()
        {
            var window = Stage.Shape("Orbit viewport", PrimitiveType.Quad, root, new(0, 1.80f, 24.55f),
                new(4.05f, 1.95f, 1), dark);
            var view = new Material(Resources.Load<Shader>("Aurora/PreviewWindow"));
            view.mainTexture = Resources.Load<Texture2D>("Aurora/Art/Approach");
            window.GetComponent<MeshRenderer>().sharedMaterial = view;
            Panel("Window sill", new(0, .83f, 24.43f), new(4.28f, .15f, .3f), steel);
            Panel("Window brow", new(0, 2.78f, 24.42f), new(4.28f, .17f, .3f), steel);
            foreach (var x in new[] {-2.07f, -.86f, .86f, 2.07f})
                Panel("Viewport frame", new(x, 1.8f, 24.42f), new(.095f, 1.98f, .22f), dark);
            Prop("wall-window-frame", new(1.73f, 1.65f, 24.42f), .64f, steel);
            Prop("table-inset", new(-1.87f, .46f, 21.67f), .76f, steel, 90, solid: true);
            Prop("chair", new(-1.87f, .65f, 22.20f), .89f, dark, 25, solid: true);
            scanner = Stage.Ring(root, new(0, 2.32f, 24.27f), .31f, green, 32);
            for (var i = 0; i < 8; i++)
            {
                var z = 22.19f + i * .26f;
                Panel("Outer route light", new(-.46f - i * .045f, .022f, z), new(.045f, .024f, .185f), outerRoute);
                Panel("Inner route light", new(.44f + i * .026f, .022f, z), new(.045f, .024f, .185f), innerRoute);
            }
        }

        Transform Panel(string label, Vector3 at, Vector3 dimensions, Material material, bool solid = false) =>
            Stage.Shape(label, PrimitiveType.Cube, root, at, dimensions, material, solid);

        void Prop(string asset, Vector3 at, float size, Material material, float turn = 0, bool solid = false, string pack = "space-station-kit")
        {
            var prop = Stage.Model(pack, asset, root, at, size, material);
            prop.localRotation = Quaternion.Euler(0, turn, 0);
            if (!solid) return;

            var renderers = prop.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            var collision = Stage.Group(asset + " collision", root, root.InverseTransformPoint(bounds.center))
                .gameObject.AddComponent<BoxCollider>();
            collision.size = bounds.size;
        }
    }
}


