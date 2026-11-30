using UnityEngine;

namespace Babel
{
    public enum PassageKind
    {
        /// <summary>A door that the narrator opens when a room is complete.</summary>
        Door,
        /// <summary>A trapdoor out of reach: needs an item (the portable ladder), set up with E, then climbed with E.</summary>
        LadderHatch,
        /// <summary>The way back: always open, E takes you to the other side.</summary>
        Climb,
    }

    /// <summary>
    /// A way from one room to another: a door, a trapdoor with a ladder, or the way back down.
    /// Its state is saved; opening one rebuilds the walkable area so the staff can go through.
    /// </summary>
    public class Passage : MonoBehaviour, IInteractable
    {
        [Tooltip("Identifiant unique, pour la sauvegarde.")]
        public string passageId = "door";
        public PassageKind kind = PassageKind.Door;
        [Tooltip("Porte : s'ouvre quand cette salle est pleine (son identifiant).")]
        public string requiredRoom = "main";
        [Tooltip("Trappe : l'objet qu'il faut avoir (ladder = l'échelle portable).")]
        public string requiredItem = "ladder";
        [Tooltip("La salle à laquelle ce passage donne accès (son identifiant).")]
        public string leadsTo = "";

        [Header("Textes")]
        [Tooltip("Ce que dit le narrateur à l'ouverture.")]
        [TextArea(2, 5)] public string narratorOnOpen = "";
        public AudioClip narratorClip;
        [Tooltip("Message quand on essaie le passage fermé.")]
        [TextArea(1, 3)] public string lockedMessage = "It won't open.";

        [Header("Objets")]
        [Tooltip("Ce qui bloque le passage fermé (le battant de la porte). Caché à l'ouverture.")]
        public GameObject closedVisual;
        [Tooltip("Ce qui apparaît à l'ouverture (l'échelle sous la trappe).")]
        public GameObject openVisual;
        [Tooltip("Trappe et retour : où l'on arrive (le regard suit la flèche bleue).")]
        public Transform climbTo;

        GameManager GM { get { return GameManager.Instance; } }

        public bool IsOpen { get { return kind == PassageKind.Climb || (GM != null && GM.IsPassageOpen(passageId)); } }

        /// <summary>Shows the open or closed state. A door whose room is complete opens here.</summary>
        public void Refresh(bool silent)
        {
            if (kind == PassageKind.Door && !IsOpen && GM != null && GM.IsRoomComplete(requiredRoom)) GM.OpenPassage(this, silent);
            ApplyVisual();
            if (IsOpen && kind != PassageKind.Climb && GM != null) GM.EnsureRoomLoaded(leadsTo);
        }

        public void ApplyVisual()
        {
            bool open = IsOpen;
            if (closedVisual != null) closedVisual.SetActive(!open);
            if (openVisual != null) openVisual.SetActive(open);
        }

        public string Prompt(PlayerInteractor p)
        {
            var gm = GM;
            switch (kind)
            {
                case PassageKind.Door:
                    if (IsOpen) return "";
                    return "A heavy door  ·  sealed" + (gm != null && gm.FindRoom(requiredRoom) != null ? " (" + gm.RoomBooks(gm.FindRoom(requiredRoom)) + " / " + gm.RoomCapacity(gm.FindRoom(requiredRoom)) + " books in " + gm.FindRoom(requiredRoom).displayName + ")" : "");
                case PassageKind.LadderHatch:
                    if (IsOpen) return "E  Climb the ladder";
                    if (gm != null && gm.HasItem(requiredItem)) return "E  Set up the portable ladder";
                    return "A trapdoor in the ceiling, far out of reach";
                default:
                    return "E  Climb down";
            }
        }

        public void Interact(PlayerInteractor p)
        {
            var gm = GM;
            if (gm == null) return;
            switch (kind)
            {
                case PassageKind.Door:
                    if (!IsOpen && !string.IsNullOrEmpty(lockedMessage)) gm.Say(lockedMessage);
                    break;
                case PassageKind.LadderHatch:
                    if (IsOpen) Go(p);
                    else if (gm.HasItem(requiredItem)) gm.OpenPassage(this, false);
                    else if (!string.IsNullOrEmpty(lockedMessage)) gm.Say(lockedMessage);
                    break;
                default:
                    Go(p);
                    break;
            }
        }

        void Go(PlayerInteractor p)
        {
            if (climbTo == null) return;
            p.TeleportTo(climbTo.position, climbTo.eulerAngles.y);
        }

        public void HoldInteract(PlayerInteractor p, float dt) { }

        void OnDrawGizmos()
        {
            if (climbTo == null) return;
            Gizmos.color = new Color(0.5f, 0.8f, 1f);
            Gizmos.DrawLine(transform.position, climbTo.position);
            Gizmos.DrawWireSphere(climbTo.position + Vector3.up * 0.1f, 0.25f);
        }
    }
}
