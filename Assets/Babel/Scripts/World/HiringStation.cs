using UnityEngine;

namespace Babel
{
    /// <summary>The hiring room counter: E opens the hiring menu. Put it on an object with a collider.</summary>
    public class HiringStation : MonoBehaviour, IInteractable
    {
        [Tooltip("Texte affiché quand on regarde le comptoir.")]
        public string prompt = "E  Hire writers and bookkeepers";

        public string Prompt(PlayerInteractor p) { return prompt; }
        public void Interact(PlayerInteractor p) { if (DebugHud.Instance != null) DebugHud.Instance.Open(HudMenu.Hiring); }
        public void HoldInteract(PlayerInteractor p, float dt) { }
    }
}
