using System.Collections.Generic;
using UnityEngine;

namespace Babel
{
    /// <summary>
    /// The rooms after the main room. Each one is loaded only when its passage opens.
    ///   Main room          y 0       the old floor 1; its north door leads to the municipal library
    ///   Municipal library  EMPTY     a temporary floor and light, and the door to the Belmont library: build it yourself
    ///   Belmont library    EMPTY     72 x 108 m, walls 12 m high, a temporary floor and light; filling it gives the portable ladder
    ///   Backrooms          y 8.2     the 120 x 120 m maze above everything, reached by the trapdoor in the main room's ceiling
    /// Build a room by hand in its scene (Assets/Babel/Scenes/Rooms/Room_id): everything under the object that has the
    /// Room component belongs to it. See "Construire une salle à la main" in the README.
    /// </summary>
    public static partial class Floor1Builder
    {
        // Where the trapdoor is, in the main hall (west of the pillar), and how high the backrooms are.
        static readonly Vector3 HatchSpot = new Vector3(-8.5f, 0f, -1.5f);
        const float BackroomsFloor = 8.2f, BackroomsHeight = 3f, BackroomsHalf = 60f, BackroomsCell = 8f;

        static readonly Color Lino = new Color(0.42f, 0.40f, 0.36f);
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
            if (System.Array.IndexOf(RoomIds, roomId) < 0) return null;
            provider = pieceProvider;
            try
            {
                var container = new GameObject("Room_" + roomId).transform;
                var spec = SpecFor(roomId);
                var go = new GameObject(spec.displayName);
                go.transform.SetParent(container, false);
                var room = go.AddComponent<Room>();
                room.roomId = roomId;
                var group = new GameObject(GeneratedRoomPart.GroupName);
                group.transform.SetParent(go.transform, false);
                var marker = group.AddComponent<GeneratedRoomPart>();
                marker.Remember(room); // so that the spec below counts as "not changed by hand"
                ApplySpec(room, marker);
                BuildGeneratedContent(roomId, group.transform, room);
                marker.version = GeneratedVersion(roomId);
                BuildOnceContent(roomId, room);
                return container.gameObject;
            }
            finally { provider = null; }
        }

        // ---------- what the code owns in each room, and what is yours ----------

        /// <summary>
        /// Version of the generated part of each room. Raise it when you change what BuildGeneratedContent makes for that room:
        /// the editor then rebuilds the group "Généré automatiquement" in the room's scene, and leaves everything else alone.
        /// </summary>
        public static string GeneratedVersion(string roomId)
        {
            switch (roomId)
            {
                case "belmont": return "2";   // 2: walls 12 m high
                default: return "1";
            }
        }

        public class RoomSpec
        {
            public string displayName;
            public int zone, saveIndexBase;
            public Vector3 areaCenter, areaSize;
            public string rewardItem = "", narratorOnComplete = "";
        }

        public static RoomSpec SpecFor(string roomId)
        {
            switch (roomId)
            {
                case "municipal":
                    return new RoomSpec { displayName = "The municipal library", zone = 0, saveIndexBase = 1000, areaCenter = new Vector3(0f, 1.5f, 30.25f), areaSize = new Vector3(33f, 6f, 39.5f) };
                case "belmont":
                    return new RoomSpec { displayName = "The Belmont library", zone = 0, saveIndexBase = 2000, areaCenter = new Vector3(0f, 6f, 104f), areaSize = new Vector3(73f, 13f, 109f), rewardItem = "ladder", narratorOnComplete = LineBelmontDone };
                default:
                    return new RoomSpec { displayName = "The backrooms", zone = 1, saveIndexBase = 3000, areaCenter = new Vector3(0f, BackroomsFloor + 1.5f, 0f), areaSize = new Vector3(BackroomsHalf * 2f, 3.4f, BackroomsHalf * 2f), narratorOnComplete = LineBackroomsDone };
            }
        }

        /// <summary>
        /// Sets the Room's settings from the code, except those you changed by hand (a setting is only updated
        /// while it still has the value the code gave it last time). Returns true if anything changed.
        /// </summary>
        public static bool ApplySpec(Room room, GeneratedRoomPart marker)
        {
            var spec = SpecFor(room.roomId);
            bool changed = false;
            if (room.displayName == marker.appliedName && room.displayName != spec.displayName) { room.displayName = spec.displayName; changed = true; }
            if (room.zone == marker.appliedZone && room.zone != spec.zone) { room.zone = spec.zone; changed = true; }
            if (room.saveIndexBase == marker.appliedSaveIndexBase && room.saveIndexBase != spec.saveIndexBase) { room.saveIndexBase = spec.saveIndexBase; changed = true; }
            if (room.areaCenter == marker.appliedAreaCenter && room.areaCenter != spec.areaCenter) { room.areaCenter = spec.areaCenter; changed = true; }
            if (room.areaSize == marker.appliedAreaSize && room.areaSize != spec.areaSize) { room.areaSize = spec.areaSize; changed = true; }
            if (room.rewardItem == marker.appliedRewardItem && room.rewardItem != spec.rewardItem) { room.rewardItem = spec.rewardItem; changed = true; }
            if (room.narratorOnComplete == marker.appliedNarratorOnComplete && room.narratorOnComplete != spec.narratorOnComplete) { room.narratorOnComplete = spec.narratorOnComplete; changed = true; }
            marker.appliedName = spec.displayName;
            marker.appliedZone = spec.zone;
            marker.appliedSaveIndexBase = spec.saveIndexBase;
            marker.appliedAreaCenter = spec.areaCenter;
            marker.appliedAreaSize = spec.areaSize;
            marker.appliedRewardItem = spec.rewardItem;
            marker.appliedNarratorOnComplete = spec.narratorOnComplete;
            return changed;
        }

