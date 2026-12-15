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
        public void UntilPlayedDiscountFollowsCopyAcrossTurnsAndEndsWhenPlayed()
        {
            var chooser = ScriptableObject.CreateInstance<CardDefinition>();
            var strike = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            var retrieve = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(chooser); var effects = data.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.ChooseDiscountUntilPlayed;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 1; data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(strike); data.FindProperty("exhaust").boolValue = true; data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(retrieve); effects = data.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.RetrieveExhaustTop;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 1; data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { chooser, strike, retrieve }, 50, instanceIds: new[] { "chooser", "strike", "retrieve" });
                Assert.That(game.Play(game.Hand.ToList().IndexOf(chooser), chosenCardIndex: game.Hand.ToList().IndexOf(strike)), Is.True);
                game.EndTurn();
                int selected = game.Hand.ToList().IndexOf(strike);
                Assert.That(game.HandCost(selected), Is.Zero);
                Assert.That(game.Play(selected), Is.True);
                Assert.That(game.Play(game.Hand.ToList().IndexOf(retrieve)), Is.True);
                selected = game.Hand.ToList().IndexOf(strike);
                Assert.That(game.HandInstanceId(selected), Is.EqualTo("strike"));
                Assert.That(game.HandCost(selected), Is.EqualTo(strike.Cost));
            }
            finally { Object.DestroyImmediate(chooser); Object.DestroyImmediate(strike); Object.DestroyImmediate(retrieve); }
        }

        [Test]
        public void SpecificPowerRemovalLeavesOtherPowerListenersIntact()
        {
            var first = ScriptableObject.CreateInstance<CardDefinition>();
            var second = ScriptableObject.CreateInstance<CardDefinition>();
            var remove = ScriptableObject.CreateInstance<CardDefinition>();
            var simple = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                foreach (var power in new[] { first, second })
                {
                    var data = new SerializedObject(power); data.FindProperty("cardType").enumValueIndex = (int)CardType.Power;
                    var triggers = data.FindProperty("triggeredEffects"); triggers.arraySize = 1;
                    var trigger = triggers.GetArrayElementAtIndex(0); trigger.FindPropertyRelative("trigger").enumValueIndex = (int)CombatTrigger.CardPlayed;
                    var effect = trigger.FindPropertyRelative("effect"); effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Block;
                    effect.FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.Self;
                    effect.FindPropertyRelative("amount").intValue = power == first ? 2 : 3; data.ApplyModifiedPropertiesWithoutUndo();
                }
                var edit = new SerializedObject(remove); var effects = edit.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.RemoveSpecificPower;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("powerToRemove").objectReferenceValue = first; edit.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { first, second, remove, simple }, 50);
                Assert.That(game.Play(game.Hand.ToList().IndexOf(first)), Is.True);
                Assert.That(game.Play(game.Hand.ToList().IndexOf(second)), Is.True);
                Assert.That(game.Play(game.Hand.ToList().IndexOf(remove)), Is.True);
                Assert.That(game.ActivePowers, Is.EquivalentTo(new[] { second }));
                int before = game.PlayerBlock;
                Assert.That(game.Play(game.Hand.ToList().IndexOf(simple)), Is.True);
                Assert.That(game.PlayerBlock, Is.EqualTo(before + 3));
            }
            finally { Object.DestroyImmediate(first); Object.DestroyImmediate(second); Object.DestroyImmediate(remove); Object.DestroyImmediate(simple); }
        }

        [Test]
        public void PileExhaustPreservesTheCardCopyAndStatusCleanupClearsDebuffs()
        {
            var effectCard = ScriptableObject.CreateInstance<CardDefinition>();
            var strike = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            try
            {
                var data = new SerializedObject(effectCard); data.FindProperty("innate").boolValue = true;
                var effects = data.FindProperty("effects"); effects.arraySize = 4;
                var types = new[] { CardEffect.Weakness, CardEffect.Poison, CardEffect.RemoveDebuffs, CardEffect.ExhaustDrawTop };
                for (int i = 0; i < types.Length; i++)
                {
                    var entry = effects.GetArrayElementAtIndex(i); entry.FindPropertyRelative("type").enumValueIndex = (int)types[i];
                    entry.FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.Self;
                    entry.FindPropertyRelative("amount").intValue = 2;
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { effectCard }.Concat(Enumerable.Repeat(strike, 7)), 50);
                Assert.That(game.Play(game.Hand.ToList().IndexOf(effectCard)), Is.True);
                Assert.That(game.Player.Weakness, Is.Zero); Assert.That(game.Player.Poison, Is.Zero);
                Assert.That(game.ExhaustCount, Is.EqualTo(2)); Assert.That(game.DrawCount, Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(effectCard); Object.DestroyImmediate(strike); }
        }

        [Test]
        public void ConditionalFirstChoiceWaitsOnlyWhenItsConditionMatches()
        {
            var chooser = ScriptableObject.CreateInstance<CardDefinition>();
            var strike = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            try
            {
                var data = new SerializedObject(chooser); var effects = data.FindProperty("effects"); effects.arraySize = 1;
                var effect = effects.GetArrayElementAtIndex(0);
                effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.ChooseExhaustHand;
                effect.FindPropertyRelative("condition").enumValueIndex = (int)EffectCondition.HandCountAtLeast;
                effect.FindPropertyRelative("threshold").intValue = 1;
                data.ApplyModifiedPropertiesWithoutUndo();
                var withCard = new Encounter(42, new[] { chooser, strike }, 50);
                Assert.That(withCard.Play(withCard.Hand.ToList().IndexOf(chooser)), Is.True);
                Assert.That(withCard.HasPendingChoice, Is.True);
                Assert.That(withCard.SubmitPendingChoice(new[] { 0 }), Is.True);
                Assert.That(withCard.ExhaustCount, Is.EqualTo(1));
                var empty = new Encounter(42, new[] { chooser }, 50);
                Assert.That(empty.Play(0), Is.True);
                Assert.That(empty.HasPendingChoice, Is.False);
            }
            finally { Object.DestroyImmediate(chooser); Object.DestroyImmediate(strike); }
        }

        [Test]
        public void CardCanDrawThenRequestSequentialChoicesBeforeCompleting()
        {
            var chooser = ScriptableObject.CreateInstance<CardDefinition>();
            var strike = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            try
            {
                var data = new SerializedObject(chooser); data.FindProperty("innate").boolValue = true;
                var effects = data.FindProperty("effects"); effects.arraySize = 3;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Draw;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 1;
                effects.GetArrayElementAtIndex(1).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.ChooseDiscardHand;
                effects.GetArrayElementAtIndex(2).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.ChooseRetrieveDiscard;
                data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { chooser }.Concat(Enumerable.Repeat(strike, 6)), 50);
                Assert.That(game.Play(game.Hand.ToList().IndexOf(chooser)), Is.True);
                Assert.That(game.Hand.Count, Is.EqualTo(5), "Draw resolves before the first choice.");
                Assert.That(game.PendingChoiceType, Is.EqualTo(CardEffect.ChooseDiscardHand));
                int energy = game.Energy;
                game.EndTurn();
                Assert.That(game.Energy, Is.EqualTo(energy));
                Assert.That(game.Play(0), Is.False);
                Assert.That(game.SubmitPendingChoice(new[] { 99 }), Is.False);
                Assert.That(game.SubmitPendingChoice(new[] { 0 }), Is.True);
                Assert.That(game.PendingChoiceType, Is.EqualTo(CardEffect.ChooseRetrieveDiscard));
                int discarded = game.DiscardPile.ToList().IndexOf(strike);
                Assert.That(discarded, Is.GreaterThanOrEqualTo(0));
                Assert.That(game.SubmitPendingChoice(new[] { discarded }), Is.True);
                Assert.That(game.HasPendingChoice, Is.False);
                Assert.That(game.Hand.Count, Is.EqualTo(5));
            }
            finally { Object.DestroyImmediate(chooser); Object.DestroyImmediate(strike); }
        }

        [Test]
        public void CombatCostFollowsSelectedCopyThroughExhaustAndResetsNextEncounter()
        {
            var chooser = ScriptableObject.CreateInstance<CardDefinition>();
            var strike = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            var retrieve = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(chooser); var effects = data.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.ChooseDiscountCombat;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 1;
                data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(strike); data.FindProperty("exhaust").boolValue = true; data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(retrieve); effects = data.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.RetrieveExhaustTop;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 1;
                data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { chooser, strike, retrieve }, 50, instanceIds: new[] { "chooser", "strike", "retrieve" });
                Assert.That(game.Play(game.Hand.ToList().IndexOf(chooser), chosenCardIndex: game.Hand.ToList().IndexOf(strike)), Is.True);
                Assert.That(game.HandCost(game.Hand.ToList().IndexOf(strike)), Is.Zero);
                Assert.That(game.Play(game.Hand.ToList().IndexOf(strike)), Is.True);
                Assert.That(game.Play(game.Hand.ToList().IndexOf(retrieve)), Is.True);
                int restored = game.Hand.ToList().IndexOf(strike);
                Assert.That(game.HandInstanceId(restored), Is.EqualTo("strike"));
                Assert.That(game.HandCost(restored), Is.Zero);
                var next = new Encounter(42, new[] { strike }, 50, instanceIds: new[] { "strike" });
                Assert.That(next.HandCost(0), Is.EqualTo(strike.Cost));
            }
            finally { Object.DestroyImmediate(chooser); Object.DestroyImmediate(strike); Object.DestroyImmediate(retrieve); }
        }

        [Test]
        public void RemovingPowersStopsTheirFutureTriggers()
        {
            var power = ScriptableObject.CreateInstance<CardDefinition>();
            var remove = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(power); data.FindProperty("cardType").enumValueIndex = (int)CardType.Power;
                var triggers = data.FindProperty("triggeredEffects"); triggers.arraySize = 1;
                var trigger = triggers.GetArrayElementAtIndex(0);
                trigger.FindPropertyRelative("trigger").enumValueIndex = (int)CombatTrigger.CardPlayed;
                var effect = trigger.FindPropertyRelative("effect");
                effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Block;
                effect.FindPropertyRelative("amount").intValue = 2;
                effect.FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.Self;
                data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(remove); var effects = data.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.RemoveAllPowers;
                data.ApplyModifiedPropertiesWithoutUndo();
                var encounter = new Encounter(42, new[] { power, remove }, 50);
                Assert.That(encounter.Play(encounter.Hand.ToList().IndexOf(power)), Is.True);
                Assert.That(encounter.ActivePowers.Count, Is.EqualTo(1));
                Assert.That(encounter.Play(encounter.Hand.ToList().IndexOf(remove)), Is.True);
                Assert.That(encounter.ActivePowers, Is.Empty);
                Assert.That(encounter.PlayerBlock, Is.Zero);
            }
            finally { Object.DestroyImmediate(power); Object.DestroyImmediate(remove); }
        }

        [Test]
        public void MultipleCardChoiceRejectsDuplicatesAndExhaustsExactCopies()
        {
            var chooser = ScriptableObject.CreateInstance<CardDefinition>();
            var strike = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            try
            {
                var data = new SerializedObject(chooser); var effects = data.FindProperty("effects"); effects.arraySize = 1;
                var effect = effects.GetArrayElementAtIndex(0);
                effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.ChooseExhaustHand;
                effect.FindPropertyRelative("selectionCount").intValue = 2;
                data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { chooser, strike, strike, strike }, 50, instanceIds: new[] { "chooser", "one", "two", "three" });
                int source = game.Hand.ToList().IndexOf(chooser);
                int first = Enumerable.Range(0, game.Hand.Count).Single(i => game.HandInstanceId(i) == "one");
                int second = Enumerable.Range(0, game.Hand.Count).Single(i => game.HandInstanceId(i) == "two");
                Assert.That(game.Play(source, chosenCardIndices: new[] { first, first }), Is.False);
                Assert.That(game.Hand.Count, Is.EqualTo(4));
                Assert.That(game.Play(source, chosenCardIndices: new[] { first, second }), Is.True);
                Assert.That(game.ExhaustCount, Is.EqualTo(2));
                Assert.That(Enumerable.Range(0, game.Hand.Count).Select(game.HandInstanceId), Is.EquivalentTo(new[] { "three" }));
            }
            finally { Object.DestroyImmediate(chooser); Object.DestroyImmediate(strike); }
        }

        [Test]
        public void DiscardDrawTopMovesCardWithoutRevealingOrDrawingIt()
        {
            var mill = ScriptableObject.CreateInstance<CardDefinition>();
            var strike = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            try
            {
                var data = new SerializedObject(mill); data.FindProperty("innate").boolValue = true;
                var effects = data.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.DiscardDrawTop;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 1;
                data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { mill }.Concat(Enumerable.Repeat(strike, 7)), 50);
                int before = game.DrawCount;
                Assert.That(game.Play(game.Hand.ToList().IndexOf(mill)), Is.True);
                Assert.That(game.DrawCount, Is.EqualTo(before - 1));
                Assert.That(game.DiscardPile.Last(), Is.SameAs(strike));
            }
            finally { Object.DestroyImmediate(mill); Object.DestroyImmediate(strike); }
        }

        [Test]
        public void RandomCardGenerationIsDeterministicAndRejectsEmptyPool()
        {
            var creator = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(creator);
                var effects = data.FindProperty("effects"); effects.arraySize = 1;
                var effect = effects.GetArrayElementAtIndex(0);
                effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.CreateCard;
                effect.FindPropertyRelative("amount").intValue = 4;
                effect.FindPropertyRelative("generationMode").enumValueIndex = (int)CardGenerationMode.RandomPool;
                data.ApplyModifiedPropertiesWithoutUndo();
                var invalid = new Encounter(42, new[] { creator }, 50);
                Assert.That(invalid.Play(0), Is.False);
                Assert.That(invalid.Hand.Count, Is.EqualTo(1));
                data = new SerializedObject(creator); effect = data.FindProperty("effects").GetArrayElementAtIndex(0);
                var pool = effect.FindPropertyRelative("generatedCardPool"); pool.arraySize = 2;
                pool.GetArrayElementAtIndex(0).objectReferenceValue = Resources.Load<CardDefinition>("PrototypeCards/Strike");
                pool.GetArrayElementAtIndex(1).objectReferenceValue = Resources.Load<CardDefinition>("PrototypeCards/Guard");
                data.ApplyModifiedPropertiesWithoutUndo();
                var first = new Encounter(42, new[] { creator }, 50);
                var second = new Encounter(42, new[] { creator }, 50);
                Assert.That(first.Play(0), Is.True); Assert.That(second.Play(0), Is.True);
                Assert.That(second.Hand.Select(c => c.PersistentId), Is.EqualTo(first.Hand.Select(c => c.PersistentId)));
                Assert.That(first.Hand.Count, Is.EqualTo(4));
            }
            finally { Object.DestroyImmediate(creator); }
        }

        [Test]
        public void EtherealStatusLosesHealthThroughBlockBeforeExhausting()
        {
            var status = ScriptableObject.CreateInstance<CardDefinition>();
            var guard = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(status);
                data.FindProperty("cardType").enumValueIndex = (int)CardType.Status;
                data.FindProperty("unplayable").boolValue = true;
                data.FindProperty("ethereal").boolValue = true;
                var effects = data.FindProperty("endOfTurnEffects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.LoseHealth;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 4;
                data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(guard); effects = data.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Block;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 30;
                data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { status, guard }, 50);
                Assert.That(game.Play(game.Hand.ToList().IndexOf(guard)), Is.True);
                game.EndTurn();
                Assert.That(game.PlayerHealth, Is.EqualTo(46));
                Assert.That(game.ExhaustPile.Any(c => c == status), Is.True);
            }
            finally { Object.DestroyImmediate(status); Object.DestroyImmediate(guard); }
        }

        [Test]
        public void ChosenDiscountChangesOnlySelectedCopyAndExpiresNextTurn()
        {
            var chooser = ScriptableObject.CreateInstance<CardDefinition>();
            var strike = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            try
            {
                var data = new SerializedObject(chooser); var effects = data.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.ChooseDiscountHand;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 1;
                data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(strike); data.FindProperty("retain").boolValue = true; data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { chooser, strike, strike }, 50, instanceIds: new[] { "chooser", "one", "two" });
                int selected = Enumerable.Range(0, game.Hand.Count).Single(i => game.HandInstanceId(i) == "one");
                Assert.That(game.Play(game.Hand.ToList().IndexOf(chooser), chosenCardIndex: selected), Is.True);
                int one = Enumerable.Range(0, game.Hand.Count).Single(i => game.HandInstanceId(i) == "one");
                int two = Enumerable.Range(0, game.Hand.Count).Single(i => game.HandInstanceId(i) == "two");
                Assert.That(game.HandCost(one), Is.Zero);
                Assert.That(game.HandCost(two), Is.EqualTo(strike.Cost));
                game.EndTurn();
                one = Enumerable.Range(0, game.Hand.Count).Single(i => game.HandInstanceId(i) == "one");
                Assert.That(game.HandCost(one), Is.EqualTo(strike.Cost));
            }
            finally { Object.DestroyImmediate(chooser); Object.DestroyImmediate(strike); }
        }

        [Test]
        public void TriggerLoopsAreBounded()
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            var block = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(item); var triggers = data.FindProperty("triggeredEffects"); triggers.arraySize = 1;
                var trigger = triggers.GetArrayElementAtIndex(0);
                trigger.FindPropertyRelative("trigger").enumValueIndex = (int)CombatTrigger.BlockGained;
                var effect = trigger.FindPropertyRelative("effect");
                effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Block;
                effect.FindPropertyRelative("amount").intValue = 1;
                effect.FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.Self;
                data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(block); var effects = data.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Block;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 1;
                data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { block }, 50, itemTriggers: item.TriggeredEffects);
                Assert.Throws<System.InvalidOperationException>(() => game.Play(0));
            }
            finally { Object.DestroyImmediate(item); Object.DestroyImmediate(block); }
        }

        [Test]
        public void TriggeredDrawEmitsDrawEventAfterCurrentListeners()
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            var card = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            try
            {
                var data = new SerializedObject(item); var triggers = data.FindProperty("triggeredEffects"); triggers.arraySize = 2;
                var first = triggers.GetArrayElementAtIndex(0);
                first.FindPropertyRelative("trigger").enumValueIndex = (int)CombatTrigger.CardPlayed;
                var firstEffect = first.FindPropertyRelative("effect");
                firstEffect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Draw;
                firstEffect.FindPropertyRelative("amount").intValue = 1;
                firstEffect.FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.Self;
                var second = triggers.GetArrayElementAtIndex(1);
                second.FindPropertyRelative("trigger").enumValueIndex = (int)CombatTrigger.CardDrawn;
                var secondEffect = second.FindPropertyRelative("effect");
                secondEffect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Block;
                secondEffect.FindPropertyRelative("amount").intValue = 2;
                secondEffect.FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.Self;
                data.ApplyModifiedPropertiesWithoutUndo();
                var encounter = new Encounter(42, Enumerable.Repeat(card, 7), 50, itemTriggers: item.TriggeredEffects);
                int before = encounter.PlayerBlock;
                Assert.That(encounter.Play(0), Is.True);
                Assert.That(encounter.PlayerBlock, Is.EqualTo(before + 2));
            }
            finally { Object.DestroyImmediate(item); Object.DestroyImmediate(card); }
        }

        [Test]
        public void ChosenHandCardIsExhaustedAndKeepsItsIdentityWhenRetrieved()
        {
            var chooser = ScriptableObject.CreateInstance<CardDefinition>();
            var strike = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            var retriever = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(chooser); var effects = data.FindProperty("effects"); effects.arraySize = 2;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.ChooseExhaustHand;
                effects.GetArrayElementAtIndex(1).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Block;
                effects.GetArrayElementAtIndex(1).FindPropertyRelative("amount").intValue = 3;
                data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(retriever); effects = data.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.ChooseRetrieveExhaust;
                data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { chooser, strike, retriever }, 50, instanceIds: new[] { "chooser", "strike", "retriever" });
                int chooserIndex = game.Hand.ToList().IndexOf(chooser);
                Assert.That(game.Play(chooserIndex), Is.False);
                Assert.That(game.Hand.Count, Is.EqualTo(3));
                Assert.That(game.Play(chooserIndex, chosenCardIndex: game.Hand.ToList().IndexOf(strike)), Is.True);
                Assert.That(game.PlayerBlock, Is.EqualTo(3));
                Assert.That(game.ExhaustPile.Single(), Is.SameAs(strike));
                Assert.That(game.Play(game.Hand.ToList().IndexOf(retriever), chosenCardIndex: 0), Is.True);
                Assert.That(game.Hand.Single(), Is.SameAs(strike));
                Assert.That(game.HandInstanceId(0), Is.EqualTo("strike"));
            }
            finally { Object.DestroyImmediate(chooser); Object.DestroyImmediate(strike); Object.DestroyImmediate(retriever); }
        }

        [Test]
        public void EmptyChoicePileDoesNotReturnTheCardJustPlayed()
        {
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(card); var effects = data.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.ChooseRetrieveDiscard;
                data.ApplyModifiedPropertiesWithoutUndo();
                var encounter = new Encounter(42, new[] { card }, 50);
                Assert.That(encounter.Play(0, chosenCardIndex: 0), Is.True);
                Assert.That(encounter.Hand, Is.Empty);
                Assert.That(encounter.DiscardPile.Single(), Is.SameAs(card));
            }
            finally { Object.DestroyImmediate(card); }
        }

        [Test]
        public void RetrievingExhaustedCopyPreservesItsRunIdentity()
        {
            var exhausted = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            var retrieve = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(exhausted); data.FindProperty("exhaust").boolValue = true; data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(retrieve);
                var effects = data.FindProperty("effects"); effects.arraySize = 1;
                var effect = effects.GetArrayElementAtIndex(0);
                effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.RetrieveExhaustTop;
                effect.FindPropertyRelative("amount").intValue = 1;
                data.ApplyModifiedPropertiesWithoutUndo();
                var encounter = new Encounter(42, new[] { exhausted, retrieve }, 50, instanceIds: new[] { "copy-a", "copy-b" });
                Assert.That(encounter.Play(encounter.Hand.ToList().IndexOf(exhausted)), Is.True);
                Assert.That(encounter.ExhaustCount, Is.EqualTo(1));
                Assert.That(encounter.Play(encounter.Hand.ToList().IndexOf(retrieve)), Is.True);
                Assert.That(encounter.ExhaustCount, Is.Zero);
                Assert.That(encounter.HandInstanceId(encounter.Hand.ToList().IndexOf(exhausted)), Is.EqualTo("copy-a"));
            }
            finally { Object.DestroyImmediate(exhausted); Object.DestroyImmediate(retrieve); }
        }

        [Test]
        public void HandCountConditionUsesStateAfterPlayedCardLeavesHand()
        {
            var conditional = ScriptableObject.CreateInstance<CardDefinition>();
            var other = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            try
            {
                var data = new SerializedObject(conditional);
                var effects = data.FindProperty("effects"); effects.arraySize = 1;
                var effect = effects.GetArrayElementAtIndex(0);
                effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Block;
                effect.FindPropertyRelative("amount").intValue = 7;
                effect.FindPropertyRelative("condition").enumValueIndex = (int)EffectCondition.HandCountAtLeast;
                effect.FindPropertyRelative("threshold").intValue = 1;
                data.ApplyModifiedPropertiesWithoutUndo();
                var withOther = new Encounter(42, new[] { conditional, other }, 50);
                Assert.That(withOther.Play(withOther.Hand.ToList().IndexOf(conditional)), Is.True);
                Assert.That(withOther.PlayerBlock, Is.EqualTo(7));
                var alone = new Encounter(42, new[] { conditional }, 50);
                Assert.That(alone.Play(0), Is.True);
                Assert.That(alone.PlayerBlock, Is.Zero);
            }
            finally { Object.DestroyImmediate(conditional); Object.DestroyImmediate(other); }
        }

        [Test]
        public void EquipmentTriggersOnlyForMatchingDrawnCardType()
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            var attack = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            var skill = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Guard"));
            try
            {
                var data = new SerializedObject(attack); data.FindProperty("cardType").enumValueIndex = (int)CardType.Attack; data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(skill); data.FindProperty("cardType").enumValueIndex = (int)CardType.Skill; data.ApplyModifiedPropertiesWithoutUndo();
                data = new SerializedObject(item);
                var triggers = data.FindProperty("triggeredEffects"); triggers.arraySize = 1;
                var trigger = triggers.GetArrayElementAtIndex(0);
                trigger.FindPropertyRelative("trigger").enumValueIndex = (int)CombatTrigger.CardDrawn;
                trigger.FindPropertyRelative("cardTypeFilter").enumValueIndex = (int)CardType.Attack;
                var effect = trigger.FindPropertyRelative("effect");
                effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Block;
                effect.FindPropertyRelative("amount").intValue = 2;
                effect.FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.Self;
                data.ApplyModifiedPropertiesWithoutUndo();
                var encounter = new Encounter(42, new[] { attack, skill }, 50, itemTriggers: item.TriggeredEffects);
                Assert.That(encounter.PlayerBlock, Is.EqualTo(2));
            }
            finally { Object.DestroyImmediate(item); Object.DestroyImmediate(attack); Object.DestroyImmediate(skill); }
        }

        [Test]
        public void DefeatingEnemyTriggersOnceAndDoesNotTriggerRepeatedly()
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            var attack = Object.Instantiate(Resources.Load<CardDefinition>("PrototypeCards/Strike"));
            try
            {
                var data = new SerializedObject(item);
                var triggers = data.FindProperty("triggeredEffects"); triggers.arraySize = 1;
                var trigger = triggers.GetArrayElementAtIndex(0);
                trigger.FindPropertyRelative("trigger").enumValueIndex = (int)CombatTrigger.EnemyDefeated;
                var effect = trigger.FindPropertyRelative("effect");
                effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Block;
                effect.FindPropertyRelative("amount").intValue = 4;
                effect.FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.Self;
                data.ApplyModifiedPropertiesWithoutUndo();
                var encounter = new Encounter(42, new[] { attack }, 50, enemyMaxHealth: 6, itemTriggers: item.TriggeredEffects);
                Assert.That(encounter.Play(0), Is.True);
                Assert.That(encounter.PlayerBlock, Is.EqualTo(4));
                Assert.That(encounter.Result, Is.EqualTo(EncounterResult.Victory));
            }
            finally { Object.DestroyImmediate(item); Object.DestroyImmediate(attack); }
        }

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
