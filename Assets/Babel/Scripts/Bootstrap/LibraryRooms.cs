using System.Collections.Generic;
using UnityEngine;

namespace Babel
{
    /// <summary>
    /// The rooms after the main room, joined by corridors. Placeholder shapes, to be redrawn from the user's plans.
    ///   Main room          y 0       the old floor 1 (x -18..18, z -17..10.5)
    ///   Corridor           z 10.5 to 26, behind the north door
    ///   Municipal library  y 0       32 x 24 m, 7 m high, 36 bookcases in 3 rows of aisles
    ///   Stone stairway     z 50 to 86, down 10 m
    ///   Belmont hold       y -10     72 x 72 m, 20 m high, 144 bookcases under tall stacks; filling it gives the portable ladder
    ///   Backrooms          y 8.2     120 x 120 m maze above everything, reached by the trapdoor in the main room's ceiling,
    ///                                and to the west, down a corridor, the Atrium (after "Level 188"): 100 x 60 m, 10 levels of
    ///                                galleries cut into small open rooms full of bookcases, around a 76 x 36 m void that drops into the dark
    /// The narrator opens each door when every bookcase of the room before it is full.
    /// Big rooms merge their walls and decoration into a few meshes (as in the load test); only the bookcases stay separate.
    /// </summary>
    public static partial class Floor1Builder
    {
        // Where the trapdoor is, in the main hall (west of the pillar), and how high the backrooms are.
        static readonly Vector3 HatchSpot = new Vector3(-8.5f, 0f, -1.5f);
        const float BackroomsFloor = 8.2f, BackroomsHeight = 3f, BackroomsHalf = 60f, BackroomsCell = 8f;
        const float BelmontFloor = -10f;
        // The Hall, west of the maze (x -172 to -72, z -30 to 30), 40 m high, with its hole in the middle.
        const float HallX0 = -172f, HallX1 = -72f, HallHalfWidth = 30f, HallTall = 40f;
        const float HoleHalfX = 38f, HoleHalfZ = 18f, PitDepth = 60f, LevelHeight = 4f;
        const int Levels = 10;
        const float WellDoorZ = -13.5f;
        static float HallCenterX { get { return (HallX0 + HallX1) * 0.5f; } }

        static readonly Color Cream = new Color(0.80f, 0.76f, 0.66f);
        static readonly Color Lino = new Color(0.42f, 0.40f, 0.36f);
        static readonly Color PaleCeiling = new Color(0.85f, 0.84f, 0.80f);
        static readonly Color Granite = new Color(0.26f, 0.24f, 0.25f);
        static readonly Color Flagstone = new Color(0.20f, 0.18f, 0.18f);
        static readonly Color Vault = new Color(0.10f, 0.09f, 0.10f);
        static readonly Color Oak = new Color(0.22f, 0.12f, 0.07f);
        static readonly Color YellowWall = new Color(0.80f, 0.74f, 0.45f);
        static readonly Color WetCarpet = new Color(0.58f, 0.52f, 0.33f);
        static readonly Color OfficeTiles = new Color(0.86f, 0.84f, 0.70f);

        // ---------- the narrator ----------

        const string LineMainDoor = "And so every shelf in the first room was full. The librarian felt a quiet pride, which lasted exactly until the great door to the north creaked open on its own, revealing that there was, of course, more library.";
        const string LineMunicipalDoor = "The municipal library was complete, every card catalogued, every whisper hushed. Behind its back wall, a stair the librarian had never noticed began its long descent toward something older. Much older.";
        const string LineBelmontDone = "When the last book slid into the Belmont hold, a chain fell from the lectern. The librarian picked up a portable ladder and thought, for no reason at all, of the trapdoor in the ceiling of the very first room.";
        const string LineHatch = "The ladder reached the trapdoor perfectly, as if the library had been waiting. Up there, the air smelled of wet carpet and humming lights.";
        const string LineBackroomsDone = "The librarian filled the backrooms. Nobody had ever filled the backrooms. There was no door this time, no ladder, no reward. Only the hum of the lights, and the certainty that somewhere, the library went on.";

        // ---------- pieces ----------

        static GameObject MakeRoomDoor()
        {
            var go = new GameObject("Room_Door");
            var t = go.transform;
            Box(t, "Post L", new Vector3(-0.88f, 1.25f, 0f), new Vector3(0.16f, 2.5f, 0.4f), Wood * 0.7f);
            Box(t, "Post R", new Vector3(0.88f, 1.25f, 0f), new Vector3(0.16f, 2.5f, 0.4f), Wood * 0.7f);
            Box(t, "Header", new Vector3(0f, 2.5f, 0f), new Vector3(1.92f, 0.2f, 0.4f), Wood * 0.7f);
            var leaf = Box(t, "Leaf", new Vector3(0f, 1.2f, 0f), new Vector3(1.6f, 2.4f, 0.12f), Wood);
            Box(leaf.transform, "Studs", new Vector3(0f, 0f, 0.6f), new Vector3(0.9f, 0.9f, 0.4f), Metal, false);
            var p = go.AddComponent<Passage>();
            p.kind = PassageKind.Door;
            p.closedVisual = leaf;
            p.lockedMessage = "The door is shut. A small brass plate reads: FILL THE SHELVES.";
            return go;
        }

        static GameObject MakeLadder()
        {
            var go = new GameObject("Ladder");
            var t = go.transform;
            Box(t, "Rail L", new Vector3(-0.24f, 3f, 0f), new Vector3(0.06f, 6f, 0.06f), Wood, false);
            Box(t, "Rail R", new Vector3(0.24f, 3f, 0f), new Vector3(0.06f, 6f, 0.06f), Wood, false);
            for (int i = 0; i < 19; i++)
                Box(t, "Rung", new Vector3(0f, 0.3f + i * 0.3f, 0f), new Vector3(0.48f, 0.04f, 0.04f), Wood * 0.85f, false);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 3f, 0f);
            col.size = new Vector3(0.6f, 6f, 0.2f);
            return go;
        }

