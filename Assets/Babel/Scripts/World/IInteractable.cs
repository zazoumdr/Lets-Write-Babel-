namespace Babel
{
    /// <summary>Anything the player can aim at and use with the Interact key (E).</summary>
    public interface IInteractable
    {
        /// <summary>The line shown under the crosshair.</summary>
        string Prompt(PlayerInteractor p);
        /// <summary>Called once when Interact is pressed.</summary>
        void Interact(PlayerInteractor p);
        /// <summary>Called every frame while Interact is held.</summary>
        void HoldInteract(PlayerInteractor p, float dt);
    }
}
