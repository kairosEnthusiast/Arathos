using Arathos.Prototype;
using Arathos.Cards;
using UnityEngine;
using System.Linq;
using UnityEditor;
using NUnit.Framework;

namespace Arathos.Tests
{
    public class EncounterTests
    {
        [Test]
        public void ReorderingMovesTheChosenCardAndRejectsInvalidIndices()
        {
            var cards = Resources.LoadAll<CardDefinition>("PrototypeCards").Where(c => c.StartingCopies > 0).ToArray();
            var game = new Encounter(42, cards, Encounter.PlayerMaxHealth);
            var first = game.Hand[0];
            var last = game.Hand[game.Hand.Count - 1];
            Assert.That(game.ReorderHand(0, game.Hand.Count - 1), Is.True);
            Assert.That(game.Hand[game.Hand.Count - 1], Is.SameAs(first));
            Assert.That(game.Hand[game.Hand.Count - 2], Is.SameAs(last));
            Assert.That(game.ReorderHand(-1, 0), Is.False);
            Assert.That(game.ReorderHand(0, game.Hand.Count), Is.False);
        }
        [Test]
        public void CardsHealPlayerAndGrantEnergy()
        {
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(card);
                data.FindProperty("cost").intValue = 1;
                var effects = data.FindProperty("effects"); effects.arraySize = 2;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Heal;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 7;
                effects.GetArrayElementAtIndex(1).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Energy;
                effects.GetArrayElementAtIndex(1).FindPropertyRelative("amount").intValue = 2;
                data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { card }, 35);
                Assert.That(game.Play(0), Is.True);
                Assert.That(game.PlayerHealth, Is.EqualTo(42));
                Assert.That(game.Energy, Is.EqualTo(4));
            }
            finally { Object.DestroyImmediate(card); }
        }
        [Test]
        public void ArtifactBlocksOneDebuffAndVulnerabilityAmplifiesDamage()
        {
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(card);
                var effects = data.FindProperty("effects"); effects.arraySize = 4;
                CardEffect[] kinds = { CardEffect.Artifact, CardEffect.Weakness, CardEffect.Vulnerable, CardEffect.Damage };
                int[] amounts = { 1, 2, 2, 10 };
                for (int i = 0; i < kinds.Length; i++)
                {
                    var effect = effects.GetArrayElementAtIndex(i);
                    effect.FindPropertyRelative("type").enumValueIndex = (int)kinds[i];
                    effect.FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.SelectedEnemy;
                    effect.FindPropertyRelative("amount").intValue = amounts[i];
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { card }, Encounter.PlayerMaxHealth);
                Assert.That(game.Play(0), Is.True);
                Assert.That(game.Enemies[0].Artifact, Is.Zero);
                Assert.That(game.Enemies[0].Weakness, Is.Zero);
                Assert.That(game.Enemies[0].Vulnerable, Is.EqualTo(2));
                Assert.That(game.EnemyHealth, Is.EqualTo(40));
            }
            finally { Object.DestroyImmediate(card); }
        }

        [Test]
        public void CardsCanTargetSelectedOrAllEnemies()
        {
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            var definition = ScriptableObject.CreateInstance<EncounterDefinition>();
            try
            {
                var encounterData = new SerializedObject(definition);
                var spawns = encounterData.FindProperty("enemies");
                spawns.arraySize = 2;
                for (int i = 0; i < 2; i++)
                {
                    spawns.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue = "Enemy " + i;
                    spawns.GetArrayElementAtIndex(i).FindPropertyRelative("health").intValue = 30;
                }
                encounterData.ApplyModifiedPropertiesWithoutUndo();
                var cardData = new SerializedObject(card);
                var effects = cardData.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Damage;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 10;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.SelectedEnemy;
                cardData.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { card, card }, Encounter.PlayerMaxHealth, spawns: definition.Enemies);
                Assert.That(game.Play(0, 1), Is.True);
                Assert.That(game.Enemies[0].Health, Is.EqualTo(30));
                Assert.That(game.Enemies[1].Health, Is.EqualTo(20));
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.AllEnemies;
                cardData.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(game.Play(0, 1), Is.True);
                Assert.That(game.Enemies[0].Health, Is.EqualTo(20));
                Assert.That(game.Enemies[1].Health, Is.EqualTo(10));
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.SelectedEnemies;
                cardData.ApplyModifiedPropertiesWithoutUndo();
                var second = new Encounter(42, new[] { card }, Encounter.PlayerMaxHealth, spawns: definition.Enemies);
                Assert.That(second.Play(0, 0, new[] { 0, 1 }), Is.True);
                Assert.That(second.Enemies[0].Health, Is.EqualTo(20));
                Assert.That(second.Enemies[1].Health, Is.EqualTo(20));
            }
            finally { Object.DestroyImmediate(card); Object.DestroyImmediate(definition); }
        }

        [Test]
        public void CardsCanDrawAndApplyPlayerWeakness()
        {
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(card);
                var effects = data.FindProperty("effects"); effects.arraySize = 2;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Weakness;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("target").enumValueIndex = (int)EffectTarget.Self;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 1;
                effects.GetArrayElementAtIndex(1).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Draw;
                effects.GetArrayElementAtIndex(1).FindPropertyRelative("amount").intValue = 1;
                data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, Enumerable.Repeat(card, 6), Encounter.PlayerMaxHealth);
                Assert.That(game.Play(0), Is.True);
                Assert.That(game.Player.Weakness, Is.EqualTo(1));
                Assert.That(game.Hand.Count, Is.EqualTo(5));
                game.EndTurn();
                Assert.That(game.Player.Weakness, Is.Zero);
            }
            finally { Object.DestroyImmediate(card); }
        }
        [Test]
        public void CardCanDealDamageAndApplyWeaknessForEnemyTurns()
        {
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(card);
                var effects = data.FindProperty("effects");
                effects.arraySize = 2;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Damage;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 6;
                effects.GetArrayElementAtIndex(1).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Weakness;
                effects.GetArrayElementAtIndex(1).FindPropertyRelative("amount").intValue = 2;
                data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { card }, Encounter.PlayerMaxHealth);
                Assert.That(game.Play(0), Is.True);
                Assert.That(game.EnemyHealth, Is.EqualTo(49));
                Assert.That(game.EnemyWeaknessTurns, Is.EqualTo(2));
                Assert.That(game.EnemyAttackDamage(6), Is.EqualTo(4));
                Assert.That(game.EnemyAttackDamage(10), Is.EqualTo(7));
                var intent = game.EnemyIntent;
                game.EndTurn();
                Assert.That(game.EnemyWeaknessTurns, Is.EqualTo(1));
                if (intent != Move.Guard) Assert.That(game.PlayerHealth, Is.EqualTo(intent == Move.Strike ? 46 : 43));
                game.EndTurn();
                Assert.That(game.EnemyWeaknessTurns, Is.Zero);
                Assert.That(game.EnemyAttackDamage(6), Is.EqualTo(6));
            }
            finally { Object.DestroyImmediate(card); }
        }
        [Test]
        public void CardAssetValuesControlCostAndEffect()
        {
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            try
            {
                var data = new SerializedObject(card);
                data.FindProperty("displayName").stringValue = "Test attack";
                data.FindProperty("cost").intValue = 2;
                var effects = data.FindProperty("effects");
                effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Damage;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 17;
                data.ApplyModifiedPropertiesWithoutUndo();
                var game = new Encounter(42, new[] { card }, Encounter.PlayerMaxHealth);
                Assert.That(game.Play(0), Is.True);
                Assert.That(game.Energy, Is.EqualTo(1));
                Assert.That(game.EnemyHealth, Is.EqualTo(38));
            }
            finally { Object.DestroyImmediate(card); }
        }
        [Test]
        public void StartsWithHandAndPlayingAttackChangesHealthAndEnergy()
        {
            var game = new Encounter(42, Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(card => card.name).SelectMany(card => Enumerable.Repeat(card, card.StartingCopies)), Encounter.PlayerMaxHealth);
            Assert.That(game.Hand.Count, Is.EqualTo(5));
            Assert.That(game.Energy, Is.EqualTo(3));
            int attack = -1;
            for (int i = 0; i < game.Hand.Count; i++) if (game.Hand[i].DisplayName == "Strike") { attack = i; break; }
            Assert.That(attack, Is.GreaterThanOrEqualTo(0));
            Assert.That(game.Play(attack), Is.True);
            Assert.That(game.EnemyHealth, Is.EqualTo(49));
            Assert.That(game.Energy, Is.EqualTo(2));
            Assert.That(game.Hand.Count, Is.EqualTo(4));
        }

        [Test]
        public void TurnResetsEnergyDrawsAndEnemyActs()
        {
            var game = new Encounter(42, Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(card => card.name).SelectMany(card => Enumerable.Repeat(card, card.StartingCopies)), Encounter.PlayerMaxHealth);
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
            var game = new Encounter(42, Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(card => card.name).SelectMany(card => Enumerable.Repeat(card, card.StartingCopies)), Encounter.PlayerMaxHealth);
            for (int i = 0; i < 30 && game.Result == EncounterResult.Ongoing; i++) game.EndTurn();
            Assert.That(game.Result, Is.EqualTo(EncounterResult.Defeat));
            Assert.That(game.PlayerHealth, Is.Zero);
            Assert.That(game.Play(0), Is.False);
            game.EndTurn();
            Assert.That(game.PlayerHealth, Is.Zero);
        }
    }
}