        static GameObject MakeTrapdoor()
        {
            var go = new GameObject("Trapdoor");
            var t = go.transform;
            Box(t, "Frame", new Vector3(0f, 0f, 0f), new Vector3(1.4f, 0.06f, 1.4f), Wood * 0.6f, false);
            Box(t, "Lid", new Vector3(0f, 0.02f, 0f), new Vector3(1.2f, 0.05f, 1.2f), Wood, false);
            Box(t, "Ring", new Vector3(0f, 0.05f, 0.4f), new Vector3(0.18f, 0.02f, 0.06f), Metal, false);
            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = new Vector3(1.4f, 0.1f, 1.4f);
            return go;
        }

        // ---------- the main room's part ----------

        static void MainRoom(Transform root)
        {
            var room = root.gameObject.AddComponent<Room>();
            room.roomId = "main";
            room.displayName = "The main room";
            room.startsUnlocked = true;
            room.zone = 0;
            room.areaCenter = new Vector3(-0.25f, 2.5f, -2f);
            room.areaSize = new Vector3(37f, 7f, 29.5f);
        }

        static void NorthDoor(Transform g, float hz)
        {
            var p = Place("Room_Door", g, new Vector3(0f, 0f, hz), 0f).GetComponent<Passage>();
            p.passageId = "door_main_municipal";
            p.requiredRoom = "main";
            p.leadsTo = "municipal";
            p.narratorOnOpen = LineMainDoor;
        }

        static void CeilingTrapdoor(Transform g)
        {
            Place("Trapdoor", g, new Vector3(HatchSpot.x, HallHeight - 0.03f, HatchSpot.z), 0f);
            var below = new GameObject("Trapdoor (from below)");
            below.transform.SetParent(g, false);
            below.transform.position = HatchSpot;
            // A worn square on the floor under the trapdoor: what you look at to use it.
            Box(below.transform, "Floor mark", new Vector3(0f, 0.01f, 0f), new Vector3(1.2f, 0.02f, 1.2f), new Color(0.32f, 0.25f, 0.2f));
            var ladder = Place("Ladder", below.transform, HatchSpot + new Vector3(0f, 0f, -0.1f), 0f);
            var p = below.AddComponent<Passage>();
            p.passageId = "hatch_main_backrooms";
            p.kind = PassageKind.LadderHatch;
            p.requiredItem = "ladder";
            p.leadsTo = "backrooms";
            p.narratorOnOpen = LineHatch;
            p.lockedMessage = "The trapdoor is far too high to reach. You would need a ladder.";
            p.openVisual = ladder;
            ladder.SetActive(false);
            p.climbTo = Point(below.transform, "Arrive up", new Vector3(0f, BackroomsFloor + 0.05f, 1.2f));
        }

        // ---------- the other rooms ----------

        /// <summary>The rooms after the main one, each loaded only when its passage opens.</summary>
        public static readonly string[] RoomIds = { "municipal", "belmont", "backrooms" };

        /// <summary>
        /// Builds one room (and its corridor) under a new top object "Room_id". The Game Manager calls this when the room
        /// opens and has no scene of its own; the editor uses it to make the scenes Assets/Babel/Scenes/Rooms/Room_id.
        /// Desks and bookcases get save numbers of their own (municipal from 1000, Belmont 2000, backrooms 3000).
        /// </summary>
        public static GameObject BuildRoom(string roomId, System.Func<string, GameObject> pieceProvider = null)
        {
            int index = System.Array.IndexOf(RoomIds, roomId);
            if (index < 0) return null;
            provider = pieceProvider;
            shelfIndex = deskIndex = 1000 * (index + 1);
            try
            {
                var container = new GameObject("Room_" + roomId).transform;
                if (roomId == "municipal") MunicipalLibrary(container);
                else if (roomId == "belmont") BelmontHold(container);
                else Backrooms(container);
                return container.gameObject;
            }
            finally { provider = null; }
        }

        static void ConfigureWalkableAreas(GameObject game)
        {
            // The walkable area: one for the rooms joined by corridors, one for the backrooms.
            var nav = game.GetComponent<RuntimeNavMesh>();
            if (nav == null) nav = game.AddComponent<RuntimeNavMesh>();
            nav.center = new Vector3(0f, (BelmontFloor + 0.6f) * 0.5f - 0.3f, 70.5f);
            nav.size = new Vector3(80f, -BelmontFloor + 1.2f, 176f);
            nav.extraAreas.Clear();
            nav.extraAreas.Add(new Bounds(new Vector3(0f, BackroomsFloor + 0.3f, 0f), new Vector3(BackroomsHalf * 2f + 4f, 0.8f, BackroomsHalf * 2f + 4f)));
            // The Hall gets its own area, joined to the maze by a link across the corridor.
            float wx0 = HallX0 - 2f, wx1 = -BackroomsHalf - 2.5f;
            nav.extraAreas.Add(new Bounds(new Vector3((wx0 + wx1) * 0.5f, BackroomsFloor + 0.3f, 0f), new Vector3(wx1 - wx0, 0.8f, HallHalfWidth * 2f + 4f)));
            nav.links.Clear();
            nav.links.Add(new RuntimeNavMesh.Link { start = new Vector3(-BackroomsHalf - 1.5f, BackroomsFloor, WellDoorZ), end = new Vector3(-BackroomsHalf - 3.5f, BackroomsFloor, WellDoorZ), width = 2f });
        }

        static Room NewRoom(Transform root, string id, string name, int zone, Vector3 areaCenter, Vector3 areaSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var room = go.AddComponent<Room>();
            room.roomId = id;
            room.displayName = name;
            room.zone = zone;
            room.areaCenter = areaCenter;
            room.areaSize = areaSize;
            return room;
        }

        /// <summary>An invisible wall that only blocks (for walls whose look is merged into one mesh).</summary>
        static void Blocker(Transform p, Vector3 center, Vector3 size)
        {
            var go = new GameObject("Blocker");
            go.transform.SetParent(p, false);
            go.transform.position = center;
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
        }

        /// <summary>A wall: its look goes into `look` (merged later), its collider into `solid`.</summary>
        static void SolidBox(Transform look, Transform solid, string name, Vector3 center, Vector3 size, Color c)
        {
            Box(look, name, center, size, c, false);
            Blocker(solid, center, size);
        }

