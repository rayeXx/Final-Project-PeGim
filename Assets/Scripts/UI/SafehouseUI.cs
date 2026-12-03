using UnityEngine;
using UnityEngine.UI;

namespace QuarantineBreach
{
    /// <summary>
    /// Safehouse Upgrade Station & Medical Supplies UI using Scrap (PRD 11.3 & 11.4).
    /// </summary>
    public class SafehouseUI : MonoBehaviour
    {
        public static SafehouseUI Instance { get; private set; }

        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text scrapHeaderText;
        [SerializeField] private Text statusText;
        [SerializeField] private Text[] upgradeButtonLabels;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        private const int MedkitCost = 25;
        private PlayerInventory _inventory;
        private PlayerHealth _health;

        private void Awake()
        {
            Instance = this;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void BindUI(GameObject root, Text scrapText, Text infoText, Text[] labels)
        {
            panelRoot = root;
            scrapHeaderText = scrapText;
            statusText = infoText;
            upgradeButtonLabels = labels;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void Open()
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                _inventory = p.GetComponent<PlayerInventory>();
                _health = p.GetComponent<PlayerHealth>();
            }

            if (panelRoot != null) panelRoot.SetActive(true);
            GameManager.Instance?.SetState(GameState.SafehouseUI);
            RefreshUI();
        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            GameManager.Instance?.SetState(GameState.Playing);
            HUDController.Instance?.RefreshAll();
        }

        public void BuyMedkit()
        {
            if (_inventory == null) return;

            if (_inventory.Medkits >= _inventory.MaxMedkits)
            {
                SetStatus("Medkit capacity is full!");
                return;
            }

            if (!_inventory.SpendScrap(MedkitCost))
            {
                SetStatus($"Need {MedkitCost} Scrap!");
                return;
            }

            _inventory.AddMedkit(1);
            AudioManager.Instance?.PlayPickup();
            SetStatus("Purchased +1 Medkit.");
            RefreshUI();
        }

        public void PurchaseUpgrade(int upgradeIndex)
        {
            if (_inventory == null) return;

            UpgradeType type = (UpgradeType)upgradeIndex;
            int level = _inventory.GetUpgradeLevel(type);
            int maxLevel = 3;
            if (level >= maxLevel)
            {
                SetStatus($"{type} is already MAX level!");
                return;
            }

            int cost = GetUpgradeCost(type, level);
            if (!_inventory.SpendScrap(cost))
            {
                SetStatus($"Need {cost} Scrap for {type}!");
                return;
            }

            _inventory.IncrementUpgradeLevel(type);
            if (type == UpgradeType.MaxHealth && _health != null)
            {
                _health.OnMaxHealthUpgraded(20f);
            }

            AudioManager.Instance?.PlayGenerator();
            SetStatus($"Upgraded {type} to Lv.{level + 1}!");
            RefreshUI();
        }

        private static int GetUpgradeCost(UpgradeType type, int currentLevel)
        {
            int baseCost = type switch
            {
                UpgradeType.WeaponDamage => 40,
                UpgradeType.MedkitCapacity => 35,
                _ => 30
            };
            return baseCost + currentLevel * 20;
        }

        private void RefreshUI()
        {
            if (_inventory == null) return;
            if (scrapHeaderText != null)
            {
                scrapHeaderText.text = $"SAFEHOUSE WORKBENCH  |  SCRAP: {_inventory.Scrap}";
            }

            if (upgradeButtonLabels == null) return;

            string[] names =
            {
                "Max HP (+20)",
                "Magazine Cap (+20%)",
                "Reload Speed (+12%)",
                "Weapon Damage (+15%)",
                "Medkit Cap (+1)"
            };

            for (int i = 0; i < 5 && i < upgradeButtonLabels.Length; i++)
            {
                if (upgradeButtonLabels[i] == null) continue;
                UpgradeType t = (UpgradeType)i;
                int lvl = _inventory.GetUpgradeLevel(t);
                upgradeButtonLabels[i].text = lvl >= 3
                    ? $"{names[i]} [MAX]"
                    : $"{names[i]} Lv.{lvl}/3 — {GetUpgradeCost(t, lvl)} Scrap";
            }

            if (upgradeButtonLabels.Length > 5 && upgradeButtonLabels[5] != null)
            {
                upgradeButtonLabels[5].text = $"Buy Medkit ({_inventory.Medkits}/{_inventory.MaxMedkits}) — {MedkitCost} Scrap";
            }
        }

        private void SetStatus(string msg)
        {
            if (statusText != null) statusText.text = msg;
        }
    }
}
