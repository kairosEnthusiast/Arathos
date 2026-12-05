using Arathos.Prototype;
using NUnit.Framework;

namespace Arathos.Tests
{
    public class EncounterTests
    {
        [Test]
        public void StartsWithHandAndPlayingAttackChangesHealthAndEnergy()
        {
            var game = new Encounter(42);
            Assert.That(game.Hand.Count, Is.EqualTo(5));
            Assert.That(game.Energy, Is.EqualTo(3));
            int attack = -1;
            for (int i = 0; i < game.Hand.Count; i++) if (game.Hand[i] == Move.Strike) { attack = i; break; }
            Assert.That(attack, Is.GreaterThanOrEqualTo(0));
            Assert.That(game.Play(attack), Is.True);
            Assert.That(game.EnemyHealth, Is.EqualTo(49));
            Assert.That(game.Energy, Is.EqualTo(2));
            Assert.That(game.Hand.Count, Is.EqualTo(4));
        }

        [Test]
        public void TurnResetsEnergyDrawsAndEnemyActs()
        {
            var game = new Encounter(42);
            var intent = game.EnemyIntent;
            game.EndTurn();
            Assert.That(game.Hand.Count, Is.EqualTo(5));
            Assert.That(game.Energy, Is.EqualTo(3));
            if (intent == Move.Guard) Assert.That(game.EnemyBlock, Is.EqualTo(6));
            else Assert.That(game.PlayerHealth, Is.EqualTo(intent == Move.HeavyStrike ? 40 : 44));
        }

        [Test]
        public void DefeatStopsFurtherActions()
        {
            var game = new Encounter(42);
            for (int i = 0; i < 30 && game.Result == EncounterResult.Ongoing; i++) game.EndTurn();
            Assert.That(game.Result, Is.EqualTo(EncounterResult.Defeat));
            Assert.That(game.PlayerHealth, Is.Zero);
            Assert.That(game.Play(0), Is.False);
            game.EndTurn();
            Assert.That(game.PlayerHealth, Is.Zero);
        }
    }
}
