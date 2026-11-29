using System;
using UnityEngine;

namespace Babel
{
    /// <summary>
    /// Builds floor 1 following the declared rooms (Rooms tab, F1-01 to F1-06).
    /// Every piece of furniture and every character is a separate "piece" with a name: the editor
    /// turns each one into a grey prefab (Assets/Babel/Prefabs/Greybox) and builds the scene from those
    /// prefabs, so replacing a prefab's model updates every copy in the scene.
    /// Metres; x points east, z points north, the pillar is at the origin.
    /// Each piece is made with its pivot on the floor, centred, its front facing +Z.
    ///   Main hall     24 x 21 m around the pillar, 6 m high
    ///   Pillar        8 m across, 10 bookcases outside, staircase door on the north side
    ///   Cubicles      4, two desks each (8 writer desks)
    ///   Wall shelves  6 on the north wall, 4 on the south wall (20 bookcases x 32 books = 640)
    ///   Hiring room   west, 6 x 7 m      Upgrade room  east, 5.5 x 7 m
    ///   Living hall   south, 5.5 x 6 m (bed, kitchen, fox, warm music)
    ///   Elevator      north, broken until floor 5
    /// </summary>
    public static class Floor1Builder
    {
        const float HallHalfX = 12f, HallHalfZ = 10.5f, HallHeight = 6f, Wall = 0.3f;
        const float PillarRadius = 4f;

        static readonly Color Stone = new Color(0.40f, 0.37f, 0.39f);
        static readonly Color DarkStone = new Color(0.27f, 0.24f, 0.27f);
        static readonly Color FloorColor = new Color(0.24f, 0.19f, 0.17f);
        static readonly Color Ceiling = new Color(0.12f, 0.10f, 0.12f);
        static readonly Color Wood = new Color(0.36f, 0.22f, 0.13f);
        static readonly Color Warm = new Color(0.58f, 0.40f, 0.28f);
        static readonly Color Rug = new Color(0.30f, 0.12f, 0.12f);
        static readonly Color Metal = new Color(0.45f, 0.47f, 0.50f);
        static readonly Color LampColor = new Color(1f, 0.82f, 0.55f);

        // ---------- the pieces (one prefab each) ----------

        public class Piece
        {
            public readonly string name;
            public readonly string description;
            public readonly Func<GameObject> make;
            public Piece(string name, string description, Func<GameObject> make) { this.name = name; this.description = description; this.make = make; }
        }

        public static readonly Piece[] Pieces =
        {
            new Piece("Bookcase", "Bibliothèque 2 × 2,4 × 0,5 m, 5 planches, 32 livres", MakeBookcase),
            new Piece("Book", "Un livre 0,22 × 0,06 × 0,30 m (piles sur les bureaux et dans les mains)", MakeBook),
            new Piece("Desk_Writer", "Bureau d'écrivain 1,4 × 0,74 × 0,7 m avec machine à écrire et chaise", () => MakeDesk(false)),
            new Piece("Desk_Player", "Ton bureau 1,4 × 0,74 × 0,7 m avec papier, chaise et lampe", () => MakeDesk(true)),
            new Piece("Cubicle", "Box de 5 × 3,4 m : tapis et cloisons de 1,2 m sur 3 côtés", MakeCubicle),
            new Piece("Pillar", "Pilier central, Ø 8 m, 6 m de haut (l'escalier est à l'intérieur)", MakePillar),
            new Piece("Staircase_Door", "Porte de l'escalier dans le pilier, 1,4 × 2,4 m", MakeStaircaseDoor),
            new Piece("Elevator_Door", "Porte d'ascenseur, 1,6 × 2,4 m (en panne)", MakeElevatorDoor),
            new Piece("Hiring_Counter", "Comptoir d'embauche, 2,6 × 1,1 × 0,9 m", MakeHiringCounter),
            new Piece("Notice_Board", "Tableau d'annonces, 2 × 1,2 m", MakeNoticeBoard),
            new Piece("Upgrade_Workbench", "Établi d'amélioration, 2,4 × 1 × 0,9 m", MakeWorkbench),
            new Piece("Tool_Rack", "Râtelier à outils, 2,2 × 1 m", MakeToolRack),
            new Piece("Bed", "Lit, 1,6 × 0,6 × 2,2 m", MakeBed),
            new Piece("Kitchen", "Cuisine, 2,6 × 1 × 1,1 m", MakeKitchen),
            new Piece("Lamp", "Lampe suspendue avec sa lumière", MakeLamp),
            new Piece("Character_Monkey", "Singe écrivain, 1,3 m (enfant Body)", MakeMonkey),
            new Piece("Character_Bookkeeper", "Bibliothécaire, 1,7 m (enfant Hands pour porter)", MakeBookkeeper),
            new Piece("Character_Fox", "Renard, 0,3 × 0,6 × 1 m", MakeFox),
        };

