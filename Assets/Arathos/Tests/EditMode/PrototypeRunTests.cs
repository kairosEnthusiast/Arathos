using Arathos.Prototype;
using NUnit.Framework;

namespace Arathos.Tests
{
    public class PrototypeRunTests
    {
        [Test]
        public void VictoryAwardsMoneyOnceAndBucketAddsThreeCardsToNextEncounter()
        {
            var run = new PrototypeRun(42);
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
            var run = new PrototypeRun(42);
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
            var run = new PrototypeRun(42);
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
                    if (game.Hand[i] != Move.Guard && Encounter.Cost(game.Hand[i]) <= game.Energy) game.Play(i);
                if (game.Result == EncounterResult.Ongoing) game.EndTurn();
            }
            Assert.That(game.Result, Is.EqualTo(EncounterResult.Victory), "Test run must win the encounter.");
        }
    }
}
