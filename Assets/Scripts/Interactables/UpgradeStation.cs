using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Safehouse workbench opening the Upgrade & Medical Supply menu (PRD 11.3 & 11.4).
    /// </summary>
    public class UpgradeStation : MonoBehaviour, IInteractable
    {
        public bool CanInteract(PlayerInteraction player)
        {
            return SafehouseUI.Instance != null;
        }

        public string GetInteractionPrompt(PlayerInteraction player) => "Press F to Open Upgrade Station";

        public void Interact(PlayerInteraction player)
        {
            if (SafehouseUI.Instance != null)
            {
                AudioManager.Instance?.PlayUIClick();
                SafehouseUI.Instance.Open();
            }
        }
    }
}
