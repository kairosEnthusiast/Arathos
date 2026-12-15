using System;
using System.Collections.Generic;
using Arathos.Cards;
using UnityEngine;

namespace Arathos.Prototype
{
    [Serializable]
    public sealed class ItemSetBonus
    {
        [SerializeField, Min(1)] private int requiredPieces = 2;
        [SerializeField, Min(0)] private int maxHealthBonus;
        [SerializeField] private List<ItemEffectEntry> combatStartEffects = new List<ItemEffectEntry>();
        [SerializeField] private List<TriggeredEffect> triggeredEffects = new List<TriggeredEffect>();
        public int RequiredPieces => requiredPieces;
        public int MaxHealthBonus => maxHealthBonus;
        public IReadOnlyList<ItemEffectEntry> CombatStartEffects => combatStartEffects.AsReadOnly();
        public IReadOnlyList<TriggeredEffect> TriggeredEffects => triggeredEffects.AsReadOnly();
    }

    [CreateAssetMenu(fileName = "New Equipment Set", menuName = "Arathos/Equipment Set")]
    public sealed class ItemSetDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private List<ItemSetBonus> bonuses = new List<ItemSetBonus>();
        public string DisplayName => displayName;
        public IReadOnlyList<ItemSetBonus> Bonuses => bonuses.AsReadOnly();
    }
}
