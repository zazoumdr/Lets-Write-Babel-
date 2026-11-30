using UnityEngine;

namespace Babel
{
    /// <summary>
    /// One bookcase (Borges: 32 books to a shelf). Books put here earn coins, and filling it pays a bonus.
    /// When every bookcase on the floor is full, the floor is complete.
    /// Adding this component creates its Approach point as a child.
    /// </summary>
    public class ShelfBay : MonoBehaviour, IInteractable
    {
        [Header("Capacité")]
        [Tooltip("Livres que cette bibliothèque contient. 0 = la valeur du Game Config (Books Per Bay).")]
        [Min(0)] public int capacityOverride;
        [Tooltip("Numéro dans la sauvegarde. Chaque bibliothèque doit avoir le sien (clic droit sur le Game Manager > Renuméroter).")]
        public int saveIndex;

        [Header("Points")]
        [Tooltip("Où le bibliothécaire se tient pour ranger les livres (repère jaune), environ 1 m devant le meuble.")]
        public Transform approach;

        [Header("Remplissage visible")]
        [Tooltip("Un objet par planche. Sans enfant, il s'allonge depuis la gauche pour montrer le remplissage. Avec des enfants (des groupes de livres), ils apparaissent un par un, de gauche à droite. Clic droit > « Générer un meuble provisoire » pour en créer.")]
        public Transform[] rowFills = new Transform[0];
        [Tooltip("Longueur d'une rangée pleine, dans l'échelle locale des objets de rangée.")]
        [Min(0.01f)] public float rowWidth = 1.8f;

        public int Count { get; private set; }
        int reserved;

        public int Capacity
        {
            get
            {
                if (capacityOverride > 0) return capacityOverride;
                return GameManager.Instance != null ? GameManager.Instance.Config.booksPerBay : 32;
            }
        }
        public int Free { get { return Capacity - Count - reserved; } }
        public Vector3 ApproachPoint { get { return approach != null ? approach.position : transform.position + transform.forward; } }

        public void Restore(int count)
        {
            Count = Mathf.Clamp(count, 0, Capacity);
            reserved = 0;
            RefreshVisual();
        }

        public int Reserve(int want)
        {
            int n = Mathf.Clamp(want, 0, Free);
            reserved += n;
            return n;
        }

        public void CancelReserve(int n) { reserved = Mathf.Max(0, reserved - n); }

        /// <summary>Puts reserved books on the shelf and pays for them.</summary>
        public int CommitReserved(int n)
        {
            n = Mathf.Clamp(n, 0, reserved);
            reserved -= n;
            Count += n;
            RefreshVisual();
            if (GameManager.Instance != null) GameManager.Instance.NotifyBooksShelved(n, this);
            return n;
        }

        /// <summary>Puts books straight on the shelf (the player does this) and pays for them.</summary>
        public int ShelveDirect(int want)
        {
            int n = Mathf.Clamp(want, 0, Free);
            Count += n;
            RefreshVisual();
            if (GameManager.Instance != null) GameManager.Instance.NotifyBooksShelved(n, this);
            return n;
        }

        void RefreshVisual()
        {
            int rows = rowFills.Length;
            if (rows == 0) return;
            float perRow = Capacity / (float)rows;
            for (int r = 0; r < rows; r++)
            {
                if (rowFills[r] == null) continue;
                float f = Mathf.Clamp01((Count - r * perRow) / perRow);
                var t = rowFills[r];
                if (t.childCount > 0)
                {
                    // Groups of books: show as many as the row is full, from the left.
                    t.gameObject.SetActive(true);
                    int shown = f <= 0f ? 0 : Mathf.Clamp(Mathf.CeilToInt(f * t.childCount - 0.001f), 1, t.childCount);
                    for (int i = 0; i < t.childCount; i++) t.GetChild(i).gameObject.SetActive(i < shown);
                    continue;
                }
                t.gameObject.SetActive(f > 0f);
                var s = t.localScale;
                s.x = Mathf.Max(0.001f, rowWidth * f);
                t.localScale = s;
                var p = t.localPosition;
                p.x = -rowWidth * 0.5f + s.x * 0.5f;
                t.localPosition = p;
            }
        }

