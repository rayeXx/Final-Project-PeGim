using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Door supporting key-unlock puzzles and building interior/exterior transitions (PRD 5.2 & 12.1).
    /// </summary>
    public class DoorInteractable : MonoBehaviour, IInteractable
    {
        [Header("Identity & Lock")]
        [SerializeField] private string doorId = "";
        [SerializeField] private bool isLocked = false;
        [SerializeField] private string requiredKeyId = "";
        [SerializeField] private string lockedHint = "Locked. Find the key nearby.";

        [Header("Behavior")]
        [SerializeField] private Transform teleportDestination;
        [SerializeField] private bool openBarrierOnUnlock = true;
        [SerializeField] private Collider2D blockingCollider;
        [SerializeField] private SpriteRenderer spriteRenderer;

        private bool _unlocked;

        private void Awake()
        {
            if (string.IsNullOrEmpty(doorId))
            {
                doorId = $"Door_{transform.position.x:F1}_{transform.position.y:F1}";
            }
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            SyncWithCheckpoint();
        }

        public void Configure(string id, bool locked, string keyId, Transform destination, bool openBarrier, Collider2D blocker = null)
        {
            doorId = id;
            isLocked = locked;
            requiredKeyId = keyId;
            teleportDestination = destination;
            openBarrierOnUnlock = openBarrier;
            blockingCollider = blocker;
            SyncWithCheckpoint();
        }

        public void SyncWithCheckpoint()
        {
            _unlocked = !isLocked || (GameManager.Instance != null && GameManager.Instance.IsDoorUnlocked(doorId));
            ApplyDoorVisual();
        }

        public bool CanInteract(PlayerInteraction player)
        {
            if (teleportDestination != null) return true;
            return !_unlocked;
        }

        public string GetInteractionPrompt(PlayerInteraction player)
        {
            if (!_unlocked)
            {
                PlayerInventory inv = player.GetComponent<PlayerInventory>();
                if (inv != null && inv.HasKey(requiredKeyId))
                {
                    return "Press F to Unlock Door";
                }
                return "Press F to Inspect Door (Locked)";
            }

            return teleportDestination != null ? "Press F to Enter / Exit" : "Press F to Open";
        }

        public void Interact(PlayerInteraction player)
        {
            if (!_unlocked)
            {
                PlayerInventory inv = player.GetComponent<PlayerInventory>();
                if (inv != null && inv.HasKey(requiredKeyId))
                {
                    _unlocked = true;
                    GameManager.Instance?.RegisterUnlockedDoor(doorId);
                    GameManager.Instance?.RegisterCompletedPuzzle(doorId);
                    AudioManager.Instance?.PlayDoor();
                    ApplyDoorVisual();
                    HUDController.Instance?.ShowToast(teleportDestination != null
                        ? "Door Unlocked! Press F to Enter."
                        : "Door Unlocked!");
                    return;
                }
                else
                {
                    AudioManager.Instance?.PlayUIClick();
                    HUDController.Instance?.ShowToast(lockedHint);
                    return;
                }
            }

            if (teleportDestination != null)
            {
                PlayerController pc = player.GetComponent<PlayerController>();
                AudioManager.Instance?.PlayDoor();
                if (pc != null)
                {
                    pc.TeleportTo(teleportDestination.position);
                }
                else
                {
                    player.transform.position = teleportDestination.position;
                }
            }
        }

        private void ApplyDoorVisual()
        {
            if (blockingCollider != null && openBarrierOnUnlock)
            {
                blockingCollider.enabled = !_unlocked;
            }

            if (spriteRenderer != null)
            {
                if (teleportDestination != null)
                {
                    spriteRenderer.color = _unlocked ? new Color(0.28f, 0.7f, 0.45f, 1f) : new Color(0.75f, 0.25f, 0.25f, 1f);
                }
                else
                {
                    spriteRenderer.enabled = !_unlocked;
                }
            }
        }
    }
}
