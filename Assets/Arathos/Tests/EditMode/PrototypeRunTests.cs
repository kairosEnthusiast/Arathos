using Arathos.Prototype;
using Arathos.Cards;
using UnityEngine;
using System.Linq;
using UnityEditor;
using NUnit.Framework;

namespace Arathos.Tests
{
    public class PrototypeRunTests
    {
        [Test]
        public void BiomeRestrictionsFilterCardsAndEncounters()
        {
            var west = Resources.Load<BiomeDefinition>("PrototypeBiomes/West");
            var east = Resources.Load<BiomeDefinition>("PrototypeBiomes/East");
            var encounters = Resources.LoadAll<EncounterDefinition>("PrototypeEncounters");
            Assert.That(west, Is.Not.Null);
            Assert.That(east, Is.Not.Null);
            Assert.That(encounters.Count(e => !e.Boss && e.AvailableIn(west)), Is.EqualTo(1));
            Assert.That(encounters.Count(e => e.Boss && e.AvailableIn(east)), Is.EqualTo(1));
            var restricted = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            try
            {
                var data = new SerializedObject(restricted);
                var biomes = data.FindProperty("biomes");
                biomes.arraySize = 1;
                biomes.GetArrayElementAtIndex(0).objectReferenceValue = east;
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(restricted.AvailableIn(east), Is.True);
                Assert.That(restricted.AvailableIn(west), Is.False);
                var run = new PrototypeRun(42, new[] { restricted }, new[] { west, east }, encounters);
                Assert.That(run.Visit(0, 0), Is.True);
                Win(run.Encounter);
                Assert.That(run.CollectVictory(), Is.True);
                Assert.That(run.Buckets, Is.Empty);
                Assert.That(run.ContinueWithoutReward(), Is.True);
            }
            finally { Object.DestroyImmediate(restricted); }
        }
        [Test]
        public void NonLootableCardCanStartInDeckButCannotAppearInRewards()
        {
            var cards = Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(card => card.name).ToArray();
            var locked = Object.Instantiate(cards.First(card => card.StartingCopies > 0));
            try
            {
                var data = new SerializedObject(locked);
                data.FindProperty("rewardEligible").boolValue = false;
                data.ApplyModifiedPropertiesWithoutUndo();
                var run = new PrototypeRun(42, cards.Concat(new[] { locked }));
                Assert.That(run.Deck, Does.Contain(locked));
                Assert.That(run.Visit(0, 0), Is.True);
                Win(run.Encounter);
                Assert.That(run.CollectVictory(), Is.True);
                Assert.That(run.Buckets.SelectMany(bucket => bucket).Any(card => card == locked), Is.False);
            }
            finally { Object.DestroyImmediate(locked); }
        }
        [Test]
        public void VictoryAwardsMoneyOnceAndBucketAddsThreeCardsToNextEncounter()
        {
            var run = new PrototypeRun(42, Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(card => card.name));
            Assert.That(run.Screen, Is.EqualTo(RunScreen.Map));
            Assert.That(run.Visit(0, 0), Is.True);
            Win(run.Encounter);
            Assert.That(run.CollectVictory(), Is.True);
            Assert.That(run.CollectVictory(), Is.False);
            Assert.That(run.Money, Is.EqualTo(25));
            Assert.That(run.Buckets.Count, Is.EqualTo(3));
            Assert.That(run.Buckets[1].Length, Is.EqualTo(3));
            Assert.That(run.ChooseBucket(1), Is.True);
            Assert.That(run.ChooseBucket(1), Is.False);
            Assert.That(run.Deck.Count, Is.EqualTo(13));
            int health = run.Encounter.PlayerHealth;
            Assert.That(run.Visit(1, 0), Is.True);
            Assert.That(run.Encounter.PlayerHealth, Is.EqualTo(health));
            Assert.That(run.Encounter.Hand.Count + run.Encounter.DrawCount, Is.EqualTo(13));
        }

        [Test]
        public void MapEnforcesFourSeparateRoutesAndSideBosses()
        {
            var run = new PrototypeRun(42, Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(card => card.name));
            for (int col = 0; col < 4; col++) Assert.That(run.CanVisit(0, col), Is.True);
            Assert.That(run.CanVisit(1, 0), Is.False);
            Assert.That(run.Visit(0, 0), Is.True);
            Win(run.Encounter);
            run.CollectVictory();
            run.ChooseBucket(0);
            Assert.That(run.CanVisit(1, 0), Is.True);
            Assert.That(run.CanVisit(1, 1), Is.False);
            Assert.That(run.CanVisit(1, 2), Is.False);
            Assert.That(run.Visit(1, 0), Is.True);
            Win(run.Encounter);
            run.CollectVictory();
            run.ChooseBucket(0);
            Assert.That(run.CanVisit(2, 0), Is.True);
            Assert.That(run.CanVisit(2, 1), Is.False);
            Assert.That(run.Visit(2, 0), Is.True);
            Assert.That(run.Encounter.EnemyName, Is.EqualTo("West Boss"));
        }

        [Test]
        public void EquipmentCanBeEquippedAndRemovedOnMap()
        {
            var run = new PrototypeRun(42, Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(card => card.name));
            Assert.That(run.Equip(0), Is.True);
            Assert.That(run.Equipped(EquipmentSlot.Head).Name, Is.EqualTo("Training Mask"));
            Assert.That(run.Unequip(EquipmentSlot.Head), Is.True);
            Assert.That(run.Equipped(EquipmentSlot.Head), Is.Null);
            Assert.That(run.Inventory.Count, Is.EqualTo(2));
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
            Assert.That(game.Result, Is.EqualTo(EncounterResult.Victory), "Test run must win the encounter.");
        }
    }
}
