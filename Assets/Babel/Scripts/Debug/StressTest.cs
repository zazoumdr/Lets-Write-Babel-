using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Babel
{
    /// <summary>
    /// Load test for a very large library: a grid of Borges hexagons (bookcases on all six walls,
    /// a doorway in each wall, a lamp, optional walking staff), rebuilt from buttons on screen.
    /// Compare the two ways of building them:
    ///   Detailed  = every bookcase is its own object, like the current floor (about 36 objects each);
    ///   Optimised = a whole hexagon is one merged mesh, repeated (one object per hexagon).
    /// Streaming keeps only the hexagons near the camera switched on.
    /// The camera tours the grid by itself so two runs are comparable; "Caméra libre" lets you walk (Esc frees the mouse).
    /// Made by the menu Babel > Test de charge.
    /// </summary>
    public class StressTest : MonoBehaviour
    {
        public enum BuildMode { Detailed, Optimised }

        [Header("Grille")]
        [Tooltip("Anneaux d'hexagones autour du centre. 2 = 19 hexagones, 5 = 91, 10 = 331, 18 = 1 027, 29 = 2 611.")]
        [Range(0, 40)] public int rings = 5;
        [Tooltip("Détaillé : chaque bibliothèque est un objet à part (comme l'étage actuel). Optimisé : un hexagone entier = un seul objet.")]
        public BuildMode mode = BuildMode.Optimised;
        public FurnitureStyle style = FurnitureStyle.Babel;
        [Tooltip("Bibliothèques par mur (0 à 2). Chaque hexagone a 6 murs.")]
        [Range(0, 2)] public int bookcasesPerWall = 2;

        [Header("Coût en plus")]
        [Tooltip("Une lampe (lumière ponctuelle, sans ombre) par hexagone.")]
        public bool lights = true;
        [Tooltip("Personnages qui marchent en rond dans chaque hexagone.")]
        [Range(0, 6)] public int walkersPerHex = 2;
        [Tooltip("N'allume que les hexagones à moins de Stream Radius de la caméra.")]
        public bool streaming = true;
        [Tooltip("Distance de chargement, en mètres.")]
        [Min(10f)] public float streamRadius = 45f;
        [Tooltip("Décoché : le nombre d'images par seconde n'est pas limité à celui de l'écran (mesure plus juste).")]
        public bool vSync = false;

        [Header("Textures")]
        [Tooltip("Matériaux texturés par surface (rempli par le menu Babel > Test de charge si les styles ont été créés). Vide = couleurs unies.")]
        public List<SurfaceEntry> surfaces = new List<SurfaceEntry>();

        [System.Serializable]
        public class SurfaceEntry { public string key; public Material material; }

        [Header("Caméra")]
        [Tooltip("La caméra traverse la grille toute seule, toujours sur le même trajet.")]
        public bool autoTour = true;
        [Min(0.5f)] public float tourSpeed = 2.5f;

        const float Side = 6.2f, WallHeight = 3.2f, WallThick = 0.25f, Door = 1.2f;
        static readonly float Apothem = Side * Mathf.Sqrt(3f) / 2f;

        class Hex { public GameObject root; public Vector3 center; public int renderers; public Light light; }
        class Walker { public Transform t; public Vector3 center; public float angle, radius, speed; }

        readonly List<Hex> hexes = new List<Hex>();
        readonly List<Walker> walkers = new List<Walker>();
        Transform world;
        GameObject hexTemplate, bookcaseTemplate, lampTemplate;
        Camera cam;
        bool building;
        string status = "";
        float buildSeconds;
        float streamTimer, tourT;
        float yaw, pitch;
        bool cursorFree = true;

        // frame timing
        readonly Queue<float> frameTimes = new Queue<float>();
        float frameSum;

        void Start()
        {
            Visuals.SurfaceFactory = key =>
            {
                foreach (var e in surfaces) if (e != null && e.key == key) return e.material;
                return null;
            };
            cam = Camera.main;
            if (cam == null)
            {
                var c = new GameObject("Camera");
                cam = c.AddComponent<Camera>();
                c.tag = "MainCamera";
            }
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = FurnitureStyles.Ambient(style);
            Rebuild();
        }

        public void Rebuild()
        {
            if (!building) StartCoroutine(BuildRoutine());
        }

        IEnumerator BuildRoutine()
        {
            building = true;
            status = "Construction...";
            yield return null;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            if (world != null) Destroy(world.gameObject);
            hexes.Clear();
            walkers.Clear();
            DestroyTemplates();
            yield return null;

            if (mode == BuildMode.Detailed && rings > 10)
            {
                rings = 10;
                status = "Détaillé est limité à 10 anneaux (331 hexagones) : au-delà, Unity met des minutes à construire.";
            }
            world = new GameObject("Library").transform;

            // Templates first. Merged meshes drop their pieces at the end of the frame, so wait one frame before copying them.
            bookcaseTemplate = FurnitureStyles.BookcaseModel(style);
            lampTemplate = FurnitureStyles.LampModel(style);
            yield return null;
            if (mode == BuildMode.Optimised) { hexTemplate = BuildMergedHex(); yield return null; }
            foreach (var t in new[] { bookcaseTemplate, lampTemplate, hexTemplate }) if (t != null) t.SetActive(false);
            EnableInstancing(bookcaseTemplate);
            EnableInstancing(hexTemplate);

            int made = 0;
            foreach (var axial in Grid(rings))
            {
                var hex = new Hex { center = AxialToWorld(axial.x, axial.y) };
                hex.root = new GameObject("Hex " + axial.x + "," + axial.y);
                hex.root.transform.SetParent(world, false);
                hex.root.transform.position = hex.center;
                if (mode == BuildMode.Optimised)
                {
                    var copy = Instantiate(hexTemplate, hex.root.transform);
                    copy.transform.localPosition = Vector3.zero;
                    copy.SetActive(true);
                }
                else BuildDetailedHex(hex.root.transform);
                if (lights)
                {
                    var lamp = Instantiate(lampTemplate, hex.root.transform);
                    lamp.transform.localPosition = new Vector3(0f, WallHeight - 0.35f, 0f);
                    lamp.SetActive(true);
                    hex.light = lamp.GetComponentInChildren<Light>();
                    hex.light.range = 9f;
                    hex.light.shadows = LightShadows.None;
                    if (mode == BuildMode.Optimised) Destroy(lamp.transform.Find("Fixture").gameObject); // the fixture is in the merged mesh
                }
                for (int w = 0; w < walkersPerHex; w++) AddWalker(hex, w);
                hex.renderers = hex.root.GetComponentsInChildren<Renderer>(true).Length;
                hexes.Add(hex);
                if (++made % 25 == 0) { status = "Construction... " + made + " hexagones"; yield return null; }
            }
            buildSeconds = (float)watch.Elapsed.TotalSeconds;
            if (!status.StartsWith("Détaillé")) status = "";
            tourT = 0f;
            building = false;
            ApplyStreaming(true);
        }

        void OnDestroy() { Visuals.SurfaceFactory = null; }

        void DestroyTemplates()
        {
            foreach (var t in new[] { bookcaseTemplate, lampTemplate, hexTemplate }) if (t != null) Destroy(t);
            bookcaseTemplate = lampTemplate = hexTemplate = null;
        }

        static void EnableInstancing(GameObject go)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials) if (m != null) m.enableInstancing = true;
        }

        // ---------- one hexagon ----------

        /// <summary>Walls with a doorway, floor, ceiling, bookcases, under `parent` (centre at local zero).</summary>
        void BuildShell(Transform parent, bool withBookcases)
        {
            var wall = Visuals.Surface(FurnitureStyles.WallSurface(style), style == FurnitureStyle.Babel ? new Color(0.6f, 0.47f, 0.28f) : new Color(0.8f, 0.78f, 0.72f));
            var floor = Visuals.Surface(FurnitureStyles.FloorSurface(style), style == FurnitureStyle.Babel ? new Color(0.27f, 0.17f, 0.11f) : new Color(0.35f, 0.38f, 0.42f));
            var ceiling = Visuals.Surface(FurnitureStyles.CeilingSurface(style), style == FurnitureStyle.Babel ? new Color(0.22f, 0.18f, 0.16f) : new Color(0.9f, 0.9f, 0.88f));
            Hexagon(parent, "Floor", -0.05f, 0.1f, floor);
            Hexagon(parent, "Ceiling", WallHeight + 0.05f, 0.1f, ceiling);
            for (int k = 0; k < 6; k++)
            {
                float a = (30f + 60f * k) * Mathf.Deg2Rad;
                var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var along = new Vector3(-outward.z, 0f, outward.x);
                var rot = Quaternion.LookRotation(-outward); // faces the centre
                // Neighbours share walls: build three of the six, so no wall is doubled.
                if (k < 3)
                {
                    float seg = (Side - Door) * 0.5f;
                    foreach (int sgn in new[] { -1, 1 })
                    {
                        var p = outward * Apothem + along * sgn * (Door * 0.5f + seg * 0.5f) + Vector3.up * WallHeight * 0.5f;
                        Block(parent, "Wall", p, rot, new Vector3(seg, WallHeight, WallThick), wall);
                    }
                    Block(parent, "Lintel", outward * Apothem + Vector3.up * (WallHeight - 0.4f), rot, new Vector3(Door, 0.8f, WallThick), wall);
                }
                if (!withBookcases) continue;
                for (int b = 0; b < bookcasesPerWall; b++)
                {
                    float offset = bookcasesPerWall == 1 ? Door * 0.5f + 1.02f : (b == 0 ? -1 : 1) * (Door * 0.5f + 1.02f);
                    var bc = Instantiate(bookcaseTemplate, parent);
                    bc.transform.localPosition = outward * (Apothem - WallThick * 0.5f - 0.27f) + along * offset;
                    bc.transform.localRotation = rot;
                    bc.SetActive(true);
                }
            }
        }

        void BuildDetailedHex(Transform parent) { BuildShell(parent, true); }

        GameObject BuildMergedHex()
        {
            var root = new GameObject("Hex template");
            BuildShell(root.transform, true);
            var lamp = Instantiate(lampTemplate, root.transform);
            lamp.transform.localPosition = new Vector3(0f, WallHeight - 0.35f, 0f);
            lamp.SetActive(true);
            foreach (var l in lamp.GetComponentsInChildren<Light>(true)) Destroy(l.gameObject);
            Visuals.Combine(root);
            return root;
        }

        static void Block(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            Destroy(go.GetComponent<Collider>());
        }

        /// <summary>A flat hexagonal slab made of three overlapping boxes.</summary>
        static void Hexagon(Transform parent, string name, float y, float thickness, Material m)
        {
            for (int i = 0; i < 3; i++)
                Block(parent, name, new Vector3(0f, y, 0f), Quaternion.Euler(0f, 60f * i, 0f), new Vector3(Side, thickness, Apothem * 2f), m);
        }

        void AddWalker(Hex hex, int i)
        {
            var body = style == FurnitureStyle.Babel ? new Color(0.25f, 0.2f, 0.3f) : new Color(0.3f, 0.32f, 0.36f);
            var fig = Visuals.Figure("Walker", body, new Color(0.85f, 0.7f, 0.55f), 1.7f);
            fig.transform.SetParent(hex.root.transform, false);
            walkers.Add(new Walker { t = fig.transform, center = hex.center, angle = i * 2.1f, radius = 1.2f + 0.35f * i, speed = 0.5f + 0.15f * i });
        }

        // ---------- grid ----------

        static IEnumerable<Vector2Int> Grid(int n)
        {
            for (int q = -n; q <= n; q++)
                for (int r = Mathf.Max(-n, -q - n); r <= Mathf.Min(n, -q + n); r++)
                    yield return new Vector2Int(q, r);
        }

        /// <summary>Pointy sides: neighbours sit across each wall, at 30° + 60° k.</summary>
        static Vector3 AxialToWorld(int q, int r)
        {
            float d = Apothem * 2f;
            var e1 = new Vector3(Mathf.Cos(30f * Mathf.Deg2Rad), 0f, Mathf.Sin(30f * Mathf.Deg2Rad)) * d;
            var e2 = new Vector3(Mathf.Cos(90f * Mathf.Deg2Rad), 0f, Mathf.Sin(90f * Mathf.Deg2Rad)) * d;
            return e1 * q + e2 * r;
        }

        // ---------- every frame ----------

        void Update()
        {
            QualitySettings.vSyncCount = vSync ? 1 : 0;
            Application.targetFrameRate = vSync ? -1 : 1000;
            float dt = Time.unscaledDeltaTime;
            frameTimes.Enqueue(dt);
            frameSum += dt;
            while (frameSum > 2f && frameTimes.Count > 1) frameSum -= frameTimes.Dequeue();
            if (building) return;

            MoveCamera(dt);
            foreach (var w in walkers)
            {
                if (!w.t.gameObject.activeInHierarchy) continue;
                w.angle += w.speed / w.radius * dt;
                w.t.position = w.center + new Vector3(Mathf.Cos(w.angle), 0f, Mathf.Sin(w.angle)) * w.radius;
                w.t.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(w.angle), 0f, Mathf.Cos(w.angle)));
            }
            streamTimer -= dt;
            if (streamTimer <= 0f) { streamTimer = 0.25f; ApplyStreaming(false); }
        }

        void MoveCamera(float dt)
        {
            if (InputShim.EscapePressed()) { cursorFree = !cursorFree; }
            if (autoTour)
            {
                // Out from the centre along the doorways at 30°, then back, looking left and right at the shelves.
                float length = Mathf.Max(1, rings) * Apothem * 2f;
                tourT += dt * tourSpeed;
                float s = Mathf.PingPong(tourT, length);
                bool back = Mathf.Repeat(tourT, length * 2f) > length;
                var dir = new Vector3(Mathf.Cos(30f * Mathf.Deg2Rad), 0f, Mathf.Sin(30f * Mathf.Deg2Rad));
                cam.transform.position = dir * s + Vector3.up * 1.6f;
                float look = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + (back ? 180f : 0f) + Mathf.Sin(tourT * 0.35f) * 55f;
                cam.transform.rotation = Quaternion.Euler(4f, look, 0f);
                yaw = look; pitch = 4f;
                cursorFree = true;
            }
            else if (!cursorFree)
            {
                var lk = InputShim.Look();
                yaw += lk.x * 2f;
                pitch = Mathf.Clamp(pitch - lk.y * 2f, -80f, 80f);
                cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
                var mv = InputShim.Move();
                float speed = InputShim.Sprint() ? 9f : 4f;
                var fwd = Quaternion.Euler(0f, yaw, 0f);
                cam.transform.position += fwd * new Vector3(mv.x, 0f, mv.y) * speed * dt;
            }
            Cursor.lockState = cursorFree ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = cursorFree;
        }

        void ApplyStreaming(bool force)
        {
            var p = cam.transform.position;
            float r2 = streamRadius * streamRadius;
            foreach (var h in hexes)
            {
                bool on = !streaming || (h.center - p).sqrMagnitude <= r2;
                if (force || h.root.activeSelf != on) h.root.SetActive(on);
            }
        }

        // ---------- on screen ----------

        void OnGUI()
        {
            float avg = frameTimes.Count > 0 ? frameSum / frameTimes.Count : 0f;
            float worst = 0f;
            foreach (var f in frameTimes) worst = Mathf.Max(worst, f);
            int active = 0, renderers = 0, lit = 0;
            foreach (var h in hexes)
                if (h.root.activeSelf) { active++; renderers += h.renderers; if (h.light != null) lit++; }
            int bookcases = hexes.Count * 6 * bookcasesPerWall;

            GUILayout.BeginArea(new Rect(10, 10, 430, 640), GUI.skin.box);
            GUILayout.Label("<b>Test de charge</b>   " + (avg > 0 ? Mathf.RoundToInt(1f / avg) : 0) + " FPS   ·   moyenne " + (avg * 1000f).ToString("0.0") + " ms   ·   pire " + (worst * 1000f).ToString("0") + " ms (2 s)",
                new GUIStyle(GUI.skin.label) { richText = true, fontSize = 15 });
            GUILayout.Label(hexes.Count + " hexagones (" + active + " allumés)  ·  " + bookcases.ToString("N0") + " bibliothèques  ·  " + (bookcases * 32).ToString("N0") + " livres");
            GUILayout.Label(renderers.ToString("N0") + " objets dessinables allumés  ·  " + lit + " lampes allumées  ·  construit en " + buildSeconds.ToString("0.0") + " s");
            if (status != "") GUILayout.Label(status);
            if (building) { GUILayout.EndArea(); return; }

            GUILayout.Space(6);
            GUILayout.Label("Taille");
            GUILayout.BeginHorizontal();
            foreach (var n in new[] { 2, 5, 10, 18, 29 })
                if (GUILayout.Toggle(rings == n, (1 + 3 * n * (n + 1)).ToString(), GUI.skin.button) && rings != n) { rings = n; Rebuild(); }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(mode == BuildMode.Detailed, "Détaillé", GUI.skin.button) && mode != BuildMode.Detailed) { mode = BuildMode.Detailed; Rebuild(); }
            if (GUILayout.Toggle(mode == BuildMode.Optimised, "Optimisé", GUI.skin.button) && mode != BuildMode.Optimised) { mode = BuildMode.Optimised; Rebuild(); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(style == FurnitureStyle.Babel, "Style Babel", GUI.skin.button) && style != FurnitureStyle.Babel) { style = FurnitureStyle.Babel; RenderSettings.ambientLight = FurnitureStyles.Ambient(style); Rebuild(); }
            if (GUILayout.Toggle(style == FurnitureStyle.Office, "Style Bureau", GUI.skin.button) && style != FurnitureStyle.Office) { style = FurnitureStyle.Office; RenderSettings.ambientLight = FurnitureStyles.Ambient(style); Rebuild(); }
            GUILayout.EndHorizontal();

            bool l = GUILayout.Toggle(lights, " Une lampe par hexagone");
            if (l != lights) { lights = l; Rebuild(); }
            GUILayout.BeginHorizontal();
            GUILayout.Label("Personnages par hexagone : " + walkersPerHex, GUILayout.Width(220));
            if (GUILayout.Button("−") && walkersPerHex > 0) { walkersPerHex--; Rebuild(); }
            if (GUILayout.Button("+") && walkersPerHex < 6) { walkersPerHex++; Rebuild(); }
            GUILayout.EndHorizontal();
            bool st = GUILayout.Toggle(streaming, " Chargement autour de la caméra (" + Mathf.RoundToInt(streamRadius) + " m)");
            if (st != streaming) { streaming = st; ApplyStreaming(true); }
            if (streaming)
            {
                float sr = GUILayout.HorizontalSlider(streamRadius, 15f, 150f);
                if (Mathf.Abs(sr - streamRadius) > 0.5f) { streamRadius = sr; ApplyStreaming(true); }
            }
            vSync = GUILayout.Toggle(vSync, " Synchro écran (limite les FPS à l'écran)");
            bool tour = GUILayout.Toggle(autoTour, " Visite automatique (décoche pour marcher : ZQSD, souris, Échap = souris libre)");
            if (tour != autoTour) { autoTour = tour; cursorFree = autoTour; }
            GUILayout.EndArea();
        }
    }
}
