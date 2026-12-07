using System;
using System.Collections.Generic;
using Arathos.Cards;

namespace Arathos.Prototype
{
    public enum RunScreen { Combat, Reward, Map, Complete }
    public enum EquipmentSlot { Head, Body, Hands, Legs, Accessory }

    public sealed class EquipmentItem
    {
        public string Name { get; }
        public EquipmentSlot Slot { get; }
        public EquipmentItem(string name, EquipmentSlot slot) { Name = name; Slot = slot; }
    }

    public sealed class PrototypeRun
    {
        public const int RewardMoney = 25;
        private readonly Random random;
        private readonly List<CardDefinition> deck = new List<CardDefinition>();
        private readonly List<CardDefinition[]> buckets = new List<CardDefinition[]>();
        private readonly List<CardDefinition> rewards = new List<CardDefinition>();
        private readonly List<EncounterDefinition> encounters = new List<EncounterDefinition>();
        private readonly BiomeDefinition[] routeBiomes;
        private readonly List<EquipmentItem> inventory = new List<EquipmentItem>();
        private readonly Dictionary<EquipmentSlot, EquipmentItem> equipment = new Dictionary<EquipmentSlot, EquipmentItem>();
        public IReadOnlyList<CardDefinition> Deck => deck.AsReadOnly();
        public IReadOnlyList<CardDefinition[]> Buckets => buckets.AsReadOnly();
        public IReadOnlyList<EquipmentItem> Inventory => inventory.AsReadOnly();
        public Encounter Encounter { get; private set; }
        public RunScreen Screen { get; private set; } = RunScreen.Map;
        public int PlayerHealth => Encounter == null ? Arathos.Prototype.Encounter.PlayerMaxHealth : Encounter.PlayerHealth;
        public int Money { get; private set; }
        public int MapRow { get; private set; } = -1;
        public int MapColumn { get; private set; } = -1;
        public BiomeDefinition CurrentBiome { get; private set; }

        public PrototypeRun(int seed, IEnumerable<CardDefinition> cards, BiomeDefinition[] routeBiomes = null, IEnumerable<EncounterDefinition> encounters = null)
        {
            random = new Random(seed);
            this.routeBiomes = routeBiomes != null ? (BiomeDefinition[])routeBiomes.Clone() : new BiomeDefinition[0];
            if (encounters != null) this.encounters.AddRange(encounters);
            if (cards == null) throw new ArgumentNullException(nameof(cards));
            foreach (var card in cards)
            {
                if (card == null) throw new ArgumentException("Card catalog contains a missing card.", nameof(cards));
                for (int i = 0; i < card.StartingCopies; i++) deck.Add(card);
                if (card.Lootable) rewards.Add(card);
            }
            if (deck.Count == 0)
                throw new ArgumentException("Card catalog needs at least one starting card.", nameof(cards));
            inventory.Add(new EquipmentItem("Training Mask", EquipmentSlot.Head));
            inventory.Add(new EquipmentItem("Training Jacket", EquipmentSlot.Body));
        }

        public bool CollectVictory()
        {
            if (Screen != RunScreen.Combat || Encounter.Result != EncounterResult.Victory) return false;
            Money += RewardMoney;
            buckets.Clear();
            var available = rewards.FindAll(card => card.AvailableIn(CurrentBiome));
            for (int i = 0; i < 3 && available.Count > 0; i++)
            {
                var bucket = new CardDefinition[3];
                for (int j = 0; j < 3; j++) bucket[j] = available[random.Next(available.Count)];
                buckets.Add(bucket);
            }
            Screen = RunScreen.Reward;
            return true;
        }

        public bool ContinueWithoutReward()
        {
            if (Screen != RunScreen.Reward || buckets.Count != 0) return false;
            Screen = MapRow >= 2 ? RunScreen.Complete : RunScreen.Map;
            return true;
        }

        public bool ChooseBucket(int index)
        {
            if (Screen != RunScreen.Reward || index < 0 || index >= buckets.Count) return false;
            deck.AddRange(buckets[index]);
            Screen = MapRow >= 2 ? RunScreen.Complete : RunScreen.Map;
            return true;
        }

        public bool CanVisit(int row, int column)
        {
            if (Screen != RunScreen.Map || row != MapRow + 1) return false;
            bool valid = row == 0 ? column >= 0 && column < 4 : row == 1 ? column == MapColumn : row == 2 && column == MapColumn / 2;
            if (!valid) return false;
            if (encounters.Count == 0) return true;
            var biome = BiomeFor(row, column);
            return encounters.Exists(e => e != null && e.Boss == (row == 2) && e.AvailableIn(biome));
        }

        private BiomeDefinition BiomeFor(int row, int column)
        {
            int side = row == 2 ? column : column / 2;
            return side >= 0 && side < routeBiomes.Length ? routeBiomes[side] : null;
        }

        public bool Visit(int row, int column)
        {
            if (!CanVisit(row, column)) return false;
            int health = PlayerHealth;
            CurrentBiome = BiomeFor(row, column);
            MapRow = row;
            MapColumn = column;
            string enemyName = row == 2 ? (column == 0 ? "West Boss" : "East Boss") : "Kaiju";
            int enemyHealth = row == 2 ? (column == 0 ? 70 : 80) : 55;
            IReadOnlyList<EnemySpawn> spawns = null;
            if (encounters.Count > 0)
            {
                var matching = encounters.FindAll(e => e != null && e.Boss == (row == 2) && e.AvailableIn(CurrentBiome));
                var selected = matching[random.Next(matching.Count)];
                enemyName = selected.EnemyName;
                enemyHealth = selected.EnemyHealth;
                spawns = selected.Enemies;
            }
            Encounter = new Encounter(random.Next(), deck, health, enemyName, enemyHealth, spawns);
            Screen = RunScreen.Combat;
            return true;
        }

        public EquipmentItem Equipped(EquipmentSlot slot) => equipment.TryGetValue(slot, out var item) ? item : null;

        public bool Equip(int index)
        {
            if (Screen != RunScreen.Map || index < 0 || index >= inventory.Count) return false;
            var item = inventory[index];
            inventory.RemoveAt(index);
            if (equipment.TryGetValue(item.Slot, out var previous)) inventory.Add(previous);
            equipment[item.Slot] = item;
            return true;
        }

        public bool Unequip(EquipmentSlot slot)
        {
            if (Screen != RunScreen.Map || !equipment.TryGetValue(slot, out var item)) return false;
            equipment.Remove(slot);
            inventory.Add(item);
            return true;
        }
    }
}
