using System;
using System.IO;
using System.Linq;
using Arathos.Cards;
using Arathos.Prototype;
using NUnit.Framework;
using UnityEngine;

namespace Arathos.Tests
{
    public class RunSaveTests
    {
        private CardDefinition[] cards;
        private BiomeDefinition[] biomes;
        private EncounterDefinition[] encounters;

        [SetUp]
        public void SetUp()
        {
            cards = Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(card => card.name).ToArray();
            biomes = new[] { Resources.Load<BiomeDefinition>("PrototypeBiomes/West"), Resources.Load<BiomeDefinition>("PrototypeBiomes/East") };
            encounters = Resources.LoadAll<EncounterDefinition>("PrototypeEncounters");
        }

        [Test]
        public void MapSaveRestoresDeckEquipmentAndRelics()
        {
            var original = new PrototypeRun(41, cards, biomes, encounters);
            Assert.That(original.Equip(0), Is.True);
            original.AddRelic("test-relic");
            string json = JsonUtility.ToJson(original.CaptureSave());
            var restored = PrototypeRun.Restore(JsonUtility.FromJson<RunSaveData>(json), cards, biomes, encounters);
            Assert.That(restored.Screen, Is.EqualTo(RunScreen.Map));
            Assert.That(restored.Deck.Select(c => c.PersistentId), Is.EqualTo(original.Deck.Select(c => c.PersistentId)));
            Assert.That(restored.Equipped(EquipmentSlot.Head).Name, Is.EqualTo("Training Mask"));
            Assert.That(restored.Inventory.Single().Name, Is.EqualTo("Training Jacket"));
            Assert.That(restored.Relics.Single(), Is.EqualTo("test-relic"));
        }

        [Test]
        public void CombatSaveKeepsEncounterIdentityAndEntryCheckpoint()
        {
            var original = new PrototypeRun(41, cards, biomes, encounters);
            Assert.That(original.Visit(0, 0), Is.True);
            var initialHand = original.Encounter.Hand.Select(card => card.PersistentId).ToArray();
            string enemyName = original.Encounter.Enemies[0].Name;
            int maxHealth = original.Encounter.Enemies[0].MaxHealth;
            int attackIndex = original.Encounter.Hand.ToList().FindIndex(card => card.Effects.Any(effect => effect.Type == CardEffect.Damage));
            Assert.That(attackIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(original.Encounter.Play(attackIndex), Is.True);
            Assert.That(original.Encounter.Enemies[0].Health, Is.LessThan(maxHealth));
            var saved = JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(original.CaptureSave()));
            var restored = PrototypeRun.Restore(saved, cards, biomes, encounters);
            Assert.That(restored.Screen, Is.EqualTo(RunScreen.Combat));
            Assert.That(restored.Encounter.Enemies[0].Name, Is.EqualTo(enemyName));
            Assert.That(restored.Encounter.Enemies[0].Health, Is.EqualTo(maxHealth));
            Assert.That(restored.PlayerHealth, Is.EqualTo(Encounter.PlayerMaxHealth));
            Assert.That(restored.Encounter.Hand.Select(card => card.PersistentId), Is.EqualTo(initialHand));
        }

        [Test]
        public void PendingRewardsRoundTripWithoutExtraMoneyOrReroll()
        {
            var original = new PrototypeRun(42, cards);
            Assert.That(original.Visit(0, 0), Is.True);
            Win(original.Encounter);
            Assert.That(original.CollectVictory(), Is.True);
            var restored = PrototypeRun.Restore(JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(original.CaptureSave())), cards, null, null);
            Assert.That(restored.Screen, Is.EqualTo(RunScreen.Reward));
            Assert.That(restored.Money, Is.EqualTo(original.Money));
            Assert.That(restored.Buckets.SelectMany(b => b).Select(c => c.PersistentId), Is.EqualTo(original.Buckets.SelectMany(b => b).Select(c => c.PersistentId)));
            Assert.That(restored.ChooseBucket(0), Is.True);
            Assert.That(restored.Deck.Count, Is.EqualTo(original.Deck.Count + 3));
        }

