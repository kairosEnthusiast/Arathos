using UnityEngine;
using System;
using System.Collections.Generic;

namespace Arathos.Cards
{
    public enum CardEffect { Damage, Block, Weakness, Heal, Draw, Energy, Vulnerable, Frail, Strength, Dexterity, Poison, Artifact, Thorns, Intangible, Regen, Doom, StrengthDown, DexterityDown, CreateCard, DiscountHandThisTurn, IncreaseHandCostThisTurn, RetrieveDiscardTop, RetrieveExhaustTop, ChooseDiscardHand, ChooseExhaustHand, ChooseRetrieveDiscard, ChooseRetrieveExhaust, ChooseDiscountHand, ChooseIncreaseHandCost, LoseHealth, ShuffleDiscardIntoDraw, DiscardDrawTop, MoveDiscardTopToDraw, RemoveAllPowers, ChooseDiscountCombat, ChooseIncreaseCostCombat, ChooseDiscountUntilPlayed, ChooseIncreaseCostUntilPlayed, ExhaustDrawTop, ExhaustDiscardTop, ShuffleDrawPile, RemoveSpecificPower, RemoveDebuffs, RemoveBuffs }
    public enum EffectTarget { Automatic, Self, SelectedEnemy, AllEnemies, SelectedEnemies }
    public enum CardRarity { Common, Uncommon, Rare, Special, Epic, Legendary }
    public enum CardSet { General, Mutant, Agent }
    public enum CardType { Unspecified, Attack, Skill, Power, Status, Curse }
    public enum EffectCondition { Always, TargetHasWeakness, TargetHasVulnerable, TargetHasPoison, TargetHealthAtOrBelowPercent, SourceHealthAtOrBelowPercent, EnergyAtLeast, HandCountAtLeast, DrawCountAtLeast, DiscardCountAtLeast, ExhaustCountAtLeast, CardsPlayedThisTurnAtLeast, SourceHasBlock, TargetHasBlock }
    public enum CombatTrigger { TurnStart, CardPlayed, CardExhausted, TurnEnd, CardDrawn, CardDiscarded, PlayerDamaged, BlockGained, EnemyDefeated }
    public enum CreatedCardDestination { Hand, DrawPile, DiscardPile }
    public enum CardGenerationMode { Specific, RandomPool }

    [Serializable]
    public sealed class CardEffectEntry
    {
        [SerializeField] private CardEffect type;
        [SerializeField, Min(0)] private int amount;
        [SerializeField] private EffectTarget target;
        [SerializeField] private EffectCondition condition;
        [SerializeField, Range(0, 100)] private int healthPercent;
        [SerializeField, Min(0)] private int threshold;
        [SerializeField, Min(0), Tooltip("Number of cards to select; 0 defaults to 1.")] private int selectionCount;
        [SerializeField, Min(0), Tooltip("0 or 1 resolves once; larger values repeat the effect.")] private int repeatCount;
        [SerializeField] private CardDefinition createdCard;
        [SerializeField] private CardGenerationMode generationMode;
        [SerializeField] private List<CardDefinition> generatedCardPool = new List<CardDefinition>();
        [SerializeField] private CreatedCardDestination createdCardDestination;
        [SerializeField, Tooltip("Power definition removed by Remove Specific Power.")] private CardDefinition powerToRemove;
        public CardEffect Type => type;
        public int Amount => amount;
        public EffectTarget Target => target;
        public EffectCondition Condition => condition;
        public int HealthPercent => healthPercent;
        public int Threshold => threshold;
        public int SelectionCount => Math.Max(1, selectionCount);
        public int RepeatCount => Math.Max(1, repeatCount);
        public CardDefinition CreatedCard => createdCard;
        public CardGenerationMode GenerationMode => generationMode;
        public IReadOnlyList<CardDefinition> GeneratedCardPool => generatedCardPool.AsReadOnly();
        public CreatedCardDestination CreatedCardDestination => createdCardDestination;
        public CardDefinition PowerToRemove => powerToRemove;
    }

    [Serializable]
    public sealed class TriggeredEffect
    {
        [SerializeField] private CombatTrigger trigger;
        [SerializeField, Tooltip("Unspecified matches any card type; applies to card events only.")] private CardType cardTypeFilter;
        [SerializeField] private CardEffectEntry effect = new CardEffectEntry();
        public CombatTrigger Trigger => trigger;
        public CardType CardTypeFilter => cardTypeFilter;
        public CardEffectEntry Effect => effect;
    }

    [CreateAssetMenu(fileName = "New Card", menuName = "Arathos/Card")]
    public sealed class CardDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private bool placeholder;
        [SerializeField] private CardSet cardSet;
        [SerializeField] private CardType cardType;
        [SerializeField, Tooltip("Card definition used when an individual copy is upgraded.")] private CardDefinition upgradeTo;
        [SerializeField] private bool exhaust;
        [SerializeField] private bool banish;
        [SerializeField] private bool retain;
        [SerializeField] private bool ethereal;
        [SerializeField] private bool innate;
        [SerializeField] private bool unplayable;
        [SerializeField, HideInInspector] private string persistentId;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite artwork;
        [SerializeField, Min(0)] private int cost;
        [SerializeField] private CardRarity rarity;
        [SerializeField] private List<CardEffectEntry> effects = new List<CardEffectEntry>();
        [SerializeField] private List<CardEffectEntry> endOfTurnEffects = new List<CardEffectEntry>();
        [SerializeField] private List<TriggeredEffect> triggeredEffects = new List<TriggeredEffect>();
        [SerializeField, Min(0)] private int startingCopies;
        [SerializeField, InspectorName("Lootable")] private bool rewardEligible = true;
        [SerializeField, Tooltip("Empty means available in every biome.")] private List<BiomeDefinition> biomes = new List<BiomeDefinition>();

        public string DisplayName => displayName;
        public bool Placeholder => placeholder;
        public CardSet Set => cardSet;
        public CardType Type => cardType;
        public CardDefinition UpgradeTo => upgradeTo;
        public bool Exhaust => exhaust;
        public bool Banish => banish;
        public bool Retain => retain;
        public bool Ethereal => ethereal;
        public bool Innate => innate;
        public bool Unplayable => unplayable;
        public string PersistentId => persistentId;
        public string Description => description;
        public Sprite Artwork => artwork;
        public int Cost => cost;
        public CardRarity Rarity => rarity;
        public IReadOnlyList<CardEffectEntry> Effects => effects.AsReadOnly();
        public IReadOnlyList<CardEffectEntry> EndOfTurnEffects => endOfTurnEffects.AsReadOnly();
        public IReadOnlyList<TriggeredEffect> TriggeredEffects => triggeredEffects.AsReadOnly();
        public int StartingCopies => startingCopies;
        public bool Lootable => rewardEligible;
        public bool AvailableIn(BiomeDefinition biome) => biomes.Count == 0 || (biome != null && biomes.Contains(biome));
#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(persistentId)) persistentId = Guid.NewGuid().ToString("N");
        }
#endif
    }
}
