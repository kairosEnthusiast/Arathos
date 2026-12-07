using System;
using System.Collections.Generic;
using Arathos.Cards;

namespace Arathos.Prototype
{
    public enum Move { Strike, Guard, HeavyStrike }
    public enum EncounterResult { Ongoing, Victory, Defeat }

    public sealed class Combatant
    {
        public string Name { get; }
        public int MaxHealth { get; }
        public int Health { get; internal set; }
        public int Block { get; internal set; }
        public int Weakness { get; internal set; }
        public int Vulnerable { get; internal set; }
        public int Frail { get; internal set; }
        public int Strength { get; internal set; }
        public int Dexterity { get; internal set; }
        public int Poison { get; internal set; }
        public int Artifact { get; internal set; }
        public int Thorns { get; internal set; }
        public int Intangible { get; internal set; }
        public int Regen { get; internal set; }
        public int Doom { get; internal set; }
        public Move Intent { get; internal set; }
        internal readonly List<Move> Draw = new List<Move>();
        internal readonly List<Move> Discard = new List<Move>();
        public bool Alive => Health > 0;
        public Combatant(string name, int health)
        {
            if (health < 1) throw new ArgumentOutOfRangeException(nameof(health));
            Name = name; MaxHealth = health; Health = health;
        }
    }

    public sealed class Encounter
    {
        private readonly Random random;
        private readonly List<CardDefinition> playerDraw = new List<CardDefinition>();
        private readonly List<CardDefinition> playerDiscard = new List<CardDefinition>();
        private readonly List<CardDefinition> hand = new List<CardDefinition>();
        private readonly List<Combatant> enemies = new List<Combatant>();
        private readonly IReadOnlyList<CardDefinition> handView, drawView, discardView;
        private readonly IReadOnlyList<Combatant> enemyView;
        public const int PlayerMaxHealth = 50;
        public Combatant Player { get; }
        public IReadOnlyList<Combatant> Enemies => enemyView;
        public int EnemyMaxHealth => enemies[0].MaxHealth;
        public string EnemyName => enemies[0].Name;
        public int EnemyHealth => enemies[0].Health;
        public int PlayerHealth => Player.Health;
        public int PlayerBlock => Player.Block;
        public int EnemyBlock => enemies[0].Block;
        public int EnemyWeaknessTurns => enemies[0].Weakness;
        public int Energy { get; private set; }
        public int DrawCount => playerDraw.Count;
        public int DiscardCount => playerDiscard.Count;
        public IReadOnlyList<CardDefinition> Hand => handView;
        public IReadOnlyList<CardDefinition> DrawPile => drawView;
        public IReadOnlyList<CardDefinition> DiscardPile => discardView;
        public Move EnemyIntent => enemies[0].Intent;
        public EncounterResult Result { get; private set; }
        public string Message { get; private set; }

        public Encounter(int seed, IEnumerable<CardDefinition> deck, int health, string enemyName = "Kaiju", int enemyMaxHealth = 55, IReadOnlyList<EnemySpawn> spawns = null)
        {
            if (deck == null) throw new ArgumentNullException(nameof(deck));
            if (health < 1 || health > PlayerMaxHealth) throw new ArgumentOutOfRangeException(nameof(health));
            random = new Random(seed);
            Player = new Combatant("Hero", PlayerMaxHealth) { Health = health };
            handView = hand.AsReadOnly(); drawView = playerDraw.AsReadOnly(); discardView = playerDiscard.AsReadOnly();
            enemyView = enemies.AsReadOnly();
            playerDraw.AddRange(deck);
            if (playerDraw.Count == 0 || playerDraw.Exists(card => card == null)) throw new ArgumentException("The player deck must contain valid cards.", nameof(deck));
            if (spawns == null || spawns.Count == 0) enemies.Add(new Combatant(enemyName, enemyMaxHealth));
            else foreach (var spawn in spawns) { if (spawn == null) throw new ArgumentException("Missing enemy spawn.", nameof(spawns)); enemies.Add(new Combatant(spawn.Name, spawn.Health)); }
            foreach (var enemy in enemies)
            {
                enemy.Draw.AddRange(new[] { Move.Strike, Move.Strike, Move.HeavyStrike, Move.Guard });
                Shuffle(enemy.Draw); ChooseEnemyIntent(enemy);
            }
            Shuffle(playerDraw); StartTurn();
            Message = "The kaiju approaches. Play cards, then end your turn.";
        }

