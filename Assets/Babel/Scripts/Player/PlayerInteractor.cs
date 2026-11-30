using System.Collections.Generic;
using UnityEngine;

namespace Babel
{
    /// <summary>
    /// Aims at whatever is in front of the camera, shows its prompt, and uses it with E.
    /// At your own desk, E sits you down: every key you then press writes one letter into the book; Esc gets you up.
    /// Also holds the books the player is carrying (how many: Game Config > Player Carry Capacity, plus the Satchel upgrade).
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public static PlayerInteractor Instance { get; private set; }

        [Tooltip("La caméra du joueur. Vide = la première caméra trouvée parmi les enfants.")]
        public Camera cam;
        [Tooltip("Distance à laquelle tu peux utiliser un objet, en mètres.")]
        [Min(0.5f)] public float reach = 3.2f;
        [Tooltip("Calques que le regard peut toucher. « Everything » par défaut.")]
        public LayerMask interactLayers = ~0;
        [Tooltip("Où sont dessinés les livres que tu portes (un enfant de la caméra, en bas à droite de l'écran).")]
        public Transform carryAnchor;
        [Tooltip("Livres dessinés au maximum dans les mains.")]
        [Min(0)] public int maxCarriedShown = 12;

        [Header("Assis au bureau")]
        [Tooltip("Angle de la caméra vers le bas quand tu es assis, en degrés.")]
        [Range(0f, 80f)] public float seatedLookDown = 35f;
        [Tooltip("Hauteur des yeux quand tu es assis, en mètres (debout : 1,65).")]
        [Min(0.5f)] public float seatedEyeHeight = 1.2f;
        [Tooltip("Nombre de lignes du livre en cours affichées sur la feuille à l'écran.")]
        [Range(1, 12)] public int linesShown = 6;

        public int Carrying { get; private set; }
        public int Capacity { get { return GameManager.Instance != null ? GameManager.Instance.PlayerCarryCapacity : 2; } }
        public string FocusPrompt { get; private set; }

        /// <summary>The desk you are sitting at, or null when standing.</summary>
        public Desk SeatedAt { get; private set; }
        public bool IsSeated { get { return SeatedAt != null; } }
        /// <summary>Lines of the book in progress (80 characters each, like a line of a Borges book). The last one is being written.</summary>
        public IList<string> TypedLines { get { return typedLines; } }

        const int LineLength = 80;
        /// <summary>The 25 signs of the books of Babel (Borges: 22 letters, the space, the comma and the period; here the 26 Latin letters).</summary>
        public const string Alphabet = "abcdefghijklmnopqrstuvwxyz ,.";
        float letterCredit;
        readonly List<string> typedLines = new List<string> { "" };
        Vector3 standPosition;
        Quaternion standRotation;
        float standEyeHeight;

        IInteractable focus;
        readonly List<GameObject> carriedVisuals = new List<GameObject>();

