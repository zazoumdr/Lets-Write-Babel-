using System;
using UnityEngine;

namespace Babel
{
    public enum FurnitureStyle
    {
        /// <summary>Borges's library: dark walnut, leather books, brass lamps, ochre hexagon wallpaper.</summary>
        Babel,
        /// <summary>A 1990s office, a bit uncanny (The Stanley Parable): beige laminate, grey binders, fabric partitions, fluorescent light.</summary>
        Office,
    }

    /// <summary>
    /// Detailed versions of the furniture, in two styles, built from simple shapes (no imported model needed).
    /// They keep the same size, points (Seat, Approach, Pile) and components as the grey pieces, so they drop into the same places.
    /// Made into prefabs and a scene by the menu Babel > Styles.
    /// Textured surfaces (wood, fabric) come from Visuals.Surface; without the textures they fall back to plain colours.
    /// </summary>
    public static class FurnitureStyles
    {
        // ---------- palettes ----------

        static readonly Color Walnut = new Color(0.33f, 0.19f, 0.10f);
        static readonly Color WalnutDark = new Color(0.17f, 0.09f, 0.05f);
        static readonly Color Brass = new Color(0.78f, 0.60f, 0.28f);
        static readonly Color Gold = new Color(0.83f, 0.68f, 0.34f);
        static readonly Color Parchment = new Color(0.90f, 0.84f, 0.68f);
        static readonly Color GreenLeather = new Color(0.13f, 0.24f, 0.16f);
        static readonly Color RugRed = new Color(0.36f, 0.10f, 0.09f);
        static readonly Color RugInner = new Color(0.52f, 0.25f, 0.14f);
        static readonly Color BabelLight = new Color(1f, 0.80f, 0.52f);
        static readonly Color[] LeatherBooks =
        {
            new Color(0.42f, 0.10f, 0.08f), new Color(0.30f, 0.07f, 0.07f), new Color(0.14f, 0.26f, 0.17f),
            new Color(0.13f, 0.17f, 0.30f), new Color(0.55f, 0.36f, 0.18f), new Color(0.28f, 0.18f, 0.11f),
        };

        static readonly Color Laminate = new Color(0.80f, 0.76f, 0.66f);
        static readonly Color OfficeBeige = new Color(0.86f, 0.83f, 0.74f);
        static readonly Color SteelGrey = new Color(0.43f, 0.44f, 0.46f);
        static readonly Color ShelfSteel = new Color(0.70f, 0.69f, 0.64f);
        static readonly Color ChairFabric = new Color(0.20f, 0.21f, 0.24f);
        static readonly Color Screen = new Color(0.10f, 0.17f, 0.19f);
        static readonly Color Aluminium = new Color(0.74f, 0.75f, 0.77f);
        static readonly Color Fabric = new Color(0.41f, 0.45f, 0.52f);
        static readonly Color Label = new Color(0.93f, 0.92f, 0.88f);
        static readonly Color OfficeLight = new Color(0.86f, 0.93f, 1f);
        static readonly Color[] Binders =
        {
            new Color(0.45f, 0.47f, 0.50f), new Color(0.20f, 0.27f, 0.42f), new Color(0.78f, 0.74f, 0.64f),
        };

        /// <summary>Surface keys; the style menus map each one to a texture in Assets/Babel/Art/Textures.</summary>
        public const string BabelWood = "babel_wood", BabelWall = "babel_wallpaper", BabelFloor = "babel_floor", BabelCeiling = "babel_ceiling";
        public const string OfficeWall = "office_wall", OfficeFabric = "office_fabric", OfficeCarpet = "office_carpet", OfficeCeiling = "office_ceiling";

        public static string WallSurface(FurnitureStyle s) { return s == FurnitureStyle.Babel ? BabelWall : OfficeWall; }
        public static string FloorSurface(FurnitureStyle s) { return s == FurnitureStyle.Babel ? BabelFloor : OfficeCarpet; }
        public static string CeilingSurface(FurnitureStyle s) { return s == FurnitureStyle.Babel ? BabelCeiling : OfficeCeiling; }
        public static Color Ambient(FurnitureStyle s) { return s == FurnitureStyle.Babel ? new Color(0.21f, 0.16f, 0.12f) : new Color(0.44f, 0.45f, 0.47f); }
        public static Color LightColor(FurnitureStyle s) { return s == FurnitureStyle.Babel ? BabelLight : OfficeLight; }
        public static string FolderName(FurnitureStyle s) { return s == FurnitureStyle.Babel ? "Style_Babel" : "Style_Bureau"; }

