using System.Collections.Generic;
using UnityEngine;

namespace Babel
{
    /// <summary>
    /// A hired bookkeeper. Loops forever:
    /// find the desk with the most finished books -> walk there -> pick them up
    /// -> walk to the nearest shelf with room -> shelve them (which earns coins) -> repeat.
    /// How many books it carries: Game Config > Bookkeeper Carry, plus the Book cart upgrade.
    /// Created by the Game Manager when you hire one; don't place it by hand.
    /// </summary>
    [RequireComponent(typeof(Mover))]
    public class BookkeeperAgent : MonoBehaviour
    {
        [Tooltip("Livres dessinés au maximum dans les mains (le nombre réel peut être plus grand).")]
        [Min(0)] public int maxCarriedShown = 8;

        enum Task { Idle, ToDesk, PickingUp, ToShelf, Shelving, Resting }

        /// <summary>The group of rooms this bookkeeper works in (Room.zone). Set by the Game Manager when hired.</summary>
        [HideInInspector] public int zone;

        public int Carrying { get; private set; }
        public string Status { get { return task.ToString(); } }

        Mover mover;
        Task task = Task.Idle;
        Desk desk;
        int deskReserved;
        ShelfBay shelf;
        int shelfReserved;
        float timer;
        Transform hands;
        readonly List<GameObject> carried = new List<GameObject>();

        public static BookkeeperAgent Spawn(GameObject prefab, Vector3 start, Vector3? via)
        {
            GameObject go;
            if (prefab != null) go = Instantiate(prefab, start, Quaternion.identity);
            else
            {
                go = Visuals.Figure("Bookkeeper", new Color(0.20f, 0.32f, 0.45f), new Color(0.90f, 0.78f, 0.66f), 1.7f);
                go.transform.position = start;
            }
            var mover = go.GetComponent<Mover>();
            if (mover == null) mover = go.AddComponent<Mover>();
            var b = go.GetComponent<BookkeeperAgent>();
            if (b == null) b = go.AddComponent<BookkeeperAgent>();
            b.mover = mover;
            if (via.HasValue && GameManager.Instance != null)
            {
                b.task = Task.Resting;
                mover.MoveTo(GameManager.Instance.RestPoint(b), via);
            }
            return b;
        }

        void Awake()
        {
            mover = GetComponent<Mover>();
            hands = transform.Find("Hands");
            if (hands == null)
            {
                var h = new GameObject("Hands");
                h.transform.SetParent(transform, false);
                h.transform.localPosition = new Vector3(0f, 0.95f, 0.35f);
                hands = h.transform;
            }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            mover.speed = gm.BookkeeperSpeed;

            switch (task)
            {
                case Task.Idle:
                    if (Carrying > 0) { GoToShelf(gm); break; }
                    desk = gm.FindDeskWithBooks(transform.position, zone);
                    if (desk != null)
                    {
                        deskReserved = desk.Reserve(gm.BookkeeperCarry);
                        if (deskReserved > 0) { task = Task.ToDesk; mover.MoveTo(desk.ApproachPoint); break; }
                        desk = null;
                    }
                    task = Task.Resting;
                    mover.MoveTo(gm.RestPoint(this));
                    break;

                case Task.Resting:
                    // Check for work every so often while walking to, or standing at, the rest spot.
                    timer += Time.deltaTime;
                    if (timer > 0.5f) { timer = 0f; if (Carrying > 0 || gm.FindDeskWithBooks(transform.position, zone) != null) task = Task.Idle; }
                    break;

                case Task.ToDesk:
                    if (desk == null) { task = Task.Idle; break; }
                    if (mover.Arrived) { task = Task.PickingUp; timer = gm.Config.pickUpSeconds; FaceTowards(desk.transform.position); }
                    break;

                case Task.PickingUp:
                    timer -= Time.deltaTime;
                    if (timer > 0f) break;
                    if (desk != null) SetCarrying(Carrying + desk.TakeReserved(deskReserved));
                    desk = null;
                    deskReserved = 0;
                    if (Carrying > 0) GoToShelf(gm); else task = Task.Idle;
                    break;

                case Task.ToShelf:
                    if (shelf == null) { task = Task.Idle; break; }
                    if (mover.Arrived) { task = Task.Shelving; timer = gm.Config.shelveSeconds; FaceTowards(shelf.transform.position); }
                    break;

                case Task.Shelving:
                    timer -= Time.deltaTime;
                    if (timer > 0f) break;
                    if (shelf != null) SetCarrying(Carrying - shelf.CommitReserved(shelfReserved));
                    shelf = null;
                    shelfReserved = 0;
                    task = Task.Idle;
                    break;
            }
        }

        void GoToShelf(GameManager gm)
        {
            shelf = gm.FindShelfWithSpace(transform.position, zone);
            if (shelf == null)
            {
                // Every shelf is full: wait with the books.
                task = Task.Resting;
                mover.MoveTo(gm.RestPoint(this));
                return;
            }
            shelfReserved = shelf.Reserve(Carrying);
            task = Task.ToShelf;
            mover.MoveTo(shelf.ApproachPoint);
        }

        void FaceTowards(Vector3 p)
        {
            Vector3 d = p - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d.normalized);
        }

        void SetCarrying(int n)
        {
            Carrying = Mathf.Max(0, n);
            Visuals.BookStack(hands, carried, Carrying, maxCarriedShown);
        }

        void OnDestroy()
        {
            if (desk != null && deskReserved > 0) desk.CancelReserve(deskReserved);
            if (shelf != null && shelfReserved > 0) shelf.CancelReserve(shelfReserved);
        }
    }
}