        static void Lamps(Transform g, IEnumerable<Vector3> spots, Color color, float range, float intensity)
        {
            foreach (var spot in spots)
            {
                var l = Place("Lamp", g, spot, 0f).GetComponentInChildren<Light>();
                l.color = color;
                l.range = range;
                l.intensity = intensity;
                l.shadows = LightShadows.None;
            }
        }

        // A pair of bookcases back to back, along x, facing north and south.
        static void BackToBack(Transform g, float x, float y, float z)
        {
            Bookcase(g, new Vector3(x, y, z + 0.27f), Vector3.forward);
            Bookcase(g, new Vector3(x, y, z - 0.27f), Vector3.back);
        }

        // ---------- municipal library ----------

        static void MunicipalLibrary(Transform root)
        {
            var room = NewRoom(root, "municipal", "The municipal library", 0, new Vector3(0f, 1.5f, 30.25f), new Vector3(33f, 6f, 39.5f));
            var g = room.transform;
            var look = Group(g, "Architecture (merged)");
            var solid = Group(g, "Walls (colliders)");

            // Corridor from the main room's north door, 15 m long.
            const float c0 = 10.5f, c1 = 26f, ch = 3f;
            SolidBox(look, solid, "Corridor floor", new Vector3(0f, -0.1f, (c0 + c1) * 0.5f), new Vector3(2.7f, 0.2f, c1 - c0), Lino * 0.8f);
            SolidBox(look, solid, "Corridor wall W", new Vector3(-1.35f, ch * 0.5f, (c0 + c1) * 0.5f), new Vector3(0.3f, ch, c1 - c0), Cream * 0.9f);
            SolidBox(look, solid, "Corridor wall E", new Vector3(1.35f, ch * 0.5f, (c0 + c1) * 0.5f), new Vector3(0.3f, ch, c1 - c0), Cream * 0.9f);
            Box(look, "Corridor ceiling", new Vector3(0f, ch + 0.05f, (c0 + c1) * 0.5f), new Vector3(3f, 0.1f, c1 - c0), PaleCeiling, false);
            Box(look, "Corridor runner", new Vector3(0f, 0.01f, (c0 + c1) * 0.5f), new Vector3(1.2f, 0.02f, c1 - c0 - 1f), new Color(0.35f, 0.16f, 0.14f), false);
            Lamps(g, new[] { new Vector3(0f, 2.7f, 14f), new Vector3(0f, 2.7f, 19f), new Vector3(0f, 2.7f, 24f) }, new Color(1f, 0.86f, 0.62f), 6f, 0.9f);

            // The hall: 32 x 24 m, 7 m high.
            const float x0 = -16f, x1 = 16f, z0 = 26f, z1 = 50f, h = 7f;
            SolidBox(look, solid, "Floor", new Vector3(0f, -0.1f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.2f, z1 - z0), Lino);
            Box(look, "Ceiling", new Vector3(0f, h + 0.05f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.1f, z1 - z0), PaleCeiling, false);
            SolidBox(look, solid, "West wall", new Vector3(x0, h * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.3f, h, z1 - z0), Cream);
            SolidBox(look, solid, "East wall", new Vector3(x1, h * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.3f, h, z1 - z0), Cream);
            SolidBox(look, solid, "South wall W", new Vector3((x0 - 1.2f) * 0.5f, h * 0.5f, z0), new Vector3(-1.2f - x0, h, 0.3f), Cream);
            SolidBox(look, solid, "South wall E", new Vector3((x1 + 1.2f) * 0.5f, h * 0.5f, z0), new Vector3(x1 - 1.2f, h, 0.3f), Cream);
            SolidBox(look, solid, "South lintel", new Vector3(0f, (ch + h) * 0.5f, z0), new Vector3(2.4f, h - ch, 0.3f), Cream);
            SolidBox(look, solid, "North wall W", new Vector3((x0 - 0.8f) * 0.5f, h * 0.5f, z1), new Vector3(-0.8f - x0, h, 0.3f), Cream);
            SolidBox(look, solid, "North wall E", new Vector3((x1 + 0.8f) * 0.5f, h * 0.5f, z1), new Vector3(x1 - 0.8f, h, 0.3f), Cream);
            SolidBox(look, solid, "North lintel", new Vector3(0f, (2.4f + h) * 0.5f, z1), new Vector3(1.6f, h - 2.4f, 0.3f), Cream);
            Box(look, "Skirting", new Vector3(0f, 0.6f, z1 - 0.18f), new Vector3(x1 - x0, 1.2f, 0.05f), Oak * 1.6f, false);

            // Reception desk by the entrance, and a sign.
            var desk = Box(g, "Reception desk", new Vector3(-4.5f, 0.55f, 28.5f), new Vector3(3f, 1.1f, 0.8f), Oak * 1.5f);
            var flavor = desk.AddComponent<FlavorObject>();
            flavor.prompt = "Reception  ·  silence please";
            flavor.message = "A bell, a stamp, and a card: \"Late returns are not tolerated. Nothing is ever returned.\"";
            Sign(g, "Municipal library", new Vector3(0f, 3.6f, z0 + 0.2f), 180f);

            // 3 rows of aisles, back-to-back bookcases, a wide aisle down the middle: 36 bookcases.
            foreach (float z in new[] { 32f, 38f, 44f })
                foreach (float x in new[] { -11.5f, -8f, -4.5f, 4.5f, 8f, 11.5f })
                    BackToBack(g, x, 0f, z);

            // The way on: a door in the north wall.
            var p = Place("Room_Door", g, new Vector3(0f, 0f, z1), 0f).GetComponent<Passage>();
            p.passageId = "door_municipal_belmont";
            p.requiredRoom = "municipal";
            p.leadsTo = "belmont";
            p.narratorOnOpen = LineMunicipalDoor;
            p.lockedMessage = "A plain service door. Locked. Someone has scratched into the paint: FILL THEM ALL.";

            Lamps(g, new[] { new Vector3(-8f, 5.8f, 32f), new Vector3(8f, 5.8f, 32f), new Vector3(-8f, 5.8f, 44f), new Vector3(8f, 5.8f, 44f), new Vector3(0f, 5.8f, 38f) },
                new Color(1f, 0.95f, 0.85f), 14f, 1.1f);
            Visuals.Combine(look.gameObject);
        }

        // ---------- the Belmont hold ----------

