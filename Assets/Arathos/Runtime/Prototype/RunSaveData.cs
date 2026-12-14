using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arathos.Prototype
{
    [Serializable]
    public sealed class SavedEquipmentItem
    {
        public string id;
        public string name;
        public EquipmentSlot slot;
        public bool equipped;
    }

    [Serializable]
    public sealed class SavedBucket
    {
        public RewardRarity rarity;
        public List<string> cards = new List<string>();
    }

    [Serializable]
    public sealed class SavedCardInstance
    {
        public string instanceId;
        public string definitionId;
    }

    [Serializable]
    public sealed class RunSaveData
    {
        public int version = 4;
        public int seed;
        public RunScreen screen;
        public int health;
        public int money;
        public int rewardMoney;
        public int mapRow;
        public int mapColumn;
        public string encounterId;
        public string legacyEnemyName;
        public int legacyEnemyHealth;
        public int encounterSeed;
        public List<int> randomBounds = new List<int>();
        public List<string> deck = new List<string>();
        public List<SavedCardInstance> cardInstances = new List<SavedCardInstance>();
        public List<SavedEquipmentItem> items = new List<SavedEquipmentItem>();
        public List<string> activeConsumables = new List<string>();
        public List<string> relics = new List<string>();
        public List<SavedBucket> buckets = new List<SavedBucket>();
    }

    public static class RunSaveStore
    {
        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "run-save.json");

        public static void Write(string path, RunSaveData data, bool preserveExistingBackup = false)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            string fullPath = Path.GetFullPath(path);
            string folder = Path.GetDirectoryName(fullPath);
            Directory.CreateDirectory(folder);
            string temporary = fullPath + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
            if (File.Exists(fullPath)) File.Replace(temporary, fullPath, preserveExistingBackup ? null : fullPath + ".bak");
            else File.Move(temporary, fullPath);
        }

        public static RunSaveData Read(string path)
        {
            string json = File.ReadAllText(path);
            var data = JsonUtility.FromJson<RunSaveData>(json);
            if (data == null || data.version < 1 || data.version > 4) throw new InvalidDataException("Save version is missing or unsupported.");
            return data;
        }
    }
}
