using System.IO;
using System.Linq;
using Arathos.Cards;
using Arathos.Prototype;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Arathos.Tests
{
    public class CardInstanceSaveTests
    {
        [Test]
        public void PlayedBanishRemovesOnlyThatCopyOnVictoryAndReloadRestartsEncounter()
        {
            var source = Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(c => c.name).ToArray();
            var strike = Object.Instantiate(source.Single(c => c.name == "Strike"));
            try
            {
                var editor = new SerializedObject(strike);
                editor.FindProperty("banish").boolValue = true;
                editor.FindProperty("effects").GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 100;
                editor.ApplyModifiedPropertiesWithoutUndo();
                var catalog = source.Select(c => c.name == "Strike" ? strike : c).ToArray();
                var run = new PrototypeRun(41, catalog);
                Assert.That(run.Visit(0, 0), Is.True);
                var encounter = run.Encounter;
                int handIndex = encounter.Hand.ToList().IndexOf(strike);
                Assert.That(handIndex, Is.GreaterThanOrEqualTo(0));
                string usedId = encounter.HandInstanceId(handIndex);
                int originalCount = run.Deck.Count;
                Assert.That(encounter.Play(handIndex), Is.True);
                Assert.That(encounter.BanishedInstanceIds, Does.Contain(usedId));
                var checkpoint = PrototypeRun.Restore(JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(run.CaptureSave())), catalog, null, null);
                Assert.That(Enumerable.Range(0, checkpoint.Deck.Count).Select(checkpoint.CardInstanceId), Does.Contain(usedId));
                Assert.That(run.CollectVictory(), Is.True);
                Assert.That(run.Deck.Count, Is.EqualTo(originalCount - 1));
                Assert.That(Enumerable.Range(0, run.Deck.Count).Select(run.CardInstanceId), Does.Not.Contain(usedId));
                var restored = PrototypeRun.Restore(JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(run.CaptureSave())), catalog, null, null);
                Assert.That(Enumerable.Range(0, restored.Deck.Count).Select(restored.CardInstanceId), Does.Not.Contain(usedId));
            }
            finally { Object.DestroyImmediate(strike); }
        }

        [Test]
        public void IndividualUpgradeAndBanishRoundTripWithoutChangingOtherCopies()
        {
            var source = Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(c => c.name).ToArray();
            var strike = Object.Instantiate(source.Single(c => c.name == "Strike"));
            var guard = source.Single(c => c.name == "Guard");
            try
            {
                var editor = new SerializedObject(strike);
                editor.FindProperty("upgradeTo").objectReferenceValue = guard;
                editor.ApplyModifiedPropertiesWithoutUndo();
                var catalog = source.Select(c => c.name == "Strike" ? strike : c).ToArray();
                var run = new PrototypeRun(41, catalog);
                int first = run.Deck.ToList().IndexOf(strike);
                string id = run.CardInstanceId(first);
                int before = run.Deck.Count(c => c == strike);
                Assert.That(run.UpgradeCard(first), Is.True);
                Assert.That(run.CardInstanceId(first), Is.EqualTo(id));
                Assert.That(run.Deck.Count(c => c == strike), Is.EqualTo(before - 1));
                var upgradedSave = JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(run.CaptureSave()));
                var upgradedRun = PrototypeRun.Restore(upgradedSave, catalog, null, null);
                Assert.That(upgradedRun.CardInstanceId(first), Is.EqualTo(id));
                Assert.That(upgradedRun.Deck[first], Is.SameAs(guard));
                Assert.That(run.BanishCard(first), Is.True);
                Assert.That(Enumerable.Range(0, run.Deck.Count).Select(run.CardInstanceId), Does.Not.Contain(id));
                var saved = JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(run.CaptureSave()));
                var restored = PrototypeRun.Restore(saved, catalog, null, null);
                Assert.That(Enumerable.Range(0, restored.Deck.Count).Select(restored.CardInstanceId), Is.EqualTo(Enumerable.Range(0, run.Deck.Count).Select(run.CardInstanceId)));
                saved.cardInstances[1].instanceId = saved.cardInstances[0].instanceId;
                Assert.Throws<InvalidDataException>(() => PrototypeRun.Restore(saved, catalog, null, null));
            }
            finally { Object.DestroyImmediate(strike); }
        }

        [Test]
        public void VersionThreeMigratesIdenticalDefinitionsIntoDistinctCopies()
        {
            var cards = Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(c => c.name).ToArray();
            var saved = new PrototypeRun(41, cards).CaptureSave();
            saved.version = 3; saved.cardInstances = null;
            var restored = PrototypeRun.Restore(saved, cards, null, null);
            Assert.That(Enumerable.Range(0, restored.Deck.Count).Select(restored.CardInstanceId).Distinct().Count(), Is.EqualTo(restored.Deck.Count));
            Assert.That(restored.CaptureSave().version, Is.EqualTo(4));
            Assert.That(restored.Visit(0, 0), Is.True);
            Assert.That(restored.BanishCard(0), Is.False);
            Assert.That(restored.UpgradeCard(0), Is.False);
        }

        [Test]
        public void EventCanRemoveLastCardAndEmptyDeckRoundTrips()
        {
            var cards = Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(c => c.name).ToArray();
            var run = new PrototypeRun(41, cards);
            while (run.Deck.Count > 0) Assert.That(run.BanishCard(0), Is.True);
            var restored = PrototypeRun.Restore(JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(run.CaptureSave())), cards, null, null);
            Assert.That(restored.Deck, Is.Empty);
            Assert.That(restored.Visit(0, 0), Is.True);
            Assert.That(restored.Encounter.Hand, Is.Empty);
            Assert.That(PrototypeRun.Restore(restored.CaptureSave(), cards, null, null).Encounter.Hand, Is.Empty);
        }
    }
}
