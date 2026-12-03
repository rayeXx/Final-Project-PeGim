using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace QuarantineBreach
{
    /// <summary>
    /// Searchable crate or locker yielding ammo, scrap, or medkits (PRD 5.3 & 10.2).
    /// </summary>
    public class LootContainer : MonoBehaviour, IInteractable
    {
        [SerializeField] private string containerId = "";
        [SerializeField] private int pistolAmmoReward = 8;
        [SerializeField] private int rifleAmmoReward = 0;
        [SerializeField] private int scrapReward = 15;
        [SerializeField] private int medkitReward = 0;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Light2D highlightLight;

        private bool _opened;

        private void Awake()
        {
            if (string.IsNullOrEmpty(containerId))
            {
                containerId = $"Container_{transform.position.x:F1}_{transform.position.y:F1}";
            }
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            SyncWithCheckpoint();
        }

        public void Configure(string id, int pistolAmmo, int rifleAmmo, int scrap, int medkit, Light2D light = null)
        {
            containerId = id;
            pistolAmmoReward = pistolAmmo;
            rifleAmmoReward = rifleAmmo;
            scrapReward = scrap;
            medkitReward = medkit;
            if (light != null) highlightLight = light;
        }

        public void SyncWithCheckpoint()
        {
            _opened = GameManager.Instance != null && GameManager.Instance.IsItemCollected(containerId);
            UpdateVisual();
        }

        public bool CanInteract(PlayerInteraction player) => !_opened;

        public string GetInteractionPrompt(PlayerInteraction player) => "Press F to Search Container";

        public void Interact(PlayerInteraction player)
        {
            if (_opened) return;

            PlayerInventory inv = player.GetComponent<PlayerInventory>();
            if (inv == null) return;

            if (pistolAmmoReward > 0) inv.AddAmmo(WeaponType.Pistol, pistolAmmoReward);
            if (rifleAmmoReward > 0) inv.AddAmmo(WeaponType.AssaultRifle, rifleAmmoReward);
            if (scrapReward > 0) inv.AddScrap(scrapReward);
            if (medkitReward > 0) inv.AddMedkit(medkitReward);

            _opened = true;
            GameManager.Instance?.RegisterCollectedItem(containerId);
            AudioManager.Instance?.PlayPickup();
            UpdateVisual();

            HUDController.Instance?.ShowToast($"Found: {(pistolAmmoReward > 0 ? $"+{pistolAmmoReward} Ammo " : "")}{(rifleAmmoReward > 0 ? $"+{rifleAmmoReward} Rifle " : "")}{(scrapReward > 0 ? $"+{scrapReward} Scrap " : "")}{(medkitReward > 0 ? $"+{medkitReward} Medkit" : "")}".Trim());
        }

        private void UpdateVisual()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = _opened ? new Color(0.35f, 0.35f, 0.35f, 0.7f) : Color.white;
            }
            if (highlightLight != null)
            {
                highlightLight.enabled = !_opened;
            }
        }
    }
}