        public bool Play(int index, int targetIndex = 0, IReadOnlyCollection<int> selectedTargets = null)
        {
            if (Result != EncounterResult.Ongoing || index < 0 || index >= hand.Count) return false;
            CardDefinition card = hand[index];
            if (card.Cost > Energy) { Message = "Not enough energy."; return false; }
            bool needsEnemy = false;
            foreach (var effect in card.Effects)
            {
                if ((effect.Type == CardEffect.Draw || effect.Type == CardEffect.Energy) && effect.Target != EffectTarget.Automatic && effect.Target != EffectTarget.Self)
                { Message = "Draw and energy currently require the player as target."; return false; }
                if (effect.Target == EffectTarget.SelectedEnemies)
                {
                    if (selectedTargets == null || selectedTargets.Count == 0) { Message = "Select at least one enemy."; return false; }
                    foreach (int target in selectedTargets)
                        if (target < 0 || target >= enemies.Count || !enemies[target].Alive) { Message = "Select living enemies."; return false; }
                }
                if (effect.Target == EffectTarget.SelectedEnemy || (effect.Target == EffectTarget.Automatic && TargetsEnemy(effect.Type))) needsEnemy = true;
            }
            if (needsEnemy && (targetIndex < 0 || targetIndex >= enemies.Count || !enemies[targetIndex].Alive)) { Message = "Select a living enemy."; return false; }
            Energy -= card.Cost; hand.RemoveAt(index); playerDiscard.Add(card);
            foreach (var effect in card.Effects)
            {
                var target = effect.Target;
                if (target == EffectTarget.Automatic) target = TargetsEnemy(effect.Type) ? EffectTarget.SelectedEnemy : EffectTarget.Self;
                if (target == EffectTarget.AllEnemies)
                {
                    foreach (var enemy in enemies) if (enemy.Alive) Apply(effect, enemy);
                }
                else if (target == EffectTarget.SelectedEnemies)
                {
                    var unique = new HashSet<int>(selectedTargets);
                    foreach (int targetId in unique) if (enemies[targetId].Alive) Apply(effect, enemies[targetId]);
                }
                else if (target == EffectTarget.SelectedEnemy) Apply(effect, enemies[targetIndex]);
                else Apply(effect, Player);
            }
            Message = card.DisplayName + ": " + card.Description;
            UpdateResult();
            return true;
        }

        private static bool TargetsEnemy(CardEffect type) => type == CardEffect.Damage || type == CardEffect.Weakness || type == CardEffect.Vulnerable || type == CardEffect.Poison || type == CardEffect.Doom || type == CardEffect.StrengthDown || type == CardEffect.DexterityDown;
        private void Apply(CardEffectEntry effect, Combatant target)
        {
            int amount = Math.Max(0, effect.Amount);
            bool debuff = effect.Type == CardEffect.Weakness || effect.Type == CardEffect.Vulnerable || effect.Type == CardEffect.Frail || effect.Type == CardEffect.Poison || effect.Type == CardEffect.Doom || effect.Type == CardEffect.StrengthDown || effect.Type == CardEffect.DexterityDown;
            if (debuff && amount > 0 && target.Artifact > 0) { target.Artifact--; return; }
            switch (effect.Type)
            {
                case CardEffect.Damage: DealAttack(Player, target, amount); break;
                case CardEffect.Block: target.Block += BlockAmount(target, amount); break;
                case CardEffect.Weakness: target.Weakness += amount; break;
                case CardEffect.Vulnerable: target.Vulnerable += amount; break;
                case CardEffect.Frail: target.Frail += amount; break;
                case CardEffect.Strength: target.Strength += amount; break;
                case CardEffect.Dexterity: target.Dexterity += amount; break;
                case CardEffect.Poison: target.Poison += amount; break;
                case CardEffect.Artifact: target.Artifact += amount; break;
                case CardEffect.Thorns: target.Thorns += amount; break;
                case CardEffect.Intangible: target.Intangible += amount; break;
                case CardEffect.Regen: target.Regen += amount; break;
                case CardEffect.Doom: target.Doom += amount; break;
                case CardEffect.StrengthDown: target.Strength -= amount; break;
                case CardEffect.DexterityDown: target.Dexterity -= amount; break;
                case CardEffect.Heal: target.Health = Math.Min(target.MaxHealth, target.Health + amount); break;
                case CardEffect.Draw: if (target == Player) DrawCards(amount); break;
                case CardEffect.Energy: if (target == Player) Energy += amount; break;
            }
        }

