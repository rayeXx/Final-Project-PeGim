using System;
using System.Collections.Generic;
using UnityEngine;

namespace QuarantineBreach
{
    public enum UpgradeType
    {
        MaxHealth = 0,
        MagazineCapacity = 1,
        ReloadSpeed = 2,
        WeaponDamage = 3,
        MedkitCapacity = 4
    }

    /// <summary>
    /// Full serializable snapshot for Quarantine Breach save slots and checkpoints (PRD 19.5).
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int slotIndex = 1;
        public bool isValid = false;
        public string lastSavedTimestamp = "";
        public float playTimeSeconds = 0f;

        public string chapter = "Chapter1";
        public string checkpointID = "Start";
        public Vector3 checkpointPosition = Vector3.zero;
        public string currentObjective = "Find a way out of the city.";

        public float playerHealth = 100f;
        public float maxPlayerHealth = 100f;

        public int pistolMag = 12;
        public int pistolAmmo = 24;
        public int rifleMag = 30;
        public int rifleAmmo = 0;
        public int shotgunMag = 6;
        public int shotgunAmmo = 0;

        public int medkit = 1;
        public int maxMedkit = 3;
        public int scrap = 0;

        public string activeWeapon = "pistol";

        public List<string> unlockedWeapons = new List<string> { "pistol" };
        public List<string> collectedItems = new List<string>();
        public List<string> keysOwned = new List<string>();
        public List<string> completedPuzzles = new List<string>();
        public List<string> unlockedDoors = new List<string>();
        public List<string> activatedGenerators = new List<string>();
        public List<string> defeatedEnemies = new List<string>();

        // Indexed by UpgradeType enum int value (5 entries)
        public int[] purchasedUpgrades = new int[5];

        public SaveData Clone()
        {
            string json = JsonUtility.ToJson(this);
            return JsonUtility.FromJson<SaveData>(json);
        }

        public static SaveData CreateNewGameData(int slot)
        {
            return new SaveData
            {
                slotIndex = slot,
                isValid = true,
                lastSavedTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                playTimeSeconds = 0f,
                chapter = "Chapter1",
                checkpointID = "Start",
                checkpointPosition = new Vector3(-27f, -1.5f, 0f),
                currentObjective = "Search the outskirts and find a key to enter the guardhouse.",
                playerHealth = 100f,
                maxPlayerHealth = 100f,
                pistolMag = 12,
                pistolAmmo = 24,
                rifleMag = 30,
                rifleAmmo = 0,
                shotgunMag = 6,
                shotgunAmmo = 0,
                medkit = 1,
                maxMedkit = 3,
                scrap = 15,
                activeWeapon = "pistol",
                unlockedWeapons = new List<string> { "pistol" },
                collectedItems = new List<string>(),
                keysOwned = new List<string>(),
                completedPuzzles = new List<string>(),
                unlockedDoors = new List<string>(),
                activatedGenerators = new List<string>(),
                defeatedEnemies = new List<string>(),
                purchasedUpgrades = new int[5]
            };
        }
    }
}