        /// <summary>The pieces this style replaces. Everything else keeps its grey prefab.</summary>
        public static Floor1Builder.Piece[] Pieces(FurnitureStyle s)
        {
            return new[]
            {
                new Floor1Builder.Piece("Bookcase", "Bibliothèque", () => Bookcase(s)),
                new Floor1Builder.Piece("Book", "Un livre", () => Book(s)),
                new Floor1Builder.Piece("Desk_Writer", "Bureau d'écrivain", () => Desk(s, false)),
                new Floor1Builder.Piece("Desk_Player", "Ton bureau", () => Desk(s, true)),
                new Floor1Builder.Piece("Cubicle", "Box", () => Cubicle(s)),
                new Floor1Builder.Piece("Lamp", "Lampe", () => Lamp(s)),
            };
        }

        /// <summary>A bookcase full of books with no gameplay on it (no Shelf Bay, no collider): for the load test.</summary>
        public static GameObject BookcaseModel(FurnitureStyle s)
        {
            var go = Bookcase(s);
            var bay = go.GetComponent<ShelfBay>();
            bay.Restore(bay.Capacity);
            foreach (var row in bay.rowFills) for (int i = 0; i < row.childCount; i++) row.GetChild(i).gameObject.SetActive(true);
            Visuals.Kill(bay);
            Visuals.Kill(go.GetComponent<Collider>());
            var approach = go.transform.Find("Approach");
            if (approach != null) Visuals.Kill(approach.gameObject);
            return go;
        }

        /// <summary>A ceiling lamp of this style, light included.</summary>
        public static GameObject LampModel(FurnitureStyle s) { return Lamp(s); }

        // ---------- shape helpers ----------