        [Test]
        public void LoadingCheckpointPreservesFutureRewardRandomness()
        {
            var original = new PrototypeRun(42, cards);
            Assert.That(original.Visit(0, 0), Is.True);
            var restored = PrototypeRun.Restore(JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(original.CaptureSave())), cards, null, null);
            Win(original.Encounter); Win(restored.Encounter);
            Assert.That(original.CollectVictory(), Is.True);
            Assert.That(restored.CollectVictory(), Is.True);
            Assert.That(restored.Buckets.SelectMany(b => b).Select(c => c.PersistentId), Is.EqualTo(original.Buckets.SelectMany(b => b).Select(c => c.PersistentId)));
        }

        [Test]
        public void MissingCardAndInvalidVersionAreRejected()
        {
            var run = new PrototypeRun(42, cards);
            var data = run.CaptureSave();
            data.deck[0] = "missing-card-id";
            Assert.Throws<InvalidDataException>(() => PrototypeRun.Restore(data, cards, null, null));
            data.version = 999;
            Assert.Throws<InvalidDataException>(() => PrototypeRun.Restore(data, cards, null, null));
        }

        [Test]
        public void FileSaveKeepsPreviousCheckpointAsBackup()
        {
            string directory = Path.Combine(Path.GetTempPath(), "ArathosSaveTest-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "run.json");
            try
            {
                var data = new PrototypeRun(42, cards).CaptureSave();
                RunSaveStore.Write(path, data);
                data.money = 37;
                RunSaveStore.Write(path, data);
                Assert.That(RunSaveStore.Read(path).money, Is.EqualTo(37));
                Assert.That(RunSaveStore.Read(path + ".bak").money, Is.Zero);
                data.money = 56;
                RunSaveStore.Write(path, data);
                Assert.That(RunSaveStore.Read(path).money, Is.EqualTo(56));
                Assert.That(RunSaveStore.Read(path + ".bak").money, Is.EqualTo(37));
            }
            finally
            {
                foreach (string file in new[] { path, path + ".bak", path + ".tmp" }) if (File.Exists(file)) File.Delete(file);
                if (Directory.Exists(directory)) Directory.Delete(directory);
            }
        }

        [Test]
        public void FailedWriteLeavesExistingSaveUntouched()
        {
            string directory = Path.Combine(Path.GetTempPath(), "ArathosSaveTest-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "run.json");
            try
            {
                var data = new PrototypeRun(42, cards).CaptureSave();
                RunSaveStore.Write(path, data);
                Directory.CreateDirectory(path + ".tmp");
                data.money = 37;
                Assert.Catch<Exception>(() => RunSaveStore.Write(path, data));
                Assert.That(RunSaveStore.Read(path).money, Is.Zero);
            }
            finally
            {
                if (Directory.Exists(path + ".tmp")) Directory.Delete(path + ".tmp");
                foreach (string file in new[] { path, path + ".bak" }) if (File.Exists(file)) File.Delete(file);
                if (Directory.Exists(directory)) Directory.Delete(directory);
            }
        }

        [Test]
        public void RecoveryCanReplaceDamagedMainWithoutOverwritingBackup()
        {
            string directory = Path.Combine(Path.GetTempPath(), "ArathosSaveTest-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "run.json");
            try
            {
                var data = new PrototypeRun(42, cards).CaptureSave();
                RunSaveStore.Write(path, data);
                data.money = 37; RunSaveStore.Write(path, data);
                File.WriteAllText(path, "damaged");
                var backup = RunSaveStore.Read(path + ".bak");
                RunSaveStore.Write(path, backup, preserveExistingBackup: true);
                Assert.That(RunSaveStore.Read(path).money, Is.Zero);
                Assert.That(RunSaveStore.Read(path + ".bak").money, Is.Zero);
            }
            finally
            {
                foreach (string file in new[] { path, path + ".bak", path + ".tmp" }) if (File.Exists(file)) File.Delete(file);
                if (Directory.Exists(directory)) Directory.Delete(directory);
            }
        }

        private static void Win(Encounter game)
        {
            for (int turn = 0; turn < 30 && game.Result == EncounterResult.Ongoing; turn++)
            {
                for (int i = game.Hand.Count - 1; i >= 0; i--)
                    if (game.Hand[i].Effects.Any(effect => effect.Type == CardEffect.Damage) && game.Hand[i].Cost <= game.Energy) game.Play(i);
                for (int i = game.Hand.Count - 1; i >= 0; i--)
                    if (game.Hand[i].Effects.Any(effect => effect.Type == CardEffect.Block) && game.Hand[i].Cost <= game.Energy) game.Play(i);
                if (game.Result == EncounterResult.Ongoing) game.EndTurn();
            }
            Assert.That(game.Result, Is.EqualTo(EncounterResult.Victory));
        }
    }
}
