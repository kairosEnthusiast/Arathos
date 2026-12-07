using System.Linq;
using Arathos.Cards;
using Arathos.Prototype;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Arathos.Tests
{
    public class RewardTests
    {
        [Test]
        public void MultipleEnemiesPayExactlyOnceWhenEachDies()
        {
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            var enemy = Object.Instantiate(Resources.Load<EnemyDefinition>("PrototypeEnemies/WestKaijuEnemy"));
            var definition = ScriptableObject.CreateInstance<EncounterDefinition>();
            try
            {
                var cardData = new SerializedObject(card);
                cardData.FindProperty("startingCopies").intValue = 2;
                cardData.FindProperty("cost").intValue = 0;
                var effects = cardData.FindProperty("effects"); effects.arraySize = 1;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)CardEffect.Damage;
                effects.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 100;
                cardData.ApplyModifiedPropertiesWithoutUndo();
                var encounterData = new SerializedObject(definition);
                var spawns = encounterData.FindProperty("enemies"); spawns.arraySize = 2;
                for (int i = 0; i < 2; i++) spawns.GetArrayElementAtIndex(i).FindPropertyRelative("enemy").objectReferenceValue = enemy;
                encounterData.ApplyModifiedPropertiesWithoutUndo();
                var biomes = new[] { Resources.Load<BiomeDefinition>("PrototypeBiomes/West"), Resources.Load<BiomeDefinition>("PrototypeBiomes/East") };
                var run = new PrototypeRun(42, new[] { card }, biomes, new[] { definition });
                Assert.That(run.Visit(0, 0), Is.True);
                Assert.That(run.Encounter.Play(0, 0), Is.True);
                run.RefreshCombatRewards(); run.RefreshCombatRewards();
                Assert.That(run.Money, Is.EqualTo(25));
                Assert.That(run.Encounter.Play(0, 1), Is.True);
                run.RefreshCombatRewards();
                Assert.That(run.Money, Is.EqualTo(50));
                Assert.That(run.CollectVictory(), Is.True);
                Assert.That(run.Money, Is.EqualTo(50));
            }
            finally { Object.DestroyImmediate(card); Object.DestroyImmediate(enemy); Object.DestroyImmediate(definition); }
        }
        [Test]
        public void EnemyPaysOnceAndRewardsComeFromItsRarityPool()
        {
            var cards = Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(card => card.name).ToArray();
            var strike = cards.Single(card => card.name == "Strike");
            var enemy = Object.Instantiate(Resources.Load<EnemyDefinition>("PrototypeEnemies/WestKaijuEnemy"));
            var definition = ScriptableObject.CreateInstance<EncounterDefinition>();
            try
            {
                var data = new SerializedObject(enemy);
                data.FindProperty("moneyReward").intValue = 37;
                var pools = data.FindProperty("rewardPools"); pools.arraySize = 1;
                var pool = pools.GetArrayElementAtIndex(0);
                pool.FindPropertyRelative("rarity").enumValueIndex = (int)RewardRarity.Legendary;
                pool.FindPropertyRelative("weight").intValue = 1;
                var poolCards = pool.FindPropertyRelative("cards"); poolCards.arraySize = 1;
                poolCards.GetArrayElementAtIndex(0).objectReferenceValue = strike;
                data.ApplyModifiedPropertiesWithoutUndo();
                var encounterData = new SerializedObject(definition);
                var spawns = encounterData.FindProperty("enemies"); spawns.arraySize = 1;
                spawns.GetArrayElementAtIndex(0).FindPropertyRelative("enemy").objectReferenceValue = enemy;
                encounterData.ApplyModifiedPropertiesWithoutUndo();
                var biomes = new[] { Resources.Load<BiomeDefinition>("PrototypeBiomes/West"), Resources.Load<BiomeDefinition>("PrototypeBiomes/East") };
                var run = new PrototypeRun(42, cards, biomes, new[] { definition });
                Assert.That(run.Visit(0, 0), Is.True);
                Win(run.Encounter);
                run.RefreshCombatRewards(); run.RefreshCombatRewards();
                Assert.That(run.Money, Is.EqualTo(37));
                Assert.That(run.CollectVictory(), Is.True);
                Assert.That(run.Money, Is.EqualTo(37));
                Assert.That(run.BucketRarities.All(r => r == RewardRarity.Legendary), Is.True);
                Assert.That(run.Buckets.SelectMany(b => b).All(card => card == strike), Is.True);
            }
            finally { Object.DestroyImmediate(enemy); Object.DestroyImmediate(definition); }
        }

        [Test]
        public void DeckProfileCountsCopiesAndFavorsMatchingCards()
        {
            var strike = Resources.Load<CardDefinition>("PrototypeCards/Strike");
            var heavy = Resources.Load<CardDefinition>("PrototypeCards/HeavyStrike");
            var guard = Resources.Load<CardDefinition>("PrototypeCards/Guard");
            var profile = DeckProfile.FromDeck(new[] { strike, strike, heavy, guard });
            Assert.That(profile.AttackCards, Is.EqualTo(3));
            Assert.That(profile.HeavyAttackCards, Is.EqualTo(1));
            Assert.That(profile.WeightFor(heavy), Is.GreaterThan(profile.WeightFor(guard)));
            var singleHeavy = DeckProfile.FromDeck(Enumerable.Repeat(guard, 9).Concat(new[] { heavy }));
            Assert.That(singleHeavy.WeightFor(heavy), Is.GreaterThan(singleHeavy.WeightFor(guard)));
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
