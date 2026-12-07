using System;
using System.Collections.Generic;
using Arathos.Cards;
using UnityEngine;

namespace Arathos.Prototype
{
    public enum EnemyCondition { Always, HealthAtOrBelowPercent, HealthAtOrAbovePercent, TurnAtLeast, PlayerAttacksLastTurnAtLeast, AlliesDefeatedAtLeast }
    public enum RewardRarity { Common, Uncommon, Rare, Epic, Legendary }

    [Serializable]
    public sealed class EnemyRewardPool
    {
        [SerializeField] private RewardRarity rarity;
        [SerializeField, Min(0)] private int weight = 1;
        [SerializeField] private List<CardDefinition> cards = new List<CardDefinition>();
        public RewardRarity Rarity => rarity;
        public int Weight => weight;
        public IReadOnlyList<CardDefinition> Cards => cards.AsReadOnly();
    }

    [Serializable]
    public sealed class EnemyCardCopies
    {
        [SerializeField] private CardDefinition card;
        [SerializeField, Min(1)] private int copies = 1;
        public CardDefinition Card => card;
        public int Copies => copies;
    }

    [Serializable]
    public sealed class EnemyMoveRule
    {
        [SerializeField] private CardDefinition card;
        [SerializeField] private EnemyCondition condition;
        [SerializeField, Min(0)] private int threshold;
        [SerializeField] private int priority;
        [SerializeField, Min(0), Tooltip("Whole turns after a use before this card can be used again.")] private int cooldownTurns;
        [SerializeField, Min(0), Tooltip("0 means unlimited consecutive uses.")] private int maxConsecutiveUses;
        [SerializeField] private bool oncePerCombat;
        public CardDefinition Card => card;
        public EnemyCondition Condition => condition;
        public int Threshold => threshold;
        public int Priority => priority;
        public int CooldownTurns => cooldownTurns;
        public int MaxConsecutiveUses => maxConsecutiveUses;
        public bool OncePerCombat => oncePerCombat;
    }

    [CreateAssetMenu(fileName = "New Enemy", menuName = "Arathos/Enemy")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "Enemy";
        [SerializeField, Min(0)] private int moneyReward = 25;
        [SerializeField] private List<EnemyRewardPool> rewardPools = new List<EnemyRewardPool>();
        [SerializeField, Min(1)] private int maxHealth = 55;
        [SerializeField, Min(0)] private int energyPerTurn = 3;
        [SerializeField, Min(1)] private int cardsPerTurn = 5;
        [SerializeField, Tooltip("Empty means available in every biome.")] private List<BiomeDefinition> biomes = new List<BiomeDefinition>();
        [SerializeField] private Sprite artwork;
        [SerializeField] private List<EnemyCardCopies> cardPool = new List<EnemyCardCopies>();
        [SerializeField, Tooltip("Rules only apply when their card is drawn. Higher priority wins. A card with rules is unavailable unless a rule matches.")] private List<EnemyMoveRule> moveset = new List<EnemyMoveRule>();
        public string DisplayName => displayName;
        public int MoneyReward => moneyReward;
        public IReadOnlyList<EnemyRewardPool> RewardPools => rewardPools.AsReadOnly();
        public int MaxHealth => maxHealth;
        public int EnergyPerTurn => energyPerTurn;
        public int CardsPerTurn => cardsPerTurn;
        public Sprite Artwork => artwork;
        public IReadOnlyList<EnemyCardCopies> CardPool => cardPool.AsReadOnly();
        public IReadOnlyList<EnemyMoveRule> Moveset => moveset.AsReadOnly();
        public bool AvailableIn(BiomeDefinition biome) => biomes.Count == 0 || (biome != null && biomes.Contains(biome));
        public bool ReadyForCombat()
        {
            if (maxHealth < 1 || cardPool.Count == 0) return false;
            foreach (var entry in cardPool) if (entry == null || entry.Card == null || entry.Copies < 1) return false;
            return true;
        }
    }
}
