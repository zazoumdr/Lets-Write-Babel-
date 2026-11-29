using UnityEngine;

namespace Babel
{
    /// <summary>The way into the staircase inside the pillar. Opens when every shelf on the floor is full.</summary>
    public class StaircaseDoor : MonoBehaviour, IInteractable
    {
        [Tooltip("Texte affiché quand l'escalier est ouvert.")]
        public string openPrompt = "E  Take the stairs";
        [Tooltip("Message quand on utilise la porte fermée.")]
        public string lockedMessage = "The door won't move. Fill every shelf on this floor first.";
        [Tooltip("Message quand on utilise la porte ouverte (tant que l'étage 2 n'existe pas).")]
        public string openMessage = "The stairs lead to floor 2, which hasn't been designed yet.";

        public string Prompt(PlayerInteractor p)
        {
            var gm = GameManager.Instance;
            if (gm == null) return "Staircase";
            if (gm.State.floorComplete) return openPrompt;
            return "Staircase  ·  sealed until every shelf is full (" + gm.BooksOnShelves + " / " + gm.ShelfCapacity + ")";
        }

        public void Interact(PlayerInteractor p)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.Say(gm.State.floorComplete ? openMessage : lockedMessage);
        }

        public void HoldInteract(PlayerInteractor p, float dt) { }
    }
}
