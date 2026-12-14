using UnityEngine;
using System;
using System.Collections.Generic;

namespace Arathos.Cards
{
    public enum CardEffect { Damage, Block, Weakness, Heal, Draw, Energy, Vulnerable, Frail, Strength, Dexterity, Poison, Artifact, Thorns, Intangible, Regen, Doom, StrengthDown, DexterityDown, CreateCard, DiscountHandThisTurn }
    public enum EffectTarget { Automatic, Self, SelectedEnemy, AllEnemies, SelectedEnemies }
    public enum CardRarity { Common, Uncommon, Rare, Special, Epic, Legendary }
    public enum CardSet { General, Mutant, Agent }
    public enum CardType { Unspecified, Attack, Skill, Power, Status, Curse }
    public enum EffectCondition { Always, TargetHasWeakness, TargetHasVulnerable, TargetHasPoison, TargetHealthAtOrBelowPercent, SourceHealthAtOrBelowPercent }
    public enum CombatTrigger { TurnStart, CardPlayed, CardExhausted }
    public enum CreatedCardDestination { Hand, DrawPile, DiscardPile }

    [Serializable]
    public sealed class CardEffectEntry
    {
        [SerializeField] private CardEffect type;
        [SerializeField, Min(0)] private int amount;
        [SerializeField] private EffectTarget target;
        [SerializeField] private EffectCondition condition;
        [SerializeField, Range(0, 100)] private int healthPercent;
        [SerializeField, Min(0), Tooltip("0 or 1 resolves once; larger values repeat the effect.")] private int repeatCount;
        [SerializeField] private CardDefinition createdCard;
        [SerializeField] private CreatedCardDestination createdCardDestination;
        public CardEffect Type => type;
        public int Amount => amount;
        public EffectTarget Target => target;
        public EffectCondition Condition => condition;
        public int HealthPercent => healthPercent;
        public int RepeatCount => Math.Max(1, repeatCount);
        public CardDefinition CreatedCard => createdCard;
        public CreatedCardDestination CreatedCardDestination => createdCardDestination;
    }

    [Serializable]
    public sealed class TriggeredEffect
    {
        [SerializeField] private CombatTrigger trigger;
        [SerializeField] private CardEffectEntry effect = new CardEffectEntry();
        public CombatTrigger Trigger => trigger;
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