        static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 size, Material m, bool collider = false, Vector3 euler = default(Vector3))
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Visuals.Kill(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Cube(string name, Transform p, Vector3 pos, Vector3 size, Material m, bool collider = false, Vector3 euler = default(Vector3))
        {
            return Part(PrimitiveType.Cube, name, p, pos, size, m, collider, euler);
        }

        /// <summary>A cylinder `height` tall standing on `baseCenter` (Unity's cylinder is 2 units tall).</summary>
        static GameObject Post(string name, Transform p, Vector3 baseCenter, float diameter, float height, Material m)
        {
            return Part(PrimitiveType.Cylinder, name, p, baseCenter + Vector3.up * height * 0.5f, new Vector3(diameter, height * 0.5f, diameter), m);
        }

        static Transform Group(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        static Transform Point(Transform parent, string name, Vector3 pos) { return Group(parent, name, pos); }

        static Material C(Color c) { return Visuals.Mat(c); }
        static Material S(string key, Color fallback) { return Visuals.Surface(key, fallback); }

        static void AddLight(Transform parent, Vector3 pos, Color c, float range, float intensity)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
        }

        static BoxCollider Hitbox(GameObject go, Vector3 center, Vector3 size)
        {
            var col = go.AddComponent<BoxCollider>();
            col.center = center;
            col.size = size;
            return col;
        }

        // ---------- bookcases ----------

        const int Boards = 5, GroupsPerRow = 7;

        static GameObject Bookcase(FurnitureStyle s)
        {
            var go = new GameObject("Bookcase");
            var t = go.transform;
            var bay = go.AddComponent<ShelfBay>();
            bay.approach = Point(t, "Approach", new Vector3(0, 0, 1.2f));
            var rng = new System.Random(s == FurnitureStyle.Babel ? 410 : 1990);
            float height;
            if (s == FurnitureStyle.Babel) height = BabelFrame(t);
            else height = OfficeFrame(t);

            bay.rowFills = new Transform[Boards];
            float bottom = s == FurnitureStyle.Babel ? 0.155f : 0.1025f;
            float gap = s == FurnitureStyle.Babel ? 0.428f : 0.375f;
            float inner = s == FurnitureStyle.Babel ? 1.84f : 1.90f;
            for (int r = 0; r < Boards; r++)
            {
                var row = Group(t, "Books" + r, new Vector3(0f, bottom + r * gap, 0f));
                float w = inner / GroupsPerRow;
                for (int g = 0; g < GroupsPerRow; g++)
                {
                    var grp = Group(row, "Group" + g, new Vector3(-inner * 0.5f + w * (g + 0.5f), 0f, 0f));
                    if (s == FurnitureStyle.Babel) LeatherSpines(grp, w, gap, rng);
                    else BinderSpines(grp, w, gap);
                    Visuals.Combine(grp.gameObject);
                }
                bay.rowFills[r] = row;
            }
            bay.rowWidth = inner;
            // One collider over the whole case, easy to aim at and seen by the walkable-area builder.
            Hitbox(go, new Vector3(0f, height * 0.5f, 0f), new Vector3(2f, height, 0.5f));
            return go;
        }

        static float BabelFrame(Transform t)
        {
            var frame = Group(t, "Frame", Vector3.zero);
            var wood = S(BabelWood, Walnut);
            var dark = C(WalnutDark);
            Cube("Plinth", frame, new Vector3(0f, 0.06f, 0.02f), new Vector3(2.08f, 0.12f, 0.54f), wood);
            Cube("Side L", frame, new Vector3(-0.97f, 1.2f, 0f), new Vector3(0.07f, 2.4f, 0.5f), wood);
            Cube("Side R", frame, new Vector3(0.97f, 1.2f, 0f), new Vector3(0.07f, 2.4f, 0.5f), wood);
            Cube("Back", frame, new Vector3(0f, 1.2f, -0.235f), new Vector3(1.94f, 2.4f, 0.03f), dark);
            Cube("Frieze", frame, new Vector3(0f, 2.33f, 0.01f), new Vector3(2.04f, 0.14f, 0.52f), wood);
            Cube("Cornice", frame, new Vector3(0f, 2.44f, 0.03f), new Vector3(2.16f, 0.08f, 0.58f), wood);
            Cube("Cornice top", frame, new Vector3(0f, 2.505f, 0.04f), new Vector3(2.26f, 0.05f, 0.62f), wood);
            Cube("Pilaster L", frame, new Vector3(-0.95f, 1.2f, 0.255f), new Vector3(0.09f, 2.2f, 0.03f), wood);
            Cube("Pilaster R", frame, new Vector3(0.95f, 1.2f, 0.255f), new Vector3(0.09f, 2.2f, 0.03f), wood);
            for (int i = 0; i < Boards; i++)
            {
                float y = 0.12f + i * 0.428f;
                Cube("Board" + i, frame, new Vector3(0f, y + 0.017f, 0f), new Vector3(1.88f, 0.035f, 0.46f), wood);
                Cube("Lip" + i, frame, new Vector3(0f, y + 0.02f, 0.235f), new Vector3(1.88f, 0.05f, 0.02f), wood);
            }
            Visuals.Combine(frame.gameObject);
            return 2.53f;
        }

        static float OfficeFrame(Transform t)
        {
            var frame = Group(t, "Frame", Vector3.zero);
            var steel = C(ShelfSteel);
            var shadow = C(ShelfSteel * 0.8f);
            foreach (float x in new[] { -0.98f, 0.98f })
            {
                Cube("Side", frame, new Vector3(x, 1.0f, 0f), new Vector3(0.025f, 2.0f, 0.45f), steel);
                foreach (float z in new[] { -0.215f, 0.215f })
                    Cube("Upright", frame, new Vector3(x, 1.0f, z), new Vector3(0.04f, 2.0f, 0.04f), shadow);
            }
            Cube("Back", frame, new Vector3(0f, 1.0f, -0.22f), new Vector3(1.94f, 2.0f, 0.01f), shadow);
            for (int i = 0; i <= Boards; i++)
            {
                float y = i == Boards ? 1.985f : 0.09f + i * 0.375f;
                Cube("Shelf" + i, frame, new Vector3(0f, y, 0f), new Vector3(1.94f, 0.025f, 0.45f), steel);
                Cube("Lip" + i, frame, new Vector3(0f, y - 0.02f, 0.222f), new Vector3(1.94f, 0.04f, 0.008f), steel);
            }
            Cube("Kick", frame, new Vector3(0f, 0.04f, 0.2f), new Vector3(1.94f, 0.08f, 0.02f), shadow);
            Visuals.Combine(frame.gameObject);
            return 2.0f;
        }

        /// <summary>Leather books of uneven sizes, some with gold bands, filling `width` metres.</summary>
        static void LeatherSpines(Transform grp, float width, float gap, System.Random rng)
        {
            float x = -width * 0.5f + 0.004f;
            int n = 0;
            while (true)
            {
                float w = 0.034f + (float)rng.NextDouble() * 0.028f;
                if (x + w > width * 0.5f) break;
                float h = gap * (0.62f + (float)rng.NextDouble() * 0.24f);
                float d = 0.24f + (float)rng.NextDouble() * 0.06f;
                var color = LeatherBooks[rng.Next(LeatherBooks.Length)];
                float cx = x + w * 0.5f, cz = 0.20f - d * 0.5f;
                Cube("Spine", grp, new Vector3(cx, h * 0.5f, cz), new Vector3(w, h, d), C(color));
                if (rng.NextDouble() < 0.55)
                {
                    var gold = C(Gold);
                    Cube("Band", grp, new Vector3(cx, h * 0.82f, cz + d * 0.5f + 0.002f), new Vector3(w * 0.9f, 0.01f, 0.004f), gold);
                    Cube("Band", grp, new Vector3(cx, h * 0.16f, cz + d * 0.5f + 0.002f), new Vector3(w * 0.9f, 0.01f, 0.004f), gold);
                }
                x += w + 0.002f;
                n++;
            }
        }

        /// <summary>Identical binders in a strict repeating colour order, each with a label and a finger hole.</summary>
        static void BinderSpines(Transform grp, float width, float gap)
        {
            const float w = 0.075f, d = 0.28f;
            float h = gap * 0.84f;
            int count = Mathf.FloorToInt(width / (w + 0.006f));
            float start = -(count * (w + 0.006f)) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                float cx = start + i * (w + 0.006f) + w * 0.5f;
                float cz = 0.2f - d * 0.5f;
                Cube("Binder", grp, new Vector3(cx, h * 0.5f, cz), new Vector3(w, h, d), C(Binders[i % Binders.Length]));
                Cube("Label", grp, new Vector3(cx, h * 0.62f, cz + d * 0.5f + 0.002f), new Vector3(w * 0.6f, h * 0.26f, 0.003f), C(Label));
                Cube("Hole", grp, new Vector3(cx, h * 0.2f, cz + d * 0.5f + 0.002f), new Vector3(w * 0.4f, w * 0.4f, 0.003f), C(Binders[i % Binders.Length] * 0.45f));
            }
        }