        void Awake()
        {
            Instance = this;
            if (cam == null) cam = GetComponentInChildren<Camera>();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            focus = null;
            FocusPrompt = "";
            if (IsSeated) { TypeAtDesk(); return; }
            if (InputShim.UIOpen || cam == null) return;

            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, reach, interactLayers, QueryTriggerInteraction.Ignore))
                focus = hit.collider.GetComponentInParent<IInteractable>();
            if (focus == null) return;

            if (InputShim.InteractPressed()) focus.Interact(this);
            if (InputShim.InteractHeld()) focus.HoldInteract(this, Time.deltaTime);
            FocusPrompt = focus.Prompt(this);
        }

        // ---------- sitting and typing ----------

        /// <summary>Sits at a desk: the camera looks down at it and every key typed writes into the book.</summary>
        public void SitAt(Desk desk)
        {
            if (desk == null || IsSeated) return;
            SeatedAt = desk;
            standPosition = transform.position;
            standRotation = transform.rotation;
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            Vector3 seat = desk.SeatPoint;
            Vector3 face = desk.transform.position - seat;
            face.y = 0f;
            transform.position = new Vector3(seat.x, transform.position.y, seat.z);
            if (face.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(face.normalized);
            var fpc = GetComponent<FirstPersonController>();
            if (fpc != null)
            {
                fpc.Locked = true;
                if (fpc.cameraPivot != null)
                {
                    standEyeHeight = fpc.cameraPivot.localPosition.y;
                    var lp = fpc.cameraPivot.localPosition;
                    fpc.cameraPivot.localPosition = new Vector3(lp.x, seatedEyeHeight, lp.z);
                }
                fpc.SetPitch(seatedLookDown);
            }
            InputShim.Keystrokes(); // drop the E that made you sit down
            letterCredit = 0f;
        }

        /// <summary>Gets up from the desk, a step back from where you sat.</summary>
        public void StandUp()
        {
            if (!IsSeated) return;
            Vector3 seat = SeatedAt.SeatPoint;
            Vector3 back = seat - SeatedAt.transform.position;
            back.y = 0f;
            SeatedAt = null;
            transform.position = new Vector3(seat.x, standPosition.y, seat.z) + (back.sqrMagnitude > 0.001f ? back.normalized * 0.4f : Vector3.zero);
            var fpc = GetComponent<FirstPersonController>();
            if (fpc != null)
            {
                fpc.Locked = false;
                if (fpc.cameraPivot != null)
                {
                    var lp = fpc.cameraPivot.localPosition;
                    fpc.cameraPivot.localPosition = new Vector3(lp.x, standEyeHeight, lp.z);
                }
                fpc.SetPitch(10f);
            }
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;
        }

        void TypeAtDesk()
        {
            if (InputShim.UIOpen) return;
            string keys = InputShim.Keystrokes();
            if (string.IsNullOrEmpty(keys) || SeatedAt.IsFull) return;
            var gm = GameManager.Instance;
            float perKey = gm != null ? gm.LettersPerKeystroke : 1f;
            foreach (char key in keys)
            {
                // Every key writes a letter: the one you typed when Babel has it, a random sign otherwise
                // (Enter, Backspace, digits, Shift...). With a sharper quill, a key can write more than one.
                letterCredit += perKey;
                bool first = true;
                while (letterCredit >= 1f)
                {
                    letterCredit -= 1f;
                    char c = first ? ToBabel(key) : RandomSign();
                    first = false;
                    int last = typedLines.Count - 1;
                    if (typedLines[last].Length >= LineLength) { typedLines.Add(""); last++; }
                    typedLines[last] += c;
                    if (SeatedAt.Write(1f) > 0)
                    {
                        typedLines.Clear(); // the book is done: a blank page for the next one
                        typedLines.Add("");
                    }
                    if (SeatedAt.IsFull) { letterCredit = 0f; return; }
                }
            }
        }

        static char RandomSign() { return Alphabet[Mathf.Clamp(Mathf.FloorToInt(Random.Range(0f, Alphabet.Length)), 0, Alphabet.Length - 1)]; }

        /// <summary>The key's own sign when Babel's alphabet has it (accents dropped: é → e), a random sign otherwise.</summary>
        static char ToBabel(char key)
        {
            if (key == '\0') return RandomSign();
            string plain = char.ToLowerInvariant(key).ToString().Normalize(System.Text.NormalizationForm.FormD);
            char c = plain.Length > 0 ? plain[0] : key;
            return Alphabet.IndexOf(c) >= 0 ? c : RandomSign();
        }

        /// <summary>Moves the player somewhere else (up a ladder, down a trapdoor), facing `yaw` degrees.</summary>
        public void TeleportTo(Vector3 feet, float yaw)
        {
            if (IsSeated) StandUp();
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.position = feet;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (cc != null) cc.enabled = true;
        }

        public void AddBooks(int n) { SetCarrying(Carrying + n); }

        public int RemoveBooks(int n)
        {
            n = Mathf.Clamp(n, 0, Carrying);
            SetCarrying(Carrying - n);
            return n;
        }

        public void SetCarrying(int n)
        {
            Carrying = Mathf.Max(0, n);
            if (carryAnchor != null) Visuals.BookStack(carryAnchor, carriedVisuals, Carrying, maxCarriedShown);
        }
    }
}
