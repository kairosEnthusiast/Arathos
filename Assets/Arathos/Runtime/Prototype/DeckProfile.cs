using System.Collections.Generic;
using Arathos.Cards;

namespace Arathos.Prototype
{
    public sealed class DeckProfile
    {
        public int TotalCards { get; private set; }
        public int AttackCards { get; private set; }
        public int HeavyAttackCards { get; private set; }
        public int DebuffCards { get; private set; }

        public static DeckProfile FromDeck(IEnumerable<CardDefinition> cards)
        {
            var profile = new DeckProfile();
            foreach (var card in cards)
            {
                if (card == null) continue;
                profile.TotalCards++;
                bool attack = false, heavy = false, debuff = false;
                foreach (var effect in card.Effects)
                {
                    if (effect.Type == CardEffect.Damage && effect.Target != EffectTarget.Self) { attack = true; if (effect.Amount >= 10) heavy = true; }
                    if (effect.Target != EffectTarget.Self && (effect.Type == CardEffect.Weakness || effect.Type == CardEffect.Vulnerable || effect.Type == CardEffect.Poison || effect.Type == CardEffect.Doom || effect.Type == CardEffect.StrengthDown || effect.Type == CardEffect.DexterityDown)) debuff = true;
                }
                if (attack) profile.AttackCards++;
                if (heavy) profile.HeavyAttackCards++;
                if (debuff) profile.DebuffCards++;
            }
            return profile;
        }

        public int WeightFor(CardDefinition card)
        {
            int score = 1;
            bool attack = false, heavy = false, debuff = false;
            foreach (var effect in card.Effects)
            {
                if (effect.Type == CardEffect.Damage && effect.Target != EffectTarget.Self) { attack = true; if (effect.Amount >= 10) heavy = true; }
                if (effect.Target != EffectTarget.Self && (effect.Type == CardEffect.Weakness || effect.Type == CardEffect.Vulnerable || effect.Type == CardEffect.Poison || effect.Type == CardEffect.Doom || effect.Type == CardEffect.StrengthDown || effect.Type == CardEffect.DexterityDown)) debuff = true;
            }
            if (TotalCards > 0)
            {
                if (attack && AttackCards * 3 >= TotalCards) score++;
                if (heavy && HeavyAttackCards > 0) score++;
                if (debuff && DebuffCards * 4 >= TotalCards) score++;
            }
            return score;
        }
    }
}
