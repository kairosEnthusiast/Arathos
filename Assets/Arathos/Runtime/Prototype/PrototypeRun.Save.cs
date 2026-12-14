using System;
using System.Collections.Generic;
using System.IO;
using Arathos.Cards;
using UnityEngine;

namespace Arathos.Prototype
{
    public sealed partial class PrototypeRun
    {
        public void AddRelic(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Relic ID is required.", nameof(id));
            relics.Add(id);
        }

        public RunSaveData CaptureSave()
        {
            BuildCardIndex(catalog);
            var itemIndex = BuildItemIndex(Resources.LoadAll<ItemDefinition>("PrototypeItems"));
            var data = new RunSaveData
            {
                seed = runSeed,
                screen = Screen,
                health = Screen == RunScreen.Combat ? battleStartHealth : PlayerHealth,
                money = Screen == RunScreen.Combat ? battleStartMoney : Money,
                rewardMoney = Screen == RunScreen.Reward ? LastRewardMoney : 0,
                mapRow = MapRow,
                mapColumn = MapColumn,
                encounterSeed = encounterSeed,
                encounterId = selectedEncounter != null ? selectedEncounter.PersistentId : null,
                legacyEnemyName = Encounter != null ? Encounter.EnemyName : null,
                legacyEnemyHealth = Encounter != null ? Encounter.EnemyMaxHealth : 0
            };
            if (Screen == RunScreen.Combat && selectedEncounter != null && string.IsNullOrEmpty(data.encounterId))
                throw new InvalidDataException("The selected encounter has no persistent ID.");
            if (Screen == RunScreen.Combat && selectedEncounter != null)
            {
                int matches = 0;
                foreach (var definition in encounters)
                    if (definition != null && definition.PersistentId == data.encounterId) matches++;
                if (matches != 1) throw new InvalidDataException("The selected encounter has a duplicated or missing persistent ID.");
            }
            if (deck.Count != cardInstanceIds.Count) throw new InvalidDataException("Card instance data is inconsistent.");
            var uniqueCardIds = new HashSet<string>();
            for (int i = 0; i < deck.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(cardInstanceIds[i]) || !uniqueCardIds.Add(cardInstanceIds[i])) throw new InvalidDataException("Card instance IDs are missing or duplicated.");
                data.deck.Add(deck[i].PersistentId);
                data.cardInstances.Add(new SavedCardInstance { instanceId = cardInstanceIds[i], definitionId = deck[i].PersistentId });
            }
            data.randomBounds.AddRange(randomBounds);
            foreach (var item in inventory) data.items.Add(SaveItem(item, false, itemIndex));
            foreach (var pair in equipment) data.items.Add(SaveItem(pair.Value, true, itemIndex));
            var savedConsumables = Screen == RunScreen.Combat ? battleStartConsumables : consumables;
            foreach (var item in savedConsumables)
                data.activeConsumables.Add(item == null ? "" : SaveItem(item, false, itemIndex).id);
            data.relics.AddRange(relics);
            if (Screen == RunScreen.Reward)
                for (int i = 0; i < buckets.Count; i++)
                {
                    var saved = new SavedBucket { rarity = bucketRarities[i] };
                    foreach (var card in buckets[i]) saved.cards.Add(card.PersistentId);
                    data.buckets.Add(saved);
                }
            return data;
        }

