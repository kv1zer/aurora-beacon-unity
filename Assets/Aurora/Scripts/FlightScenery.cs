using UnityEngine;
using UnityEngine.Rendering;

namespace Aurora
{
    internal sealed class FlightScenery
    {
        const string Modules = "modular-space-kit";
        readonly Material frame, steel, graphite, orange, cyan, blue, rock;
        readonly Material ironRock = Stage.Textured(new(.46f, .35f, .28f), "Rock", .6f, .92f);
        readonly Material iceRock = Stage.Textured(new(.46f, .59f, .67f), "Rock", .57f, .85f);
        Transform wheel;
        Mesh[] debrisMeshes;

        public FlightScenery()
        {
            frame = Stage.Textured(new Color(.10f, .15f, .22f), "Metal", 2.8f, .79f);
            steel = Stage.Textured(new Color(.47f, .55f, .61f), "Metal", .28f, .61f);
            graphite = Stage.Textured(new Color(.17f, .24f, .31f), "Metal", .26f, .75f);
            orange = Stage.Material(new Color(.96f, .52f, .20f), true);
            cyan = Stage.Material(new Color(.25f, .83f, .84f), true);
            blue = Stage.Material(new Color(.15f, .31f, .50f), true);
            rock = Stage.Textured(new Color(.49f, .44f, .42f), "Rock", .44f, .90f);
        }

        public void Cockpit(Transform ship)
        {
            var deck = Stage.Group("ECHO-7 / Cockpit", ship, Vector3.zero);
            Part("Instrument housing", deck, new Vector3(0, -.68f, 1.26f), new Vector3(1.87f, .24f, .38f), frame);
            Part("Instrument lip", deck, new Vector3(0, -.556f, 1.25f), new Vector3(1.74f, .026f, .31f), graphite);
            Part("Center channel", deck, new Vector3(0, -.546f, 1.110f), new Vector3(1.57f, .008f, .012f), blue);
            Part("Center channel / amber", deck, new Vector3(0, -.545f, 1.109f), new Vector3(.21f, .010f, .015f), orange);
            Part("Lower avionics panel", deck, new Vector3(0, -.71f, 1.058f),
                new Vector3(.86f, .14f, .025f), graphite);
            for (var vent = 0; vent < 11; vent++)
                Part("Avionics vent", deck, new Vector3((vent - 5) * .068f, -.700f, 1.041f),
                    new Vector3(.042f, .021f, .010f), frame);

            for (var side = -1; side <= 1; side += 2)
            {
                var pod = Stage.Group("Side console", deck, new Vector3(side * .75f, -.55f, 1.12f));
                Part("Console casing", pod, Vector3.zero, new Vector3(.30f, .15f, .30f), frame);
                var screen = Part("Screen gasket", pod, new Vector3(0, .076f, -.043f), new Vector3(.24f, .018f, .18f), graphite);
                screen.localRotation = Quaternion.Euler(12, 0, 0);
                Part("Display", screen, new Vector3(0, .55f, 0), new Vector3(.90f, .17f, .74f), blue);
                for (var key = 0; key < 5; key++)
                    Part("Console key", pod, new Vector3((key - 2) * .044f, .081f, -.14f),
                        new Vector3(.027f, .009f, .027f), key == 0 ? orange : cyan);
                for (var n = 0; n < 4; n++)
                    Part("Display trace", pod, new Vector3(.079f - n * .042f, .092f, .023f),
                        new Vector3(.027f, .005f, .016f), n < 2 ? cyan : blue);

                var support = Stage.Group("Canopy frame", deck, new Vector3(side * 1.07f, -.19f, 1.15f));
                support.localRotation = Quaternion.Euler(0, 0, -side * 23);
                Part("Canopy brace", support, Vector3.zero, new Vector3(.081f, 1.56f, .11f), frame);
                Part("Reinforcement", support, new Vector3(side * .014f, 0, -.061f),
                    new Vector3(.065f, 1.36f, .023f), graphite);
                Part("Canopy guide light", support, new Vector3(-side * .035f, -.35f, -.073f),
                    new Vector3(.009f, .31f, .009f), cyan);
                for (var bolt = 0; bolt < 5; bolt++)
                {
                    var fastener = Stage.Shape("Canopy fastener", PrimitiveType.Cylinder, support,
                        new Vector3(side * .016f, (bolt - 2) * .26f, -.083f), new Vector3(.034f, .012f, .034f), steel);
                    fastener.localRotation = Quaternion.Euler(90, 0, 0);
                }

                for (var rib = 0; rib < 5; rib++)
                {
                    Part("Console cooling fin", pod, new Vector3(.12f * side, -.042f + rib * .017f, -.152f),
                        new Vector3(.095f, .009f, .012f), graphite);
                    Part("Inlaid service marker", deck, new Vector3(side * (.42f + rib * .043f), -.620f, 1.060f),
                        new Vector3(.019f, .007f, .012f), rib == 0 ? orange : blue);
                }
                Stage.Model("space-station-kit", side < 0 ? "display-wall" : "computer-system",
                    deck, new Vector3(side * .86f, -.645f, 1.03f), .20f, graphite);
            }
            Stage.Model(Modules, "cables", deck, new Vector3(-.72f, -.699f, 1.07f), .26f, frame);
            Stage.Model(Modules, "template-wall-detail-a", deck, new Vector3(.68f, -.706f, .999f), .24f, graphite);

            var sight = Stage.Group("Flight sight", ship, new Vector3(0, 0, 3.2f));
            for (var side = -1; side <= 1; side += 2)
                Part("Sight line", sight, new Vector3(side * .075f, 0, 0), new Vector3(.049f, .003f, .002f), cyan);
            Part("Sight tick", sight, new Vector3(0, -.043f, 0), new Vector3(.003f, .022f, .002f), cyan);
        }

