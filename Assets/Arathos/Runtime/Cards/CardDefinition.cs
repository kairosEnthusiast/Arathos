using UnityEngine;
using System;
using System.Collections.Generic;

namespace Arathos.Cards
{
    public enum CardEffect { Damage, Block, Weakness, Heal, Draw, Energy, Vulnerable, Frail, Strength, Dexterity, Poison, Artifact, Thorns, Intangible, Regen, Doom, StrengthDown, DexterityDown }
    public enum EffectTarget { Automatic, Self, SelectedEnemy, AllEnemies, SelectedEnemies }
    public enum CardRarity { Common, Uncommon, Rare, Special, Epic, Legendary }

    [Serializable]
    public sealed class CardEffectEntry
    {
        [SerializeField] private CardEffect type;
        [SerializeField, Min(0)] private int amount;
        [SerializeField] private EffectTarget target;
        public CardEffect Type => type;
        public int Amount => amount;
        public EffectTarget Target => target;
    }

    [CreateAssetMenu(fileName = "New Card", menuName = "Arathos/Card")]
    public sealed class CardDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, HideInInspector] private string persistentId;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite artwork;
        [SerializeField, Min(0)] private int cost;
        [SerializeField] private CardRarity rarity;
        [SerializeField] private List<CardEffectEntry> effects = new List<CardEffectEntry>();
        [SerializeField, Min(0)] private int startingCopies;
        [SerializeField, InspectorName("Lootable")] private bool rewardEligible = true;
        [SerializeField, Tooltip("Empty means available in every biome.")] private List<BiomeDefinition> biomes = new List<BiomeDefinition>();

        public string DisplayName => displayName;
        public string PersistentId => persistentId;
        public string Description => description;
        public Sprite Artwork => artwork;
        public int Cost => cost;
        public CardRarity Rarity => rarity;
        public IReadOnlyList<CardEffectEntry> Effects => effects.AsReadOnly();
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
