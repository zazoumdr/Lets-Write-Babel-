using UnityEngine;

namespace Babel
{
    /// <summary>An object that only shows a message when used: the elevator, the kitchen, a painting... Put it on an object with a collider.</summary>
    public class FlavorObject : MonoBehaviour, IInteractable
    {
        [Tooltip("Texte affiché quand on regarde l'objet.")]
        public string prompt = "E  Look";
        [Tooltip("Message affiché quand on appuie sur E. Vide = rien.")]
        [TextArea(1, 4)] public string message = "";

        public string Prompt(PlayerInteractor p) { return prompt; }
        public void Interact(PlayerInteractor p) { if (GameManager.Instance != null && !string.IsNullOrEmpty(message)) GameManager.Instance.Say(message); }
        public void HoldInteract(PlayerInteractor p, float dt) { }
    }
}