        public void Course(Transform world)
        {
            var passing = new[] { "craft_cargoA", "craft_speederB", "meteor_half", "machine_generatorLarge",
                "machine_wireless", "hangar_roundA", "gate_simple", "platform_large", "rocket_topB", "rocket_baseB", "rock_crystals" };
            for (var i = 0; i < passing.Length; i++)
            {
                var side = i % 2 == 0 ? 1 : -1;
                var piece = Stage.Model("space-kit", passing[i], world,
                    new Vector3(side * (24 + i % 3 * 6), (i % 4 - 1) * 7 - 7, 75 + i * 181), 8 + i % 4 * 3,
                    i == 2 || i == 10 ? rock : i % 3 == 0 ? steel : graphite);
                piece.localRotation = Quaternion.Euler(i * 19, 110 + i * 51, i * 8);
                if (i is 2 or 10) continue;
                Part("Navigation light", piece, new Vector3(0, 1.6f, -1.5f),
                    new Vector3(.22f, .22f, .55f), i % 2 == 0 ? cyan : orange);
            }

            var random = new System.Random(332);
            for (var i = 0; i < 182; i++)
            {
                var side = i % 2 == 0 ? 1 : -1;
                var size = 1.2f + (float)random.NextDouble() * 6.7f;
                Asteroid(world, new Vector3(side * random.Next(23, 61), random.Next(-22, 23), 38 + i * 11 + random.Next(-5, 6)),
                    size, i);
            }
            SetPieces(world);
            SurveySite(world);
            LunarDebris(world);
            Station(world);
        }

        void SetPieces(Transform world)
        {
            var set = new (string asset, Vector3 position, float size)[]
            {
                ("craft_cargoB", new(-31, -7, 218), 13),
                ("machine_generator", new(31, -5, 429), 10),
                ("craft_miner", new(34, 3, 729), 14),
                ("satelliteDish", new(-31, 8, 933), 12),
                ("monorail_trainCargo", new(33, -5, 1180), 10),
                ("craft_speederD", new(-30, 5, 1460), 11),
                ("satelliteDish_detailed", new(39, 5, 1686), 15),
                ("satelliteDish_large", new(-33, 12, 2085), 18)
            };
            Stage.Model("modular-space-kit", "gate-door", world, new(32, -5, 2025), 14, graphite)
                .localRotation = Quaternion.Euler(38, 69, 12);
            Stage.Model("modular-space-kit", "corridor-end", world, new(-26, -7, 2130), 12, steel)
                .localRotation = Quaternion.Euler(16, 104, 35);
            for (var i = 0; i < set.Length; i++)
            {
                var item = set[i];
                var prop = Stage.Model("space-kit", item.asset, world, item.position, item.size, i % 2 == 0 ? steel : graphite);
                prop.localRotation = Quaternion.Euler(i * 19, 34 + i * 41, i * 13);
                Part("Telemetry light", prop, new Vector3(0, .65f, -1.12f), new Vector3(.19f, .19f, .30f), cyan);
            }
        }

