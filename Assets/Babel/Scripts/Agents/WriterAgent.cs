using UnityEngine;

namespace Babel
{
    /// <summary>
    /// A hired writer (a monkey, to start with). Walks to its desk, sits, and types letters until each book is long enough.
    /// Stops when the desk's pile of finished books is full.
    /// Created by the Game Manager when you hire one; don't place it by hand.
    /// </summary>
    [RequireComponent(typeof(Mover))]
    public class WriterAgent : MonoBehaviour
    {
        [Tooltip("Hochement pendant la frappe, en degrés (0 = aucun). S'applique à l'enfant nommé « Body ».")]
        [Min(0)] public float typingBob = 4f;

        public Desk Desk { get; private set; }
        public bool IsSeated { get; private set; }
        public bool IsBlocked { get { return IsSeated && Desk != null && Desk.IsFull; } }

        Mover mover;
        Transform body;
        float typingClock;

        public static WriterAgent Spawn(GameObject prefab, Desk desk, Vector3 start, Vector3? via)
        {
            GameObject go;
            if (prefab != null) go = Instantiate(prefab, start, Quaternion.identity);
            else
            {
                go = Visuals.Figure("Writer (monkey)", new Color(0.45f, 0.30f, 0.18f), new Color(0.80f, 0.62f, 0.45f), 1.3f);
                go.transform.position = start;
            }
            var mover = go.GetComponent<Mover>();
            if (mover == null) mover = go.AddComponent<Mover>();
            var w = go.GetComponent<WriterAgent>();
            if (w == null) w = go.AddComponent<WriterAgent>();
            w.mover = mover;
            w.Desk = desk;
            desk.Occupant = w;
            mover.speed = GameManager.Instance != null ? GameManager.Instance.BookkeeperSpeed : 2.4f;
            if (via.HasValue || (start - desk.SeatPoint).sqrMagnitude > 0.01f) mover.MoveTo(desk.SeatPoint, via);
            else w.SitDown();
            return w;
        }

        void Awake()
        {
            mover = GetComponent<Mover>();
            body = transform.Find("Body");
        }

        void SitDown()
        {
            IsSeated = true;
            mover.Stop();
            mover.Place(Desk.SeatPoint);
            Vector3 face = Desk.transform.position - Desk.SeatPoint;
            face.y = 0f;
            if (face.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(face.normalized);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || Desk == null) return;
            if (!IsSeated)
            {
                if (mover.Arrived) SitDown();
                return;
            }
            if (Desk.IsFull) { if (body != null) body.localRotation = Quaternion.identity; return; }
            Desk.Write(gm.WriterLettersPerSecond * Time.deltaTime);
            if (body != null && typingBob > 0f)
            {
                typingClock += Time.deltaTime * 14f;
                body.localRotation = Quaternion.Euler(Mathf.Sin(typingClock) * typingBob, 0f, 0f);
            }
        }

        void OnDestroy()
        {
            if (Desk != null && Desk.Occupant == this) Desk.Occupant = null;
        }
    }
}
