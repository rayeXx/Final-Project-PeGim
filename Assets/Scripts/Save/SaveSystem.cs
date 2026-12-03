using System;
using System.IO;
using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Handles 3-slot JSON persistence, Continue metadata, and Checkpoint snapshots (PRD Section 15).
    /// </summary>
    public static class SaveSystem
    {
        public const int MaxSlots = 3;
        private const string LastSlotPrefKey = "QB_LastValidSlot";

        private static string SaveDirectory => Path.Combine(Application.persistentDataPath, "Saves");

        private static string GetSlotPath(int slotIndex)
        {
            int clamped = Mathf.Clamp(slotIndex, 1, MaxSlots);
            return Path.Combine(SaveDirectory, $"slot_{clamped}.json");
        }

        public static bool SlotExists(int slotIndex)
        {
            string path = GetSlotPath(slotIndex);
            if (!File.Exists(path)) return false;

            SaveData data = LoadSlot(slotIndex);
            return data != null && data.isValid;
        }

        public static SaveData LoadSlot(int slotIndex)
        {
            string path = GetSlotPath(slotIndex);
            if (!File.Exists(path)) return null;

            try
            {
                string json = File.ReadAllText(path);
                SaveData data = JsonUtility.FromJson<SaveData>(json);
                if (data != null && data.purchasedUpgrades == null)
                {
                    data.purchasedUpgrades = new int[5];
                }
                return data;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Failed to load slot {slotIndex}: {ex.Message}");
                return null;
            }
        }

        public static void SaveSlot(int slotIndex, SaveData data)
        {
            if (data == null) return;

            if (!Directory.Exists(SaveDirectory))
            {
                Directory.CreateDirectory(SaveDirectory);
            }

            data.slotIndex = Mathf.Clamp(slotIndex, 1, MaxSlots);
            data.isValid = true;
            data.lastSavedTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(GetSlotPath(data.slotIndex), json);

            PlayerPrefs.SetInt(LastSlotPrefKey, data.slotIndex);
            PlayerPrefs.Save();
        }

        public static void DeleteSlot(int slotIndex)
        {
            string path = GetSlotPath(slotIndex);
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            if (PlayerPrefs.GetInt(LastSlotPrefKey, -1) == slotIndex)
            {
                PlayerPrefs.DeleteKey(LastSlotPrefKey);
                PlayerPrefs.Save();
            }
        }

        public static int GetLastValidSlot()
        {
            int last = PlayerPrefs.GetInt(LastSlotPrefKey, -1);
            if (last >= 1 && last <= MaxSlots && SlotExists(last))
            {
                return last;
            }

            for (int i = 1; i <= MaxSlots; i++)
            {
                if (SlotExists(i)) return i;
            }

            return -1;
        }

        public static bool HasAnyValidSave()
        {
            return GetLastValidSlot() != -1;
        }
    }
}