        public static PrototypeRun Restore(RunSaveData data, IEnumerable<CardDefinition> cards, BiomeDefinition[] routeBiomes, IEnumerable<EncounterDefinition> encounterDefinitions)
        {
            if (data == null || data.version < 1 || data.version > 4) throw new InvalidDataException("Save version is missing or unsupported.");
            if (!Enum.IsDefined(typeof(RunScreen), data.screen) || data.health < 1 || data.money < 0 || data.rewardMoney < 0 || data.rewardMoney > data.money || data.mapRow < -1 || data.mapRow > 2 || data.mapColumn < -1 || data.mapColumn > 3)
                throw new InvalidDataException("Save contains invalid run values.");
            if ((data.mapRow == -1 && data.mapColumn != -1) || (data.mapRow >= 0 && data.mapColumn < 0) || (data.mapRow == 2 && data.mapColumn > 1) || ((data.screen == RunScreen.Combat || data.screen == RunScreen.Reward) && data.mapRow < 0) || (data.screen == RunScreen.Map && data.mapRow == 2) || (data.screen == RunScreen.Complete && data.mapRow != 2))
                throw new InvalidDataException("Save contains an invalid location.");
            if (cards == null || data.deck == null || data.items == null || data.relics == null || data.buckets == null || data.randomBounds == null || data.randomBounds.Count > 1000000)
                throw new InvalidDataException("Save is missing run data.");
            var cardList = new List<CardDefinition>(cards);
            var index = BuildCardIndex(cardList);
            var itemIndex = BuildItemIndex(Resources.LoadAll<ItemDefinition>("PrototypeItems"));
            var run = new PrototypeRun(data.seed, cardList, routeBiomes, encounterDefinitions, allowEmptyStarter: true);
            foreach (int bound in data.randomBounds)
            {
                if (bound < 0) throw new InvalidDataException("Save contains invalid random state.");
                if (bound == 0) run.NextSeed(); else run.NextChoice(bound);
            }
            run.deck.Clear(); run.cardInstanceIds.Clear();
            if (data.version < 4)
                foreach (string id in data.deck) run.AddCardCopy(ResolveCard(index, id));
            else
            {
                if (data.cardInstances == null || data.cardInstances.Count != data.deck.Count) throw new InvalidDataException("Save contains invalid card instances.");
                var ids = new HashSet<string>();
                for (int i = 0; i < data.cardInstances.Count; i++)
                {
                    var copy = data.cardInstances[i];
                    if (copy == null || string.IsNullOrWhiteSpace(copy.instanceId) || !ids.Add(copy.instanceId) || copy.definitionId != data.deck[i]) throw new InvalidDataException("Save contains invalid or duplicated card instances.");
                    run.deck.Add(ResolveCard(index, copy.definitionId)); run.cardInstanceIds.Add(copy.instanceId);
                }
            }
            run.inventory.Clear(); run.equipment.Clear();
            foreach (var item in data.items)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.name) || !Enum.IsDefined(typeof(EquipmentSlot), item.slot)) throw new InvalidDataException("Save contains an invalid item.");
                EquipmentItem restored;
                if (data.version >= 2 && !string.IsNullOrEmpty(item.id))
                {
                    if (!itemIndex.TryGetValue(item.id, out var definition)) throw new InvalidDataException("An item referenced by the save is missing.");
                    if (definition.Slot != item.slot) throw new InvalidDataException("A saved item's slot has changed.");
                    restored = new EquipmentItem(definition);
                }
                else restored = new EquipmentItem(item.name, item.slot);
                if (item.equipped)
                {
                    if (restored.Definition != null && restored.Definition.Kind != ItemKind.Equipment) throw new InvalidDataException("A consumable cannot occupy an equipment slot.");
                    if (run.equipment.ContainsKey(item.slot)) throw new InvalidDataException("Save contains duplicate equipment slots.");
                    run.equipment.Add(item.slot, restored);
                }
                else run.inventory.Add(restored);
            }
            if (data.version >= 3)
            {
                if (data.activeConsumables == null || data.activeConsumables.Count != ConsumableSlotCount) throw new InvalidDataException("Save contains invalid consumable slots.");
                for (int i = 0; i < ConsumableSlotCount; i++)
                {
                    var id = data.activeConsumables[i];
                    if (id == null) throw new InvalidDataException("Save contains an invalid consumable ID.");
                    if (id.Length == 0) continue;
                    if (!itemIndex.TryGetValue(id, out var definition) || definition.Kind != ItemKind.Consumable) throw new InvalidDataException("A saved consumable is missing or invalid.");
                    run.consumables[i] = new EquipmentItem(definition);
                }
            }
            if (data.health > run.PlayerMaxHealth) throw new InvalidDataException("Saved health exceeds maximum health.");
            foreach (string id in data.relics) { if (string.IsNullOrWhiteSpace(id)) throw new InvalidDataException("Save contains an invalid relic ID."); run.relics.Add(id); }
            if (data.screen != RunScreen.Reward && data.buckets.Count != 0) throw new InvalidDataException("Save contains unexpected rewards.");
            foreach (var bucket in data.buckets)
            {
                if (bucket == null || bucket.cards == null || bucket.cards.Count != 3 || !Enum.IsDefined(typeof(RewardRarity), bucket.rarity)) throw new InvalidDataException("Save contains an invalid reward bucket.");
                var restored = new CardDefinition[3];
                for (int i = 0; i < 3; i++) restored[i] = ResolveCard(index, bucket.cards[i]);
                run.buckets.Add(restored); run.bucketRarities.Add(bucket.rarity);
            }
            if (data.buckets.Count != 0 && data.buckets.Count != 3) throw new InvalidDataException("Save contains an incomplete set of rewards.");
            run.storedHealth = data.health; run.Money = data.money; run.LastRewardMoney = data.rewardMoney;
            run.MapRow = data.mapRow; run.MapColumn = data.mapColumn; run.Screen = data.screen;
            run.CurrentBiome = data.mapRow < 0 ? null : run.BiomeFor(data.mapRow, data.mapColumn);
            run.encounterSeed = data.encounterSeed;
            if (data.screen == RunScreen.Combat)
            {
                run.battleStartHealth = data.health; run.battleStartMoney = data.money;
                Array.Copy(run.consumables, run.battleStartConsumables, ConsumableSlotCount);
                string enemyName = data.legacyEnemyName;
                int enemyHealth = data.legacyEnemyHealth;
                IReadOnlyList<EnemySpawn> spawns = null;
                if (!string.IsNullOrEmpty(data.encounterId))
                {
                    foreach (var definition in run.encounters)
                    {
                        if (definition == null || definition.PersistentId != data.encounterId) continue;
                        if (run.selectedEncounter != null) throw new InvalidDataException("Encounter IDs are duplicated.");
                        run.selectedEncounter = definition;
                    }
                    if (run.selectedEncounter == null) throw new InvalidDataException("The saved encounter is missing from this project.");
                    if (run.selectedEncounter.Boss != (data.mapRow == 2) || !run.selectedEncounter.AvailableIn(run.CurrentBiome)) throw new InvalidDataException("The saved encounter is unavailable or invalid for its location.");
                    enemyName = run.selectedEncounter.EnemyName; enemyHealth = run.selectedEncounter.EnemyHealth; spawns = run.selectedEncounter.Enemies;
                }
                if (string.IsNullOrEmpty(enemyName) || enemyHealth < 1) throw new InvalidDataException("Saved encounter data is incomplete.");
                run.Encounter = run.CreateEncounter(data.encounterSeed, data.health, enemyName, enemyHealth, spawns);
            }
            return run;
        }

        private static SavedEquipmentItem SaveItem(EquipmentItem item, bool equipped, Dictionary<string, ItemDefinition> index)
        {
            if (item.Definition != null && (string.IsNullOrEmpty(item.Definition.PersistentId) || !index.TryGetValue(item.Definition.PersistentId, out var found) || found != item.Definition))
                throw new InvalidDataException("An item is missing from the prototype item catalog or has an invalid ID.");
            return new SavedEquipmentItem { id = item.Definition != null ? item.Definition.PersistentId : null, name = item.Name, slot = item.Slot, equipped = equipped };
        }

        private static Dictionary<string, ItemDefinition> BuildItemIndex(IEnumerable<ItemDefinition> definitions)
        {
            var index = new Dictionary<string, ItemDefinition>();
            foreach (var item in definitions)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.PersistentId) || index.ContainsKey(item.PersistentId))
                    throw new InvalidDataException("Item IDs are missing or duplicated. Create a new item rather than duplicating an asset.");
                index.Add(item.PersistentId, item);
            }
            return index;
        }

        private static Dictionary<string, CardDefinition> BuildCardIndex(IEnumerable<CardDefinition> cards)
        {
            var index = new Dictionary<string, CardDefinition>();
            foreach (var card in cards)
            {
                if (card == null || string.IsNullOrWhiteSpace(card.PersistentId)) throw new InvalidDataException("A card is missing its persistent ID.");
                if (index.ContainsKey(card.PersistentId)) throw new InvalidDataException("Card persistent IDs are duplicated. Create a new card asset rather than duplicating an existing one.");
                index.Add(card.PersistentId, card);
            }
            return index;
        }

        private static CardDefinition ResolveCard(Dictionary<string, CardDefinition> index, string id)
        {
            if (string.IsNullOrEmpty(id) || !index.TryGetValue(id, out var card)) throw new InvalidDataException("A card referenced by the save is missing.");
            return card;
        }
    }
}
