using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuarantineBreach
{
    /// <summary>
    /// Handles chapter progression or vertical slice completion at the end of a level (PRD 5.4 & 19.3).
    /// </summary>
    public class ChapterExitTrigger : MonoBehaviour, IInteractable
    {
        [SerializeField] private string nextSceneName = "Chapter2";
        [SerializeField] private Vector3 nextSceneSpawn = Vector3.zero;
        [SerializeField] private string nextObjective = "Navigate the underground tunnel.";
        [SerializeField] private string requiredKeyId = "";
        [SerializeField] private bool endAsDemoIfSceneMissing = true;

        public void Configure(string targetScene, string keyId, string objectiveText)
        {
            nextSceneName = targetScene;
            requiredKeyId = keyId;
            nextObjective = objectiveText;
        }

        public bool CanInteract(PlayerInteraction player) => true;

        public string GetInteractionPrompt(PlayerInteraction player)
        {
            if (!string.IsNullOrEmpty(requiredKeyId))
            {
                PlayerInventory inv = player.GetComponent<PlayerInventory>();
                if (inv == null || !inv.HasKey(requiredKeyId))
                {
                    return "Press F to Inspect Subway Tunnel (Requires Tunnel Key)";
                }
            }
            return $"Press F to Enter Subway Tunnel ({nextSceneName})";
        }

        public void Interact(PlayerInteraction player)
        {
            if (!string.IsNullOrEmpty(requiredKeyId))
            {
                PlayerInventory inv = player.GetComponent<PlayerInventory>();
                if (inv == null || !inv.HasKey(requiredKeyId))
                {
                    AudioManager.Instance?.PlayUIClick();
                    HUDController.Instance?.ShowToast("Locked! Need Tunnel Access Key.");
                    return;
                }
            }

            AudioManager.Instance?.PlayDoor();

            if (!string.IsNullOrEmpty(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                GameManager.Instance?.TransitionToChapter(nextSceneName, nextSceneSpawn, nextObjective);
            }
            else if (endAsDemoIfSceneMissing)
            {
                HUDController.Instance?.ShowToast("Chapter 1 Vertical Slice Complete! Returning to Main Menu...", 3.5f);
                Invoke(nameof(ReturnMenu), 2.5f);
            }
        }

        private void ReturnMenu()
        {
            GameManager.Instance?.ReturnToMainMenu();
        }
    }
}