        // ---------- the book carried and piled ----------

        static GameObject Book(FurnitureStyle s)
        {
            var go = new GameObject("Book");
            var t = go.transform;
            if (s == FurnitureStyle.Babel)
            {
                var leather = C(LeatherBooks[0]);
                Cube("Pages", t, new Vector3(0.005f, 0.03f, 0f), new Vector3(0.205f, 0.048f, 0.29f), C(Parchment));
                Cube("Cover top", t, new Vector3(0f, 0.057f, 0f), new Vector3(0.22f, 0.006f, 0.3f), leather);
                Cube("Cover bottom", t, new Vector3(0f, 0.003f, 0f), new Vector3(0.22f, 0.006f, 0.3f), leather);
                Cube("Spine", t, new Vector3(-0.107f, 0.03f, 0f), new Vector3(0.006f, 0.06f, 0.3f), leather);
                Cube("Band", t, new Vector3(-0.111f, 0.03f, 0.1f), new Vector3(0.003f, 0.05f, 0.012f), C(Gold));
                Cube("Band", t, new Vector3(-0.111f, 0.03f, -0.1f), new Vector3(0.003f, 0.05f, 0.012f), C(Gold));
            }
            else
            {
                var cover = C(Binders[1]);
                Cube("Pages", t, new Vector3(0.005f, 0.03f, 0f), new Vector3(0.2f, 0.044f, 0.28f), C(Label));
                Cube("Cover top", t, new Vector3(0f, 0.057f, 0f), new Vector3(0.22f, 0.006f, 0.3f), cover);
                Cube("Cover bottom", t, new Vector3(0f, 0.003f, 0f), new Vector3(0.22f, 0.006f, 0.3f), cover);
                Cube("Spine", t, new Vector3(-0.107f, 0.03f, 0f), new Vector3(0.006f, 0.06f, 0.3f), cover);
                Cube("Label", t, new Vector3(-0.111f, 0.03f, 0f), new Vector3(0.003f, 0.035f, 0.12f), C(Label));
            }
            Visuals.Combine(go);
            return go;
        }

        // ---------- desks ----------

