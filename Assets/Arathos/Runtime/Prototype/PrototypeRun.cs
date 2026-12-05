using System;
using System.Collections.Generic;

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
        private readonly List<Move> deck = new List<Move>();
        private readonly List<Move[]> buckets = new List<Move[]>();
        private readonly List<EquipmentItem> inventory = new List<EquipmentItem>();
        private readonly Dictionary<EquipmentSlot, EquipmentItem> equipment = new Dictionary<EquipmentSlot, EquipmentItem>();
        public IReadOnlyList<Move> Deck => deck.AsReadOnly();
        public IReadOnlyList<Move[]> Buckets => buckets.AsReadOnly();
        public IReadOnlyList<EquipmentItem> Inventory => inventory.AsReadOnly();
        public Encounter Encounter { get; private set; }
        public RunScreen Screen { get; private set; } = RunScreen.Map;
        public int PlayerHealth => Encounter == null ? Arathos.Prototype.Encounter.PlayerMaxHealth : Encounter.PlayerHealth;
        public int Money { get; private set; }
        public int MapRow { get; private set; } = -1;
        public int MapColumn { get; private set; } = -1;

        public PrototypeRun(int seed)
        {
            random = new Random(seed);
            deck.AddRange(Encounter.StartingDeck());
            inventory.Add(new EquipmentItem("Training Mask", EquipmentSlot.Head));
            inventory.Add(new EquipmentItem("Training Jacket", EquipmentSlot.Body));
        }

        public bool CollectVictory()
        {
            if (Screen != RunScreen.Combat || Encounter.Result != EncounterResult.Victory) return false;
            Money += RewardMoney;
            buckets.Clear();
            for (int i = 0; i < 3; i++)
            {
                var bucket = new Move[3];
                for (int j = 0; j < 3; j++) bucket[j] = (Move)random.Next(3);
                buckets.Add(bucket);
            }
            Screen = RunScreen.Reward;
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
            if (row == 0) return column >= 0 && column < 4;
            if (row == 1) return column == MapColumn;
            if (row == 2) return column == MapColumn / 2;
            return false;
        }

        public bool Visit(int row, int column)
        {
            if (!CanVisit(row, column)) return false;
            int health = PlayerHealth;
            MapRow = row;
            MapColumn = column;
            string enemyName = row == 2 ? (column == 0 ? "West Boss" : "East Boss") : "Kaiju";
            int enemyHealth = row == 2 ? (column == 0 ? 70 : 80) : 55;
            Encounter = new Encounter(random.Next(), deck, health, enemyName, enemyHealth);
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
