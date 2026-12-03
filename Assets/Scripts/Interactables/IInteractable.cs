namespace QuarantineBreach
{
    /// <summary>
    /// Contract for all world objects Arya can interact with using the F key (PRD 12.2).
    /// </summary>
    public interface IInteractable
    {
        bool CanInteract(PlayerInteraction player);
        string GetInteractionPrompt(PlayerInteraction player);
        void Interact(PlayerInteraction player);
    }
}
