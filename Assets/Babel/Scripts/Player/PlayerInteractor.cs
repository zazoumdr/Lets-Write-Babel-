using System.Collections.Generic;
using UnityEngine;

namespace Babel
{
    /// <summary>
    /// Aims at whatever is in front of the camera, shows its prompt, and uses it with E.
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

        public int Carrying { get; private set; }
        public int Capacity { get { return GameManager.Instance != null ? GameManager.Instance.PlayerCarryCapacity : 2; } }
        public string FocusPrompt { get; private set; }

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