        static void BelmontHold(Transform root)
        {
            float y = BelmontFloor;
            var room = NewRoom(root, "belmont", "The Belmont library", 0, new Vector3(0f, -5f, 104f), new Vector3(73f, 13f, 108f));
            room.rewardItem = "ladder";
            room.narratorOnComplete = LineBelmontDone;
            var g = room.transform;
            var look = Group(g, "Architecture (merged)");
            var solid = Group(g, "Walls (colliders)");

            // A stone stairway: 6 m flat, 24 m down a slope (10 m lower), 6 m flat.
            const float w = 2.8f;
            float s0 = 50f, s1 = 56f, s2 = 80f, s3 = 86f;
            SolidBox(look, solid, "Landing", new Vector3(0f, -0.1f, (s0 + s1) * 0.5f), new Vector3(w, 0.2f, s1 - s0), Flagstone);
            SolidBox(look, solid, "Bottom landing", new Vector3(0f, y - 0.1f, (s2 + s3) * 0.5f), new Vector3(w, 0.2f, s3 - s2), Flagstone);
            float run = s2 - s1, drop = -y, len = Mathf.Sqrt(run * run + drop * drop), angle = Mathf.Atan2(drop, run) * Mathf.Rad2Deg;
            var slope = Quaternion.Euler(angle, 0f, 0f);
            var rampTop = new Vector3(0f, y * 0.5f, (s1 + s2) * 0.5f);
            var rampCenter = rampTop - slope * Vector3.up * 0.15f;
            var ramp = Box(look, "Ramp", rampCenter, new Vector3(w, 0.3f, len + 0.2f), Flagstone, false);
            ramp.transform.rotation = slope;
            var rampSolid = new GameObject("Ramp collider");
            rampSolid.transform.SetParent(solid, false);
            rampSolid.transform.position = rampCenter;
            rampSolid.transform.rotation = slope;
            rampSolid.AddComponent<BoxCollider>().size = new Vector3(w, 0.3f, len + 0.2f);
            // Steps drawn on the ramp, for the look.
            for (int i = 1; i < 40; i++)
            {
                float f = i / 40f;
                var stepPos = new Vector3(0f, -drop * f + 0.02f, s1 + run * f);
                Box(look, "Step edge", stepPos, new Vector3(w, 0.04f, 0.06f), Granite * 0.8f, false);
            }
            SolidBox(look, solid, "Stair wall W", new Vector3(-w * 0.5f - 0.15f, (y + 3.5f) * 0.5f, (s0 + s3) * 0.5f), new Vector3(0.3f, 3.5f - y, s3 - s0), Granite);
            SolidBox(look, solid, "Stair wall E", new Vector3(w * 0.5f + 0.15f, (y + 3.5f) * 0.5f, (s0 + s3) * 0.5f), new Vector3(0.3f, 3.5f - y, s3 - s0), Granite);
            Box(look, "Landing ceiling", new Vector3(0f, 3.05f, (s0 + s1) * 0.5f), new Vector3(w + 0.6f, 0.1f, s1 - s0), Vault, false);
            var vault = Box(look, "Stair ceiling", rampTop + slope * Vector3.up * 3.2f, new Vector3(w + 0.6f, 0.1f, len + 0.4f), Vault, false);
            vault.transform.rotation = slope;
            Box(look, "Bottom ceiling", new Vector3(0f, y + 3.05f, (s2 + s3) * 0.5f), new Vector3(w + 0.6f, 0.1f, s3 - s2), Vault, false);
            Lamps(g, new[] { new Vector3(0f, 2.6f, 53f), new Vector3(0f, -2f, 64f), new Vector3(0f, -5.5f, 72f), new Vector3(0f, y + 2.6f, 83f) },
                new Color(1f, 0.62f, 0.32f), 7f, 1f);

            // The hold: 72 x 72 m, 20 m of darkness overhead.
            float x0 = -36f, x1 = 36f, z0 = s3, z1 = s3 + 72f, h = 20f;
            SolidBox(look, solid, "Floor", new Vector3(0f, y - 0.1f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.2f, z1 - z0), Flagstone);
            Box(look, "Ceiling", new Vector3(0f, y + h + 0.05f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.1f, z1 - z0), Vault, false);
            SolidBox(look, solid, "West wall", new Vector3(x0, y + h * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.6f, h, z1 - z0), Granite);
            SolidBox(look, solid, "East wall", new Vector3(x1, y + h * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.6f, h, z1 - z0), Granite);
            SolidBox(look, solid, "North wall", new Vector3(0f, y + h * 0.5f, z1), new Vector3(x1 - x0, h, 0.6f), Granite);
            SolidBox(look, solid, "South wall W", new Vector3((x0 - w * 0.5f) * 0.5f, y + h * 0.5f, z0), new Vector3(-w * 0.5f - x0, h, 0.6f), Granite);
            SolidBox(look, solid, "South wall E", new Vector3((x1 + w * 0.5f) * 0.5f, y + h * 0.5f, z0), new Vector3(x1 - w * 0.5f, h, 0.6f), Granite);
            SolidBox(look, solid, "South lintel", new Vector3(0f, y + (2.8f + h) * 0.5f, z0), new Vector3(w, h - 2.8f, 0.6f), Granite);
            // Buttresses along the walls.
            for (float z = z0 + 6f; z < z1; z += 12f)
            {
                SolidBox(look, solid, "Buttress", new Vector3(x0 + 0.9f, y + h * 0.5f, z), new Vector3(1.2f, h, 1.6f), Granite * 0.9f);
                SolidBox(look, solid, "Buttress", new Vector3(x1 - 0.9f, y + h * 0.5f, z), new Vector3(1.2f, h, 1.6f), Granite * 0.9f);
            }

            // Six rows of stacks. The bottom two and a half metres are real bookcases (144 of them, 4,608 books);
            // above them the stacks climb to 9 m, with a walkway rail, out of reach.
            var stacks = Group(g, "Stacks (merged)");
            float[] xs = { -25f, -21f, -17f, -13f, -9f, -5f, 5f, 9f, 13f, 17f, 21f, 25f };
            foreach (float z in new[] { 94f, 104f, 114f, 124f, 134f, 144f })
            {
                foreach (float x in xs) BackToBack(g, x, y, z);
                foreach (int side in new[] { -1, 1 })
                {
                    float cx = side * 15f;
                    Box(stacks, "Upper stack", new Vector3(cx, y + 2.53f + 3.25f, z), new Vector3(22f, 6.5f, 1.04f), Oak, false);
                    for (int level = 0; level < 5; level++)
                    {
                        float ly = y + 3.1f + level * 1.25f;
                        Box(stacks, "Books", new Vector3(cx, ly, z + 0.53f), new Vector3(21.6f, 0.9f, 0.02f), Visuals.Leather[(level + side + 3) % Visuals.Leather.Length], false);
                        Box(stacks, "Books", new Vector3(cx, ly, z - 0.53f), new Vector3(21.6f, 0.9f, 0.02f), Visuals.Leather[(level + 2) % Visuals.Leather.Length], false);
                    }
                    Box(stacks, "Walkway", new Vector3(cx, y + 2.6f, z), new Vector3(22f, 0.08f, 2.2f), Oak * 1.3f, false);
                    Box(stacks, "Rail", new Vector3(cx, y + 3.6f, z + 1.08f), new Vector3(22f, 0.05f, 0.05f), Oak * 1.3f, false);
                    Box(stacks, "Rail", new Vector3(cx, y + 3.6f, z - 1.08f), new Vector3(22f, 0.05f, 0.05f), Oak * 1.3f, false);
                    Box(stacks, "Cornice", new Vector3(cx, y + 9.1f, z), new Vector3(22.4f, 0.2f, 1.3f), Oak * 0.8f, false);
                    // A rolling ladder leaning on each side, for the look.
                    var lad = Box(stacks, "Rolling ladder", new Vector3(cx + side * 4f, y + 2.2f, z + 1.4f), new Vector3(0.5f, 4.4f, 0.06f), Oak * 1.6f, false);
                    lad.transform.rotation = Quaternion.Euler(-12f, 0f, 0f);
                }
            }

            // The lectern at the far end, and the ladder chained behind it.
            var lectern = Box(g, "Lectern", new Vector3(0f, y + 0.6f, z1 - 4f), new Vector3(1f, 1.2f, 0.7f), Oak * 1.4f);
            var flavor = lectern.AddComponent<FlavorObject>();
            flavor.prompt = "A lectern";
            flavor.message = "Behind the lectern, a portable ladder hangs from a heavy chain. The lock is shaped like an empty shelf.";
            Box(g, "Chained ladder", new Vector3(0f, y + 2.2f, z1 - 1.2f), new Vector3(0.6f, 4.4f, 0.08f), Wood, false);

            // Few, warm, far-reaching lights: chandeliers high up.
            var spots = new List<Vector3>();
            foreach (float x in new[] { -15f, 0f, 15f })
                foreach (float z in new[] { 99f, 119f, 139f })
                    spots.Add(new Vector3(x, y + 11f, z));
            Lamps(g, spots, new Color(1f, 0.68f, 0.38f), 20f, 1.4f);

            Visuals.Combine(look.gameObject);
            Visuals.Combine(stacks.gameObject);
        }

