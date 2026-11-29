using UnityEngine;

namespace Babel
{
    /// <summary>The bed in the living hall: sleeping saves the game. Put it on an object with a collider.</summary>
    public class Bed : MonoBehaviour, IInteractable
    {
        [Tooltip("Texte affiché quand on regarde le lit.")]
        public string prompt = "E  Sleep (save)";
        [Tooltip("Message affiché après avoir dormi.")]
        public string message = "You sleep for a while. The monkeys keep typing. (Saved)";

        public string Prompt(PlayerInteractor p) { return prompt; }
        public void Interact(PlayerInteractor p)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.Save();
            gm.Say(message);
        }
        public void HoldInteract(PlayerInteractor p, float dt) { }
    }
}
