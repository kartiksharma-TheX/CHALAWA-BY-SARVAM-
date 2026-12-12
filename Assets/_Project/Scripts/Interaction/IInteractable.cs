namespace Chhalawa.Interaction
{
    /// <summary>One contract for every object in the game (GDD 6).</summary>
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract { get; }

        /// <summary>speedMultiplier is 0.5 when the player's hands are shaking from cold.</summary>
        void Interact(float speedMultiplier);
    }
}
