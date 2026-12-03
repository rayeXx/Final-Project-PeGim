using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Locker or cover object allowing Arya to hide from zombies (PRD 6.6).
    /// </summary>
    public class HidingSpot : MonoBehaviour, IInteractable
    {
        public bool CanInteract(PlayerInteraction player)
        {
            PlayerStealth stealth = player.GetComponent<PlayerStealth>();
            return stealth != null && !stealth.IsHiding;
        }

        public string GetInteractionPrompt(PlayerInteraction player) => "Press F to Hide";

        public void Interact(PlayerInteraction player)
        {
            PlayerStealth stealth = player.GetComponent<PlayerStealth>();
            if (stealth != null && !stealth.IsHiding)
            {
                stealth.EnterHide(this);
            }
        }
    }
}
