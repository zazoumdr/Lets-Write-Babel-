using System;
using System.Collections.Generic;
using UnityEngine;

namespace Babel
{
    public enum HudMenu { None, Hiring, Upgrades, Pause }

    /// <summary>
    /// A temporary interface drawn with Unity's IMGUI, so the loop is playable with no UI setup:
    /// stats, the crosshair prompt, messages, and the hiring, upgrade and pause menus.
    /// Replace it with a real UI (UI Toolkit or uGUI) when the design is ready.
    /// Put it on the same object as the Game Manager.
    /// </summary>
    public class DebugHud : MonoBehaviour
    {
        public static DebugHud Instance { get; private set; }

        [Tooltip("Affiche le panneau de statistiques en haut à gauche.")]
        public bool showStats = true;
        [Tooltip("Affiche la ligne des touches en bas de l'écran.")]
        public bool showControls = true;
        [Tooltip("Taille de l'interface : 1 = taille normale en 1080p.")]
        [Range(0.5f, 2f)] public float uiScale = 1f;
        [Tooltip("Secondes pendant lesquelles un message reste affiché.")]
        [Min(1)] public float messageSeconds = 6f;

        public HudMenu Menu { get; private set; }

        class Msg { public string text; public float time; }
        readonly List<Msg> messages = new List<Msg>();
        GUIStyle panel, label, small, title, prompt, button, message;
        bool eraseArmed;
        Vector2 scroll;

        void Awake() { Instance = this; }

        void OnEnable() { TrySubscribe(); Narrator.Spoke += Narrate; }

        // The narrator's lines, one at a time, each staying long enough to be read.
        readonly Queue<string> narration = new Queue<string>();
        string narrating;
        float narratingUntil, narratingSince;
        GUIStyle narratorStyle;

        void Narrate(string line) { narration.Enqueue(line); }

        void DrawNarrator(float w, float h)
        {
            float now = Time.unscaledTime;
            if ((narrating == null || now > narratingUntil) && narration.Count > 0)
            {
                narrating = narration.Dequeue();
                narratingSince = now;
                narratingUntil = now + 3f + narrating.Length * 0.06f;
            }
            if (narrating == null || now > narratingUntil) return;
            if (narratorStyle == null)
            {
                narratorStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, wordWrap = true, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Italic };
                narratorStyle.normal.textColor = new Color(0.97f, 0.93f, 0.82f);
            }
            float a = Mathf.Clamp01((now - narratingSince) * 2f) * Mathf.Clamp01((narratingUntil - now) * 1.5f);
            var c = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f * a);
            GUI.DrawTexture(new Rect(w * 0.15f, h * 0.18f, w * 0.7f, 150f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(w * 0.15f + 30f, h * 0.18f, w * 0.7f - 60f, 150f), narrating, narratorStyle);
            GUI.color = c;
        }

        void Start() { TrySubscribe(); }

        bool subscribed;
        void TrySubscribe()
        {
            if (subscribed || GameManager.Instance == null) return;
            GameManager.Instance.Message += Push;
            subscribed = true;
        }

