using UnityEngine;

namespace QuarantineBreach
{
    public enum LootType
    {
        PistolAmmo,
        RifleAmmo,
        ShotgunAmmo,
        Medkit,
        Scrap,
        Key,
        WeaponUnlock,
        VirusData,
        Document
    }

    /// <summary>
    /// Collectible world item (ammo, medkits, scrap, keys, weapons, or story documents) (PRD 10.5 & 12.2).
    /// </summary>
    public class LootPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string itemId = "";
        [SerializeField] private LootType lootType = LootType.PistolAmmo;
        [SerializeField] private int amount = 12;
        [SerializeField] private string keyOrDocumentId = "";
        [SerializeField] private WeaponType weaponToUnlock = WeaponType.AssaultRifle;
        [TextArea(2, 4)]
        [SerializeField] private string displayMessage = "";
        [SerializeField] private string newObjectiveOnPickup = "";

        private bool _collected;

        private void Awake()
        {
            if (string.IsNullOrEmpty(itemId))
            {
                itemId = $"{gameObject.name}_{transform.position.x:F1}_{transform.position.y:F1}";
            }
        }

        private void Start()
        {
            SyncWithCheckpoint();
        }

        public void Configure(string id, LootType type, int qty, string extraId = "", WeaponType unlockType = WeaponType.AssaultRifle, string msg = "", string nextObj = "")
        {
            itemId = id;
            lootType = type;
            amount = qty;
            keyOrDocumentId = extraId;
            weaponToUnlock = unlockType;
            displayMessage = msg;
            newObjectiveOnPickup = nextObj;
        }

        public void SyncWithCheckpoint()
        {
            _collected = GameManager.Instance != null && GameManager.Instance.IsItemCollected(itemId);
            gameObject.SetActive(!_collected);
        }

        public bool CanInteract(PlayerInteraction player) => !_collected;

        public string GetInteractionPrompt(PlayerInteraction player)
        {
            return lootType switch
            {
                LootType.Document => "Press F to Read Document",
                LootType.WeaponUnlock => $"Press F to Take {weaponToUnlock}",
                LootType.Key => "Press F to Take Key",
                _ => $"Press F to Pick Up {lootType}"
            };
        }

        public void Interact(PlayerInteraction player)
        {
            if (_collected) return;

            PlayerInventory inv = player.GetComponent<PlayerInventory>();
            PlayerCombat combat = player.GetComponent<PlayerCombat>();
            if (inv == null) return;

            switch (lootType)
            {
                case LootType.PistolAmmo:
                    inv.AddAmmo(WeaponType.Pistol, amount);
                    HUDController.Instance?.ShowToast($"+{amount} Pistol Ammo");
                    break;
                case LootType.RifleAmmo:
                    inv.AddAmmo(WeaponType.AssaultRifle, amount);
                    HUDController.Instance?.ShowToast($"+{amount} M4 Rifle Ammo");
                    break;
                case LootType.ShotgunAmmo:
                    inv.AddAmmo(WeaponType.Shotgun, amount);
                    HUDController.Instance?.ShowToast($"+{amount} Shotgun Shells");
                    break;
                case LootType.Medkit:
                    if (!inv.AddMedkit(amount))
                    {
                        HUDController.Instance?.ShowToast("Medkit pouch full!");
                        return;
                    }
                    HUDController.Instance?.ShowToast($"+{amount} Medkit");
                    break;
                case LootType.Scrap:
                    inv.AddScrap(amount);
                    HUDController.Instance?.ShowToast($"+{amount} Scrap");
                    break;
                case LootType.Key:
                    inv.AddKey(keyOrDocumentId);
                    HUDController.Instance?.ShowToast(string.IsNullOrEmpty(displayMessage) ? $"Acquired Key: {keyOrDocumentId}" : displayMessage);
                    break;
                case LootType.WeaponUnlock:
                    inv.UnlockWeapon(weaponToUnlock);
                    inv.AddAmmo(weaponToUnlock, amount);
                    combat?.TrySwitchWeapon(weaponToUnlock);
                    HUDController.Instance?.ShowToast(string.IsNullOrEmpty(displayMessage) ? $"Unlocked {weaponToUnlock}!" : displayMessage);
                    break;
                case LootType.VirusData:
                    inv.AddVirusData(keyOrDocumentId);
                    HUDController.Instance?.ShowToast("Secured Virus Data!");
                    break;
                case LootType.Document:
                    HUDController.Instance?.ShowToast(string.IsNullOrEmpty(displayMessage) ? "Note: Evacuation route through the Safehouse." : displayMessage, 4f);
                    break;
            }

            if (!string.IsNullOrEmpty(newObjectiveOnPickup))
            {
                GameManager.Instance?.SetObjective(newObjectiveOnPickup);
            }

            AudioManager.Instance?.PlayPickup();

            if (lootType != LootType.Document)
            {
                _collected = true;
                GameManager.Instance?.RegisterCollectedItem(itemId);
                gameObject.SetActive(false);
            }
        }
    }
}