        // ---------- the backrooms ----------

        static void Backrooms(Transform root)
        {
            float y = BackroomsFloor, h = BackroomsHeight, half = BackroomsHalf, cell = BackroomsCell;
            float wellTopY = y + Levels * LevelHeight + 1f;
            float areaX0 = HallX0 - 1f;
            var room = NewRoom(root, "backrooms", "The backrooms", 1,
                new Vector3((areaX0 + half) * 0.5f, (y - 0.2f + wellTopY) * 0.5f, 0f), new Vector3(half - areaX0, wellTopY - y + 0.2f, half * 2f));
            room.narratorOnComplete = LineBackroomsDone;
            var g = room.transform;
            var look = Group(g, "Architecture (merged)");
            var solid = Group(g, "Walls (colliders)");

            SolidBox(look, solid, "Floor", new Vector3(0f, y - 0.1f, 0f), new Vector3(half * 2f, 0.2f, half * 2f), WetCarpet);
            Box(look, "Ceiling", new Vector3(0f, y + h + 0.05f, 0f), new Vector3(half * 2f, 0.1f, half * 2f), OfficeTiles, false);
            // The west wall has an opening onto the corridor to the Well.
            SolidBox(look, solid, "West wall S", new Vector3(-half, y + h * 0.5f, (-half + WellDoorZ - 1.2f) * 0.5f), new Vector3(0.2f, h, WellDoorZ - 1.2f + half), YellowWall);
            SolidBox(look, solid, "West wall N", new Vector3(-half, y + h * 0.5f, (half + WellDoorZ + 1.2f) * 0.5f), new Vector3(0.2f, h, half - WellDoorZ - 1.2f), YellowWall);
            SolidBox(look, solid, "West lintel", new Vector3(-half, y + 2.6f + (h - 2.6f) * 0.5f, WellDoorZ), new Vector3(0.2f, h - 2.6f, 2.4f), YellowWall);
            SolidBox(look, solid, "East wall", new Vector3(half, y + h * 0.5f, 0f), new Vector3(0.2f, h, half * 2f), YellowWall);
            SolidBox(look, solid, "North wall", new Vector3(0f, y + h * 0.5f, half), new Vector3(half * 2f, h, 0.2f), YellowWall);
            SolidBox(look, solid, "South wall", new Vector3(0f, y + h * 0.5f, -half), new Vector3(half * 2f, h, 0.2f), YellowWall);

            // A maze of 15 x 15 cells (always connected), then half of its walls knocked down: corridors and open rooms.
            int n = Mathf.RoundToInt(half * 2f / cell);
            var rng = new System.Random(1993);
            var eastWall = new bool[n, n];  // wall between (i, j) and (i + 1, j)
            var northWall = new bool[n, n]; // wall between (i, j) and (i, j + 1)
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { eastWall[i, j] = i < n - 1; northWall[i, j] = j < n - 1; }
            var seen = new bool[n, n];
            var stack = new Stack<Vector2Int>();
            stack.Push(new Vector2Int(0, 0));
            seen[0, 0] = true;
            while (stack.Count > 0)
            {
                var c = stack.Peek();
                var next = new List<Vector2Int>();
                if (c.x > 0 && !seen[c.x - 1, c.y]) next.Add(new Vector2Int(c.x - 1, c.y));
                if (c.x < n - 1 && !seen[c.x + 1, c.y]) next.Add(new Vector2Int(c.x + 1, c.y));
                if (c.y > 0 && !seen[c.x, c.y - 1]) next.Add(new Vector2Int(c.x, c.y - 1));
                if (c.y < n - 1 && !seen[c.x, c.y + 1]) next.Add(new Vector2Int(c.x, c.y + 1));
                if (next.Count == 0) { stack.Pop(); continue; }
                var to = next[rng.Next(next.Count)];
                if (to.x != c.x) eastWall[Mathf.Min(c.x, to.x), c.y] = false;
                else northWall[c.x, Mathf.Min(c.y, to.y)] = false;
                seen[to.x, to.y] = true;
                stack.Push(to);
            }
            // The cells around the trapdoor stay open: a little office with desks.
            int hi = Mathf.Clamp(Mathf.FloorToInt((HatchSpot.x + half) / cell), 1, n - 2);
            int hj = Mathf.Clamp(Mathf.FloorToInt((HatchSpot.z + half) / cell), 1, n - 2);
            System.Func<int, int, bool> nearHatch = (i, j) => Mathf.Abs(i - hi) <= 1 && Mathf.Abs(j - hj) <= 1;

            const int maxBookcases = 240;
            int placed = 0;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    for (int dir = 0; dir < 2; dir++)
                    {
                        bool present = dir == 0 ? eastWall[i, j] : northWall[i, j];
                        if (!present) continue;
                        bool open = nearHatch(i, j) || (dir == 0 ? nearHatch(i + 1, j) : nearHatch(i, j + 1)) || rng.NextDouble() < 0.5;
                        if (open) continue;
                        // The wall segment between the two cells.
                        Vector3 center, size, normal;
                        if (dir == 0)
                        {
                            center = new Vector3(-half + (i + 1) * cell, y + h * 0.5f, -half + (j + 0.5f) * cell);
                            size = new Vector3(0.2f, h, cell + 0.2f);
                            normal = Vector3.right;
                        }
                        else
                        {
                            center = new Vector3(-half + (i + 0.5f) * cell, y + h * 0.5f, -half + (j + 1) * cell);
                            size = new Vector3(cell + 0.2f, h, 0.2f);
                            normal = Vector3.forward;
                        }
                        SolidBox(look, solid, "Partition", center, size, YellowWall);
                        // Bookcases against most walls, often on both sides.
                        var along = new Vector3(normal.z, 0f, normal.x);
                        foreach (var side in new[] { normal, -normal })
                        {
                            if (placed >= maxBookcases || rng.NextDouble() > 0.8) continue;
                            foreach (float off in new[] { -1.8f, 1.8f })
                            {
                                if (placed >= maxBookcases) break;
                                var pos = new Vector3(center.x, y, center.z) + side * 0.36f + along * off;
                                Bookcase(g, pos, side);
                                placed++;
                            }
                        }
                    }

            // The office around the trapdoor: two cubicles of desks for writers hired up here.
            var hatchTop = new Vector3(HatchSpot.x, y, HatchSpot.z);
            foreach (float dx in new[] { -6f, 6f })
            {
                var c = hatchTop + new Vector3(dx, 0f, 6.5f);
                Place("Cubicle", g, c, 0f);
                foreach (float off in new[] { -1.2f, 1.2f })
                    WriterDesk(g, new Vector3(c.x + off, y, c.z + 0.9f), Vector3.forward, new Vector3(c.x + off * 0.5f, y, c.z - 0.6f));
            }
            room.staffSpawn = Point(g, "Staff spawn (backrooms)", hatchTop + new Vector3(2f, 0f, 2f));
            room.restPoint = Point(g, "Bookkeeper rest (backrooms)", hatchTop + new Vector3(-3f, 0f, -3f));

            // The trapdoor in the floor, back down to the main room.
            var down = Place("Trapdoor", g, hatchTop + new Vector3(0f, 0.03f, 0f), 0f);
            var p = down.AddComponent<Passage>();
            p.passageId = "hatch_backrooms_main";
            p.kind = PassageKind.Climb;
            p.leadsTo = "main";
            p.climbTo = Point(down.transform, "Arrive down", new Vector3(0f, -y + 0.05f, 1.2f));

            // Humming fluorescent lights, one every 24 m.
            var spots = new List<Vector3>();
            for (float x = -half + 12f; x < half; x += 24f)
                for (float z = -half + 12f; z < half; z += 24f)
                    spots.Add(new Vector3(x, y + h - 0.3f, z));
            spots.Add(hatchTop + new Vector3(0f, h - 0.3f, 4f));
            Lamps(g, spots, new Color(1f, 0.96f, 0.78f), 18f, 1.1f);

            Hall(g, look, solid, room);
            Visuals.Combine(look.gameObject);
        }

