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
    ///                                and to the west, down a corridor, the Hall: 100 x 60 m, 40 m high, bookcases along its walls
    ///                                and a 40 x 16 m hole in the middle of the floor that drops into the dark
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
        const float HoleHalfX = 20f, HoleHalfZ = 8f, PitDepth = 60f;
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

        static void OtherRooms(Transform root, GameObject game)
        {
            MunicipalLibrary(root);
            BelmontHold(root);
            Backrooms(root);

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
            float wellTopY = y + HallTall + 1f;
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

            const int maxBookcases = 80;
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
                        // Bookcases against some of the walls, on one side or the other.
                        if (placed < maxBookcases && rng.NextDouble() < 0.7)
                        {
                            var along = new Vector3(normal.z, 0f, normal.x);
                            var side = rng.NextDouble() < 0.5 ? normal : -normal;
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

        // ---------- the Hall (in the backrooms) ----------

        /// <summary>
        /// A huge rectangular room: 100 x 60 m, 40 m to the ceiling, lights high up, dark doorways out of reach,
        /// bookcases all along the walls, and a 40 x 16 m hole in the middle of the floor that drops 60 m into the dark.
        /// Fall in, and you wake up at the door (the narrator has something to say about it).
        /// </summary>
        static void Hall(Transform g, Transform look, Transform solid, Room room)
        {
            float y0 = BackroomsFloor, hz = HallHalfWidth, x0 = HallX0, x1 = HallX1, H = HallTall;
            float cx = HallCenterX;
            float hx0 = cx - HoleHalfX, hx1 = cx + HoleHalfX;

            // Corridor from the maze (x -60) to the Hall (x -72).
            float c0 = x1, c1 = -BackroomsHalf;
            SolidBox(look, solid, "Corridor floor", new Vector3((c0 + c1) * 0.5f, y0 - 0.1f, WellDoorZ), new Vector3(c1 - c0, 0.2f, 2.7f), WetCarpet);
            SolidBox(look, solid, "Corridor wall S", new Vector3((c0 + c1) * 0.5f, y0 + 1.5f, WellDoorZ - 1.35f), new Vector3(c1 - c0, 3f, 0.3f), YellowWall);
            SolidBox(look, solid, "Corridor wall N", new Vector3((c0 + c1) * 0.5f, y0 + 1.5f, WellDoorZ + 1.35f), new Vector3(c1 - c0, 3f, 0.3f), YellowWall);
            Box(look, "Corridor ceiling", new Vector3((c0 + c1) * 0.5f, y0 + 3.05f, WellDoorZ), new Vector3(c1 - c0, 0.1f, 3f), OfficeTiles, false);

            // The floor, in four pieces around the hole.
            SolidBox(look, solid, "Hall floor W", new Vector3((x0 + hx0) * 0.5f, y0 - 0.1f, 0f), new Vector3(hx0 - x0, 0.2f, hz * 2f), WetCarpet);
            SolidBox(look, solid, "Hall floor E", new Vector3((hx1 + x1) * 0.5f, y0 - 0.1f, 0f), new Vector3(x1 - hx1, 0.2f, hz * 2f), WetCarpet);
            SolidBox(look, solid, "Hall floor N", new Vector3(cx, y0 - 0.1f, (HoleHalfZ + hz) * 0.5f), new Vector3(hx1 - hx0, 0.2f, hz - HoleHalfZ), WetCarpet);
            SolidBox(look, solid, "Hall floor S", new Vector3(cx, y0 - 0.1f, -(HoleHalfZ + hz) * 0.5f), new Vector3(hx1 - hx0, 0.2f, hz - HoleHalfZ), WetCarpet);
            // A worn strip of carpet along the edge of the hole, nothing else to stop you.
            Box(look, "Edge", new Vector3(cx, y0 + 0.01f, HoleHalfZ + 0.4f), new Vector3(hx1 - hx0 + 1.6f, 0.02f, 0.8f), WetCarpet * 0.7f, false);
            Box(look, "Edge", new Vector3(cx, y0 + 0.01f, -HoleHalfZ - 0.4f), new Vector3(hx1 - hx0 + 1.6f, 0.02f, 0.8f), WetCarpet * 0.7f, false);
            Box(look, "Edge", new Vector3(hx0 - 0.4f, y0 + 0.01f, 0f), new Vector3(0.8f, 0.02f, HoleHalfZ * 2f), WetCarpet * 0.7f, false);
            Box(look, "Edge", new Vector3(hx1 + 0.4f, y0 + 0.01f, 0f), new Vector3(0.8f, 0.02f, HoleHalfZ * 2f), WetCarpet * 0.7f, false);

            // The hole: walls going down into the dark, a floor no light reaches.
            float pitBottom = y0 - PitDepth, py = (pitBottom + y0) * 0.5f;
            var pitColor = YellowWall * 0.5f;
            SolidBox(look, solid, "Pit wall", new Vector3(hx0 - 0.15f, py, 0f), new Vector3(0.3f, PitDepth, HoleHalfZ * 2f), pitColor);
            SolidBox(look, solid, "Pit wall", new Vector3(hx1 + 0.15f, py, 0f), new Vector3(0.3f, PitDepth, HoleHalfZ * 2f), pitColor);
            SolidBox(look, solid, "Pit wall", new Vector3(cx, py, HoleHalfZ + 0.15f), new Vector3(HoleHalfX * 2f, PitDepth, 0.3f), pitColor);
            SolidBox(look, solid, "Pit wall", new Vector3(cx, py, -HoleHalfZ - 0.15f), new Vector3(HoleHalfX * 2f, PitDepth, 0.3f), pitColor);
            SolidBox(look, solid, "Pit floor", new Vector3(cx, pitBottom, 0f), new Vector3(HoleHalfX * 2f, 0.2f, HoleHalfZ * 2f), new Color(0.02f, 0.02f, 0.02f));

            // Walls 40 m high; the east one opens onto the corridor.
            float wy = y0 + H * 0.5f;
            SolidBox(look, solid, "Hall wall W", new Vector3(x0, wy, 0f), new Vector3(0.4f, H, hz * 2f), YellowWall);
            SolidBox(look, solid, "Hall wall N", new Vector3(cx, wy, hz), new Vector3(x1 - x0, H, 0.4f), YellowWall);
            SolidBox(look, solid, "Hall wall S", new Vector3(cx, wy, -hz), new Vector3(x1 - x0, H, 0.4f), YellowWall);
            SolidBox(look, solid, "Hall wall E south", new Vector3(x1, wy, (-hz + WellDoorZ - 1.2f) * 0.5f), new Vector3(0.4f, H, WellDoorZ - 1.2f + hz), YellowWall);
            SolidBox(look, solid, "Hall wall E north", new Vector3(x1, wy, (hz + WellDoorZ + 1.2f) * 0.5f), new Vector3(0.4f, H, hz - WellDoorZ - 1.2f), YellowWall);
            SolidBox(look, solid, "Hall wall E lintel", new Vector3(x1, (y0 + 2.6f + y0 + H) * 0.5f, WellDoorZ), new Vector3(0.4f, H - 2.6f, 2.4f), YellowWall);
            Box(look, "Hall ceiling", new Vector3(cx, y0 + H + 0.05f, 0f), new Vector3(x1 - x0, 0.1f, hz * 2f), OfficeTiles, false);

            // Faint bands every 3 m up the walls, and dark doorways out of reach: the room seems made of stacked floors.
            var band = YellowWall * 0.86f;
            for (float by = 3f; by < H; by += 3f)
            {
                Box(look, "Band", new Vector3(cx, y0 + by, hz - 0.22f), new Vector3(x1 - x0, 0.12f, 0.04f), band, false);
                Box(look, "Band", new Vector3(cx, y0 + by, -hz + 0.22f), new Vector3(x1 - x0, 0.12f, 0.04f), band, false);
                Box(look, "Band", new Vector3(x0 + 0.22f, y0 + by, 0f), new Vector3(0.04f, 0.12f, hz * 2f), band, false);
            }
            var rng = new System.Random(2026);
            for (int i = 0; i < 26; i++)
            {
                float dy = y0 + 3f * (2 + rng.Next(11)) + 0.12f;
                int wall = rng.Next(3);
                var dark = new Color(0.05f, 0.04f, 0.03f);
                if (wall == 0) Box(look, "Doorway", new Vector3(x0 + 4f + (float)rng.NextDouble() * (x1 - x0 - 8f), dy + 1.1f, hz - 0.21f), new Vector3(1.1f, 2.2f, 0.03f), dark, false);
                else if (wall == 1) Box(look, "Doorway", new Vector3(x0 + 4f + (float)rng.NextDouble() * (x1 - x0 - 8f), dy + 1.1f, -hz + 0.21f), new Vector3(1.1f, 2.2f, 0.03f), dark, false);
                else Box(look, "Doorway", new Vector3(x0 + 0.21f, dy + 1.1f, -hz + 4f + (float)rng.NextDouble() * (hz * 2f - 8f)), new Vector3(0.03f, 2.2f, 1.1f), dark, false);
            }

            // Bookcases all along the walls, every 3.2 m (none in front of the door).
            for (float x = x0 + 2.5f; x <= x1 - 2.5f; x += 3.2f)
            {
                Bookcase(g, new Vector3(x, y0, hz - 0.45f), Vector3.back);
                Bookcase(g, new Vector3(x, y0, -hz + 0.45f), Vector3.forward);
            }
            for (float z = -hz + 3.5f; z <= hz - 3.5f; z += 3.2f)
            {
                Bookcase(g, new Vector3(x0 + 0.45f, y0, z), Vector3.right);
                if (Mathf.Abs(z - WellDoorZ) > 2.6f) Bookcase(g, new Vector3(x1 - 0.45f, y0, z), Vector3.left);
            }

            // Big lights high up, and a few lower ones by the walls so the floor isn't pitch black.
            var high = new List<Vector3>();
            for (float x = x0 + 12f; x < x1; x += 25f)
                foreach (float z in new[] { -18f, 0f, 18f })
                    high.Add(new Vector3(x, y0 + H - 1f, z));
            Lamps(g, high, new Color(1f, 0.96f, 0.80f), 48f, 1.2f);

            // Falling into the hole: back at the door.
            room.fallLimitY = y0 - 12f;
            room.fallRespawn = Point(g, "After a fall", new Vector3(x1 - 2.5f, y0 + 0.05f, WellDoorZ));
            room.fallRespawn.rotation = Quaternion.Euler(0f, -90f, 0f);
            room.narratorOnFall = "The librarian stepped into the hole. There was a long fall, then nothing, then the familiar smell of wet carpet by the door. The backrooms, it seemed, were not finished with him.";
        }
    }
}
