using System;
using System.Collections.Generic;
using Arathos.Cards;
using UnityEngine;

namespace Arathos.Prototype
{
    public enum ItemEffectTarget { Player, AllEnemies, SelectedEnemy }
    public enum ItemKind { Equipment, Consumable }

    [Serializable]
    public sealed class ItemGrantedCard
    {
        [SerializeField] private CardDefinition card;
        [SerializeField, Min(1)] private int copies = 1;
        public CardDefinition Card => card;
        public int Copies => copies;
    }

    [Serializable]
    public sealed class ItemEffectEntry
    {
        [SerializeField] private CardEffect type;
        [SerializeField, Min(0)] private int amount;
        [SerializeField] private ItemEffectTarget target;
        public CardEffect Type => type;
        public int Amount => amount;
        public ItemEffectTarget Target => target;
    }

    [CreateAssetMenu(fileName = "New Item", menuName = "Arathos/Item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField, HideInInspector] private string persistentId;
        [SerializeField] private string displayName;
        [SerializeField] private bool placeholder;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite artwork;
        [SerializeField] private ItemKind kind;
        [SerializeField] private ItemSetDefinition equipmentSet;
        [SerializeField] private EquipmentSlot slot;
        [SerializeField, Min(0)] private int maxHealthBonus;
        [SerializeField, Min(0)] private int startingCopies;
        [SerializeField] private List<ItemEffectEntry> combatStartEffects = new List<ItemEffectEntry>();
        [SerializeField] private List<ItemEffectEntry> useEffects = new List<ItemEffectEntry>();
        [SerializeField] private List<TriggeredEffect> triggeredEffects = new List<TriggeredEffect>();
        [SerializeField] private List<ItemGrantedCard> grantedCards = new List<ItemGrantedCard>();
        public string PersistentId => persistentId;
        public string DisplayName => displayName;
        public bool Placeholder => placeholder;
        public string Description => description;
        public Sprite Artwork => artwork;
        public ItemKind Kind => kind;
        public ItemSetDefinition EquipmentSet => equipmentSet;
        public EquipmentSlot Slot => slot;
        public int MaxHealthBonus => maxHealthBonus;
        public int StartingCopies => startingCopies;
        public IReadOnlyList<ItemEffectEntry> CombatStartEffects => combatStartEffects.AsReadOnly();
        public IReadOnlyList<ItemEffectEntry> UseEffects => useEffects.AsReadOnly();
        public IReadOnlyList<TriggeredEffect> TriggeredEffects => triggeredEffects.AsReadOnly();
        public IReadOnlyList<ItemGrantedCard> GrantedCards => grantedCards.AsReadOnly();
#if UNITY_EDITOR
        private void OnValidate() { if (string.IsNullOrEmpty(persistentId)) persistentId = Guid.NewGuid().ToString("N"); }
#endif
    }
}
