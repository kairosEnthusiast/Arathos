using System.Linq;
using Arathos.Cards;
using Arathos.Prototype;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Arathos.Tests
{
    public class CardKeywordTests
    {
        private CardDefinition Card(string keyword)
        {
            var card = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            var data = new SerializedObject(card);
            data.FindProperty(keyword).boolValue = true;
            data.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        [Test]
        public void ExhaustedCardLeavesCombatDeckButReturnsInNewEncounter()
        {
            var card = Card("exhaust");
            try
            {
                var encounter = new Encounter(42, new[] { card }, 50);
                Assert.That(encounter.Play(0), Is.True);
                Assert.That(encounter.ExhaustPile.Single(), Is.SameAs(card));
                encounter.EndTurn();
                Assert.That(encounter.Hand, Is.Empty);
                Assert.That(new Encounter(42, new[] { card }, 50).Hand.Single(), Is.SameAs(card));
            }
            finally { Object.DestroyImmediate(card); }
        }

        [Test]
        public void EtherealExhaustsBeforeRetainAndUnplayableCannotBePlayed()
        {
            var card = Card("ethereal");
            try
            {
                var data = new SerializedObject(card);
                data.FindProperty("retain").boolValue = true;
                data.FindProperty("unplayable").boolValue = true;
                data.ApplyModifiedPropertiesWithoutUndo();
                var encounter = new Encounter(42, new[] { card }, 50);
                Assert.That(encounter.Play(0), Is.False);
                encounter.EndTurn();
                Assert.That(encounter.ExhaustPile.Single(), Is.SameAs(card));
                Assert.That(encounter.Hand, Is.Empty);
            }
            finally { Object.DestroyImmediate(card); }
        }

        [Test]
        public void RetainKeepsCardAndInnateStartsInOpeningHand()
        {
            var card = Card("retain");
            var other = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Guard"));
            try
            {
                var data = new SerializedObject(card);
                data.FindProperty("innate").boolValue = true;
                data.ApplyModifiedPropertiesWithoutUndo();
                var encounter = new Encounter(42, Enumerable.Repeat(other, 12).Concat(new[] { card }), 50);
                Assert.That(encounter.Hand, Does.Contain(card));
                encounter.EndTurn();
                Assert.That(encounter.Hand, Does.Contain(card));
            }
            finally { Object.DestroyImmediate(card); Object.DestroyImmediate(other); }
        }
    }
}