        void SurveySite(Transform world)
        {
            const string pack = "quaternius-ultimate-space";
            var site = Stage.Group("Abandoned survey platform", world, new Vector3(39, -9, 640));
            Stage.Model(pack, "Base_Large", site, new(0, -4, 0), 23, steel);
            Stage.Model(pack, "Building_L", site, new(-4, 1, 0), 10, graphite);
            Stage.Model(pack, "GeodesicDome", site, new(4, 2, 0), 6, steel);
            Stage.Model(pack, "House_Cylinder", site, new(6, .3f, 4), 6, steel);
            Stage.Model(pack, "SolarPanel_Ground", site, new(-9, -.4f, -4), 6, graphite);
            Stage.Model(pack, "SolarPanel_Roof", site, new(-4, 4, -.4f), 5, graphite);
            Stage.Model(pack, "SolarPanel_Structure", site, new(11, 0, 3), 9, graphite);
            Stage.Model(pack, "Roof_Antenna", site, new(-6, 4.5f, 2), 3, steel);
            Stage.Model(pack, "Roof_Radar", site, new(4, 3.8f, 5), 3, steel);
            Stage.Model(pack, "Rover_1", site, new(1, -2, -4), 3, steel);
            Stage.Model(pack, "Rover_2", site, new(6, -2, -6), 3, steel);
            Part("Survey platform lights", site, new Vector3(-2, -1.5f, -7), new Vector3(7, .12f, .20f), cyan);
            site.localRotation = Quaternion.Euler(12, -30, -12);

            Stage.Model(pack, "Rock_Large_1", world, new(-46, 14, 305), 13, rock);
            Stage.Model(pack, "Rock_Large_2", world, new(47, 11, 1085), 17, iceRock);
            Stage.Model(pack, "Rock_Large_3", world, new(-45, -11, 1505), 14, ironRock);
            Stage.Model(pack, "Planet_5", world, new(-95, 37, 1730), 50, rock);
        }

        void LunarDebris(Transform world)
        {
            for (var i = 1; i <= 7; i++)
            {
                var side = i % 2 == 0 ? 1 : -1;
                var surface = i % 3 == 0 ? iceRock : ironRock;
                var fragment = Stage.Model("poly-haven-lunar", $"moon_rock_{i:00}", world,
                    new(side * (30 + i % 3 * 3), 3 - i % 4 * 3, 92 + i * 248), 8 + i % 4, surface);
                fragment.localRotation = Quaternion.Euler(i * 25, i * 47, i * 31);
            }
        }

        public void Asteroid(Transform parent, Vector3 center, float size, int variant)
        {
            var surface = variant % 7 == 0 ? iceRock : variant % 3 == 0 ? ironRock : rock;
            var node = Stage.Shape("Asteroid", PrimitiveType.Sphere, parent, center,
                new Vector3(size, size * .82f, size * .92f), surface);
            var filter = node.GetComponent<MeshFilter>();
            if (debrisMeshes == null)
            {
                debrisMeshes = new Mesh[3];
                for (var n = 0; n < debrisMeshes.Length; n++)
                {
                    var mesh = Object.Instantiate(filter.sharedMesh);
                    mesh.name = $"Debris {n + 1}";
                    var vertices = mesh.vertices;
                    for (var i = 0; i < vertices.Length; i++)
                    {
                        var v = vertices[i];
                        var broad = Mathf.PerlinNoise(v.x * 4.5f + v.z * 1.5f + n * 6, v.y * 5 + v.z * 2);
                        var fine = Mathf.PerlinNoise(v.y * 16 + n * 3, v.x * 14 + v.z * 9);
                        vertices[i] *= .70f + broad * .44f + fine * .19f;
                    }
                    mesh.vertices = vertices;
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    debrisMeshes[n] = mesh;
                }
            }
            filter.sharedMesh = debrisMeshes[variant % debrisMeshes.Length];
            node.localRotation = Quaternion.Euler(variant * 63, variant * 23, variant * 37);
        }