        /// <summary>
        /// When set (by the editor), pieces come from here (prefab instances) instead of being built from boxes.
        /// Returning null falls back to boxes.
        /// </summary>
        static Func<string, GameObject> provider;

        static GameObject Spawn(string name)
        {
            GameObject go = provider != null ? provider(name) : null;
            if (go == null)
            {
                foreach (var p in Pieces) if (p.name == name) { go = p.make(); break; }
                go.name = name;
            }
            return go;
        }

        static GameObject Place(string name, Transform parent, Vector3 pos, float yaw)
        {
            var go = Spawn(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        static GameObject Place(string name, Transform parent, Vector3 pos, Vector3 facing)
        {
            return Place(name, parent, pos, Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg);
        }

        static GameObject MakeBookcase()
        {
            var go = new GameObject("Bookcase");
            var bay = go.AddComponent<ShelfBay>();
            bay.approach = Point(go.transform, "Approach", new Vector3(0, 0, 1.2f));
            bay.BuildPlaceholder(2f, 2.4f, 0.5f, 5, 0);
            return go;
        }

        static GameObject MakeBook()
        {
            var go = new GameObject("Book");
            Box(go.transform, "Cover", new Vector3(0f, 0.03f, 0f), new Vector3(0.22f, 0.06f, 0.3f), Visuals.Leather[0], false);
            return go;
        }

        static GameObject MakeDesk(bool player)
        {
            var go = new GameObject(player ? "Desk_Player" : "Desk_Writer");
            var t = go.transform;
            Box(t, "Desk", new Vector3(0, 0.37f, 0), new Vector3(1.4f, 0.74f, 0.7f), Wood);
            Box(t, player ? "Paper" : "Typewriter", new Vector3(-0.15f, 0.82f, 0.05f), player ? new Vector3(0.3f, 0.02f, 0.4f) : new Vector3(0.45f, 0.16f, 0.32f),
                player ? new Color(0.92f, 0.86f, 0.70f) : new Color(0.15f, 0.15f, 0.16f));
            Box(t, "Chair", new Vector3(0, 0.25f, -0.75f), new Vector3(0.5f, 0.5f, 0.5f), Wood * 0.8f, false);
            var desk = go.AddComponent<Desk>();
            desk.isPlayerDesk = player;
            desk.seat = Point(t, "Seat", new Vector3(0, 0, -0.75f));
            desk.pileAnchor = Point(t, "Pile", new Vector3(0.45f, 0.74f, -0.05f));
            desk.approach = Point(t, "Approach", new Vector3(0.9f, 0, -0.9f));
            if (player) Light(t, new Vector3(0f, 1.6f, 0.1f), new Color(1f, 0.75f, 0.45f), 4f, 1.2f);
            return go;
        }

        static GameObject MakeCubicle()
        {
            var go = new GameObject("Cubicle");
            var t = go.transform;
            Box(t, "Rug", new Vector3(0, 0.01f, 0), new Vector3(5f, 0.02f, 3.4f), Rug, false);
            Box(t, "Partition back", new Vector3(0, 0.6f, 1.7f), new Vector3(5f, 1.2f, 0.08f), Warm);
            Box(t, "Partition left", new Vector3(-2.5f, 0.6f, 0), new Vector3(0.08f, 1.2f, 3.4f), Warm);
            Box(t, "Partition right", new Vector3(2.5f, 0.6f, 0), new Vector3(0.08f, 1.2f, 3.4f), Warm);
            return go;
        }

        static GameObject MakePillar()
        {
            var go = new GameObject("Pillar");
            var body = Visuals.Shape(PrimitiveType.Cylinder, "Body", go.transform, new Vector3(0, HallHeight * 0.5f, 0),
                new Vector3(PillarRadius * 2, HallHeight * 0.5f, PillarRadius * 2), DarkStone, false);
            // A stretched cylinder's default capsule collider turns into a sphere; use the mesh instead.
            body.AddComponent<MeshCollider>();
            return go;
        }

        static GameObject MakeStaircaseDoor()
        {
            var go = new GameObject("Staircase_Door");
            Box(go.transform, "Door", new Vector3(0, 1.2f, 0), new Vector3(1.4f, 2.4f, 0.15f), Wood);
            go.AddComponent<StaircaseDoor>();
            return go;
        }

        static GameObject MakeElevatorDoor()
        {
            var go = new GameObject("Elevator_Door");
            Box(go.transform, "Door", new Vector3(0, 1.2f, 0), new Vector3(1.6f, 2.4f, 0.2f), Metal);
            var f = go.AddComponent<FlavorObject>();
            f.prompt = "Elevator  ·  broken";
            f.message = "The elevator is broken. It might work again from floor 5.";
            return go;
        }

        static GameObject MakeHiringCounter()
        {
            var go = new GameObject("Hiring_Counter");
            Box(go.transform, "Counter", new Vector3(0, 0.55f, 0), new Vector3(2.6f, 1.1f, 0.9f), Wood);
            go.AddComponent<HiringStation>();
            return go;
        }

        static GameObject MakeNoticeBoard()
        {
            var go = new GameObject("Notice_Board");
            Box(go.transform, "Board", new Vector3(0, 1.8f, 0), new Vector3(2f, 1.2f, 0.05f), new Color(0.65f, 0.55f, 0.35f), false);
            return go;
        }

        static GameObject MakeWorkbench()
        {
            var go = new GameObject("Upgrade_Workbench");
            Box(go.transform, "Bench", new Vector3(0, 0.5f, 0), new Vector3(2.4f, 1f, 0.9f), Wood);
            go.AddComponent<UpgradeStation>();
            return go;
        }

        static GameObject MakeToolRack()
        {
            var go = new GameObject("Tool_Rack");
            Box(go.transform, "Rack", new Vector3(0, 1.9f, 0), new Vector3(2.2f, 1f, 0.05f), Metal, false);
            return go;
        }

        static GameObject MakeBed()
        {
            var go = new GameObject("Bed");
            Box(go.transform, "Frame", new Vector3(0, 0.3f, 0), new Vector3(1.6f, 0.6f, 2.2f), new Color(0.50f, 0.25f, 0.22f));
            Box(go.transform, "Pillow", new Vector3(0, 0.66f, -0.8f), new Vector3(1.2f, 0.15f, 0.4f), new Color(0.90f, 0.85f, 0.75f), false);
            go.AddComponent<Bed>();
            return go;
        }

        static GameObject MakeKitchen()
        {
            var go = new GameObject("Kitchen");
            Box(go.transform, "Counter", new Vector3(0, 0.5f, 0), new Vector3(2.6f, 1f, 1.1f), new Color(0.62f, 0.52f, 0.40f));
            var k = go.AddComponent<FlavorObject>();
            k.prompt = "E  Make tea";
            k.message = "You make a cup of tea. It's warm in here.";
            return go;
        }

        static GameObject MakeLamp()
        {
            var go = new GameObject("Lamp");
            Light(go.transform, Vector3.zero, LampColor, 13f, 1.2f);
            return go;
        }

        static GameObject MakeMonkey()
        {
            return Visuals.Figure("Character_Monkey", new Color(0.45f, 0.30f, 0.18f), new Color(0.80f, 0.62f, 0.45f), 1.3f);
        }

        static GameObject MakeBookkeeper()
        {
            var go = Visuals.Figure("Character_Bookkeeper", new Color(0.20f, 0.32f, 0.45f), new Color(0.90f, 0.78f, 0.66f), 1.7f);
            Point(go.transform, "Hands", new Vector3(0f, 0.95f, 0.35f));
            return go;
        }

        static GameObject MakeFox()
        {
            var fox = new GameObject("Character_Fox");
            var orange = new Color(0.85f, 0.42f, 0.12f);
            Box(fox.transform, "Body", new Vector3(0, 0.25f, 0), new Vector3(0.3f, 0.25f, 0.6f), orange, false);
            Box(fox.transform, "Head", new Vector3(0, 0.42f, 0.36f), new Vector3(0.24f, 0.22f, 0.24f), orange, false);
            Box(fox.transform, "Ear L", new Vector3(-0.07f, 0.57f, 0.36f), new Vector3(0.06f, 0.1f, 0.04f), orange, false);
            Box(fox.transform, "Ear R", new Vector3(0.07f, 0.57f, 0.36f), new Vector3(0.06f, 0.1f, 0.04f), orange, false);
            Box(fox.transform, "Tail", new Vector3(0, 0.3f, -0.42f), new Vector3(0.14f, 0.14f, 0.4f), new Color(0.95f, 0.9f, 0.85f), false);
            var col = fox.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.3f, 0);
            col.size = new Vector3(0.4f, 0.6f, 1f);
            fox.AddComponent<Fox>();
            return fox;
        }

        // ---------- the floor ----------

        static int deskIndex, shelfIndex;

        /// <summary>
        /// Builds everything. `pieceProvider` (optional) returns prefab instances by piece name.
        /// Returns the three top objects (game, floor, player) so the editor can register Undo.
        /// </summary>
        public static GameObject[] Build(GameConfig config, Func<string, GameObject> pieceProvider = null)
        {
            provider = pieceProvider;
            deskIndex = 0;
            shelfIndex = 0;
            try
            {
                // The game itself comes first so everything built after can find it.
                var game = new GameObject("Babel Game");
                var gm = game.AddComponent<GameManager>();
                gm.SetConfig(config);
                game.AddComponent<DebugHud>();

                var root = new GameObject("Floor 1").transform;
                Architecture(root);
                gm.pillar = Pillar(root);
                gm.pillarAvoidRadius = PillarRadius + 0.5f;
                Cubicles(root);
                WallShelves(root);
                PlayerDesk(root);
                HiringRoom(root, gm);
                UpgradeRoom(root);
                LivingHall(root);
                Lighting(root);
                var player = Player(new Vector3(0f, 0.05f, -12.4f));
                return new[] { game, root.gameObject, player };
            }
            finally { provider = null; }
        }

        // ---------- helpers ----------

        static GameObject Box(Transform p, string name, Vector3 pos, Vector3 size, Color c, bool collider = true)
        {
            return Visuals.Box(name, p, pos, size, c, collider);
        }

        static void WallX(Transform p, string name, float z, float x0, float x1, float y0, float y1, Color c)
        {
            Box(p, name, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z), new Vector3(x1 - x0, y1 - y0, Wall), c);
        }