        // ---------- the Atrium (in the backrooms) ----------

        static readonly Color Concrete = new Color(0.60f, 0.58f, 0.53f);
        static readonly Color SlabColor = new Color(0.47f, 0.45f, 0.41f);
        static readonly Color CellWall = new Color(0.68f, 0.66f, 0.60f);

        /// <summary>
        /// After "Level 188": a 100 x 60 m building, 10 levels of 4 m, its middle hollowed out into a 76 x 36 m void
        /// that goes on down into the dark. Each level is a 12 m gallery around the void, cut into small rooms open
        /// towards it, columns on the edge and no parapet. A stairwell in the west gallery climbs from level to level.
        /// The ceiling is covered in light panels. Fall into the void, and you wake up at the door.
        /// </summary>
        static void Hall(Transform g, Transform look, Transform solid, Room room)
        {
            float y0 = BackroomsFloor, hz = HallHalfWidth, x0 = HallX0, x1 = HallX1, H = Levels * LevelHeight;
            float cx = HallCenterX;
            float vx0 = cx - HoleHalfX, vx1 = cx + HoleHalfX, vz = HoleHalfZ;   // the void
            // The stairwell: two lanes against the west wall, from z -4 to 4.
            float s0 = x0 + 0.2f, sMid = x0 + 2.6f, s1 = x0 + 5f, sz = 4f;

            // Corridor from the maze (x -60) to the Atrium (x -72).
            float c0 = x1, c1 = -BackroomsHalf;
            SolidBox(look, solid, "Corridor floor", new Vector3((c0 + c1) * 0.5f, y0 - 0.1f, WellDoorZ), new Vector3(c1 - c0, 0.2f, 2.7f), WetCarpet);
            SolidBox(look, solid, "Corridor wall S", new Vector3((c0 + c1) * 0.5f, y0 + 1.5f, WellDoorZ - 1.35f), new Vector3(c1 - c0, 3f, 0.3f), YellowWall);
            SolidBox(look, solid, "Corridor wall N", new Vector3((c0 + c1) * 0.5f, y0 + 1.5f, WellDoorZ + 1.35f), new Vector3(c1 - c0, 3f, 0.3f), YellowWall);
            Box(look, "Corridor ceiling", new Vector3((c0 + c1) * 0.5f, y0 + 3.05f, WellDoorZ), new Vector3(c1 - c0, 0.1f, 3f), OfficeTiles, false);

            // Outer walls, all the way up; the east one opens onto the corridor at the bottom level.
            float wy = y0 + H * 0.5f;
            SolidBox(look, solid, "Atrium wall W", new Vector3(x0, wy, 0f), new Vector3(0.4f, H, hz * 2f), Concrete);
            SolidBox(look, solid, "Atrium wall N", new Vector3(cx, wy, hz), new Vector3(x1 - x0, H, 0.4f), Concrete);
            SolidBox(look, solid, "Atrium wall S", new Vector3(cx, wy, -hz), new Vector3(x1 - x0, H, 0.4f), Concrete);
            SolidBox(look, solid, "Atrium wall E south", new Vector3(x1, wy, (-hz + WellDoorZ - 1.2f) * 0.5f), new Vector3(0.4f, H, WellDoorZ - 1.2f + hz), Concrete);
            SolidBox(look, solid, "Atrium wall E north", new Vector3(x1, wy, (hz + WellDoorZ + 1.2f) * 0.5f), new Vector3(0.4f, H, hz - WellDoorZ - 1.2f), Concrete);
            SolidBox(look, solid, "Atrium wall E lintel", new Vector3(x1, (y0 + 2.6f + y0 + H) * 0.5f, WellDoorZ), new Vector3(0.4f, H - 2.6f, 2.4f), Concrete);

            // The ceiling, covered in light panels.
            Box(look, "Atrium ceiling", new Vector3(cx, y0 + H + 0.05f, 0f), new Vector3(x1 - x0, 0.1f, hz * 2f), OfficeTiles * 0.9f, false);
            for (float px = x0 + 3f; px < x1; px += 4f)
                for (float pz = -hz + 3f; pz < hz; pz += 4f)
                    Box(look, "Light panel", new Vector3(px, y0 + H - 0.03f, pz), new Vector3(1.2f, 0.04f, 0.6f), new Color(1f, 0.99f, 0.93f), false);

            // The void goes on down: walls into the dark, a floor no light reaches.
            float pitBottom = y0 - PitDepth, py = (pitBottom + y0) * 0.5f;
            var pit = Concrete * 0.45f;
            SolidBox(look, solid, "Pit wall", new Vector3(vx0 - 0.15f, py, 0f), new Vector3(0.3f, PitDepth, vz * 2f), pit);
            SolidBox(look, solid, "Pit wall", new Vector3(vx1 + 0.15f, py, 0f), new Vector3(0.3f, PitDepth, vz * 2f), pit);
            SolidBox(look, solid, "Pit wall", new Vector3(cx, py, vz + 0.15f), new Vector3(HoleHalfX * 2f, PitDepth, 0.3f), pit);
            SolidBox(look, solid, "Pit wall", new Vector3(cx, py, -vz - 0.15f), new Vector3(HoleHalfX * 2f, PitDepth, 0.3f), pit);
            SolidBox(look, solid, "Pit floor", new Vector3(cx, pitBottom, 0f), new Vector3(HoleHalfX * 2f, 0.2f, vz * 2f), new Color(0.02f, 0.02f, 0.02f));

            // The stairwell walls, full height.
            SolidBox(look, solid, "Stair divider", new Vector3(sMid, wy, 0f), new Vector3(0.2f, H, sz * 2f), Concrete);
            SolidBox(look, solid, "Stair wall", new Vector3(s1 + 0.1f, wy, 0f), new Vector3(0.2f, H, sz * 2f), Concrete);

            var lights = new List<Vector3>();
            for (int L = 0; L < Levels; L++)
            {
                float ly = y0 + L * LevelHeight;
                // The slab: a ring around the void (with the stairwell left open above the ground level).
                SolidBox(look, solid, "Slab N", new Vector3(cx, ly - 0.15f, (vz + hz) * 0.5f), new Vector3(x1 - x0, 0.3f, hz - vz), SlabColor);
                SolidBox(look, solid, "Slab S", new Vector3(cx, ly - 0.15f, -(vz + hz) * 0.5f), new Vector3(x1 - x0, 0.3f, hz - vz), SlabColor);
                SolidBox(look, solid, "Slab E", new Vector3((vx1 + x1) * 0.5f, ly - 0.15f, 0f), new Vector3(x1 - vx1, 0.3f, vz * 2f), SlabColor);
                if (L == 0) SolidBox(look, solid, "Slab W", new Vector3((x0 + vx0) * 0.5f, ly - 0.15f, 0f), new Vector3(vx0 - x0, 0.3f, vz * 2f), SlabColor);
                else
                {
                    SolidBox(look, solid, "Slab W", new Vector3((s1 + vx0) * 0.5f, ly - 0.15f, 0f), new Vector3(vx0 - s1, 0.3f, vz * 2f), SlabColor);
                    SolidBox(look, solid, "Slab W south", new Vector3((x0 + s1) * 0.5f, ly - 0.15f, -(sz + vz) * 0.5f), new Vector3(s1 - x0, 0.3f, vz - sz), SlabColor);
                    SolidBox(look, solid, "Slab W north", new Vector3((x0 + s1) * 0.5f, ly - 0.15f, (sz + vz) * 0.5f), new Vector3(s1 - x0, 0.3f, vz - sz), SlabColor);
                    // A rail across the lane whose ramp below starts here, so nobody steps into the gap.
                    int below = L - 1;
                    bool laneA = below % 2 == 0;
                    float railX = laneA ? (s0 + sMid) * 0.5f : (sMid + s1) * 0.5f;
                    float railZ = laneA ? -sz : sz;
                    SolidBox(look, solid, "Stair rail", new Vector3(railX, ly + 0.55f, railZ), new Vector3(2.3f, 1.1f, 0.1f), Concrete * 0.8f);
                }
                // Columns on the edge of the void (no parapet: nothing between you and the drop).
                for (float px = vx0; px <= vx1 + 0.01f; px += 7.6f)
                {
                    SolidBox(look, solid, "Column", new Vector3(px, ly + LevelHeight * 0.5f, vz + 0.6f), new Vector3(0.6f, LevelHeight, 0.6f), Concrete);
                    SolidBox(look, solid, "Column", new Vector3(px, ly + LevelHeight * 0.5f, -vz - 0.6f), new Vector3(0.6f, LevelHeight, 0.6f), Concrete);
                }
                for (float pz = -vz + 7.2f; pz < vz; pz += 7.2f)
                {
                    SolidBox(look, solid, "Column", new Vector3(vx0 - 0.6f, ly + LevelHeight * 0.5f, pz), new Vector3(0.6f, LevelHeight, 0.6f), Concrete);
                    SolidBox(look, solid, "Column", new Vector3(vx1 + 0.6f, ly + LevelHeight * 0.5f, pz), new Vector3(0.6f, LevelHeight, 0.6f), Concrete);
                }

                // Small rooms along the long galleries: walls from the outer wall to 2 m short of the edge,
                // two bookcases at the back of each room and three along one of its walls.
                float cellW = (vx1 - vx0) / 12f;
                for (int c = 0; c <= 12; c++)
                {
                    float px = vx0 + c * cellW;
                    foreach (int side in new[] { -1, 1 })
                    {
                        float zIn = side * (vz + 2f), zOut = side * hz;
                        SolidBox(look, solid, "Room wall", new Vector3(px, ly + 1.85f, (zIn + zOut) * 0.5f), new Vector3(0.15f, 3.7f, Mathf.Abs(zOut - zIn)), CellWall);
                        if (c == 12) continue;
                        foreach (float off in new[] { -1.45f, 1.45f })
                            Bookcase(g, new Vector3(px + cellW * 0.5f + off, ly, side * (hz - 0.45f)), new Vector3(0f, 0f, -side));
                        for (int k = 0; k < 3; k++)
                            Bookcase(g, new Vector3(px + 0.35f, ly, side * (hz - 1.8f - k * 2.1f)), Vector3.right);
                    }
                }
                // The same small rooms along the east gallery (not where the corridor comes in at the bottom).
                for (float pz = -vz; pz <= vz + 0.01f; pz += 6f)
                {
                    SolidBox(look, solid, "Room wall", new Vector3((vx1 + 2f + x1) * 0.5f, ly + 1.85f, pz), new Vector3(x1 - vx1 - 2f, 3.7f, 0.15f), CellWall);
                    if (pz + 3f > vz) continue;
                    foreach (float off in new[] { 1.55f, 4.45f })
                        if (!(L == 0 && Mathf.Abs(pz + off - WellDoorZ) < 2.4f)) Bookcase(g, new Vector3(x1 - 0.45f, ly, pz + off), Vector3.left);
                    for (int k = 0; k < 3; k++)
                        Bookcase(g, new Vector3(x1 - 1.8f - k * 2.1f, ly, pz + 0.35f), Vector3.forward);
                }
                // Along the west wall, either side of the stairwell.
                foreach (float wz in new[] { -16.5f, -13.5f, -10.5f, -7.5f, 7.5f, 10.5f, 13.5f, 16.5f })
                    Bookcase(g, new Vector3(x0 + 0.45f, ly, wz), Vector3.right);
                lights.Add(new Vector3(cx - 19f, ly + LevelHeight - 0.5f, hz - 6f));
                lights.Add(new Vector3(cx + 19f, ly + LevelHeight - 0.5f, -hz + 6f));
            }
            // Ramps of the stairwell: lane A goes north on even levels, lane B south on odd ones.
            for (int L = 0; L < Levels - 1; L++)
            {
                bool laneA = L % 2 == 0;
                float lx = laneA ? (s0 + sMid) * 0.5f : (sMid + s1) * 0.5f;
                float ya = y0 + L * LevelHeight, yb = ya + LevelHeight;
                var from = new Vector3(lx, ya, laneA ? -sz : sz);
                var to = new Vector3(lx, yb, laneA ? sz : -sz);
                var dir = to - from;
                var rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                var center = (from + to) * 0.5f - rot * Vector3.up * 0.15f;
                var size = new Vector3(2.2f, 0.3f, dir.magnitude);
                var vis = Box(look, "Stair ramp", center, size, SlabColor, false);
                vis.transform.rotation = rot;
                var col = new GameObject("Stair ramp collider");
                col.transform.SetParent(solid, false);
                col.transform.position = center;
                col.transform.rotation = rot;
                col.AddComponent<BoxCollider>().size = size;
            }
            Lamps(g, lights, new Color(1f, 0.97f, 0.88f), 22f, 0.9f);
            var high = new List<Vector3>();
            for (float lx = vx0 + 10f; lx < vx1; lx += 19f) foreach (float lz in new[] { -9f, 9f }) high.Add(new Vector3(lx, y0 + H - 1f, lz));
            Lamps(g, high, new Color(1f, 0.98f, 0.9f), 55f, 1.1f);

            // Falling into the void: back at the door.
            room.fallLimitY = y0 - 12f;
            room.fallRespawn = Point(g, "After a fall", new Vector3(x1 - 2.5f, y0 + 0.05f, WellDoorZ));
            room.fallRespawn.rotation = Quaternion.Euler(0f, -90f, 0f);
            room.narratorOnFall = "The librarian leaned a little too far over the edge. There was a long fall, then nothing, then the familiar smell of wet carpet by the door. The backrooms, it seemed, were not finished with him.";
        }
    }
}
