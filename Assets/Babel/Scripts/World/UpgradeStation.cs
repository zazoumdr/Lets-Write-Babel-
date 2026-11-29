using UnityEngine;

namespace Babel
{
    /// <summary>The upgrade room workbench: E opens the upgrade menu. Put it on an object with a collider.</summary>
    public class UpgradeStation : MonoBehaviour, IInteractable
    {
        [Tooltip("Texte affiché quand on regarde l'établi.")]
        public string prompt = "E  Upgrades";

        public string Prompt(PlayerInteractor p) { return prompt; }
        public void Interact(PlayerInteractor p) { if (DebugHud.Instance != null) DebugHud.Instance.Open(HudMenu.Upgrades); }
        public void HoldInteract(PlayerInteractor p, float dt) { }
    }
}