        static GameObject Desk(FurnitureStyle s, bool player)
        {
            var go = new GameObject(player ? "Desk_Player" : "Desk_Writer");
            var t = go.transform;
            var body = Group(t, "Body", Vector3.zero);
            var props = Group(t, player ? "Paper" : "Typewriter", Vector3.zero);
            var chair = Group(t, "Chair", Vector3.zero);
            if (s == FurnitureStyle.Babel)
            {
                BabelDesk(body);
                if (player) BabelPapers(props, t); else BabelTypewriter(props);
                BabelChair(chair);
            }
            else
            {
                OfficeDesk(body);
                OfficeComputer(props);
                if (player) OfficeClutter(props);
                OfficeChair(chair);
            }
            Visuals.Combine(body.gameObject);
            Visuals.Combine(props.gameObject);
            Visuals.Combine(chair.gameObject);

            var desk = go.AddComponent<Desk>();
            desk.isPlayerDesk = player;
            desk.seat = Point(t, "Seat", new Vector3(0, 0, -0.75f));
            desk.pileAnchor = Point(t, "Pile", new Vector3(0.45f, 0.76f, -0.05f));
            desk.approach = Point(t, "Approach", new Vector3(0.9f, 0, -0.9f));
            Hitbox(go, new Vector3(0f, 0.38f, 0f), new Vector3(1.42f, 0.76f, 0.72f));
            return go;
        }

        static void BabelDesk(Transform b)
        {
            var wood = S(BabelWood, Walnut);
            var dark = C(WalnutDark);
            Cube("Top", b, new Vector3(0f, 0.72f, 0f), new Vector3(1.44f, 0.045f, 0.74f), wood);
            Cube("Inlay", b, new Vector3(0f, 0.744f, 0.02f), new Vector3(1.2f, 0.004f, 0.52f), C(GreenLeather));
            foreach (float x in new[] { -0.64f, 0.64f })
                foreach (float z in new[] { -0.29f, 0.29f })
                    Post("Leg", b, new Vector3(x, 0f, z), 0.07f, 0.7f, wood);
            Cube("Apron front", b, new Vector3(0f, 0.645f, -0.31f), new Vector3(1.24f, 0.11f, 0.025f), wood);
            Cube("Apron back", b, new Vector3(0f, 0.645f, 0.31f), new Vector3(1.24f, 0.11f, 0.025f), wood);
            Cube("Apron L", b, new Vector3(-0.64f, 0.645f, 0f), new Vector3(0.025f, 0.11f, 0.56f), wood);
            Cube("Apron R", b, new Vector3(0.64f, 0.645f, 0f), new Vector3(0.025f, 0.11f, 0.56f), wood);
            foreach (float x in new[] { -0.34f, 0.34f })
            {
                Cube("Drawer", b, new Vector3(x, 0.645f, -0.326f), new Vector3(0.42f, 0.08f, 0.01f), dark);
                Part(PrimitiveType.Sphere, "Knob", b, new Vector3(x, 0.645f, -0.338f), Vector3.one * 0.028f, C(Brass));
            }
            Cube("Stretcher", b, new Vector3(0f, 0.12f, 0f), new Vector3(1.24f, 0.03f, 0.03f), wood);
        }

        static void BabelPapers(Transform p, Transform desk)
        {
            var paper = C(Parchment);
            Cube("Stack", p, new Vector3(-0.15f, 0.76f, 0.05f), new Vector3(0.3f, 0.02f, 0.4f), paper);
            Cube("Sheet", p, new Vector3(0.1f, 0.748f, -0.12f), new Vector3(0.21f, 0.002f, 0.29f), paper, false, new Vector3(0f, 14f, 0f));
            Cube("Sheet", p, new Vector3(-0.42f, 0.748f, -0.15f), new Vector3(0.21f, 0.002f, 0.29f), paper, false, new Vector3(0f, -22f, 0f));
            Post("Inkwell", p, new Vector3(0.2f, 0.745f, 0.22f), 0.06f, 0.05f, C(new Color(0.05f, 0.05f, 0.07f)));
            Cube("Quill", p, new Vector3(0.21f, 0.83f, 0.2f), new Vector3(0.012f, 0.2f, 0.004f), C(new Color(0.95f, 0.93f, 0.88f)), false, new Vector3(18f, 0f, -15f));
            // Brass oil lamp: base, stem, amber chimney, and its warm light.
            var brass = C(Brass);
            Post("Lamp base", p, new Vector3(0.52f, 0.745f, 0.2f), 0.14f, 0.025f, brass);
            Post("Lamp stem", p, new Vector3(0.52f, 0.77f, 0.2f), 0.03f, 0.14f, brass);
            Post("Lamp fount", p, new Vector3(0.52f, 0.9f, 0.2f), 0.11f, 0.06f, brass);
            Post("Lamp chimney", p, new Vector3(0.52f, 0.96f, 0.2f), 0.07f, 0.17f, C(new Color(1f, 0.78f, 0.45f)));
            AddLight(desk, new Vector3(0.52f, 1.05f, 0.2f), new Color(1f, 0.72f, 0.42f), 4f, 1.3f);
        }