        /// <summary>Fills the group "Généré automatiquement" of a room. Rebuilt by the editor whenever GeneratedVersion changes.</summary>
        public static void BuildGeneratedContent(string roomId, Transform group, Room room, System.Func<string, GameObject> pieceProvider)
        {
            provider = pieceProvider;
            try { BuildGeneratedContent(roomId, group, room); }
            finally { provider = null; }
        }

        static void BuildGeneratedContent(string roomId, Transform group, Room room)
        {
            shelfIndex = deskIndex = room.saveIndexBase;
            if (roomId == "belmont") BelmontWalls(group);
            else if (roomId == "backrooms") BackroomsMaze(group, room);
        }

        /// <summary>Made once, when the room's scene is created; yours afterwards (move it, change it, delete it).</summary>
        static void BuildOnceContent(string roomId, Room room)
        {
            if (roomId == "municipal")
            {
                TemporaryFloor(room.transform, new Vector3(0f, 0f, 30.25f), new Vector3(32f, 0f, 39.5f));
                // The way on. Move it where your room's back door is; the narrator opens it when every bookcase here is full.
                var p = Place("Room_Door", room.transform, new Vector3(0f, 0f, 50f), 0f).GetComponent<Passage>();
                p.gameObject.name = "Porte vers la bibliothèque des Belmont (à placer)";
                p.passageId = "door_municipal_belmont";
                p.requiredRoom = "municipal";
                p.leadsTo = "belmont";
                p.narratorOnOpen = LineMunicipalDoor;
                p.lockedMessage = "A plain service door. Locked. Someone has scratched into the paint: FILL THEM ALL.";
            }
            else if (roomId == "belmont")
                TemporaryFloor(room.transform, new Vector3(0f, 0f, 104f), new Vector3(72f, 0f, 108f));
        }

        static void ConfigureWalkableAreas(GameObject game)
        {
            // The walkable areas follow the rooms: one per group of rooms, made from their areas (orange boxes).
            var nav = game.GetComponent<RuntimeNavMesh>();
            if (nav == null) nav = game.AddComponent<RuntimeNavMesh>();
            nav.fromRooms = true;
            nav.extraAreas.Clear();
            nav.links.Clear();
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

        // ---------- empty rooms, to be built by hand ----------

        /// <summary>A grey floor and a light, so an empty room can be walked into while you build it. Delete them when you have your own.</summary>
        static void TemporaryFloor(Transform g, Vector3 center, Vector3 size)
        {
            var temp = Group(g, "Temporaire (à remplacer)");
            Box(temp, "Sol provisoire", new Vector3(center.x, center.y - 0.1f, center.z), new Vector3(size.x, 0.2f, size.z), Lino);
            Lamps(temp, new[] { center + Vector3.up * 9f }, new Color(1f, 0.95f, 0.85f), 60f, 1.2f);
        }

        /// <summary>Walls 12 m high around the Belmont library's 72 x 108 m floor (room for three bookcases stacked),
        /// with an opening in the south wall where the municipal library's door is (2.4 m wide, 3 m high).</summary>
        static void BelmontWalls(Transform g)
        {
            const float x0 = -36f, x1 = 36f, z0 = 50f, z1 = 158f, h = 12f, t = 0.3f, door = 1.2f, doorH = 3f;
            var walls = Group(g, "Murs (12 m)");
            var stone = new Color(0.27f, 0.25f, 0.26f);
            Box(walls, "Mur ouest", new Vector3(x0 - t * 0.5f, h * 0.5f, (z0 + z1) * 0.5f), new Vector3(t, h, z1 - z0 + 2f * t), stone);
            Box(walls, "Mur est", new Vector3(x1 + t * 0.5f, h * 0.5f, (z0 + z1) * 0.5f), new Vector3(t, h, z1 - z0 + 2f * t), stone);
            Box(walls, "Mur nord", new Vector3(0f, h * 0.5f, z1 + t * 0.5f), new Vector3(x1 - x0, h, t), stone);
            Box(walls, "Mur sud (ouest de l'entrée)", new Vector3((x0 - door) * 0.5f, h * 0.5f, z0 - t * 0.5f), new Vector3(-door - x0, h, t), stone);
            Box(walls, "Mur sud (est de l'entrée)", new Vector3((x1 + door) * 0.5f, h * 0.5f, z0 - t * 0.5f), new Vector3(x1 - door, h, t), stone);
            Box(walls, "Mur sud (au-dessus de l'entrée)", new Vector3(0f, (doorH + h) * 0.5f, z0 - t * 0.5f), new Vector3(door * 2f, h - doorH, t), stone);
        }

        // ---------- the backrooms ----------

        static void BackroomsMaze(Transform g, Room room)
        {
            float y = BackroomsFloor, h = BackroomsHeight, half = BackroomsHalf, cell = BackroomsCell;
            var look = Group(g, "Architecture (merged)");
            var solid = Group(g, "Walls (colliders)");

            SolidBox(look, solid, "Floor", new Vector3(0f, y - 0.1f, 0f), new Vector3(half * 2f, 0.2f, half * 2f), WetCarpet);
            Box(look, "Ceiling", new Vector3(0f, y + h + 0.05f, 0f), new Vector3(half * 2f, 0.1f, half * 2f), OfficeTiles, false);
            SolidBox(look, solid, "West wall", new Vector3(-half, y + h * 0.5f, 0f), new Vector3(0.2f, h, half * 2f), YellowWall);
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

            Visuals.Combine(look.gameObject);
        }
    }
}
