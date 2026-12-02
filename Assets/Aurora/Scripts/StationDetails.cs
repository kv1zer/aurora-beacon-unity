using UnityEngine;

namespace Aurora
{
    internal sealed class StationDetails
    {
        readonly Transform root;
        readonly Material ceramic = Stage.Textured(new(.47f, .49f, .49f), "Metal", 2.8f, .53f, "StationMetal");
        readonly Material graphite = Stage.Textured(new(.17f, .21f, .25f), "Metal", 3.1f, .51f, "StationMetal");
        readonly Material alloy = Stage.Textured(new(.47f, .42f, .33f), "Metal", 4f, .68f, "StationMetal");
        readonly Material amber = Stage.Material(new(.97f, .58f, .25f), true);
        readonly Material ice = Stage.Material(new(.49f, .88f, .97f), true);
        readonly Mesh plate = MakePlate();

        public StationDetails(Transform station)
        {
            root = Stage.Group("Maintenance and surface details", station, Vector3.zero);
            BuildLighting();
            BuildServicePanels();
            BuildPumpHardware();
            BuildRadioBay();
        }

        void BuildLighting()
        {
            for (var bay = 0; bay < 12; bay++)
            {
                var z = .2f + bay * 2f;
                Slab("Ceiling fixture body", new(0, 2.876f, z), new(1.62f, .077f, .29f), graphite);
                for (var strip = -1; strip <= 1; strip += 2)
                    Box("Diffuser strip", new(0, 2.827f, z + strip * .092f), new(1.42f, .018f, .043f), bay is >= 4 and <= 6 ? amber : ice);
                for (var side = -1; side <= 1; side += 2)
                    Box("Service cable", new(side * 1.77f, 2.72f, z + .68f), new(.053f, .062f, 1.31f), alloy);
            }
        }

        void BuildServicePanels()
        {
            foreach (var z in new[] {1.05f, 4.1f, 6.7f, 8.6f, 10.1f, 13.2f, 15.8f, 17.9f, 21.3f, 23.8f})
            {
                for (var side = -1; side <= 1; side += 2)
                {
                    var x = side * 2.135f;
                    var turn = Quaternion.Euler(0, -side * 90, 0);
                    var panel = Slab("Beveled service cover", new(x, 1.84f, z), new(.75f, .59f, .068f), ceramic);
                    panel.localRotation = turn;
                    var inset = Slab("Inset panel", new(x - side * .043f, 1.84f, z), new(.66f, .48f, .018f), graphite);
                    inset.localRotation = turn;
                    for (var corner = -1; corner <= 1; corner += 2)
                    {
                        Box("Cover bolt", new(x - side * .057f, 1.66f, z + corner * .24f), new(.017f, .045f, .042f), alloy);
                        Box("Cover bolt", new(x - side * .057f, 2.02f, z + corner * .24f), new(.017f, .045f, .042f), alloy);
                    }
                    Box("Panel indicator", new(x - side * .057f, 1.95f, z - .084f), new(.012f, .026f, .16f), z < 14 ? amber : ice);
                }
            }

            for (var row = 0; row < 8; row++)
                Box("Airlock tread", new(0, .023f, 1.18f + row * .096f), new(1.25f, .018f, .042f), alloy);
        }

        void BuildPumpHardware()
        {
            for (var valve = 0; valve < 3; valve++)
            {
                var x = -1.65f + valve;
                Slab("Pump service mount", new(x, .78f, 12.77f), new(.63f, .71f, .30f), graphite);
                Stage.Shape("Cooling cartridge", PrimitiveType.Cylinder, root, new(x, .55f, 12.72f),
                    new(.24f, .19f, .24f), alloy);
                for (var rib = 0; rib < 4; rib++)
                    Stage.Shape("Cartridge cooling fin", PrimitiveType.Cylinder, root, new(x, .37f + .115f * rib, 12.72f),
                        new(.32f, .019f, .32f), ceramic);
                Slab("Valve faceplate", new(x, 1.08f, 12.54f), new(.44f, .37f, .095f), alloy);
                Stage.Ring(root, new(x, 1.08f, 12.476f), .122f, amber, 20);
                for (var stripe = 0; stripe < 3; stripe++)
                    Box("Pump warning strip", new(x - .17f + stripe * .17f, .235f, 12.411f),
                        new(.061f, .16f, .021f), amber).localRotation = Quaternion.Euler(0, 0, -29);
            }
        }

        void BuildRadioBay()
        {
            for (var side = -1; side <= 1; side += 2)
            {
                var rack = Slab("Antenna distribution rack", new(side * 2.08f, 1.82f, 19.01f), new(.84f, 1.02f, .12f), graphite);
                rack.localRotation = Quaternion.Euler(0, -side * 90, 0);
                for (var port = 0; port < 6; port++)
                {
                    Box("Rack outlet", new(side * 2.002f, 1.52f + port * .108f, 18.99f), new(.051f, .041f, .52f), ceramic);
                    Box("Rack indicator", new(side * 1.971f, 1.53f + port * .108f, 19.18f), new(.014f, .019f, .058f), port % 3 == 0 ? amber : ice);
                }
            }
        }

        Transform Box(string label, Vector3 position, Vector3 size, Material material) =>
            Stage.Shape(label, PrimitiveType.Cube, root, position, size, material);

        Transform Slab(string label, Vector3 position, Vector3 size, Material material)
        {
            var part = Stage.Group(label, root, position);
            part.localScale = size;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = plate;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        static Mesh MakePlate()
        {
            var outline = new Vector2[]
            {
                new(-.40f, -.50f), new(-.50f, -.40f), new(-.50f, .40f), new(-.40f, .50f),
                new(.40f, .50f), new(.50f, .40f), new(.50f, -.40f), new(.40f, -.50f)
            };
            var points = new Vector3[16];
            var triangles = new System.Collections.Generic.List<int>();
            for (var i = 0; i < outline.Length; i++)
            {
                points[i] = new(outline[i].x, outline[i].y, -.5f);
                points[i + 8] = new(outline[i].x, outline[i].y, .5f);
                var next = (i + 1) % outline.Length;
                triangles.AddRange(new[] {i, i + 8, next + 8, i, next + 8, next});
            }
            for (var i = 1; i < outline.Length - 1; i++)
                triangles.AddRange(new[] {0, i, i + 1, 8, i + 9, i + 8});

            var mesh = new Mesh { name = "Beveled equipment plate", vertices = points, triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