        public void EndTurn()
        {
            if (Result != EncounterResult.Ongoing) return;
            playerDiscard.AddRange(hand); hand.Clear();
            TickRegen(Player);
            foreach (var enemy in enemies)
            {
                if (!enemy.Alive) continue;
                enemy.Block = 0;
                TickPoison(enemy);
                if (!enemy.Alive) continue;
                switch (enemy.Intent)
                {
                    case Move.Strike: DealAttack(enemy, Player, 6); break;
                    case Move.HeavyStrike: DealAttack(enemy, Player, 10); break;
                    case Move.Guard: enemy.Block += BlockAmount(enemy, 6); break;
                }
                enemy.Discard.Add(enemy.Intent);
                TickRegen(enemy);
                TickDurations(enemy);
                if (!Player.Alive) break;
                ChooseEnemyIntent(enemy);
            }
            TickDurations(Player);
            foreach (var enemy in enemies) if (enemy.Alive && enemy.Doom >= enemy.Health && enemy.Doom > 0) enemy.Health = 0;
            if (Player.Alive && Player.Doom >= Player.Health && Player.Doom > 0) Player.Health = 0;
            UpdateResult();
            if (Result != EncounterResult.Ongoing) return;
            Player.Block = 0;
            TickPoison(Player);
            UpdateResult();
            if (Result != EncounterResult.Ongoing) return;
            StartTurn();
            Message = "Your turn.";
        }

        private void UpdateResult()
        {
            if (!Player.Alive) { Result = EncounterResult.Defeat; Message = "Defeat. The kaiju wins."; }
            else if (!enemies.Exists(enemy => enemy.Alive)) { Result = EncounterResult.Victory; Message = "Victory! The kaiju is defeated."; }
        }

        private void StartTurn() { Player.Block = 0; Energy = 3; DrawCards(5); }
        private void DrawCards(int count)
        {
            for (int i = 0; i < count && hand.Count < 10; i++)
            {
                if (!TryTake(playerDraw, playerDiscard, out var card)) break;
                hand.Add(card);
            }
        }
        private void ChooseEnemyIntent(Combatant enemy)
        {
            TryTake(enemy.Draw, enemy.Discard, out var first);
            if (!TryTake(enemy.Draw, enemy.Discard, out var second)) { enemy.Intent = first; return; }
            if (Preference(second) > Preference(first)) { enemy.Intent = second; enemy.Discard.Add(first); }
            else { enemy.Intent = first; enemy.Discard.Add(second); }
        }
        private static int Preference(Move move) => move == Move.HeavyStrike ? 2 : move == Move.Strike ? 1 : 0;
        public int EnemyAttackDamage(int baseDamage) => AttackAmount(enemies[0], Player, baseDamage);
        public int EnemyAttackDamage(Combatant enemy, int baseDamage) => AttackAmount(enemy, Player, baseDamage);
        private static int AttackAmount(Combatant source, Combatant target, int amount)
        {
            long value = Math.Max(0L, (long)amount + source.Strength);
            if (source.Weakness > 0) value = value * 3 / 4;
            if (target.Vulnerable > 0) value = value * 3 / 2;
            if (target.Intangible > 0 && value > 0) value = 1;
            return (int)Math.Min(int.MaxValue, value);
        }
        private static int BlockAmount(Combatant target, int amount)
        {
            long value = Math.Max(0L, (long)amount + target.Dexterity);
            return (int)Math.Min(int.MaxValue, target.Frail > 0 ? value * 3 / 4 : value);
        }
        private static void DealAttack(Combatant source, Combatant target, int amount)
        {
            int damage = AttackAmount(source, target, amount);
            int absorbed = Math.Min(target.Block, damage);
            target.Block -= absorbed; target.Health = Math.Max(0, target.Health - (damage - absorbed));
            if (target.Thorns > 0 && source.Alive)
            {
                int reflected = source.Intangible > 0 ? 1 : target.Thorns;
                int reflectedBlock = Math.Min(source.Block, reflected);
                source.Block -= reflectedBlock; source.Health = Math.Max(0, source.Health - (reflected - reflectedBlock));
            }
        }
        private static void TickPoison(Combatant target)
        {
            if (target.Poison <= 0) return;
            int damage = target.Intangible > 0 ? 1 : target.Poison;
            target.Health = Math.Max(0, target.Health - damage); target.Poison--;
        }
        private static void TickRegen(Combatant target)
        {
            if (!target.Alive || target.Regen <= 0) return;
            target.Health = Math.Min(target.MaxHealth, target.Health + target.Regen); target.Regen--;
        }
        private static void TickDurations(Combatant target)
        {
            if (target.Weakness > 0) target.Weakness--;
            if (target.Vulnerable > 0) target.Vulnerable--;
            if (target.Frail > 0) target.Frail--;
            if (target.Intangible > 0) target.Intangible--;
        }
        private bool TryTake<T>(List<T> draw, List<T> discard, out T card)
        {
            if (draw.Count == 0 && discard.Count > 0) { draw.AddRange(discard); discard.Clear(); Shuffle(draw); }
            if (draw.Count == 0) { card = default; return false; }
            int index = draw.Count - 1; card = draw[index]; draw.RemoveAt(index); return true;
        }
        private void Shuffle<T>(List<T> cards)
        {
            for (int i = cards.Count - 1; i > 0; i--) { int j = random.Next(i + 1); (cards[i], cards[j]) = (cards[j], cards[i]); }
        }
    }
}
