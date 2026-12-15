using System.Collections.Generic;
using System.Linq;
using Arathos.Cards;
using Arathos.Prototype;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Arathos.Tests
{
    public class EnemyBehaviorTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        private CardDefinition Card(string name, CardEffect effect, int amount, int cost = 1)
        {
            var card = ScriptableObject.CreateInstance<CardDefinition>(); created.Add(card);
            var data = new SerializedObject(card);
            data.FindProperty("displayName").stringValue = name;
            data.FindProperty("cost").intValue = cost;
            var effects = data.FindProperty("effects"); effects.arraySize = 1;
            effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)effect;
            effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = amount;
            data.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        private Encounter Setup(CardDefinition playerCard, CardDefinition attack, CardDefinition guard, EnemyCondition condition, int threshold)
        {
            var enemy = ScriptableObject.CreateInstance<EnemyDefinition>(); created.Add(enemy);
            var data = new SerializedObject(enemy);
            data.FindProperty("maxHealth").intValue = 20;
            data.FindProperty("energyPerTurn").intValue = 2;
            data.FindProperty("cardsPerTurn").intValue = 3;
            var pool = data.FindProperty("cardPool"); pool.arraySize = 2;
            pool.GetArrayElementAtIndex(0).FindPropertyRelative("card").objectReferenceValue = attack;
            pool.GetArrayElementAtIndex(0).FindPropertyRelative("copies").intValue = 2;
            pool.GetArrayElementAtIndex(1).FindPropertyRelative("card").objectReferenceValue = guard;
            pool.GetArrayElementAtIndex(1).FindPropertyRelative("copies").intValue = 1;
            var rules = data.FindProperty("moveset"); rules.arraySize = 3;
            Rule(rules.GetArrayElementAtIndex(0), attack, EnemyCondition.Always, 0, 3);
            Rule(rules.GetArrayElementAtIndex(1), guard, EnemyCondition.Always, 0, 1);
            Rule(rules.GetArrayElementAtIndex(2), guard, condition, threshold, 10);
            data.ApplyModifiedPropertiesWithoutUndo();
            var definition = ScriptableObject.CreateInstance<EncounterDefinition>(); created.Add(definition);
            var spawnData = new SerializedObject(definition);
            var spawns = spawnData.FindProperty("enemies"); spawns.arraySize = 1;
            spawns.GetArrayElementAtIndex(0).FindPropertyRelative("enemy").objectReferenceValue = enemy;
            spawnData.ApplyModifiedPropertiesWithoutUndo();
            return new Encounter(42, new[] { playerCard, playerCard, playerCard }, Encounter.PlayerMaxHealth, spawns: definition.Enemies);
        }

        private static void Rule(SerializedProperty rule, CardDefinition card, EnemyCondition condition, int threshold, int priority)
        {
            rule.FindPropertyRelative("card").objectReferenceValue = card;
            rule.FindPropertyRelative("condition").enumValueIndex = (int)condition;
            rule.FindPropertyRelative("threshold").intValue = threshold;
            rule.FindPropertyRelative("priority").intValue = priority;
        }

        [Test]
        public void EnemyStatusCreatesCardAtEndOfTurnForNextPlan()
        {
            var attack = Card("Enemy jab", CardEffect.Damage, 2);
            var generated = Card("Generated guard", CardEffect.Block, 3, 0);
            var status = Card("Enemy status", CardEffect.Block, 0);
            var data = new SerializedObject(status); data.FindProperty("unplayable").boolValue = true;
            data.FindProperty("ethereal").boolValue = true;
            var effects = data.FindProperty("endOfTurnEffects"); effects.arraySize = 1;
            var effect = effects.GetArrayElementAtIndex(0);
            effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.CreateCard;
            effect.FindPropertyRelative("amount").intValue = 1;
            effect.FindPropertyRelative("createdCard").objectReferenceValue = generated;
            effect.FindPropertyRelative("createdCardDestination").enumValueIndex = (int)CreatedCardDestination.DrawPile;
            data.ApplyModifiedPropertiesWithoutUndo();
            var game = Setup(Card("Player block", CardEffect.Block, 1), attack, status, EnemyCondition.Always, 0);
            game.EndTurn();
            Assert.That(game.Enemies[0].PlannedCards, Does.Contain(generated));
        }

        [Test]
        public void EnemyUnplayableEtherealStatusLosesHealthBeforeExhausting()
        {
            var attack = Card("Enemy jab", CardEffect.Damage, 2);
            var status = Card("Enemy status", CardEffect.Block, 0);
            var data = new SerializedObject(status);
            data.FindProperty("unplayable").boolValue = true;
            data.FindProperty("ethereal").boolValue = true;
            var effects = data.FindProperty("endOfTurnEffects"); effects.arraySize = 1;
            effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.LoseHealth;
            effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 4;
            data.ApplyModifiedPropertiesWithoutUndo();
            var game = Setup(Card("Player block", CardEffect.Block, 1), attack, status, EnemyCondition.Always, 0);
            game.EndTurn();
            Assert.That(game.Enemies[0].Health, Is.EqualTo(16));
            game.EndTurn();
            Assert.That(game.Enemies[0].Health, Is.EqualTo(16));
        }

        [Test]
        public void EnemyCreatesCombatOnlyCardForNextPlan()
        {
            var attack = Card("Enemy jab", CardEffect.Damage, 2);
            var generated = Card("Generated guard", CardEffect.Block, 3, 0);
            var creator = Card("Creator", CardEffect.CreateCard, 1);
            var data = new SerializedObject(creator);
            var effect = data.FindProperty("effects").GetArrayElementAtIndex(0);
            effect.FindPropertyRelative("createdCard").objectReferenceValue = generated;
            effect.FindPropertyRelative("createdCardDestination").enumValueIndex = (int)CreatedCardDestination.DrawPile;
            data.ApplyModifiedPropertiesWithoutUndo();
            var game = Setup(Card("Player block", CardEffect.Block, 1), attack, creator, EnemyCondition.Always, 0);
            Assert.That(game.Enemies[0].PlannedCards.Any(c => c == creator), Is.True);
            game.EndTurn();
            Assert.That(game.Enemies[0].PlannedCards.Any(c => c == generated), Is.True);
        }

        [Test]
        public void EnemyPowerActivatesOnLaterEnemyTurns()
        {
            var attack = Card("Enemy jab", CardEffect.Damage, 2);
            var power = Card("Enemy power", CardEffect.Block, 0);
            var data = new SerializedObject(power);
            data.FindProperty("cardType").enumValueIndex = (int)CardType.Power;
            var triggers = data.FindProperty("triggeredEffects"); triggers.arraySize = 1;
            var trigger = triggers.GetArrayElementAtIndex(0);
            trigger.FindPropertyRelative("trigger").enumValueIndex = (int)CombatTrigger.TurnStart;
            var effect = trigger.FindPropertyRelative("effect");
            effect.FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Strength;
            effect.FindPropertyRelative("amount").intValue = 1;
            effect.FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.Self;
            data.ApplyModifiedPropertiesWithoutUndo();
            var game = Setup(Card("Player block", CardEffect.Block, 1), attack, power, EnemyCondition.Always, 0);
            Assert.That(game.Enemies[0].PlannedCards.Any(c => c == power), Is.True);
            game.EndTurn();
            Assert.That(game.Enemies[0].Strength, Is.Zero);
            game.EndTurn();
            Assert.That(game.Enemies[0].Strength, Is.EqualTo(1));
            Assert.That(game.Enemies[0].PlannedCards.Any(c => c == power), Is.False);
        }

        [Test]
        public void EnemyExhaustsPlayedCardsAndCannotPlayUnplayableCards()
        {
            var attack = Card("Enemy jab", CardEffect.Damage, 2);
            var guard = Card("Enemy guard", CardEffect.Block, 4);
            var data = new SerializedObject(attack); data.FindProperty("exhaust").boolValue = true; data.ApplyModifiedPropertiesWithoutUndo();
            data = new SerializedObject(guard); data.FindProperty("unplayable").boolValue = true; data.ApplyModifiedPropertiesWithoutUndo();
            var game = Setup(Card("Player block", CardEffect.Block, 1), attack, guard, EnemyCondition.Always, 0);
            Assert.That(game.Enemies[0].PlannedCards.Count, Is.EqualTo(2));
            game.EndTurn();
            Assert.That(game.Enemies[0].PlannedCards, Is.Empty);
        }

        [Test]
        public void EnemyWithNoCardPoolCannotSpawnInEncounter()
        {
            var enemy = ScriptableObject.CreateInstance<EnemyDefinition>(); created.Add(enemy);
            var encounter = ScriptableObject.CreateInstance<EncounterDefinition>(); created.Add(encounter);
            var data = new SerializedObject(encounter);
            var spawns = data.FindProperty("enemies"); spawns.arraySize = 1;
            spawns.GetArrayElementAtIndex(0).FindPropertyRelative("enemy").objectReferenceValue = enemy;
            data.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(enemy.ReadyForCombat(), Is.False);
            Assert.That(encounter.AvailableIn(null), Is.False);
        }

        [Test]
        public void EnemyPlansDrawnCardsWithinEnergyAndChangesPreferenceAtLowHealth()
        {
            var attack = Card("Enemy jab", CardEffect.Damage, 2);
            var guard = Card("Enemy guard", CardEffect.Block, 4);
            var game = Setup(Card("Player attack", CardEffect.Damage, 12), attack, guard, EnemyCondition.HealthAtOrBelowPercent, 50);
            var enemy = game.Enemies[0];
            Assert.That(enemy.PlannedCards.Count, Is.EqualTo(2));
            Assert.That(enemy.PlannedCards[0], Is.SameAs(attack));
            Assert.That(enemy.PlannedCards[1], Is.SameAs(attack));
            Assert.That(game.Play(0), Is.True);
            Assert.That(enemy.PlannedCards[0], Is.SameAs(attack), "The announced plan stays fixed during the player's turn.");
            game.EndTurn();
            Assert.That(game.PlayerHealth, Is.EqualTo(46));
            Assert.That(enemy.PlannedCards[0], Is.SameAs(guard));
            Assert.That(enemy.PlannedCards.Count, Is.EqualTo(2));
        }

        [Test]
        public void EnemyCanReactToPreviousPlayerAttacks()
        {
            var attack = Card("Enemy jab", CardEffect.Damage, 1);
            var guard = Card("Enemy guard", CardEffect.Block, 4);
            var game = Setup(Card("Player attack", CardEffect.Damage, 1), attack, guard, EnemyCondition.PlayerAttacksLastTurnAtLeast, 2);
            game.Play(0); game.Play(0);
            game.EndTurn();
            Assert.That(game.Enemies[0].PlannedCards[0], Is.SameAs(guard));
        }

        [Test]
        public void EnemyDebuffPersistsIntoPlayerTurn()
        {
            var weakness = Card("Weaken", CardEffect.Weakness, 1);
            var game = Setup(Card("Player attack", CardEffect.Damage, 1), weakness, Card("Guard", CardEffect.Block, 1), EnemyCondition.Always, 0);
            game.EndTurn();
            Assert.That(game.Player.Weakness, Is.GreaterThan(0));
            game.Play(0);
            Assert.That(game.Enemies[0].Health, Is.EqualTo(20), "One damage is reduced to zero by Weakness.");
        }

        [Test]
        public void EnergyCardsCanExpandAVisiblePlan()
        {
            var energy = Card("Charge", CardEffect.Energy, 2);
            var attack = Card("Attack", CardEffect.Damage, 3);
            var game = Setup(Card("Player guard", CardEffect.Block, 1), energy, attack, EnemyCondition.HealthAtOrBelowPercent, 0);
            Assert.That(game.Enemies[0].PlannedCards.Count, Is.EqualTo(3));
            Assert.That(game.Enemies[0].PlannedCards[0], Is.SameAs(energy));
            Assert.That(game.Enemies[0].PlannedEnergy, Is.EqualTo(3));
            game.EndTurn();
            Assert.That(game.PlayerHealth, Is.EqualTo(47));
        }

        [Test]
        public void OncePerCombatRulePreventsRepeatingCardInLaterPlans()
        {
            var attack = Card("Enemy jab", CardEffect.Damage, 1);
            var guard = Card("Enemy guard", CardEffect.Block, 4);
            var game = Setup(Card("Player guard", CardEffect.Block, 1), attack, guard, EnemyCondition.HealthAtOrBelowPercent, 0);
            var data = new SerializedObject(game.Enemies[0].Definition);
            data.FindProperty("moveset").GetArrayElementAtIndex(0).FindPropertyRelative("oncePerCombat").boolValue = true;
            data.ApplyModifiedPropertiesWithoutUndo();
            game.EndTurn();
            Assert.That(game.Enemies[0].PlannedCards.Any(card => card == attack), Is.False);
            Assert.That(game.Enemies[0].PlannedCards.Count, Is.EqualTo(1));
        }

        [Test]
        public void CooldownSkipsNextTurnAndThenAllowsCardAgain()
        {
            var attack = Card("Enemy jab", CardEffect.Damage, 1);
            var guard = Card("Enemy guard", CardEffect.Block, 1);
            var game = Setup(Card("Player guard", CardEffect.Block, 1), attack, guard, EnemyCondition.HealthAtOrBelowPercent, 0);
            var data = new SerializedObject(game.Enemies[0].Definition);
            data.FindProperty("moveset").GetArrayElementAtIndex(0).FindPropertyRelative("cooldownTurns").intValue = 1;
            data.ApplyModifiedPropertiesWithoutUndo();
            game.EndTurn();
            Assert.That(game.Enemies[0].PlannedCards.Any(card => card == attack), Is.False);
            game.EndTurn();
            Assert.That(game.Enemies[0].PlannedCards.Any(card => card == attack), Is.True);
        }
    }
}
