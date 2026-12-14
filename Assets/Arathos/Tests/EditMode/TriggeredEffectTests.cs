using System.Linq;
using Arathos.Cards;
using Arathos.Prototype;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Arathos.Tests
{
    public class TriggeredEffectTests
    {
        [Test]
        public void TemporaryHandDiscountTracksCopiesAndExpiresOnNextTurn()
        {
            var discount = ScriptableObject.CreateInstance<CardDefinition>();
            var retained = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            try
            {
                var data = new SerializedObject(discount);
                var effects = data.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.DiscountHandThisTurn;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 1;
                data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(retained); data.FindProperty("retain").boolValue = true; data.ApplyModifiedPropertiesWithoutUndo();
                var encounter = new Encounter(42, new[] { discount, retained, retained }, 50);
                Assert.That(encounter.Play(encounter.Hand.ToList().IndexOf(discount)), Is.True);
                Assert.That(encounter.HandCost(0), Is.Zero);
                Assert.That(encounter.HandCost(1), Is.Zero);
                Assert.That(encounter.ReorderHand(0, 1), Is.True);
                Assert.That(encounter.Play(0), Is.True);
                encounter.EndTurn();
                int index = encounter.Hand.ToList().IndexOf(retained);
                Assert.That(index, Is.GreaterThanOrEqualTo(0));
                Assert.That(encounter.HandCost(index), Is.EqualTo(retained.Cost));
            }
            finally { Object.DestroyImmediate(discount); Object.DestroyImmediate(retained); }
        }

        [Test]
        public void CreatedCardsAreCombatOnlyAndCanBePlayed()
        {
            var creator = ScriptableObject.CreateInstance<CardDefinition>();
            var generated = Resources.Load<CardDefinition>("PrototypeCards/Strike");
            try
            {
                var data = new SerializedObject(creator);
                var effects = data.FindProperty("effects"); effects.arraySize = 1;
                var effect = effects.GetArrayElementAtIndex(0);
                effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.CreateCard;
                effect.FindPropertyRelative("amount").intValue = 2;
                effect.FindPropertyRelative("createdCard").objectReferenceValue = generated;
                data.ApplyModifiedPropertiesWithoutUndo();
                var encounter = new Encounter(42, new[] { creator }, 50);
                Assert.That(encounter.Play(0), Is.True);
                Assert.That(encounter.Hand.Count(c => c == generated), Is.EqualTo(2));
                Assert.That(encounter.Play(0), Is.True);
                Assert.That(encounter.EnemyHealth, Is.EqualTo(49));
                Assert.That(new Encounter(42, new[] { creator }, 50).Hand.Any(c => c == generated), Is.False);
            }
            finally { Object.DestroyImmediate(creator); }
        }

        [Test]
        public void BanishOnGeneratedCardDoesNotRemoveRunCopy()
        {
            var creator = ScriptableObject.CreateInstance<CardDefinition>();
            var generated = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            try
            {
                var data = new SerializedObject(generated);
                data.FindProperty("banish").boolValue = true;
                data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(creator);
                var effects = data.FindProperty("effects"); effects.arraySize = 1;
                var effect = effects.GetArrayElementAtIndex(0);
                effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.CreateCard;
                effect.FindPropertyRelative("amount").intValue = 1;
                effect.FindPropertyRelative("createdCard").objectReferenceValue = generated;
                data.ApplyModifiedPropertiesWithoutUndo();
                var encounter = new Encounter(42, new[] { creator, generated }, 50);
                Assert.That(encounter.Play(encounter.Hand.ToList().IndexOf(creator)), Is.True);
                int generatedIndex = Enumerable.Range(0, encounter.Hand.Count).Single(i => encounter.HandInstanceId(i) == null);
                Assert.That(encounter.Play(generatedIndex), Is.True);
                Assert.That(encounter.BanishedInstanceIds, Is.Empty);
                Assert.That(encounter.Hand.Count(c => c == generated), Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(creator); Object.DestroyImmediate(generated); }
        }

        [Test]
        public void ConditionalRepeatedDamageChecksEachTargetAndHitsSeparately()
        {
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(card);
                var effects = data.FindProperty("effects"); effects.arraySize = 2;
                var weak = effects.GetArrayElementAtIndex(0);
                weak.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Weakness;
                weak.FindPropertyRelative("amount").intValue = 1;
                var hit = effects.GetArrayElementAtIndex(1);
                hit.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Damage;
                hit.FindPropertyRelative("amount").intValue = 4;
                hit.FindPropertyRelative("condition").enumValueIndex = (int)EffectCondition.TargetHasWeakness;
                hit.FindPropertyRelative("repeatCount").intValue = 3;
                data.ApplyModifiedPropertiesWithoutUndo();
                var encounter = new Encounter(42, new[] { card }, 50);
                Assert.That(encounter.Play(0), Is.True);
                Assert.That(encounter.EnemyHealth, Is.EqualTo(43));
            }
            finally { Object.DestroyImmediate(card); }
        }

        [Test]
        public void PowerRegistersAfterItsOwnPlayAndTriggersOnLaterCard()
        {
            var power = ScriptableObject.CreateInstance<CardDefinition>();
            var card = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            try
            {
                var data = new SerializedObject(power);
                data.FindProperty("cardType").enumValueIndex = (int)CardType.Power;
                var triggers = data.FindProperty("triggeredEffects"); triggers.arraySize = 1;
                var trigger = triggers.GetArrayElementAtIndex(0);
                trigger.FindPropertyRelative("trigger").enumValueIndex = (int)CombatTrigger.CardPlayed;
                var effect = trigger.FindPropertyRelative("effect");
                effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Block;
                effect.FindPropertyRelative("amount").intValue = 3;
                effect.FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.Self;
                data.ApplyModifiedPropertiesWithoutUndo();
                var encounter = new Encounter(42, new[] { power, card }, 50);
                Assert.That(encounter.Play(encounter.Hand.ToList().IndexOf(power)), Is.True);
                Assert.That(encounter.PlayerBlock, Is.Zero);
                Assert.That(encounter.ActivePowers, Does.Contain(power));
                Assert.That(encounter.Play(encounter.Hand.ToList().IndexOf(card)), Is.True);
                Assert.That(encounter.PlayerBlock, Is.EqualTo(3));
            }
            finally { Object.DestroyImmediate(power); Object.DestroyImmediate(card); }
        }
    }
}
