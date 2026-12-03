using UnityEngine;
using UnityEngine.UI;

namespace QuarantineBreach
{
    /// <summary>
    /// Minimalist survival-horror Gameplay HUD displaying HP, Ammo, Medkit, Scrap, Objectives, and Prompts (PRD 13.3).
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [Header("Core HUD")]
        [SerializeField] private Slider healthSlider;
        [SerializeField] private Text healthText;
        [SerializeField] private Text weaponText;
        [SerializeField] private Text ammoText;
        [SerializeField] private Text weaponSlotsText;
        [SerializeField] private Text medkitText;
        [SerializeField] private Text scrapText;
        [SerializeField] private Text keysText;
        [SerializeField] private Text objectiveText;

        [Header("Prompts & Feedback")]
        [SerializeField] private GameObject promptPanel;
        [SerializeField] private Text promptText;
        [SerializeField] private GameObject progressPanel;
        [SerializeField] private Slider progressSlider;
        [SerializeField] private Text progressText;
        [SerializeField] private Text toastText;
        [SerializeField] private GameObject deathOverlay;

        private PlayerHealth _playerHealth;
        private PlayerInventory _playerInventory;
        private PlayerCombat _playerCombat;
        private float _toastTimer;

        private void Awake()
        {
            Instance = this;
            if (promptPanel != null) promptPanel.SetActive(false);
            if (progressPanel != null) progressPanel.SetActive(false);
            if (toastText != null) toastText.gameObject.SetActive(false);
            if (deathOverlay != null) deathOverlay.SetActive(false);
        }

        private void Start()
        {
            CachePlayer();
            KeyBindingManager.OnBindingsChanged += RefreshAll;
            RefreshAll();
        }

        private void OnDestroy()
        {
            KeyBindingManager.OnBindingsChanged -= RefreshAll;
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && toastText != null)
                {
                    toastText.gameObject.SetActive(false);
                }
            }
        }

        public void BindReferences(
            Slider hpSlider,
            Text hpText,
            Text wpnText,
            Text amText,
            Text slotsText,
            Text medText,
            Text scrText,
            Text keyTxt,
            Text objText,
            GameObject pPanel,
            Text pText,
            GameObject progPanel,
            Slider progSlider,
            Text progText,
            Text tstText,
            GameObject dOverlay)
        {
            healthSlider = hpSlider;
            healthText = hpText;
            weaponText = wpnText;
            ammoText = amText;
            weaponSlotsText = slotsText;
            medkitText = medText;
            scrapText = scrText;
            keysText = keyTxt;
            objectiveText = objText;
            promptPanel = pPanel;
            promptText = pText;
            progressPanel = progPanel;
            progressSlider = progSlider;
            progressText = progText;
            toastText = tstText;
            deathOverlay = dOverlay;
        }

        private void CachePlayer()
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                _playerHealth = p.GetComponent<PlayerHealth>();
                _playerInventory = p.GetComponent<PlayerInventory>();
                _playerCombat = p.GetComponent<PlayerCombat>();
            }
        }

        public void RefreshAll()
        {
            if (_playerHealth == null) CachePlayer();

            if (_playerHealth != null)
            {
                if (healthSlider != null)
                {
                    healthSlider.maxValue = _playerHealth.MaxHealth;
                    healthSlider.value = _playerHealth.CurrentHealth;
                }
                if (healthText != null)
                {
                    healthText.text = $"HP  {Mathf.CeilToInt(_playerHealth.CurrentHealth)} / {Mathf.CeilToInt(_playerHealth.MaxHealth)}";
                }
            }

            if (_playerCombat != null && _playerCombat.ActiveWeapon != null && _playerInventory != null)
            {
                WeaponData active = _playerCombat.ActiveWeapon;
                int mag = _playerCombat.CurrentMagazineAmmo;
                int reserve = _playerInventory.GetReserveAmmo(active.weaponType);

                if (weaponText != null) weaponText.text = active.displayName.ToUpperInvariant();
                if (ammoText != null) ammoText.text = $"{mag} / {reserve}";
            }

            if (_playerInventory != null)
            {
                string medKey = KeyBindingManager.GetShortLabel(GameAction.UseMedkit);
                if (medkitText != null) medkitText.text = $"MEDKIT [{medKey}]: {_playerInventory.Medkits}/{_playerInventory.MaxMedkits}";
                if (scrapText != null) scrapText.text = $"SCRAP: {_playerInventory.Scrap}";

                if (weaponSlotsText != null)
                {
                    string k1 = KeyBindingManager.GetShortLabel(GameAction.Weapon1);
                    string k2 = KeyBindingManager.GetShortLabel(GameAction.Weapon2);
                    string k3 = KeyBindingManager.GetShortLabel(GameAction.Weapon3);
                    string kKnife = KeyBindingManager.GetShortLabel(GameAction.Knife);

                    string s1 = _playerCombat != null && _playerCombat.ActiveWeapon != null && _playerCombat.ActiveWeapon.weaponType == WeaponType.Pistol ? $"[{k1}] *PISTOL*" : $"[{k1}] Pistol";
                    string s2 = _playerInventory.IsWeaponUnlocked(WeaponType.AssaultRifle)
                        ? (_playerCombat != null && _playerCombat.ActiveWeapon != null && _playerCombat.ActiveWeapon.weaponType == WeaponType.AssaultRifle ? $"[{k2}] *M4*" : $"[{k2}] M4")
                        : $"[{k2}] ---";
                    string s3 = _playerInventory.IsWeaponUnlocked(WeaponType.Shotgun)
                        ? (_playerCombat != null && _playerCombat.ActiveWeapon != null && _playerCombat.ActiveWeapon.weaponType == WeaponType.Shotgun ? $"[{k3}] *SHOTGUN*" : $"[{k3}] Shotgun")
                        : $"[{k3}] ---";
                    weaponSlotsText.text = $"{s1}   {s2}   {s3}   |   [{kKnife}] Knife";
                }

                if (keysText != null)
                {
                    var keys = _playerInventory.GetOwnedKeys();
                    keysText.text = keys.Count > 0 ? $"KEYS: {string.Join(", ", keys)}" : "KEYS: None";
                }
            }
        }

        public void SetObjective(string text)
        {
            if (objectiveText != null && !string.IsNullOrEmpty(text))
            {
                objectiveText.text = $"OBJECTIVE: {text}";
            }
        }

        public void SetInteractionPrompt(string prompt)
        {
            if (promptPanel == null || promptText == null) return;
            bool show = !string.IsNullOrEmpty(prompt);
            promptPanel.SetActive(show);
            if (show) promptText.text = prompt;
        }

        public void SetActionProgress(string label, float normalizedProgress)
        {
            if (progressPanel == null) return;
            progressPanel.SetActive(true);
            if (progressText != null) progressText.text = label;
            if (progressSlider != null) progressSlider.value = Mathf.Clamp01(normalizedProgress);
        }

        public void HideActionProgress()
        {
            if (progressPanel != null) progressPanel.SetActive(false);
        }

        public void ShowToast(string message, float duration = 2.2f)
        {
            if (toastText == null || string.IsNullOrEmpty(message)) return;
            toastText.text = message;
            toastText.gameObject.SetActive(true);
            _toastTimer = duration;
        }

        public void ShowDeathScreen(bool show)
        {
            if (deathOverlay != null) deathOverlay.SetActive(show);
        }
    }
}