        void OnDisable()
        {
            Narrator.Spoke -= Narrate;
            if (subscribed && GameManager.Instance != null) GameManager.Instance.Message -= Push;
            subscribed = false;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Push(string text)
        {
            messages.Add(new Msg { text = text, time = Time.unscaledTime });
            if (messages.Count > 5) messages.RemoveAt(0);
        }

        public void Open(HudMenu m)
        {
            Menu = m;
            eraseArmed = false;
            scroll = Vector2.zero;
            InputShim.UIOpen = m != HudMenu.None;
            FirstPersonController.SetCursorLocked(m == HudMenu.None);
        }

        public void Close() { Open(HudMenu.None); }

        void Update()
        {
            if (!InputShim.EscapePressed()) return;
            var p = PlayerInteractor.Instance;
            if (Menu != HudMenu.None) Close();
            else if (p != null && p.IsSeated) p.StandUp();
            else Open(HudMenu.Pause);
        }

        // ---------- drawing ----------

        const float RefHeight = 1080f;

        void Styles()
        {
            if (panel != null) return;
            var bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(0.08f, 0.06f, 0.07f, 0.82f));
            bg.Apply();
            panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(18, 18, 14, 14) };
            panel.normal.background = bg;
            label = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true };
            label.normal.textColor = new Color(0.95f, 0.91f, 0.82f);
            small = new GUIStyle(label) { fontSize = 17 };
            small.normal.textColor = new Color(0.78f, 0.72f, 0.64f);
            title = new GUIStyle(label) { fontSize = 30, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(0.96f, 0.73f, 0.26f);
            prompt = new GUIStyle(label) { fontSize = 24, alignment = TextAnchor.MiddleCenter };
            message = new GUIStyle(label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            button = new GUIStyle(GUI.skin.button) { fontSize = 20, padding = new RectOffset(14, 14, 8, 8) };
        }

        void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            Styles();
            float scale = Screen.height / RefHeight * uiScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale, h = Screen.height / scale;

            if (showStats) DrawStats(gm);
            var seated = PlayerInteractor.Instance;
            if (seated != null && seated.IsSeated && Menu == HudMenu.None) DrawTypingSheet(gm, seated, w, h);
            else DrawPrompt(w, h);
            DrawMessages(w, h);
            DrawNarrator(w, h);
            if (showControls) GUI.Label(new Rect(24, h - 44, w - 48, 30), "WASD/ZQSD move  ·  Shift run  ·  E use (sit at your desk, then type to write)  ·  Esc menu", small);

            if (Menu == HudMenu.Hiring) DrawWindow(w, h, "Hiring room", DrawHiring);
            else if (Menu == HudMenu.Upgrades) DrawWindow(w, h, "Upgrade room", DrawUpgrades);
            else if (Menu == HudMenu.Pause) DrawWindow(w, h, "Paused", DrawPause);
        }

        void DrawStats(GameManager gm)
        {
            GUILayout.BeginArea(new Rect(20, 20, 470, 330), panel);
            GUILayout.Label(Fmt(gm.State.coins) + " coins", title);
            GUILayout.Label("A shelved book is worth " + Fmt(gm.BookValue), small);
            GUILayout.Space(6);
            var here = PlayerInteractor.Instance != null ? gm.RoomAt(PlayerInteractor.Instance.transform.position) : null;
            if (here == null && gm.Rooms.Count > 0) here = gm.Rooms[0];
            if (here != null) GUILayout.Label(here.displayName + ": " + gm.RoomBooks(here) + " / " + gm.RoomCapacity(here) + " books" + (gm.IsRoomComplete(here.roomId) ? "  ·  full" : ""), label);
            else GUILayout.Label("Shelves: " + gm.BooksOnShelves + " / " + gm.ShelfCapacity + " books", label);
            string writers = "Writers: " + gm.Writers.Count + " / " + gm.WriterDeskCount + " desks  ·  " + Fmt(gm.LettersPerSecond) + " letters/s";
            GUILayout.Label(writers, label);
            if (gm.BlockedWriters > 0) GUILayout.Label(gm.BlockedWriters + " waiting: their desks are full", small);
            GUILayout.Label("Bookkeepers: " + gm.Bookkeepers.Count + "  ·  carry " + gm.BookkeeperCarry, label);
            var p = PlayerInteractor.Instance;
            if (p != null) GUILayout.Label("You carry " + p.Carrying + " / " + p.Capacity + " books", label);
            if (gm.HasItem("ladder")) GUILayout.Label("You own a portable ladder.", small);
            GUILayout.EndArea();
        }

        void DrawPrompt(float w, float h)
        {
            if (Menu != HudMenu.None) return;
            GUI.Label(new Rect(w / 2 - 4, h / 2 - 14, 8, 24), "+", prompt);
            var p = PlayerInteractor.Instance;
            if (p != null && !string.IsNullOrEmpty(p.FocusPrompt))
                GUI.Label(new Rect(w / 2 - 500, h / 2 + 30, 1000, 40), p.FocusPrompt, prompt);
        }

        GUIStyle sheetStyle, sheetText;

        void DrawTypingSheet(GameManager gm, PlayerInteractor p, float w, float h)
        {
            if (sheetStyle == null)
            {
                var bg = new Texture2D(1, 1);
                bg.SetPixel(0, 0, new Color(0.93f, 0.88f, 0.76f, 0.96f));
                bg.Apply();
                sheetStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(24, 24, 16, 16) };
                sheetStyle.normal.background = bg;
                sheetText = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = false };
                sheetText.normal.textColor = new Color(0.17f, 0.12f, 0.08f);
            }
            var desk = p.SeatedAt;
            float sw = 1060f, sh = 70f + p.linesShown * 30f + 40f;
            GUILayout.BeginArea(new Rect((w - sw) / 2f, h - sh - 70f, sw, sh), sheetStyle);
            GUILayout.Label("Volume in progress  ·  " + Mathf.FloorToInt(desk.Progress) + " / " + desk.BookLength + " letters"
                + (desk.Pile > 0 ? "  ·  " + desk.Pile + " finished on the desk" : "")
                + (gm.LettersPerKeystroke > 1.001f ? "  ·  each key writes " + Fmt(gm.LettersPerKeystroke) + " letters" : ""), sheetText);
            GUILayout.Space(6);
            var lines = p.TypedLines;
            int start = Mathf.Max(0, lines.Count - p.linesShown);
            for (int i = start; i < lines.Count; i++)
                GUILayout.Label(lines[i] + (i == lines.Count - 1 ? "▍" : ""), sheetText);
            GUILayout.FlexibleSpace();
            GUILayout.Label(desk.IsFull ? "The desk is full: press Esc, then E to take the books to a shelf." : "Type anything. Esc to stand up.", sheetText);
            GUILayout.EndArea();
        }

        void DrawMessages(float w, float h)
        {
            float y = h - 110;
            for (int i = messages.Count - 1; i >= 0; i--)
            {
                float age = Time.unscaledTime - messages[i].time;
                if (age > messageSeconds) continue;
                var c = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(messageSeconds - age));
                GUI.Label(new Rect(w / 2 - 600, y, 1200, 34), messages[i].text, message);
                GUI.color = c;
                y -= 36;
            }
        }

        void DrawWindow(float w, float h, string heading, Action<GameManager> body)
        {
            float ww = 760, wh = 640;
            GUILayout.BeginArea(new Rect((w - ww) / 2, (h - wh) / 2, ww, wh), panel);
            GUILayout.BeginHorizontal();
            GUILayout.Label(heading, title);
            GUILayout.FlexibleSpace();
            GUILayout.Label(Fmt(GameManager.Instance.State.coins) + " coins", label);
            GUILayout.EndHorizontal();
            GUILayout.Space(8);
            scroll = GUILayout.BeginScrollView(scroll);
            body(GameManager.Instance);
            GUILayout.EndScrollView();
            GUILayout.Space(8);
            if (GUILayout.Button("Close (Esc)", button)) Close();
            GUILayout.EndArea();
        }

        void Row(string name, string detail, string buttonText, bool enabled, Action onClick)
        {
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            GUILayout.Label(name, label);
            GUILayout.Label(detail, small);
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
            bool was = GUI.enabled;
            GUI.enabled = enabled;
            if (GUILayout.Button(buttonText, button, GUILayout.Width(230), GUILayout.Height(52))) onClick();
            GUI.enabled = was;
            GUILayout.EndHorizontal();
            GUILayout.Space(10);
        }

        void DrawHiring(GameManager gm)
        {
            int free = gm.FreeWriterDesks;
            Row("Monkey writer",
                "Sits at a free desk and types " + Fmt(gm.WriterLettersPerSecond) + " letters a second. Free desks: " + free,
                free > 0 ? "Hire · " + Fmt(gm.WriterCost) : "No free desk",
                free > 0 && gm.State.coins >= gm.WriterCost,
                () => gm.TryHireWriter());
            int max = gm.Config.maxBookkeepers;
            bool room = gm.State.bookkeepers < max;
            Row("Bookkeeper",
                "Carries finished books from the desks to the shelves. " + gm.State.bookkeepers + " / " + max + " hired",
                room ? "Hire · " + Fmt(gm.BookkeeperCost) : "Floor is full",
                room && gm.State.coins >= gm.BookkeeperCost,
                () => gm.TryHireBookkeeper());
        }

        void DrawUpgrades(GameManager gm)
        {
            var seen = new HashSet<UpgradeId>();
            foreach (var def in gm.Config.upgrades)
            {
                if (def == null || !seen.Add(def.effect)) continue;
                int lv = gm.Level(def.effect);
                bool maxed = lv >= def.maxLevel;
                double cost = def.CostAt(lv);
                UpgradeId id = def.effect;
                Row(def.displayName + "  ·  level " + lv + " / " + def.maxLevel,
                    def.description,
                    maxed ? "Maxed" : "Buy · " + Fmt(cost),
                    !maxed && gm.State.coins >= cost,
                    () => gm.TryBuyUpgrade(id));
            }
        }

        void DrawPause(GameManager gm)
        {
            GUILayout.Label("Books written: " + gm.State.booksWritten + "  ·  shelved: " + gm.State.booksShelved, label);
            GUILayout.Label("Time played: " + Mathf.FloorToInt(gm.State.playSeconds / 60f) + " min", label);
            GUILayout.Space(16);
            if (GUILayout.Button("Resume", button, GUILayout.Height(52))) Close();
            if (GUILayout.Button("Save now", button, GUILayout.Height(52))) { gm.Save(); gm.Say("Saved."); }
            GUILayout.Space(16);
            if (GUILayout.Button(eraseArmed ? "Press again to erase everything" : "Erase save and start over", button, GUILayout.Height(52)))
            {
                if (eraseArmed) { gm.EraseSaveAndRestart(); Close(); }
                else eraseArmed = true;
            }
        }

        static readonly string[] Suffix = { "", "K", "M", "B", "T", "Qa", "Qi" };

        public static string Fmt(double x)
        {
            if (double.IsInfinity(x) || double.IsNaN(x)) return "∞";
            if (x < 1000) return x < 10 && x % 1 != 0 ? x.ToString("0.0") : Math.Floor(x).ToString("0");
            int e = Mathf.Min(Suffix.Length - 1, (int)(Math.Log10(x) / 3));
            return (x / Math.Pow(10, 3 * e)).ToString(x / Math.Pow(10, 3 * e) < 100 ? "0.00" : "0") + Suffix[e];
        }
    }
}
