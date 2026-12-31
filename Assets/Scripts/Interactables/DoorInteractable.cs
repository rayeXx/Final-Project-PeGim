using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace QuarantineBreach
{
    /// <summary>
    /// Door supporting key-unlock puzzles, cutaway barrier doors (open/close + ShadowCaster2D toggle), and portal transitions (PRD 5.2 & 12.1).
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
        [SerializeField] private ShadowCaster2D shadowCaster;
        [SerializeField] private Sprite closedDoorSprite;
        [SerializeField] private Sprite openDoorSprite;

        private bool _unlocked;
        private bool _isOpen;

        private void Awake()
        {
            if (string.IsNullOrEmpty(doorId))
            {
                doorId = $"Door_{transform.position.x:F1}_{transform.position.y:F1}";
            }
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (shadowCaster == null) shadowCaster = GetComponent<ShadowCaster2D>();
        }

        private void Start()
        {
            SyncWithCheckpoint();
        }

        public void Configure(
            string id,
            bool locked,
            string keyId,
            Transform destination,
            bool openBarrier,
            Collider2D blocker = null,
            ShadowCaster2D caster = null,
            Sprite closedSprite = null,
            Sprite openSprite = null)
        {
            doorId = id;
            isLocked = locked;
            requiredKeyId = keyId;
            teleportDestination = destination;
            openBarrierOnUnlock = openBarrier;
            blockingCollider = blocker;
            if (caster != null) shadowCaster = caster;
            if (closedSprite != null) closedDoorSprite = closedSprite;
            if (openSprite != null) openDoorSprite = openSprite;
            SyncWithCheckpoint();
        }

        public void SyncWithCheckpoint()
        {
            bool wasLockedSavedUnlocked = isLocked && GameManager.Instance != null && GameManager.Instance.IsDoorUnlocked(doorId);
            _unlocked = !isLocked || wasLockedSavedUnlocked;
            _isOpen = wasLockedSavedUnlocked && teleportDestination == null && openBarrierOnUnlock;
            ApplyDoorVisual();
        }

        public bool CanInteract(PlayerInteraction player)
        {
            if (teleportDestination != null) return true;
            if (!_unlocked) return true;
            return blockingCollider != null; // Barrier doors can always be opened/closed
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

            if (teleportDestination != null) return "Press F to Enter / Exit";
            return _isOpen ? "Press F to Close Door" : "Press F to Open Door";
        }

        public void Interact(PlayerInteraction player)
        {
            if (!_unlocked)
            {
                PlayerInventory inv = player.GetComponent<PlayerInventory>();
                if (inv != null && inv.HasKey(requiredKeyId))
                {
                    _unlocked = true;
                    _isOpen = teleportDestination == null && openBarrierOnUnlock;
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
            else if (blockingCollider != null)
            {
                _isOpen = !_isOpen;
                AudioManager.Instance?.PlayDoor();
                ApplyDoorVisual();
            }
        }

        private void ApplyDoorVisual()
        {
            bool closedBarrier = !_unlocked || (teleportDestination == null && !_isOpen);

            if (blockingCollider != null)
            {
                blockingCollider.enabled = closedBarrier;
            }

            if (shadowCaster != null)
            {
                shadowCaster.castsShadows = closedBarrier;
            }

            if (spriteRenderer != null)
            {
                if (teleportDestination != null)
                {
                    spriteRenderer.color = _unlocked ? new Color(0.28f, 0.7f, 0.45f, 1f) : new Color(0.75f, 0.25f, 0.25f, 1f);
                }
                else
                {
                    if (closedDoorSprite != null && openDoorSprite != null)
                    {
                        spriteRenderer.sprite = _isOpen ? openDoorSprite : closedDoorSprite;
                        spriteRenderer.color = _unlocked
                            ? (_isOpen ? new Color(0.92f, 0.92f, 0.90f, 1f) : Color.white)
                            : new Color(0.86f, 0.80f, 0.78f, 1f);
                    }
                    else
                    {
                        spriteRenderer.color = _unlocked
                            ? (_isOpen ? new Color(0.35f, 0.45f, 0.38f, 0.22f) : Color.white)
                            : new Color(0.75f, 0.65f, 0.62f, 1f);
                    }
                }
            }
        }
    }
}
