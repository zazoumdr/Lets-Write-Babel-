using System.Collections.Generic;
using UnityEngine;

namespace Babel
{
    /// <summary>
    /// A writing desk. Pages written here add up to books, which pile on the desk
    /// until someone (you or a bookkeeper) carries them to a shelf.
    /// You write at your own desk by holding E; the others need a hired writer.
    /// Adding this component creates its three points (Seat, Approach, Pile) as children.
    /// </summary>
    public class Desk : MonoBehaviour, IInteractable
    {
        [Header("Rôle")]
        [Tooltip("Coche pour TON bureau : tu t'y assois avec E et tu écris en tapant au clavier. Les autres bureaux attendent un écrivain embauché.")]
        public bool isPlayerDesk;
        [Tooltip("Numéro dans la sauvegarde. Chaque bureau doit avoir le sien (clic droit sur le Game Manager > Renuméroter).")]
        public int saveIndex;

        [Header("Points (créés tout seuls à l'ajout du composant)")]
        [Tooltip("Où l'écrivain s'assoit (repère vert). Sur ton bureau, c'est là que tu t'assois.")]
        public Transform seat;
        [Tooltip("Où le bibliothécaire se tient pour prendre les livres (repère jaune).")]
        public Transform approach;
        [Tooltip("Où s'empilent les livres finis (repère bleu).")]
        public Transform pileAnchor;

        [Header("Affichage")]
        [Tooltip("Nombre maximum de livres dessinés sur la pile (le compte réel peut être plus grand).")]
        [Min(0)] public int maxPileShown = 12;

        public float Progress { get; private set; }
        public int Pile { get; private set; }
        public WriterAgent Occupant { get; set; }

        int reserved;
        readonly List<GameObject> pileVisuals = new List<GameObject>();

        public int AvailablePile { get { return Pile - reserved; } }
        public Vector3 SeatPoint { get { return seat != null ? seat.position : transform.position; } }
        public Vector3 ApproachPoint { get { return approach != null ? approach.position : transform.position; } }

        GameManager GM { get { return GameManager.Instance; } }

        public bool IsFull { get { return GM != null && Pile >= GM.DeskPileMax; } }

        public void Restore(float progress, int pile)
        {
            Progress = Mathf.Max(0f, progress);
            Pile = Mathf.Max(0, pile);
            reserved = 0;
            RefreshVisual();
        }

        /// <summary>Adds pages. Finished books land on the pile. Does nothing while the pile is full.</summary>
        public void Write(float pages)
        {
            var gm = GM;
            if (gm == null || pages <= 0f || IsFull) return;
            int perBook = Mathf.Max(1, gm.Config.pagesPerBook);
            Progress += pages;
            while (Progress >= perBook && Pile < gm.DeskPileMax)
            {
                Progress -= perBook;
                Pile++;
                gm.NotifyBookWritten();
            }
            if (Pile >= gm.DeskPileMax) Progress = Mathf.Min(Progress, perBook - 0.01f);
            RefreshVisual();
        }

        /// <summary>The player typed `keys` characters at this desk.</summary>
        public void Type(int keys)
        {
            if (GM != null && keys > 0) Write(keys * GM.PagesPerKeystroke);
        }

        public int Reserve(int want)
        {
            int n = Mathf.Clamp(want, 0, AvailablePile);
            reserved += n;
            return n;
        }

        public void CancelReserve(int n) { reserved = Mathf.Max(0, reserved - n); }

        public int TakeReserved(int n)
        {
            n = Mathf.Clamp(n, 0, Mathf.Min(reserved, Pile));
            reserved -= n;
            Pile -= n;
            RefreshVisual();
            return n;
        }

        public int TakeFree(int want)
        {
            int n = Mathf.Clamp(want, 0, AvailablePile);
            Pile -= n;
            RefreshVisual();
            return n;
        }

        public void AddBooks(int n)
        {
            Pile += Mathf.Max(0, n);
            RefreshVisual();
        }

        void RefreshVisual()
        {
            if (pileAnchor != null) Visuals.BookStack(pileAnchor, pileVisuals, Pile, maxPileShown);
        }

        // ---------- editor helpers ----------

        void Reset() { CreateMissingPoints(); }

        [ContextMenu("Créer les points manquants (Seat, Approach, Pile)")]
        public void CreateMissingPoints()
        {
            if (seat == null) seat = Visuals.ChildPoint(transform, "Seat", new Vector3(0f, 0f, -0.75f));
            if (approach == null) approach = Visuals.ChildPoint(transform, "Approach", new Vector3(0.9f, 0f, -0.9f));
            if (pileAnchor == null) pileAnchor = Visuals.ChildPoint(transform, "Pile", new Vector3(0.45f, 0.75f, 0f));
        }

        [ContextMenu("Test : ajouter un livre fini")]
        void TestAddBook() { if (Application.isPlaying) AddBooks(1); }

        void OnDrawGizmos()
        {
            if (seat != null) { Gizmos.color = new Color(0.2f, 0.9f, 0.3f); Gizmos.DrawWireSphere(seat.position + Vector3.up * 0.1f, 0.22f); }
            if (approach != null) { Gizmos.color = new Color(1f, 0.85f, 0.1f); Gizmos.DrawWireSphere(approach.position + Vector3.up * 0.1f, 0.22f); }
            if (pileAnchor != null) { Gizmos.color = new Color(0.3f, 0.5f, 1f); Gizmos.DrawWireCube(pileAnchor.position + Vector3.up * 0.05f, new Vector3(0.24f, 0.1f, 0.32f)); }
        }

        // ---------- interaction ----------

        public string Prompt(PlayerInteractor p)
        {
            var gm = GM;
            if (gm == null) return "";
            int per = gm.Config.pagesPerBook;
            string pages = Mathf.FloorToInt(Progress) + " / " + per + " pages";
            string books = AvailablePile > 0 ? "  ·  " + AvailablePile + (AvailablePile == 1 ? " book" : " books") + " waiting" : "";
            if (AvailablePile > 0 && p.Carrying < p.Capacity) return "E  Take books" + books;
            if (isPlayerDesk)
            {
                if (IsFull) return "Desk full: carry the books to a shelf first" + books;
                return "E  Sit and write  ·  " + pages + books;
            }
            if (Occupant == null) return "Empty desk: hire a writer in the hiring room";
            return (IsFull ? "Waiting for a bookkeeper" : "A monkey is typing") + "  ·  " + pages + books;
        }

        public void Interact(PlayerInteractor p)
        {
            if (AvailablePile > 0 && p.Carrying < p.Capacity)
            {
                p.AddBooks(TakeFree(p.Capacity - p.Carrying));
                return;
            }
            if (isPlayerDesk && !IsFull) p.SitAt(this);
        }

        public void HoldInteract(PlayerInteractor p, float dt) { }
    }
}
