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
            Assert.That(loaded.CaptureSave().version, Is.EqualTo(3));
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
            Assert.That(restored.CaptureSave().version, Is.EqualTo(3));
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
