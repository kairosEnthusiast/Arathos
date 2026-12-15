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
        public ItemDefinition Definition { get; }
        public EquipmentItem(ItemDefinition definition) { Definition = definition ?? throw new ArgumentNullException(nameof(definition)); Name = definition.DisplayName; Slot = definition.Slot; }
        public EquipmentItem(string name, EquipmentSlot slot) { Name = name; Slot = slot; }
    }

    public sealed partial class PrototypeRun
    {
        public const int RewardMoney = 25;
        private readonly Random random;
        private readonly int runSeed;
        private readonly List<int> randomBounds = new List<int>();
        private readonly List<CardDefinition> deck = new List<CardDefinition>();
        private readonly List<string> cardInstanceIds = new List<string>();
        private readonly List<CardDefinition[]> buckets = new List<CardDefinition[]>();
        private readonly List<RewardRarity> bucketRarities = new List<RewardRarity>();
        private readonly List<CardDefinition> rewards = new List<CardDefinition>();
        private readonly List<CardDefinition> catalog = new List<CardDefinition>();
        private readonly List<EncounterDefinition> encounters = new List<EncounterDefinition>();
        private readonly BiomeDefinition[] routeBiomes;
        private readonly List<EquipmentItem> inventory = new List<EquipmentItem>();
        private readonly Dictionary<EquipmentSlot, EquipmentItem> equipment = new Dictionary<EquipmentSlot, EquipmentItem>();
        public const int ConsumableSlotCount = 3;
        private readonly EquipmentItem[] consumables = new EquipmentItem[ConsumableSlotCount];
        private readonly EquipmentItem[] battleStartConsumables = new EquipmentItem[ConsumableSlotCount];
        private readonly HashSet<Combatant> rewardedEnemies = new HashSet<Combatant>();
        private readonly List<EnemyRewardPool> defeatedRewardPools = new List<EnemyRewardPool>();
        private readonly List<string> relics = new List<string>();
        private int storedHealth = Arathos.Prototype.Encounter.PlayerMaxHealth;
        private int battleStartHealth, battleStartMoney, encounterSeed;
        private EncounterDefinition selectedEncounter;
        private bool usesDefinedRewardPools;
        public IReadOnlyList<CardDefinition> Deck => deck.AsReadOnly();
        public IReadOnlyList<CardDefinition[]> Buckets => buckets.AsReadOnly();
        public IReadOnlyList<RewardRarity> BucketRarities => bucketRarities.AsReadOnly();
        public IReadOnlyList<string> Relics => relics.AsReadOnly();
        public IReadOnlyList<EquipmentItem> Inventory => inventory.AsReadOnly();
        public Encounter Encounter { get; private set; }
        public RunScreen Screen { get; private set; } = RunScreen.Map;
        public int PlayerHealth => Screen == RunScreen.Combat && Encounter != null ? Encounter.PlayerHealth : storedHealth;
        public int PlayerMaxHealth
        {
            get
            {
                int total = Arathos.Prototype.Encounter.PlayerMaxHealth;
                var counts = new Dictionary<ItemSetDefinition, int>();
                foreach (var item in equipment.Values)
                {
                    if (item.Definition == null) continue;
                    total = checked(total + item.Definition.MaxHealthBonus);
                    var set = item.Definition.EquipmentSet;
                    if (set != null) { counts.TryGetValue(set, out int count); counts[set] = count + 1; }
                }
                foreach (var pair in counts)
                    foreach (var bonus in pair.Key.Bonuses)
                    {
                        if (bonus == null || bonus.RequiredPieces < 1 || bonus.MaxHealthBonus < 0) throw new InvalidOperationException("Equipment set has an invalid bonus.");
                        if (pair.Value >= bonus.RequiredPieces) total = checked(total + bonus.MaxHealthBonus);
                    }
                return total;
            }
        }
        public int Money { get; private set; }
        public int LastRewardMoney { get; private set; }
        public int MapRow { get; private set; } = -1;
        public int MapColumn { get; private set; } = -1;
        public BiomeDefinition CurrentBiome { get; private set; }

        public PrototypeRun(int seed, IEnumerable<CardDefinition> cards, BiomeDefinition[] routeBiomes = null, IEnumerable<EncounterDefinition> encounters = null, bool allowEmptyStarter = false, IEnumerable<ItemDefinition> itemDefinitions = null)
        {
            random = new Random(seed);
            runSeed = seed;
            this.routeBiomes = routeBiomes != null ? (BiomeDefinition[])routeBiomes.Clone() : new BiomeDefinition[0];
            if (encounters != null) this.encounters.AddRange(encounters);
            if (cards == null) throw new ArgumentNullException(nameof(cards));
            foreach (var card in cards)
            {
                if (card == null) throw new ArgumentException("Card catalog contains a missing card.", nameof(cards));
                catalog.Add(card);
                for (int i = 0; i < card.StartingCopies; i++) AddCardCopy(card);
                if (card.Lootable) rewards.Add(card);
            }
            if (deck.Count == 0 && !allowEmptyStarter)
                throw new ArgumentException("Card catalog needs at least one starting card.", nameof(cards));
            inventory.Add(new EquipmentItem("Training Mask", EquipmentSlot.Head));
            inventory.Add(new EquipmentItem("Training Jacket", EquipmentSlot.Body));
            if (itemDefinitions != null) foreach (var item in itemDefinitions) { if (item == null) throw new ArgumentException("Missing item definition."); for (int i = 0; i < item.StartingCopies; i++) inventory.Add(new EquipmentItem(item)); }
        }

        public bool CollectVictory()
        {
            if (Screen != RunScreen.Combat || Encounter.Result != EncounterResult.Victory) return false;
            foreach (var id in Encounter.BanishedInstanceIds)
            {
                int index = cardInstanceIds.IndexOf(id);
                if (index < 0) throw new InvalidOperationException("Banished card instance is missing from the run deck.");
                cardInstanceIds.RemoveAt(index); deck.RemoveAt(index);
            }
            RefreshCombatRewards();
            storedHealth = Encounter.PlayerHealth;
            buckets.Clear();
            bucketRarities.Clear();
            for (int i = 0; i < 3; i++)
            {
                var pools = defeatedRewardPools.FindAll(pool => pool != null && pool.Weight > 0 && EligibleCards(pool).Count > 0);
                List<CardDefinition> available;
                RewardRarity rarity;
                if (pools.Count > 0)
                {
                    int total = 0;
                    foreach (var pool in pools) total += pool.Weight;
                    int roll = NextChoice(total);
                    var selectedPool = pools[0];
                    foreach (var pool in pools) { roll -= pool.Weight; if (roll < 0) { selectedPool = pool; break; } }
                    available = EligibleCards(selectedPool);
                    rarity = selectedPool.Rarity;
                }
                else if (!usesDefinedRewardPools)
                {
                    available = rewards.FindAll(card => card.AvailableIn(CurrentBiome));
                    rarity = RewardRarity.Common;
                }
                else break;
                if (available.Count == 0) break;
                var bucket = new CardDefinition[3];
                var profile = DeckProfile.FromDeck(deck);
                for (int j = 0; j < 3; j++)
                {
                    int totalWeight = 0;
                    foreach (var card in available) totalWeight += profile.WeightFor(card);
                    int pick = NextChoice(totalWeight);
                    foreach (var card in available) { pick -= profile.WeightFor(card); if (pick < 0) { bucket[j] = card; break; } }
                }
                buckets.Add(bucket);
                bucketRarities.Add(rarity);
            }
            Screen = RunScreen.Reward;
            return true;
        }

        private List<CardDefinition> EligibleCards(EnemyRewardPool pool)
        {
            var available = new List<CardDefinition>();
            foreach (var card in pool.Cards)
                if (card != null && card.Lootable && card.AvailableIn(CurrentBiome) && catalog.Contains(card)) available.Add(card);
            return available;
        }

        public void RefreshCombatRewards()
        {
            if (Screen != RunScreen.Combat || Encounter == null) return;
            foreach (var enemy in Encounter.Enemies)
            {
                if (enemy.Alive || !rewardedEnemies.Add(enemy)) continue;
                int amount = enemy.Definition != null ? Math.Max(0, enemy.Definition.MoneyReward) : RewardMoney;
                Money += amount;
                LastRewardMoney += amount;
                if (enemy.Definition != null) { usesDefinedRewardPools = true; defeatedRewardPools.AddRange(enemy.Definition.RewardPools); }
            }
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
            foreach (var card in buckets[index]) AddCardCopy(card);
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
            battleStartHealth = health;
            battleStartMoney = Money;
            Array.Copy(consumables, battleStartConsumables, ConsumableSlotCount);
            rewardedEnemies.Clear(); defeatedRewardPools.Clear(); usesDefinedRewardPools = false; LastRewardMoney = 0;
            CurrentBiome = BiomeFor(row, column);
            MapRow = row;
            MapColumn = column;
            string enemyName = row == 2 ? (column == 0 ? "West Boss" : "East Boss") : "Kaiju";
            int enemyHealth = row == 2 ? (column == 0 ? 70 : 80) : 55;
            IReadOnlyList<EnemySpawn> spawns = null;
            if (encounters.Count > 0)
            {
                var matching = encounters.FindAll(e => e != null && e.Boss == (row == 2) && e.AvailableIn(CurrentBiome));
                var selected = matching[NextChoice(matching.Count)];
                selectedEncounter = selected;
                enemyName = selected.EnemyName;
                enemyHealth = selected.EnemyHealth;
                spawns = selected.Enemies;
            }
            else selectedEncounter = null;
            encounterSeed = NextSeed();
            Encounter = CreateEncounter(encounterSeed, health, enemyName, enemyHealth, spawns);
            Screen = RunScreen.Combat;
            return true;
        }

        private Encounter CreateEncounter(int seed, int health, string enemyName, int enemyHealth, IReadOnlyList<EnemySpawn> spawns)
        {
            var effects = new List<ItemEffectEntry>();
            var triggers = new List<TriggeredEffect>();
            var combatDeck = new List<CardDefinition>(deck);
            var combatIds = new List<string>(cardInstanceIds);
            var setCounts = new Dictionary<ItemSetDefinition, int>();
            var setsInSlotOrder = new List<ItemSetDefinition>();
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
                if (equipment.TryGetValue(slot, out var item) && item.Definition != null)
                {
                    effects.AddRange(item.Definition.CombatStartEffects); triggers.AddRange(item.Definition.TriggeredEffects);
                    var set = item.Definition.EquipmentSet;
                    if (set != null)
                    {
                        if (!setCounts.ContainsKey(set)) { setCounts.Add(set, 0); setsInSlotOrder.Add(set); }
                        setCounts[set]++;
                    }
                    foreach (var granted in item.Definition.GrantedCards)
                    {
                        if (granted == null || granted.Card == null || granted.Copies < 1) throw new ArgumentException("Equipment has an invalid granted card.");
                        for (int i = 0; i < granted.Copies; i++) { combatDeck.Add(granted.Card); combatIds.Add(null); }
                    }
                }
            foreach (var set in setsInSlotOrder)
                foreach (var bonus in set.Bonuses)
                {
                    if (bonus == null || bonus.RequiredPieces < 1) throw new ArgumentException("Equipment set has an invalid bonus.");
                    if (setCounts[set] < bonus.RequiredPieces) continue;
                    effects.AddRange(bonus.CombatStartEffects); triggers.AddRange(bonus.TriggeredEffects);
                }
            return new Encounter(seed, combatDeck, health, enemyName, enemyHealth, spawns, PlayerMaxHealth, effects, triggers, combatIds);
        }

        public EquipmentItem Equipped(EquipmentSlot slot) => equipment.TryGetValue(slot, out var item) ? item : null;

        private void AddCardCopy(CardDefinition card)
        {
            deck.Add(card);
            cardInstanceIds.Add(Guid.NewGuid().ToString("N"));
        }

        public string CardInstanceId(int index) => index >= 0 && index < cardInstanceIds.Count ? cardInstanceIds[index] : null;

        public bool UpgradeCard(int index)
        {
            if (Screen != RunScreen.Map || index < 0 || index >= deck.Count) return false;
            var upgraded = deck[index].UpgradeTo;
            if (upgraded == null || upgraded == deck[index] || !catalog.Contains(upgraded)) return false;
            deck[index] = upgraded;
            return true;
        }

        public bool BanishCard(int index)
        {
            if (Screen != RunScreen.Map || index < 0 || index >= deck.Count) return false;
            deck.RemoveAt(index);
            cardInstanceIds.RemoveAt(index);
            return true;
        }

        public EquipmentItem ConsumableAt(int slot) => slot >= 0 && slot < ConsumableSlotCount ? consumables[slot] : null;

        public bool AssignConsumable(int inventoryIndex, int slot)
        {
            if (Screen != RunScreen.Map || slot < 0 || slot >= ConsumableSlotCount || inventoryIndex < 0 || inventoryIndex >= inventory.Count) return false;
            var item = inventory[inventoryIndex];
            if (item.Definition == null || item.Definition.Kind != ItemKind.Consumable) return false;
            inventory.RemoveAt(inventoryIndex);
            if (consumables[slot] != null) inventory.Add(consumables[slot]);
            consumables[slot] = item;
            return true;
        }

        public bool RemoveConsumable(int slot)
        {
            if (Screen != RunScreen.Map || slot < 0 || slot >= ConsumableSlotCount || consumables[slot] == null) return false;
            inventory.Add(consumables[slot]);
            consumables[slot] = null;
            return true;
        }

        public bool UseConsumable(int slot, int targetIndex = 0)
        {
            if (Screen != RunScreen.Combat || Encounter == null || slot < 0 || slot >= ConsumableSlotCount || consumables[slot] == null) return false;
            if (!Encounter.UseConsumable(consumables[slot].Definition, targetIndex)) return false;
            consumables[slot] = null;
            return true;
        }

        private int NextChoice(int maximum) { int value = random.Next(maximum); randomBounds.Add(maximum); return value; }
        private int NextSeed() { int value = random.Next(); randomBounds.Add(0); return value; }

        public bool Equip(int index)
        {
            if (Screen != RunScreen.Map || index < 0 || index >= inventory.Count) return false;
            if (inventory[index].Definition != null && inventory[index].Definition.Kind != ItemKind.Equipment) return false;
            int oldMax = PlayerMaxHealth;
            var item = inventory[index];
            inventory.RemoveAt(index);
            if (equipment.TryGetValue(item.Slot, out var previous)) inventory.Add(previous);
            equipment[item.Slot] = item;
            storedHealth = Math.Max(1, Math.Min(PlayerMaxHealth, storedHealth + PlayerMaxHealth - oldMax));
            return true;
        }

        public bool Unequip(EquipmentSlot slot)
        {
            if (Screen != RunScreen.Map || !equipment.TryGetValue(slot, out var item)) return false;
            int oldMax = PlayerMaxHealth;
            equipment.Remove(slot);
            inventory.Add(item);
            storedHealth = Math.Max(1, Math.Min(PlayerMaxHealth, storedHealth + PlayerMaxHealth - oldMax));
            return true;
        }
    }
}