        static void BabelTypewriter(Transform p)
        {
            var black = C(new Color(0.07f, 0.07f, 0.08f));
            var chrome = C(new Color(0.62f, 0.62f, 0.60f));
            var keyTop = C(new Color(0.85f, 0.82f, 0.72f));
            Vector3 o = new Vector3(-0.15f, 0.745f, 0.05f);
            Cube("Base", p, o + new Vector3(0f, 0.03f, 0f), new Vector3(0.44f, 0.06f, 0.32f), black);
            Cube("Body", p, o + new Vector3(0f, 0.1f, 0.06f), new Vector3(0.42f, 0.09f, 0.2f), black, false, new Vector3(-12f, 0f, 0f));
            Part(PrimitiveType.Cylinder, "Roller", p, o + new Vector3(0f, 0.16f, 0.13f), new Vector3(0.05f, 0.25f, 0.05f), black, false, new Vector3(0f, 0f, 90f));
            Cube("Carriage", p, o + new Vector3(0f, 0.16f, 0.15f), new Vector3(0.5f, 0.02f, 0.04f), chrome);
            Cube("Sheet", p, o + new Vector3(0f, 0.27f, 0.16f), new Vector3(0.21f, 0.22f, 0.002f), C(Parchment), false, new Vector3(-10f, 0f, 0f));
            for (int row = 0; row < 3; row++)
                for (int k = 0; k < 10; k++)
                    Post("Key", p, o + new Vector3(-0.17f + k * 0.038f + row * 0.01f, 0.06f + row * 0.012f, -0.11f + row * 0.035f), 0.022f, 0.012f, keyTop);
            Cube("Space bar", p, o + new Vector3(0f, 0.065f, -0.145f), new Vector3(0.2f, 0.012f, 0.018f), chrome);
        }

        static void BabelChair(Transform c)
        {
            var wood = S(BabelWood, Walnut);
            const float z = -0.75f;
            Cube("Seat", c, new Vector3(0f, 0.46f, z), new Vector3(0.46f, 0.05f, 0.44f), wood);
            Cube("Cushion", c, new Vector3(0f, 0.492f, z), new Vector3(0.4f, 0.02f, 0.38f), C(GreenLeather));
            foreach (float x in new[] { -0.2f, 0.2f })
            {
                Cube("Leg", c, new Vector3(x, 0.22f, z + 0.19f), new Vector3(0.04f, 0.44f, 0.04f), wood);
                Cube("Back post", c, new Vector3(x, 0.47f, z - 0.2f), new Vector3(0.045f, 0.94f, 0.045f), wood);
            }
            Cube("Top rail", c, new Vector3(0f, 0.9f, z - 0.2f), new Vector3(0.46f, 0.08f, 0.035f), wood);
            for (int i = -1; i <= 1; i++)
                Cube("Slat", c, new Vector3(i * 0.1f, 0.7f, z - 0.2f), new Vector3(0.035f, 0.32f, 0.02f), wood);
        }