        // ---------- editor helpers ----------

        void Reset()
        {
            if (approach == null) approach = Visuals.ChildPoint(transform, "Approach", new Vector3(0f, 0f, 1.2f));
        }

        [ContextMenu("Générer un meuble provisoire (2 × 2,4 m, 5 planches)")]
        void GeneratePlaceholder()
        {
            if (approach == null) approach = Visuals.ChildPoint(transform, "Approach", new Vector3(0f, 0f, 1.2f));
            BuildPlaceholder(2f, 2.4f, 0.5f, 5, saveIndex);
        }

        [ContextMenu("Test : remplir")]
        void TestFill() { if (Application.isPlaying) ShelveDirect(Free); }

        [ContextMenu("Test : vider")]
        void TestEmpty() { if (Application.isPlaying) Restore(0); }

        void OnDrawGizmos()
        {
            if (approach != null)
            {
                Gizmos.color = new Color(1f, 0.85f, 0.1f);
                Gizmos.DrawWireSphere(approach.position + Vector3.up * 0.1f, 0.22f);
                Gizmos.DrawLine(approach.position + Vector3.up * 0.1f, transform.position + Vector3.up * 0.1f);
            }
        }

        /// <summary>Builds a placeholder bookcase: frame, boards and one fill block per board.</summary>
        public void BuildPlaceholder(float width, float height, float depth, int boards, int colorSeed)
        {
            var wood = new Color(0.30f, 0.17f, 0.10f);
            // The frame (back, sides, boards) is merged into one mesh shared by every bookcase of the same size.
            var frame = new GameObject("Frame").transform;
            frame.SetParent(transform, false);
            Visuals.Box("Back", frame, new Vector3(0f, height * 0.5f, -depth * 0.45f), new Vector3(width, height, 0.06f), wood * 0.8f, false);
            Visuals.Box("SideL", frame, new Vector3(-width * 0.5f, height * 0.5f, 0f), new Vector3(0.06f, height, depth), wood, false);
            Visuals.Box("SideR", frame, new Vector3(width * 0.5f, height * 0.5f, 0f), new Vector3(0.06f, height, depth), wood, false);
            rowWidth = width - 0.12f;
            rowFills = new Transform[boards];
            float gap = height / boards;
            for (int i = 0; i < boards; i++)
            {
                float y = i * gap + 0.04f;
                Visuals.Box("Board" + i, frame, new Vector3(0f, y, 0f), new Vector3(width, 0.05f, depth), wood, false);
                var fill = Visuals.Box("Books" + i, transform, new Vector3(0f, y + gap * 0.38f, 0f), new Vector3(rowWidth, gap * 0.7f, depth * 0.75f),
                    Visuals.Leather[(colorSeed + i * 3) % Visuals.Leather.Length], false);
                rowFills[i] = fill.transform;
            }
            Visuals.CombineShared(frame.gameObject, "bookcase frame " + width + "x" + height + "x" + depth + "x" + boards);
            // One collider over the whole bookcase so it is easy to aim at.
            var col = gameObject.GetComponent<BoxCollider>();
            if (col == null) col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, height * 0.5f, 0f);
            col.size = new Vector3(width, height, depth);
            RefreshVisual();
        }

        // ---------- interaction ----------

        public string Prompt(PlayerInteractor p)
        {
            string fill = "Shelf  ·  " + Count + " / " + Capacity + " books";
            if (p.Carrying > 0 && Free > 0) return "E  Shelve " + Mathf.Min(p.Carrying, Free) + (p.Carrying == 1 ? " book" : " books") + "  ·  " + Count + " / " + Capacity;
            if (Free <= 0) return fill + "  ·  full";
            return fill;
        }

        public void Interact(PlayerInteractor p)
        {
            if (p.Carrying <= 0) return;
            int n = ShelveDirect(p.Carrying);
            p.RemoveBooks(n);
        }

        public void HoldInteract(PlayerInteractor p, float dt) { }
    }
}