        void Station(Transform world)
        {
            var relay = Stage.Group("Aurora relay station", world, new Vector3(0, 0, FlightModel.DockDistance + 39));
            wheel = Stage.Group("Rotating habitat ring", relay, Vector3.zero);
            var stationParts = new[]
            {
                "corridor-corner", "corridor-intersection", "corridor-junction", "corridor-transition",
                "corridor-wide-end", "corridor-wide", "corridor", "room-corner",
                "room-large", "room-small", "room-wide", "stairs-wide", "template-wall-top", "template-floor-layer-raised",
                "corridor-wide-intersection", "corridor-wide-junction", "room-large-variation",
                "room-small-variation", "template-floor-detail-a", "template-wall-corner"
            };

            for (var i = 0; i < 32; i++)
            {
                var angle = i * 360f / 32;
                var rotate = Quaternion.Euler(0, 0, angle);
                var cell = Stage.Group($"Habitat segment {i + 1}", wheel, rotate * new Vector3(0, 34, 0));
                cell.localRotation = rotate;
                Part("Outer hull", cell, Vector3.zero, new Vector3(6.6f, 2.14f, 5.2f), steel);
                Part("Protective shield", cell, new Vector3(0, 1.43f, -.2f), new Vector3(4.8f, .80f, 4.55f), graphite);
                Part("Front navigation lamp", cell, new Vector3(0, .40f, -2.63f),
                    new Vector3(i % 4 == 0 ? 4.1f : .45f, .23f, .11f), i % 4 == 0 ? orange : cyan);
                Part("Cooling groove", cell, new Vector3(0, -.65f, -2.626f), new Vector3(5.42f, .13f, .14f), graphite);
                if (i % 3 == 0)
                {
                    var armor = Part("Maintenance hatch", cell, new Vector3(1.63f, -.21f, -2.72f),
                        new Vector3(1.28f, .58f, .15f), frame);
                    for (var rivet = 0; rivet < 3; rivet++)
                        Part("Hatch latch", armor, new Vector3((rivet - 1) * .27f, .26f, -.63f),
                            new Vector3(.066f, .14f, .18f), orange);
                }
                if (i >= stationParts.Length) continue;
                var prop = Stage.Model(Modules, stationParts[i], cell, new Vector3(0, 2.43f, .19f), 4.4f,
                    i % 3 == 0 ? steel : graphite);
                prop.localRotation = Quaternion.Euler(0, 90 * (i % 4), 0);
            }

            for (var i = 0; i < 6; i++)
            {
                var angle = i * 60f;
                var rot = Quaternion.Euler(0, 0, angle);
                var arm = Stage.Group("Truss and service conduit", wheel, rot * new Vector3(0, 20, .8f));
                arm.localRotation = rot;
                Part("Truss", arm, Vector3.zero, new Vector3(1.8f, 27, 1.8f), graphite);
                for (var strut = 0; strut < 4; strut++)
                {
                    var brace = Part("Diagonal brace", arm, new Vector3(-1.3f, strut * 5 - 8, .83f),
                        new Vector3(.41f, 5.26f, .50f), steel);
                    brace.localRotation = Quaternion.Euler(0, 0, strut % 2 == 0 ? 21 : -21);
                }
                Part("Conduit lights", arm, new Vector3(-.63f, 0, -1), new Vector3(.15f, 22.5f, .15f), blue);
                var panel = Part("Solar radiator", arm, new Vector3(6, -1, 1), new Vector3(10, .45f, 3.9f), frame);
                panel.localRotation = Quaternion.Euler(25, 0, 0);
                for (var strip = 0; strip < 6; strip++)
                    Part("Radiator stripe", arm, new Vector3((strip - 2.5f) * 1.35f + 6, -.58f, .75f),
                        new Vector3(.72f, .19f, 2.7f), blue);
            }

            for (var side = -1; side <= 1; side += 2)
            {
                var dock = Stage.Group("Dock extension", relay, new Vector3(side * 10, -5.3f, -13));
                Part("Catwalk", dock, Vector3.zero, new Vector3(10, .64f, 3.64f), graphite);
                for (var post = 0; post < 5; post++)
                {
                    var x = (post - 2) * 2.2f;
                    Part("Catwalk light", dock, new Vector3(x, .35f, -1.72f), new Vector3(.3f, .12f, .34f), orange);
                    Part("Handrail post", dock, new Vector3(x, .53f, 1.66f), new Vector3(.16f, .68f, .19f), steel);
                }
                Part("Handrail", dock, new Vector3(0, .89f, 1.66f), new Vector3(9.8f, .11f, .15f), steel);
            }
            Stage.Model(Modules, "gate", relay, new Vector3(0, 0, -19), 16, steel);
            Stage.Model(Modules, "gate-door-window", relay, new Vector3(0, 0, -15), 14, graphite);
            Stage.Shape("Docking hub", PrimitiveType.Cylinder, relay, new Vector3(0, 0, -6),
                new Vector3(15, 8, 15), graphite).localRotation = Quaternion.Euler(90, 0, 0);
            Stage.Ring(relay, new Vector3(0, 0, -21), 9, orange, 32);
            Stage.Ring(relay, new Vector3(0, 0, -18), 11, cyan, 32);
        }

        public void Tick(float dt)
        {
            if (wheel) wheel.Rotate(0, 0, -4 * dt, Space.Self);
        }

        static Transform Part(string name, Transform parent, Vector3 point, Vector3 size, Material material) =>
            Stage.Shape(name, PrimitiveType.Cube, parent, point, size, material);
    }
}



