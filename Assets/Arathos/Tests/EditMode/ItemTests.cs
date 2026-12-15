using System.IO;
using System.Linq;
using Arathos.Cards;
using Arathos.Prototype;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Arathos.Tests
{
    public class ItemTests
    {
        private const string Folder = "Assets/Arathos/Resources/PrototypeItems";
        private const string Path = Folder + "/ItemTestTemporary.asset";
        private ItemDefinition item;
        private CardDefinition[] cards;

        [SetUp]
        public void SetUp()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Arathos/Resources", "PrototypeItems");
            Assert.That(AssetDatabase.LoadAssetAtPath<ItemDefinition>(Path), Is.Null, "Temporary test path already exists.");
            item = ScriptableObject.CreateInstance<ItemDefinition>();
            AssetDatabase.CreateAsset(item, Path);
            var data = new SerializedObject(item);
            data.FindProperty("displayName").stringValue = "Test Vest";
            data.FindProperty("slot").enumValueIndex = (int)EquipmentSlot.Body;
            data.FindProperty("maxHealthBonus").intValue = 10;
            data.FindProperty("startingCopies").intValue = 1;
            var effects = data.FindProperty("combatStartEffects");
            effects.arraySize = 2;
            effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Strength;
            effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 3;
            effects.GetArrayElementAtIndex(1).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Weakness;
            effects.GetArrayElementAtIndex(1).FindPropertyRelative("amount").intValue = 2;
            effects.GetArrayElementAtIndex(1).FindPropertyRelative("target").enumValueIndex = (int)ItemEffectTarget.AllEnemies;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            cards = Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(c => c.name).ToArray();
        }
        [TearDown] public void TearDown() { if (item != null) AssetDatabase.DeleteAsset(Path); }

        [Test]
        public void SetMaximumHealthSurvivesCheckpointRestore()
        {
            const string setPath = Folder + "/ItemSetTestTemporary.asset";
            const string secondPath = Folder + "/SecondItemTestTemporary.asset";
            Assert.That(AssetDatabase.LoadMainAssetAtPath(setPath), Is.Null);
            Assert.That(AssetDatabase.LoadMainAssetAtPath(secondPath), Is.Null);
            var set = ScriptableObject.CreateInstance<ItemSetDefinition>();
            var second = Object.Instantiate(item);
            try
            {
                AssetDatabase.CreateAsset(set, setPath);
                var data = new SerializedObject(set); var bonuses = data.FindProperty("bonuses"); bonuses.arraySize = 1;
                bonuses.GetArrayElementAtIndex(0).FindPropertyRelative("requiredPieces").intValue = 2;
                bonuses.GetArrayElementAtIndex(0).FindPropertyRelative("maxHealthBonus").intValue = 5;
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(set); AssetDatabase.SaveAssets();
                data = new SerializedObject(item); data.FindProperty("equipmentSet").objectReferenceValue = set; data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(item); AssetDatabase.SaveAssets();
                data = new SerializedObject(second); data.FindProperty("persistentId").stringValue = System.Guid.NewGuid().ToString("N");
                data.FindProperty("displayName").stringValue = "Test Helmet"; data.FindProperty("slot").enumValueIndex = (int)EquipmentSlot.Head;
                data.FindProperty("equipmentSet").objectReferenceValue = set; data.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(second, secondPath); AssetDatabase.SaveAssets();
                Assert.That(item.EquipmentSet, Is.SameAs(set));
                Assert.That(second.EquipmentSet, Is.SameAs(set));
                Assert.That(set.Bonuses[0].MaxHealthBonus, Is.EqualTo(5));
                var run = new PrototypeRun(41, cards, itemDefinitions: new[] { item, second });
                Assert.That(run.Equip(2), Is.True); Assert.That(run.Equip(2), Is.True);
                Assert.That(run.Equipped(EquipmentSlot.Body).Definition, Is.SameAs(item));
                Assert.That(run.Equipped(EquipmentSlot.Head).Definition, Is.SameAs(second));
                Assert.That(run.PlayerMaxHealth, Is.EqualTo(75), "Both equipped pieces should activate the set before saving.");
                var restored = PrototypeRun.Restore(JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(run.CaptureSave())), cards, null, null);
                Assert.That(restored.PlayerMaxHealth, Is.EqualTo(75));
                Assert.That(restored.PlayerHealth, Is.EqualTo(75));
                Assert.That(restored.Visit(0, 0), Is.True);
                Assert.That(restored.Encounter.Player.MaxHealth, Is.EqualTo(75));
            }
            finally { AssetDatabase.DeleteAsset(secondPath); AssetDatabase.DeleteAsset(setPath); }
        }

        [Test]
        public void EquipmentSetBonusRequiresThresholdAndStacksWithItemEffects()
        {
            var set = ScriptableObject.CreateInstance<ItemSetDefinition>();
            var first = Object.Instantiate(item);
            var second = Object.Instantiate(item);
            try
            {
                var data = new SerializedObject(set);
                var bonuses = data.FindProperty("bonuses"); bonuses.arraySize = 1;
                var bonus = bonuses.GetArrayElementAtIndex(0);
                bonus.FindPropertyRelative("requiredPieces").intValue = 2;
                bonus.FindPropertyRelative("maxHealthBonus").intValue = 5;
                var effects = bonus.FindPropertyRelative("combatStartEffects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Strength;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 2;
                data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(first); data.FindProperty("equipmentSet").objectReferenceValue = set; data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(second); data.FindProperty("equipmentSet").objectReferenceValue = set; data.FindProperty("slot").enumValueIndex = (int)EquipmentSlot.Head; data.ApplyModifiedPropertiesWithoutUndo();
                var one = new PrototypeRun(41, cards, itemDefinitions: new[] { first });
                Assert.That(one.Equip(2), Is.True); Assert.That(one.Visit(0, 0), Is.True);
                Assert.That(one.PlayerMaxHealth, Is.EqualTo(60));
                Assert.That(one.Encounter.Player.Strength, Is.EqualTo(3));
                var two = new PrototypeRun(41, cards, itemDefinitions: new[] { first, second });
                Assert.That(two.Equip(2), Is.True); Assert.That(two.Equip(2), Is.True); Assert.That(two.Visit(0, 0), Is.True);
                Assert.That(two.PlayerMaxHealth, Is.EqualTo(75));
                Assert.That(two.PlayerHealth, Is.EqualTo(75));
                Assert.That(two.Encounter.Player.Strength, Is.EqualTo(8));
            }
            finally { Object.DestroyImmediate(first); Object.DestroyImmediate(second); Object.DestroyImmediate(set); }
        }

        [Test]
        public void ConsumableCanTargetOnlySelectedEnemyAndRejectInvalidTargets()
        {
            var data = new SerializedObject(item);
            data.FindProperty("kind").enumValueIndex = (int)ItemKind.Consumable;
            var effects = data.FindProperty("useEffects"); effects.arraySize = 1;
            var effect = effects.GetArrayElementAtIndex(0);
            effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Damage;
            effect.FindPropertyRelative("amount").intValue = 7;
            effect.FindPropertyRelative("target").enumValueIndex = (int)ItemEffectTarget.SelectedEnemy;
            data.ApplyModifiedPropertiesWithoutUndo();
            var encounterDefinition = ScriptableObject.CreateInstance<EncounterDefinition>();
            try
            {
                var encounterData = new SerializedObject(encounterDefinition);
                var spawns = encounterData.FindProperty("enemies"); spawns.arraySize = 2;
                for (int i = 0; i < 2; i++) { var spawn = spawns.GetArrayElementAtIndex(i); spawn.FindPropertyRelative("name").stringValue = "Enemy" + i; spawn.FindPropertyRelative("health").intValue = 40; }
                encounterData.ApplyModifiedPropertiesWithoutUndo();
                var encounter = new Encounter(42, cards.SelectMany(c => Enumerable.Repeat(c, c.StartingCopies)), 50, spawns: encounterDefinition.Enemies);
                Assert.That(encounter.UseConsumable(item, 3), Is.False);
                Assert.That(encounter.UseConsumable(item, 1), Is.True);
                Assert.That(encounter.Enemies[0].Health, Is.EqualTo(40));
                Assert.That(encounter.Enemies[1].Health, Is.EqualTo(33));
            }
            finally { Object.DestroyImmediate(encounterDefinition); }
        }

        [Test]
        public void EquippedItemAddsCombatOnlyCardsAndRestoresThemOnReload()
        {
            var data = new SerializedObject(item);
            var entries = data.FindProperty("grantedCards"); entries.arraySize = 1;
            var entry = entries.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("card").objectReferenceValue = Resources.Load<CardDefinition>("PrototypeCards/Strike");
            entry.FindPropertyRelative("copies").intValue = 2;
            data.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
            var run = new PrototypeRun(41, cards, itemDefinitions: new[] { item });
            int count = run.Deck.Count;
            Assert.That(run.Equip(2), Is.True);
            Assert.That(run.Visit(0, 0), Is.True);
            Assert.That(run.Deck.Count, Is.EqualTo(count));
            Assert.That(run.Encounter.Hand.Count + run.Encounter.DrawCount, Is.EqualTo(count + 2));
            var openingHand = run.Encounter.Hand.Select(c => c.PersistentId).ToArray();
            var openingIds = Enumerable.Range(0, run.Encounter.Hand.Count).Select(run.Encounter.HandInstanceId).ToArray();
            var drawOrder = run.Encounter.DrawPile.Select(c => c.PersistentId).ToArray();
            run.Encounter.EndTurn();
            var restored = PrototypeRun.Restore(JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(run.CaptureSave())), cards, null, null);
            Assert.That(restored.Deck.Count, Is.EqualTo(count));
            Assert.That(restored.Encounter.Hand.Count + restored.Encounter.DrawCount, Is.EqualTo(count + 2));
            Assert.That(restored.Encounter.Hand.Select(c => c.PersistentId), Is.EqualTo(openingHand));
            Assert.That(Enumerable.Range(0, restored.Encounter.Hand.Count).Select(restored.Encounter.HandInstanceId), Is.EqualTo(openingIds));
            Assert.That(restored.Encounter.DrawPile.Select(c => c.PersistentId), Is.EqualTo(drawOrder));
        }

        [Test]
        public void EquippedItemTriggersOnCardPlayAndReturnsOnCheckpointReload()
        {
            var data = new SerializedObject(item);
            var triggers = data.FindProperty("triggeredEffects"); triggers.arraySize = 1;
            var trigger = triggers.GetArrayElementAtIndex(0);
            trigger.FindPropertyRelative("trigger").enumValueIndex = (int)CombatTrigger.CardPlayed;
            var effect = trigger.FindPropertyRelative("effect");
            effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Block;
            effect.FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.Self;
            effect.FindPropertyRelative("amount").intValue = 2;
            data.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
            var run = new PrototypeRun(41, cards, itemDefinitions: new[] { item });
            Assert.That(run.Equip(2), Is.True);
            Assert.That(run.Visit(0, 0), Is.True);
            var restored = PrototypeRun.Restore(JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(run.CaptureSave())), cards, null, null);
            int index = restored.Encounter.Hand.ToList().FindIndex(c => c.Effects.Any(e => e.Type == CardEffect.Damage));
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            Assert.That(restored.Encounter.Play(index), Is.True);
            Assert.That(restored.Encounter.PlayerBlock, Is.EqualTo(2));
        }

        [Test]
        public void EquippedItemAppliesAndRestoresAtEncounterEntry()
        {
            var run = new PrototypeRun(41, cards, itemDefinitions: new[] { item });
            Assert.That(run.Equip(2), Is.True);
            Assert.That(run.PlayerMaxHealth, Is.EqualTo(60));
            Assert.That(run.PlayerHealth, Is.EqualTo(60));
            Assert.That(run.Visit(0, 0), Is.True);
            Assert.That(run.Encounter.Player.Strength, Is.EqualTo(3));
            Assert.That(run.Encounter.Enemies.All(e => e.Weakness == 2), Is.True);
            var saved = JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(run.CaptureSave()));
            var loaded = PrototypeRun.Restore(saved, cards, null, null);
            Assert.That(loaded.Equipped(EquipmentSlot.Body).Definition, Is.EqualTo(item));
            Assert.That(loaded.Encounter.Player.MaxHealth, Is.EqualTo(60));
            Assert.That(loaded.Encounter.Player.Strength, Is.EqualTo(3));
            Assert.That(loaded.Encounter.Enemies.All(e => e.Weakness == 2), Is.True);
        }

        [Test]
        public void LegacyItemsMigrateAndMissingDefinitionsAreRejected()
        {
            var run = new PrototypeRun(41, cards, itemDefinitions: new[] { item });
            var saved = run.CaptureSave();
            saved.items[2].id = "missing-item";
            Assert.Throws<InvalidDataException>(() => PrototypeRun.Restore(saved, cards, null, null));
            saved.items.RemoveAt(2);
            saved.version = 1;
            var loaded = PrototypeRun.Restore(saved, cards, null, null);
            Assert.That(loaded.Inventory.Select(i => i.Name), Is.EqualTo(new[] { "Training Mask", "Training Jacket" }));
            Assert.That(loaded.CaptureSave().version, Is.EqualTo(4));
        }

        [Test]
        public void ConsumableSlotsLockDuringCombatAndRestoreAtEncounterEntry()
        {
            var data = new SerializedObject(item);
            data.FindProperty("kind").enumValueIndex = (int)ItemKind.Consumable;
            data.FindProperty("startingCopies").intValue = 4;
            var effects = data.FindProperty("useEffects");
            effects.arraySize = 1;
            effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Damage;
            effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 8;
            effects.GetArrayElementAtIndex(0).FindPropertyRelative("target").enumValueIndex = (int)ItemEffectTarget.AllEnemies;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();

            var run = new PrototypeRun(41, cards, itemDefinitions: new[] { item });
            Assert.That(run.Equip(2), Is.False);
            Assert.That(run.AssignConsumable(2, 0), Is.True);
            Assert.That(run.AssignConsumable(2, 1), Is.True);
            Assert.That(run.AssignConsumable(2, 2), Is.True);
            Assert.That(run.Inventory.Count, Is.EqualTo(3));
            Assert.That(run.Visit(0, 0), Is.True);
            int health = run.Encounter.EnemyHealth;
            Assert.That(run.AssignConsumable(2, 0), Is.False);
            Assert.That(run.RemoveConsumable(1), Is.False);
            Assert.That(run.Equip(0), Is.False);
            Assert.That(run.UseConsumable(0), Is.True);
            Assert.That(run.Encounter.EnemyHealth, Is.EqualTo(health - 8));
            Assert.That(run.UseConsumable(0), Is.False);
            var saved = JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(run.CaptureSave()));
            var restored = PrototypeRun.Restore(saved, cards, null, null);
            Assert.That(restored.ConsumableAt(0).Definition, Is.EqualTo(item));
            Assert.That(restored.Encounter.EnemyHealth, Is.EqualTo(health));
            Assert.That(restored.AssignConsumable(2, 0), Is.False);
            Assert.That(restored.RemoveConsumable(0), Is.False);
            Assert.That(restored.Equip(0), Is.False);
            Assert.That(restored.UseConsumable(0), Is.True);
            Assert.That(restored.Encounter.EnemyHealth, Is.EqualTo(health - 8));
            saved.activeConsumables[1] = "missing";
            Assert.Throws<InvalidDataException>(() => PrototypeRun.Restore(saved, cards, null, null));
        }

        [Test]
        public void VersionTwoLoadsWithEmptyConsumableSlots()
        {
            var run = new PrototypeRun(41, cards);
            var saved = run.CaptureSave();
            saved.version = 2;
            saved.activeConsumables = null;
            var restored = PrototypeRun.Restore(saved, cards, null, null);
            Assert.That(restored.ConsumableAt(0), Is.Null);
            Assert.That(restored.ConsumableAt(1), Is.Null);
            Assert.That(restored.ConsumableAt(2), Is.Null);
            Assert.That(restored.CaptureSave().version, Is.EqualTo(4));
        }

        [Test]
        public void VictoryPersistsUsedConsumableAndUnslottedCopiesStayInBag()
        {
            var data = new SerializedObject(item);
            data.FindProperty("kind").enumValueIndex = (int)ItemKind.Consumable;
            data.FindProperty("startingCopies").intValue = 2;
            var effects = data.FindProperty("useEffects");
            effects.arraySize = 1;
            effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Damage;
            effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 1000;
            effects.GetArrayElementAtIndex(0).FindPropertyRelative("target").enumValueIndex = (int)ItemEffectTarget.AllEnemies;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            var run = new PrototypeRun(41, cards, itemDefinitions: new[] { item });
            Assert.That(run.UseConsumable(0), Is.False);
            Assert.That(run.AssignConsumable(2, 0), Is.True);
            Assert.That(run.Visit(0, 0), Is.True);
            Assert.That(run.UseConsumable(1), Is.False);
            Assert.That(run.UseConsumable(0), Is.True);
            Assert.That(run.CollectVictory(), Is.True);
            var restored = PrototypeRun.Restore(JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(run.CaptureSave())), cards, null, null);
            Assert.That(restored.ConsumableAt(0), Is.Null);
            Assert.That(restored.Inventory.Count(i => i.Definition == item), Is.EqualTo(1));
            Assert.That(restored.Screen, Is.EqualTo(RunScreen.Reward));
        }
    }
}