        static void OfficeDesk(Transform b)
        {
            var top = C(Laminate);
            var steel = C(SteelGrey);
            Cube("Top", b, new Vector3(0f, 0.725f, 0f), new Vector3(1.42f, 0.03f, 0.72f), top);
            Cube("Edge", b, new Vector3(0f, 0.725f, -0.362f), new Vector3(1.42f, 0.03f, 0.006f), C(SteelGrey * 0.7f));
            Cube("Panel L", b, new Vector3(-0.68f, 0.355f, 0f), new Vector3(0.03f, 0.71f, 0.66f), steel);
            Cube("Modesty", b, new Vector3(0f, 0.45f, 0.32f), new Vector3(1.34f, 0.42f, 0.02f), steel);
            Cube("Pedestal", b, new Vector3(0.47f, 0.355f, 0.02f), new Vector3(0.42f, 0.71f, 0.64f), steel);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.13f + i * 0.2f;
                Cube("Drawer line", b, new Vector3(0.47f, y + 0.1f, -0.302f), new Vector3(0.4f, 0.006f, 0.004f), C(SteelGrey * 0.6f));
                Cube("Handle", b, new Vector3(0.47f, y + 0.05f, -0.31f), new Vector3(0.14f, 0.015f, 0.015f), C(Aluminium));
            }
        }

        static void OfficeComputer(Transform p)
        {
            var beige = C(OfficeBeige);
            Vector3 o = new Vector3(-0.15f, 0.74f, 0.1f);
            Cube("Foot", p, o + new Vector3(0f, 0.01f, 0.02f), new Vector3(0.24f, 0.02f, 0.22f), beige);
            Cube("Neck", p, o + new Vector3(0f, 0.04f, 0.04f), new Vector3(0.1f, 0.05f, 0.1f), beige);
            Cube("Tube", p, o + new Vector3(0f, 0.24f, 0.1f), new Vector3(0.32f, 0.28f, 0.26f), beige);
            Cube("Bezel", p, o + new Vector3(0f, 0.24f, -0.06f), new Vector3(0.4f, 0.34f, 0.08f), beige);
            Cube("Screen", p, o + new Vector3(0f, 0.25f, -0.102f), new Vector3(0.31f, 0.24f, 0.004f), C(Screen));
            Cube("Power light", p, o + new Vector3(0.16f, 0.09f, -0.102f), new Vector3(0.012f, 0.012f, 0.004f), C(new Color(0.3f, 0.9f, 0.4f)));
            Vector3 k = new Vector3(-0.15f, 0.74f, -0.17f);
            Cube("Keyboard", p, k + new Vector3(0f, 0.012f, 0f), new Vector3(0.46f, 0.024f, 0.16f), beige, false, new Vector3(4f, 0f, 0f));
            Cube("Keys", p, k + new Vector3(-0.02f, 0.027f, 0.005f), new Vector3(0.38f, 0.008f, 0.12f), C(OfficeBeige * 0.82f), false, new Vector3(4f, 0f, 0f));
            Cube("Mouse", p, new Vector3(0.18f, 0.755f, -0.17f), new Vector3(0.06f, 0.03f, 0.1f), beige);
        }

        static void OfficeClutter(Transform p)
        {
            Cube("Stack", p, new Vector3(0.35f, 0.75f, 0.12f), new Vector3(0.22f, 0.02f, 0.3f), C(Label));
            Post("Mug", p, new Vector3(0.55f, 0.74f, -0.1f), 0.08f, 0.1f, C(new Color(0.94f, 0.94f, 0.92f)));
            Cube("Phone", p, new Vector3(0.48f, 0.77f, 0.22f), new Vector3(0.2f, 0.06f, 0.18f), C(OfficeBeige * 0.9f), false, new Vector3(-8f, 0f, 0f));
        }

        static void OfficeChair(Transform c)
        {
            var dark = C(ChairFabric);
            var metal = C(SteelGrey * 0.6f);
            const float z = -0.75f;
            for (int i = 0; i < 5; i++)
                Cube("Leg", c, new Vector3(0f, 0.05f, z), new Vector3(0.04f, 0.035f, 0.58f), metal, false, new Vector3(0f, i * 72f, 0f));
            Post("Column", c, new Vector3(0f, 0.05f, z), 0.05f, 0.37f, metal);
            Cube("Seat", c, new Vector3(0f, 0.46f, z), new Vector3(0.48f, 0.08f, 0.46f), dark);
            Cube("Back", c, new Vector3(0f, 0.8f, z - 0.25f), new Vector3(0.44f, 0.5f, 0.06f), dark, false, new Vector3(-8f, 0f, 0f));
            Cube("Back bar", c, new Vector3(0f, 0.55f, z - 0.24f), new Vector3(0.05f, 0.18f, 0.03f), metal);
        }

        // ---------- cubicles ----------

        static GameObject Cubicle(FurnitureStyle s)
        {
            var go = new GameObject("Cubicle");
            var t = go.transform;
            bool babel = s == FurnitureStyle.Babel;
            var panel = babel ? S(BabelWood, Walnut) : S(OfficeFabric, Fabric);
            var trim = babel ? C(WalnutDark) : C(Aluminium);
            // The three partitions keep their colliders: staff walk around them.
            Cube("Partition back", t, new Vector3(0, 0.6f, 1.7f), new Vector3(5f, 1.2f, 0.07f), panel, true);
            Cube("Partition left", t, new Vector3(-2.5f, 0.6f, 0), new Vector3(0.07f, 1.2f, 3.4f), panel, true);
            Cube("Partition right", t, new Vector3(2.5f, 0.6f, 0), new Vector3(0.07f, 1.2f, 3.4f), panel, true);
            var details = Group(t, "Trim", Vector3.zero);
            Cube("Cap back", details, new Vector3(0, 1.215f, 1.7f), new Vector3(5.04f, 0.03f, 0.1f), trim);
            Cube("Cap left", details, new Vector3(-2.5f, 1.215f, 0), new Vector3(0.1f, 0.03f, 3.44f), trim);
            Cube("Cap right", details, new Vector3(2.5f, 1.215f, 0), new Vector3(0.1f, 0.03f, 3.44f), trim);
            foreach (var p in new[] { new Vector3(-2.5f, 0, 1.7f), new Vector3(2.5f, 0, 1.7f), new Vector3(-2.5f, 0, -1.7f), new Vector3(2.5f, 0, -1.7f), new Vector3(0f, 0, 1.7f) })
                Cube("Post", details, p + Vector3.up * 0.61f, new Vector3(0.1f, 1.22f, 0.1f), trim);
            if (babel)
            {
                for (int i = -1; i <= 1; i += 2)
                    Cube("Moulding", details, new Vector3(i * 1.25f, 0.6f, 1.66f), new Vector3(2.2f, 0.9f, 0.01f), C(WalnutDark * 1.3f));
                Cube("Rug", details, new Vector3(0, 0.006f, 0), new Vector3(4.6f, 0.012f, 3.0f), C(RugRed));
                Cube("Rug pattern", details, new Vector3(0, 0.013f, 0), new Vector3(4.1f, 0.004f, 2.5f), C(RugInner));
                Cube("Rug centre", details, new Vector3(0, 0.016f, 0), new Vector3(3.5f, 0.004f, 1.9f), C(RugRed * 1.2f));
            }
            Visuals.Combine(details.gameObject);
            return go;
        }

        // ---------- ceiling lamps ----------

        static GameObject Lamp(FurnitureStyle s)
        {
            var go = new GameObject("Lamp");
            var t = go.transform;
            var shape = Group(t, "Fixture", Vector3.zero);
            if (s == FurnitureStyle.Babel)
            {
                var brass = C(Brass);
                Post("Chain", shape, new Vector3(0f, 0.25f, 0f), 0.02f, 1.0f, C(WalnutDark));
                Part(PrimitiveType.Cylinder, "Shade", shape, new Vector3(0f, 0.22f, 0f), new Vector3(0.7f, 0.03f, 0.7f), brass);
                Part(PrimitiveType.Cylinder, "Crown", shape, new Vector3(0f, 0.27f, 0f), new Vector3(0.2f, 0.04f, 0.2f), brass);
                Part(PrimitiveType.Sphere, "Globe", shape, new Vector3(0f, 0.1f, 0f), Vector3.one * 0.26f, C(new Color(1f, 0.86f, 0.6f)));
            }
            else
            {
                Cube("Wire", shape, new Vector3(-0.5f, 0.6f, 0f), new Vector3(0.006f, 1.2f, 0.006f), C(SteelGrey));
                Cube("Wire", shape, new Vector3(0.5f, 0.6f, 0f), new Vector3(0.006f, 1.2f, 0.006f), C(SteelGrey));
                Cube("Housing", shape, new Vector3(0f, 0f, 0f), new Vector3(1.24f, 0.06f, 0.32f), C(new Color(0.9f, 0.9f, 0.88f)));
                Cube("Diffuser", shape, new Vector3(0f, -0.032f, 0f), new Vector3(1.18f, 0.006f, 0.26f), C(new Color(0.97f, 0.99f, 1f)));
            }
            Visuals.Combine(shape.gameObject);
            AddLight(t, Vector3.down * 0.15f, LightColor(s), 13f, s == FurnitureStyle.Babel ? 1.2f : 1.05f);
            return go;
        }
    }
}