        static void WallZ(Transform p, string name, float x, float z0, float z1, float y0, float y1, Color c)
        {
            Box(p, name, new Vector3(x, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(Wall, y1 - y0, z1 - z0), c);
        }

        static Transform Group(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        /// <summary>A marker child; reuses one of the same name (a component's Reset may already have made it).</summary>
        static Transform Point(Transform parent, string name, Vector3 localPos)
        {
            var t = Visuals.ChildPoint(parent, name, localPos);
            t.localPosition = localPos;
            return t;
        }

        static void Light(Transform parent, Vector3 localPos, Color c, float range, float intensity)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            Visuals.Shape(PrimitiveType.Sphere, "Bulb", go.transform, Vector3.zero, Vector3.one * 0.3f, new Color(1f, 0.85f, 0.55f), false);
        }

        static void Sign(Transform parent, string text, Vector3 pos, float yaw)
        {
            Font font = null;
            try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (font == null) return;
            var go = new GameObject("Sign: " + text);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = 0.05f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.96f, 0.80f, 0.45f);
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        // ---------- rooms ----------

        static void Architecture(Transform root)
        {
            var g = Group(root, "Architecture (to model: room shells)");
            Box(g, "Floor", new Vector3(-0.25f, -0.1f, -2f), new Vector3(36.5f, 0.2f, 29.5f), FloorColor);

            float hx = HallHalfX, hz = HallHalfZ, h = HallHeight;
            WallX(g, "Hall north wall W", hz, -hx, -0.8f, 0, h, Stone);
            WallX(g, "Hall north wall E", hz, 0.8f, hx, 0, h, Stone);
            WallX(g, "Hall north lintel", hz, -0.8f, 0.8f, 2.4f, h, Stone);
            WallX(g, "Hall south wall W", -hz, -hx, -0.9f, 0, h, Stone);
            WallX(g, "Hall south wall E", -hz, 0.9f, hx, 0, h, Stone);
            WallX(g, "Hall south lintel", -hz, -0.9f, 0.9f, 2.5f, h, Stone);
            WallZ(g, "Hall west wall S", -hx, -hz, -1.5f, 0, h, Stone);
            WallZ(g, "Hall west wall N", -hx, 1.5f, hz, 0, h, Stone);
            WallZ(g, "Hall west lintel", -hx, -1.5f, 1.5f, 3f, h, Stone);
            WallZ(g, "Hall east wall S", hx, -hz, -1.5f, 0, h, Stone);
            WallZ(g, "Hall east wall N", hx, 1.5f, hz, 0, h, Stone);
            WallZ(g, "Hall east lintel", hx, -1.5f, 1.5f, 3f, h, Stone);
            Box(g, "Hall ceiling", new Vector3(0, h + 0.05f, 0), new Vector3(hx * 2, 0.1f, hz * 2), Ceiling);

            Place("Elevator_Door", g, new Vector3(0, 0, hz + 0.02f), 0f);
            Box(g, "Elevator shaft", new Vector3(0, 2f, hz + 1.2f), new Vector3(3f, 4f, 2f), DarkStone);
            Sign(g, "Elevator", new Vector3(0, 3.1f, hz - 0.2f), 0f);
            Sign(g, "Hiring room", new Vector3(-hx + 0.2f, 3.6f, 0), -90f);
            Sign(g, "Upgrade room", new Vector3(hx - 0.2f, 3.6f, 0), 90f);
            Sign(g, "Home", new Vector3(0, 3.1f, -hz + 0.2f), 180f);
        }

        static Transform Pillar(Transform root)
        {
            var g = Group(root, "Central pillar");
            Place("Pillar", g, Vector3.zero, 0f);
            // 11 slots around the pillar: the staircase door, then 10 bookcases.
            const int slots = 11;
            for (int k = 0; k < slots; k++)
            {
                float a = (90f + k * 360f / slots) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                if (k == 0) { Place("Staircase_Door", g, dir * (PillarRadius + 0.02f), dir); continue; }
                Bookcase(g, dir * (PillarRadius + 0.25f), dir);
            }
            return g;
        }

        static void Bookcase(Transform parent, Vector3 pos, Vector3 facing)
        {
            var go = Place("Bookcase", parent, pos, facing);
            go.name = "Bookcase " + shelfIndex;
            go.GetComponent<ShelfBay>().saveIndex = shelfIndex++;
        }

        static void WallShelves(Transform root)
        {
            var g = Group(root, "Wall bookcases");
            float zN = HallHalfZ - Wall * 0.5f - 0.25f;
            foreach (float x in new[] { -9f, -5.8f, -2.6f, 2.6f, 5.8f, 9f })
                Bookcase(g, new Vector3(x, 0, zN), Vector3.back);
            foreach (float x in new[] { -9.2f, -6f, 6f, 9.2f })
                Bookcase(g, new Vector3(x, 0, -zN), Vector3.forward);
        }

        static void Cubicles(Transform root)
        {
            var g = Group(root, "Employee cubicles");
            var centers = new[] { new Vector2(-6.8f, 6.2f), new Vector2(6.8f, 6.2f), new Vector2(-6.8f, -6.2f), new Vector2(6.8f, -6.2f) };
            foreach (var c in centers)
            {
                float sz = Mathf.Sign(c.y);
                // The open side of the cubicle faces the pillar.
                Place("Cubicle", g, new Vector3(c.x, 0, c.y), sz > 0 ? 0f : 180f);
                foreach (float off in new[] { -1.2f, 1.2f })
                {
                    var deskPos = new Vector3(c.x + off, 0, c.y + sz * 0.9f);
                    var approach = new Vector3(c.x + off * 0.5f, 0, c.y - sz * 0.6f);
                    WriterDesk(g, deskPos, new Vector3(0, 0, sz), approach);
                }
            }
        }

        static void WriterDesk(Transform parent, Vector3 pos, Vector3 facing, Vector3 approachWorld)
        {
            var go = Place("Desk_Writer", parent, pos, facing);
            go.name = "Desk_Writer " + deskIndex;
            var desk = go.GetComponent<Desk>();
            desk.saveIndex = deskIndex++;
            desk.approach.position = approachWorld;
        }

        static void PlayerDesk(Transform root)
        {
            var g = Group(root, "Your desk");
            var go = Place("Desk_Player", g, new Vector3(-2.8f, 0, -8.4f), Vector3.back);
            var desk = go.GetComponent<Desk>();
            desk.saveIndex = deskIndex++;
            desk.approach.position = new Vector3(-1.5f, 0, -7.4f);
        }

        static void HiringRoom(Transform root, GameManager gm)
        {
            var g = Group(root, "Hiring room");
            float x0 = -18f, x1 = -HallHalfX, z0 = -3.5f, z1 = 3.5f, h = 3.6f;
            WallX(g, "North wall", z1, x0, x1, 0, h, Warm);
            WallX(g, "South wall", z0, x0, x1, 0, h, Warm);
            WallZ(g, "West wall", x0, z0, z1, 0, h, Warm);
            Box(g, "Ceiling", new Vector3((x0 + x1) * 0.5f, h + 0.05f, 0), new Vector3(x1 - x0, 0.1f, z1 - z0), Ceiling);
            Place("Hiring_Counter", g, new Vector3(-16.2f, 0, 0), 90f);
            Place("Notice_Board", g, new Vector3(x0 + 0.2f, 0, 0), 90f);

            gm.staffSpawn = Point(g, "Staff spawn", new Vector3(-14.5f, 0, 2.3f));
            gm.staffDoor = Point(g, "Staff door", new Vector3(-11f, 0, 0));
            gm.bookkeeperRest = Point(g, "Bookkeeper rest", new Vector3(-11.2f, 0, -2.2f));
        }

        static void UpgradeRoom(Transform root)
        {
            var g = Group(root, "Upgrade room");
            float x0 = HallHalfX, x1 = 17.5f, z0 = -3.5f, z1 = 3.5f, h = 3.6f;
            WallX(g, "North wall", z1, x0, x1, 0, h, Warm);
            WallX(g, "South wall", z0, x0, x1, 0, h, Warm);
            WallZ(g, "East wall", x1, z0, z1, 0, h, Warm);
            Box(g, "Ceiling", new Vector3((x0 + x1) * 0.5f, h + 0.05f, 0), new Vector3(x1 - x0, 0.1f, z1 - z0), Ceiling);
            Place("Upgrade_Workbench", g, new Vector3(16f, 0, 0), -90f);
            Place("Tool_Rack", g, new Vector3(x1 - 0.2f, 0, 0), -90f);
        }

        static void LivingHall(Transform root)
        {
            var g = Group(root, "Living hall");
            float x0 = -2.75f, x1 = 2.75f, z0 = -16.5f, z1 = -HallHalfZ, h = 3.4f;
            WallZ(g, "West wall", x0, z0, z1, 0, h, Warm);
            WallZ(g, "East wall", x1, z0, z1, 0, h, Warm);
            WallX(g, "South wall", z0, x0, x1, 0, h, Warm);
            Box(g, "Ceiling", new Vector3(0, h + 0.05f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.1f, z1 - z0), Ceiling);
            Box(g, "Rug", new Vector3(0, 0.01f, -13.4f), new Vector3(3.2f, 0.02f, 3.6f), new Color(0.55f, 0.30f, 0.18f), false);

            Place("Bed", g, new Vector3(-1.65f, 0, -15.2f), 0f);
            Place("Kitchen", g, new Vector3(1.95f, 0, -14.6f), -90f);

            var fox = Place("Character_Fox", g, new Vector3(0.8f, 0, -12.6f), 0f).GetComponent<Fox>();
            fox.areaCenter = new Vector3(0, 0, -13.6f);
            fox.areaSize = new Vector3(4f, 0, 4.6f);

            var zone = new GameObject("Music zone (living hall)");
            zone.transform.SetParent(g, false);
            zone.transform.position = new Vector3(0, 1.7f, -13.5f);
            zone.AddComponent<MusicZone>().size = new Vector3(5.5f, 3.4f, 6f);

            var lamp = Place("Lamp", g, new Vector3(0, 2.9f, -13.5f), 0f).GetComponentInChildren<Light>();
            lamp.color = new Color(1f, 0.70f, 0.42f);
            lamp.range = 8f;
            lamp.intensity = 2f;
        }

        static void Lighting(Transform root)
        {
            var g = Group(root, "Lamps");
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.19f, 0.22f);
            foreach (var p in new[] { new Vector3(-6, 4.8f, 6), new Vector3(6, 4.8f, 6), new Vector3(-6, 4.8f, -6), new Vector3(6, 4.8f, -6) })
                Place("Lamp", g, p, 0f);
            foreach (var p in new[] { new Vector3(-15f, 3f, 0), new Vector3(14.75f, 3f, 0) })
            {
                var l = Place("Lamp", g, p, 0f).GetComponentInChildren<Light>();
                l.range = 7f;
                l.intensity = 1f;
            }
        }

        static GameObject Player(Vector3 pos)
        {
            var player = new GameObject("Player");
            player.transform.position = pos;
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0, 0.9f, 0);

            var pivot = Point(player.transform, "Camera pivot", new Vector3(0, 1.65f, 0));
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.transform.SetParent(pivot, false);
            cam.transform.localPosition = Vector3.zero;
            cam.transform.localRotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.02f, 0.03f);
            cam.nearClipPlane = 0.05f;

            var fpc = player.AddComponent<FirstPersonController>();
            fpc.cameraPivot = pivot;
            var interactor = player.AddComponent<PlayerInteractor>();
            interactor.cam = cam;
            interactor.carryAnchor = Point(cam.transform, "Carried books", new Vector3(0.35f, -0.35f, 0.6f));
            return player;
        }
    }
}
