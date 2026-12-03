using System.Collections.Generic;
using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Stores Arya's unlocked weapons, ammo reserves, medkits, scrap, keys, virus data, and upgrades (PRD Section 10).
    /// </summary>
    public class PlayerInventory : MonoBehaviour
    {
        [Header("Starting Resources")]
        [SerializeField] private int startingPistolAmmo = 24;
        [SerializeField] private int startingMedkits = 1;
        [SerializeField] private int baseMaxMedkits = 3;
        [SerializeField] private int startingScrap = 15;

        private readonly HashSet<string> _unlockedWeapons = new HashSet<string> { "pistol" };
        private readonly HashSet<string> _keysOwned = new HashSet<string>();
        private readonly HashSet<string> _collectedStoryItems = new HashSet<string>();

        public int PistolReserveAmmo { get; private set; }
        public int RifleReserveAmmo { get; private set; }
        public int ShotgunReserveAmmo { get; private set; }
        public int Medkits { get; private set; }
        public int MaxMedkits => baseMaxMedkits + GetUpgradeLevel(UpgradeType.MedkitCapacity);
        public int Scrap { get; private set; }
        public int VirusDataCount { get; private set; }

        private int[] _upgradeLevels = new int[5];

        private void Awake()
        {
            PistolReserveAmmo = startingPistolAmmo;
            Medkits = startingMedkits;
            Scrap = startingScrap;
        }

        public bool IsWeaponUnlocked(WeaponType type)
        {
            return _unlockedWeapons.Contains(WeaponTypeToId(type));
        }

        public void UnlockWeapon(WeaponType type)
        {
            _unlockedWeapons.Add(WeaponTypeToId(type));
            HUDController.Instance?.RefreshAll();
        }

        public int GetReserveAmmo(WeaponType type)
        {
            return type switch
            {
                WeaponType.Pistol => PistolReserveAmmo,
                WeaponType.AssaultRifle => RifleReserveAmmo,
                WeaponType.Shotgun => ShotgunReserveAmmo,
                _ => 0
            };
        }

        public void AddAmmo(WeaponType type, int amount)
        {
            if (amount <= 0) return;
            switch (type)
            {
                case WeaponType.Pistol:
                    PistolReserveAmmo += amount;
                    break;
                case WeaponType.AssaultRifle:
                    RifleReserveAmmo += amount;
                    break;
                case WeaponType.Shotgun:
                    ShotgunReserveAmmo += amount;
                    break;
            }
            HUDController.Instance?.RefreshAll();
        }

        public int ConsumeReserveAmmo(WeaponType type, int requested)
        {
            int available = GetReserveAmmo(type);
            int taken = Mathf.Min(available, requested);
            switch (type)
            {
                case WeaponType.Pistol:
                    PistolReserveAmmo -= taken;
                    break;
                case WeaponType.AssaultRifle:
                    RifleReserveAmmo -= taken;
                    break;
                case WeaponType.Shotgun:
                    ShotgunReserveAmmo -= taken;
                    break;
            }
            HUDController.Instance?.RefreshAll();
            return taken;
        }

        public bool AddMedkit(int amount = 1)
        {
            if (Medkits >= MaxMedkits) return false;
            Medkits = Mathf.Min(MaxMedkits, Medkits + amount);
            HUDController.Instance?.RefreshAll();
            return true;
        }

        public bool ConsumeMedkit()
        {
            if (Medkits <= 0) return false;
            Medkits--;
            HUDController.Instance?.RefreshAll();
            return true;
        }

        public void AddScrap(int amount)
        {
            Scrap += Mathf.Max(0, amount);
            HUDController.Instance?.RefreshAll();
        }

        public bool SpendScrap(int cost)
        {
            if (Scrap < cost) return false;
            Scrap -= cost;
            HUDController.Instance?.RefreshAll();
            return true;
        }

        public void AddKey(string keyId)
        {
            if (!string.IsNullOrEmpty(keyId))
            {
                _keysOwned.Add(keyId);
                HUDController.Instance?.RefreshAll();
            }
        }

        public bool HasKey(string keyId) => _keysOwned.Contains(keyId);

        public void AddVirusData(string dataId)
        {
            if (_collectedStoryItems.Add(dataId))
            {
                VirusDataCount++;
                HUDController.Instance?.RefreshAll();
            }
        }

        public int GetUpgradeLevel(UpgradeType type)
        {
            int idx = (int)type;
            if (idx < 0 || idx >= _upgradeLevels.Length) return 0;
            return _upgradeLevels[idx];
        }

        public void IncrementUpgradeLevel(UpgradeType type)
        {
            int idx = (int)type;
            if (idx >= 0 && idx < _upgradeLevels.Length)
            {
                _upgradeLevels[idx]++;
                HUDController.Instance?.RefreshAll();
            }
        }

        public float GetDamageMultiplier() => 1f + GetUpgradeLevel(UpgradeType.WeaponDamage) * 0.15f;
        public float GetMagazineMultiplier() => 1f + GetUpgradeLevel(UpgradeType.MagazineCapacity) * 0.20f;
        public float GetReloadTimeMultiplier() => Mathf.Max(0.45f, 1f - GetUpgradeLevel(UpgradeType.ReloadSpeed) * 0.12f);

        public IReadOnlyCollection<string> GetOwnedKeys() => _keysOwned;

        public void WriteToSaveData(SaveData data)
        {
            data.pistolAmmo = PistolReserveAmmo;
            data.rifleAmmo = RifleReserveAmmo;
            data.shotgunAmmo = ShotgunReserveAmmo;
            data.medkit = Medkits;
            data.scrap = Scrap;
            data.unlockedWeapons = new List<string>(_unlockedWeapons);
            data.keysOwned = new List<string>(_keysOwned);
            data.purchasedUpgrades = (int[])_upgradeLevels.Clone();
        }

        public void LoadFromSaveData(SaveData data)
        {
            if (data == null) return;

            PistolReserveAmmo = data.pistolAmmo;
            RifleReserveAmmo = data.rifleAmmo;
            ShotgunReserveAmmo = data.shotgunAmmo;
            Medkits = data.medkit;
            Scrap = data.scrap;

            _unlockedWeapons.Clear();
            if (data.unlockedWeapons != null && data.unlockedWeapons.Count > 0)
            {
                foreach (string w in data.unlockedWeapons) _unlockedWeapons.Add(w);
            }
            else
            {
                _unlockedWeapons.Add("pistol");
            }

            _keysOwned.Clear();
            if (data.keysOwned != null)
            {
                foreach (string k in data.keysOwned) _keysOwned.Add(k);
            }

            if (data.purchasedUpgrades != null && data.purchasedUpgrades.Length == 5)
            {
                _upgradeLevels = (int[])data.purchasedUpgrades.Clone();
            }
            else
            {
                _upgradeLevels = new int[5];
            }
        }

        public static string WeaponTypeToId(WeaponType type)
        {
            return type switch
            {
                WeaponType.Pistol => "pistol",
                WeaponType.AssaultRifle => "rifle",
                WeaponType.Shotgun => "shotgun",
                _ => "pistol"
            };
        }

        public static WeaponType IdToWeaponType(string id)
        {
            return id switch
            {
                "rifle" => WeaponType.AssaultRifle,
                "shotgun" => WeaponType.Shotgun,
                _ => WeaponType.Pistol
            };
        }
    }
}
