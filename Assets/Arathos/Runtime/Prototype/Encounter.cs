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
        public EnemyDefinition Definition { get; internal set; }
        public IReadOnlyList<CardDefinition> PlannedCards => Planned.AsReadOnly();
        public int PlannedEnergy { get; internal set; }
        internal readonly List<Move> Draw = new List<Move>();
        internal readonly List<Move> Discard = new List<Move>();
        internal readonly List<CardDefinition> CardDraw = new List<CardDefinition>();
        internal readonly List<CardDefinition> CardDiscard = new List<CardDefinition>();
        internal readonly List<CardDefinition> CardExhaust = new List<CardDefinition>();
        internal readonly List<CardDefinition> CardHand = new List<CardDefinition>();
        internal readonly List<CardDefinition> Planned = new List<CardDefinition>();
        internal readonly Dictionary<CardDefinition, int> LastUsedTurn = new Dictionary<CardDefinition, int>();
        internal CardDefinition PreviousCard;
        internal int ConsecutiveUses;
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
        private readonly List<string> drawIds = new List<string>();
        private readonly List<string> discardIds = new List<string>();
        private readonly List<string> handIds = new List<string>();
        private readonly List<string> banishedIds = new List<string>();
        private readonly List<CardDefinition> playerExhaust = new List<CardDefinition>();
        private readonly List<CardDefinition> activePowers = new List<CardDefinition>();
        private readonly List<TriggeredEffect> combatTriggers = new List<TriggeredEffect>();
        private readonly List<CardDefinition> hand = new List<CardDefinition>();
        private readonly List<int> handCosts = new List<int>();
        private readonly List<Combatant> enemies = new List<Combatant>();
        private readonly IReadOnlyList<CardDefinition> handView, drawView, discardView;
        private readonly IReadOnlyList<Combatant> enemyView;
        private int turn = 1;
        private int playerAttacksThisTurn;
        private int playerAttacksLastTurn;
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
        public int ExhaustCount => playerExhaust.Count;
        public IReadOnlyList<CardDefinition> Hand => handView;
        public int HandCost(int index) => handCosts[index];
        public IReadOnlyList<CardDefinition> DrawPile => drawView;
        public IReadOnlyList<CardDefinition> DiscardPile => discardView;
        public IReadOnlyList<CardDefinition> ExhaustPile => playerExhaust.AsReadOnly();
        public IReadOnlyList<CardDefinition> ActivePowers => activePowers.AsReadOnly();
        public IReadOnlyList<string> BanishedInstanceIds => banishedIds.AsReadOnly();
        public string HandInstanceId(int index) => handIds[index];
        public Move EnemyIntent => enemies[0].Intent;
        public EncounterResult Result { get; private set; }
        public string Message { get; private set; }

        public Encounter(int seed, IEnumerable<CardDefinition> deck, int health, string enemyName = "Kaiju", int enemyMaxHealth = 55, IReadOnlyList<EnemySpawn> spawns = null, int playerMaxHealth = PlayerMaxHealth, IEnumerable<ItemEffectEntry> itemEffects = null, IEnumerable<TriggeredEffect> itemTriggers = null, IEnumerable<string> instanceIds = null)
        {
            if (deck == null) throw new ArgumentNullException(nameof(deck));
            if (health < 1 || health > playerMaxHealth) throw new ArgumentOutOfRangeException(nameof(health));
            random = new Random(seed);
            Player = new Combatant("Hero", playerMaxHealth) { Health = health };
            handView = hand.AsReadOnly(); drawView = playerDraw.AsReadOnly(); discardView = playerDiscard.AsReadOnly();
            enemyView = enemies.AsReadOnly();
            playerDraw.AddRange(deck);
            if (playerDraw.Exists(card => card == null)) throw new ArgumentException("The player deck must contain valid cards.", nameof(deck));
            if (instanceIds != null) drawIds.AddRange(instanceIds);
            else for (int i = 0; i < playerDraw.Count; i++) drawIds.Add(Guid.NewGuid().ToString("N"));
            var uniqueRunIds = new HashSet<string>();
            if (drawIds.Count != playerDraw.Count) throw new ArgumentException("Card instance IDs do not match the deck.", nameof(instanceIds));
            foreach (var id in drawIds) if (id != null && (string.IsNullOrWhiteSpace(id) || !uniqueRunIds.Add(id))) throw new ArgumentException("Card instance IDs are invalid or duplicated.", nameof(instanceIds));
            if (spawns == null || spawns.Count == 0) enemies.Add(new Combatant(enemyName, enemyMaxHealth));
            else foreach (var spawn in spawns) { if (spawn == null) throw new ArgumentException("Missing enemy spawn.", nameof(spawns)); enemies.Add(new Combatant(spawn.Name, spawn.Health) { Definition = spawn.Enemy }); }
            foreach (var enemy in enemies)
            {
                if (enemy.Definition != null)
                {
                    foreach (var entry in enemy.Definition.CardPool)
                    {
                        if (entry == null || entry.Card == null || entry.Copies < 1) throw new ArgumentException("Enemy card pool contains an invalid entry.", nameof(spawns));
                        for (int i = 0; i < entry.Copies; i++) enemy.CardDraw.Add(entry.Card);
                    }
                    if (enemy.CardDraw.Count == 0) throw new ArgumentException("Enemy card pool cannot be empty.", nameof(spawns));
                    Shuffle(enemy.CardDraw);
                    var innateEnemyCards = enemy.CardDraw.FindAll(card => card.Innate);
                    enemy.CardDraw.RemoveAll(card => card.Innate);
                    enemy.CardDraw.AddRange(innateEnemyCards);
                    PlanEnemyTurn(enemy, Math.Max(enemy.Definition.CardsPerTurn, innateEnemyCards.Count));
                }
                else
                {
                    enemy.Draw.AddRange(new[] { Move.Strike, Move.Strike, Move.HeavyStrike, Move.Guard });
                    Shuffle(enemy.Draw); ChooseEnemyIntent(enemy);
                }
            }
            if (itemTriggers != null) foreach (var trigger in itemTriggers) { ValidateTrigger(trigger); combatTriggers.Add(trigger); }
            ShufflePlayerDraw();
            var innateCards = new List<CardDefinition>(); var innateIds = new List<string>();
            for (int i = playerDraw.Count - 1; i >= 0; i--) if (playerDraw[i].Innate) { innateCards.Add(playerDraw[i]); innateIds.Add(drawIds[i]); playerDraw.RemoveAt(i); drawIds.RemoveAt(i); }
            playerDraw.AddRange(innateCards); drawIds.AddRange(innateIds);
            StartTurn(Math.Max(5, innateCards.Count));
            if (itemEffects != null) foreach (var effect in itemEffects)
            {
                if (effect == null) throw new ArgumentException("Missing item effect.");
                if (effect.Target == ItemEffectTarget.Player) ApplyEffect(effect.Type, effect.Amount, Player, Player);
                else if (effect.Target == ItemEffectTarget.AllEnemies)
                {
                    if (effect.Type == CardEffect.Draw || effect.Type == CardEffect.Energy) throw new ArgumentException("Enemy item effects cannot draw or gain energy.");
                    foreach (var enemy in enemies) if (enemy.Alive) ApplyEffect(effect.Type, effect.Amount, enemy, Player);
                }
                else throw new ArgumentException("Invalid item effect target.");
            }
            UpdateResult();
            Message = "The kaiju approaches. Play cards, then end your turn.";
        }

        public bool Play(int index, int targetIndex = 0, IReadOnlyCollection<int> selectedTargets = null)
        {
            if (Result != EncounterResult.Ongoing || index < 0 || index >= hand.Count) return false;
            CardDefinition card = hand[index];
            if (card.Unplayable) { Message = "This card cannot be played."; return false; }
            if (card.Type == CardType.Power) foreach (var trigger in card.TriggeredEffects) ValidateTrigger(trigger);
            if (handCosts[index] > Energy) { Message = "Not enough energy."; return false; }
            bool needsEnemy = false;
            foreach (var effect in card.Effects)
            {
                if (effect.Type == CardEffect.CreateCard && (effect.CreatedCard == null || (effect.Target != EffectTarget.Self && effect.Target != EffectTarget.Automatic)))
                { Message = "Card creation requires a card and Self target."; return false; }
                if (effect.Type == CardEffect.DiscountHandThisTurn && effect.Target != EffectTarget.Self && effect.Target != EffectTarget.Automatic)
                { Message = "Hand discounts require Self target."; return false; }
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
            string instanceId = handIds[index];
            Energy -= handCosts[index]; hand.RemoveAt(index); handCosts.RemoveAt(index); handIds.RemoveAt(index);
            if (card.Type == CardType.Power) activePowers.Add(card);
            if (card.Banish) { if (instanceId != null) banishedIds.Add(instanceId); }
            else if (card.Type != CardType.Power)
            {
                if (card.Exhaust) playerExhaust.Add(card); else { playerDiscard.Add(card); discardIds.Add(instanceId); }
            }
            foreach (var effect in card.Effects) if (effect.Type == CardEffect.Damage) { playerAttacksThisTurn++; break; }
            foreach (var effect in card.Effects)
            {
                var target = effect.Target;
                if (target == EffectTarget.Automatic) target = TargetsEnemy(effect.Type) ? EffectTarget.SelectedEnemy : EffectTarget.Self;
                if (target == EffectTarget.AllEnemies)
                {
                    foreach (var enemy in enemies) if (enemy.Alive) Apply(effect, enemy, Player);
                }
                else if (target == EffectTarget.SelectedEnemies)
                {
                    var unique = new HashSet<int>(selectedTargets);
                    foreach (int targetId in unique) if (enemies[targetId].Alive) Apply(effect, enemies[targetId], Player);
                }
                else if (target == EffectTarget.SelectedEnemy) Apply(effect, enemies[targetIndex], Player);
                else Apply(effect, Player, Player);
            }
            if (card.Exhaust && !card.Banish && card.Type != CardType.Power) Dispatch(CombatTrigger.CardExhausted);
            Dispatch(CombatTrigger.CardPlayed);
            if (card.Type == CardType.Power) combatTriggers.AddRange(card.TriggeredEffects);
            Message = card.DisplayName + ": " + card.Description;
            UpdateResult();
            return true;
        }

        public bool ReorderHand(int from, int to)
        {
            if (Result != EncounterResult.Ongoing || from < 0 || from >= hand.Count || to < 0 || to >= hand.Count) return false;
            if (from == to) return true;
            CardDefinition card = hand[from];
            int cost = handCosts[from];
            string id = handIds[from];
            hand.RemoveAt(from);
            handCosts.RemoveAt(from);
            handIds.RemoveAt(from);
            hand.Insert(to, card);
            handCosts.Insert(to, cost);
            handIds.Insert(to, id);
            return true;
        }

        public bool UseConsumable(ItemDefinition item, int targetIndex = 0)
        {
            if (Result != EncounterResult.Ongoing || item == null || item.Kind != ItemKind.Consumable || item.UseEffects.Count == 0) return false;
            foreach (var effect in item.UseEffects)
                if (effect == null || !Enum.IsDefined(typeof(CardEffect), effect.Type) || !Enum.IsDefined(typeof(ItemEffectTarget), effect.Target) || effect.Amount < 0 ||
                    effect.Type == CardEffect.CreateCard || effect.Type == CardEffect.DiscountHandThisTurn ||
                    (effect.Target != ItemEffectTarget.Player && (effect.Type == CardEffect.Draw || effect.Type == CardEffect.Energy)) ||
                    (effect.Target == ItemEffectTarget.SelectedEnemy && (targetIndex < 0 || targetIndex >= enemies.Count || !enemies[targetIndex].Alive)))
                    return false;
            foreach (var effect in item.UseEffects)
            {
                if (effect.Target == ItemEffectTarget.Player) ApplyEffect(effect.Type, effect.Amount, Player, Player);
                else if (effect.Target == ItemEffectTarget.SelectedEnemy) ApplyEffect(effect.Type, effect.Amount, enemies[targetIndex], Player);
                else foreach (var enemy in enemies) if (enemy.Alive) ApplyEffect(effect.Type, effect.Amount, enemy, Player);
            }
            Message = "Used " + item.DisplayName + ".";
            UpdateResult();
            return true;
        }

        private static bool TargetsEnemy(CardEffect type) => type == CardEffect.Damage || type == CardEffect.Weakness || type == CardEffect.Vulnerable || type == CardEffect.Poison || type == CardEffect.Doom || type == CardEffect.StrengthDown || type == CardEffect.DexterityDown;
        private void Apply(CardEffectEntry effect, Combatant target, Combatant source)
        {
            bool matches;
            switch (effect.Condition)
            {
                case EffectCondition.Always: matches = true; break;
                case EffectCondition.TargetHasWeakness: matches = target.Weakness > 0; break;
                case EffectCondition.TargetHasVulnerable: matches = target.Vulnerable > 0; break;
                case EffectCondition.TargetHasPoison: matches = target.Poison > 0; break;
                case EffectCondition.TargetHealthAtOrBelowPercent: matches = (long)target.Health * 100 <= (long)target.MaxHealth * effect.HealthPercent; break;
                case EffectCondition.SourceHealthAtOrBelowPercent: matches = (long)source.Health * 100 <= (long)source.MaxHealth * effect.HealthPercent; break;
                default: matches = false; break;
            }
            if (!matches) return;
            for (int i = 0; i < effect.RepeatCount && target.Alive && source.Alive; i++)
            {
                if (effect.Type == CardEffect.CreateCard)
                {
                    if (target != Player || effect.CreatedCard == null) continue;
                    for (int n = 0; n < effect.Amount; n++)
                    {
                        if (effect.CreatedCardDestination == CreatedCardDestination.Hand && hand.Count < 10) { hand.Add(effect.CreatedCard); handCosts.Add(effect.CreatedCard.Cost); handIds.Add(null); }
                        else if (effect.CreatedCardDestination == CreatedCardDestination.DrawPile) { playerDraw.Add(effect.CreatedCard); drawIds.Add(null); }
                        else { playerDiscard.Add(effect.CreatedCard); discardIds.Add(null); }
                    }
                }
                else if (effect.Type == CardEffect.DiscountHandThisTurn && target == Player)
                    for (int n = 0; n < handCosts.Count; n++) handCosts[n] = Math.Max(0, handCosts[n] - effect.Amount);
                else ApplyEffect(effect.Type, effect.Amount, target, source);
            }
        }

        private static void ValidateTrigger(TriggeredEffect trigger)
        {
            if (trigger == null || trigger.Effect == null || !Enum.IsDefined(typeof(CombatTrigger), trigger.Trigger) ||
                (trigger.Effect.Target != EffectTarget.Self && trigger.Effect.Target != EffectTarget.AllEnemies))
                throw new ArgumentException("Triggered effects must target Self or All Enemies.");
            if (trigger.Effect.Target == EffectTarget.AllEnemies && (trigger.Effect.Type == CardEffect.Draw || trigger.Effect.Type == CardEffect.Energy))
                throw new ArgumentException("Triggered draw and energy require Self.");
            if (trigger.Effect.Type == CardEffect.CreateCard && (trigger.Effect.Target != EffectTarget.Self || trigger.Effect.CreatedCard == null))
                throw new ArgumentException("Triggered card creation requires a card and Self target.");
            if (trigger.Effect.Type == CardEffect.DiscountHandThisTurn && trigger.Effect.Target != EffectTarget.Self)
                throw new ArgumentException("Hand discounts require Self target.");
        }

        private void Dispatch(CombatTrigger trigger)
        {
            foreach (var entry in combatTriggers)
            {
                if (entry.Trigger != trigger) continue;
                var effect = entry.Effect;
                if (effect.Target == EffectTarget.Self) Apply(effect, Player, Player);
                else foreach (var enemy in enemies) if (enemy.Alive) Apply(effect, enemy, Player);
            }
        }

        private void ApplyEffect(CardEffect type, int value, Combatant target, Combatant source)
        {
            int amount = Math.Max(0, value);
            bool debuff = type == CardEffect.Weakness || type == CardEffect.Vulnerable || type == CardEffect.Frail || type == CardEffect.Poison || type == CardEffect.Doom || type == CardEffect.StrengthDown || type == CardEffect.DexterityDown;
            if (debuff && amount > 0 && target.Artifact > 0) { target.Artifact--; return; }
            switch (type)
            {
                case CardEffect.Damage: DealAttack(source, target, amount); break;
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
            int exhausted = 0;
            for (int i = hand.Count - 1; i >= 0; i--)
            {
                var card = hand[i];
                if (card.Ethereal) { hand.RemoveAt(i); handCosts.RemoveAt(i); handIds.RemoveAt(i); playerExhaust.Add(card); exhausted++; }
                else if (!card.Retain) { hand.RemoveAt(i); handCosts.RemoveAt(i); discardIds.Add(handIds[i]); handIds.RemoveAt(i); playerDiscard.Add(card); }
            }
            for (int i = 0; i < exhausted; i++) Dispatch(CombatTrigger.CardExhausted);
            TickRegen(Player);
            bool hadWeakness = Player.Weakness > 0, hadVulnerable = Player.Vulnerable > 0;
            bool hadFrail = Player.Frail > 0, hadIntangible = Player.Intangible > 0;
            foreach (var enemy in enemies)
            {
                if (!enemy.Alive) continue;
                enemy.Block = 0;
                TickPoison(enemy);
                if (!enemy.Alive) continue;
                if (enemy.Definition != null)
                {
                    foreach (var card in enemy.Planned)
                    {
                        if (!enemy.Alive || !Player.Alive) break;
                        foreach (var effect in card.Effects)
                        {
                            // Draw and energy were accounted for while committing the visible plan.
                            if (effect.Type == CardEffect.Draw || effect.Type == CardEffect.Energy) continue;
                            var target = effect.Target;
                            if (target == EffectTarget.Automatic) target = TargetsEnemy(effect.Type) ? EffectTarget.SelectedEnemy : EffectTarget.Self;
                            Apply(effect, target == EffectTarget.Self ? enemy : Player, enemy);
                            if (!enemy.Alive || !Player.Alive) break;
                        }
                    }
                    foreach (var card in enemy.Planned)
                        if (card.Exhaust || card.Banish) enemy.CardExhaust.Add(card); else enemy.CardDiscard.Add(card);
                    enemy.Planned.Clear();
                    for (int i = enemy.CardHand.Count - 1; i >= 0; i--)
                    {
                        var card = enemy.CardHand[i];
                        if (card.Ethereal) { enemy.CardHand.RemoveAt(i); enemy.CardExhaust.Add(card); }
                        else if (!card.Retain) { enemy.CardHand.RemoveAt(i); enemy.CardDiscard.Add(card); }
                    }
                }
                else
                {
                    switch (enemy.Intent)
                    {
                        case Move.Strike: DealAttack(enemy, Player, 6); break;
                        case Move.HeavyStrike: DealAttack(enemy, Player, 10); break;
                        case Move.Guard: enemy.Block += BlockAmount(enemy, 6); break;
                    }
                    enemy.Discard.Add(enemy.Intent);
                }
                TickRegen(enemy);
                TickDurations(enemy);
                if (!Player.Alive) break;
            }
            if (hadWeakness && Player.Weakness > 0) Player.Weakness--;
            if (hadVulnerable && Player.Vulnerable > 0) Player.Vulnerable--;
            if (hadFrail && Player.Frail > 0) Player.Frail--;
            if (hadIntangible && Player.Intangible > 0) Player.Intangible--;
            foreach (var enemy in enemies) if (enemy.Alive && enemy.Doom >= enemy.Health && enemy.Doom > 0) enemy.Health = 0;
            if (Player.Alive && Player.Doom >= Player.Health && Player.Doom > 0) Player.Health = 0;
            UpdateResult();
            if (Result != EncounterResult.Ongoing) return;
            Player.Block = 0;
            TickPoison(Player);
            UpdateResult();
            if (Result != EncounterResult.Ongoing) return;
            playerAttacksLastTurn = playerAttacksThisTurn;
            playerAttacksThisTurn = 0;
            turn++;
            foreach (var enemy in enemies)
            {
                if (!enemy.Alive) continue;
                if (enemy.Definition != null) PlanEnemyTurn(enemy);
                else ChooseEnemyIntent(enemy);
            }
            StartTurn();
            Message = "Your turn.";
        }

        private void UpdateResult()
        {
            if (!Player.Alive) { Result = EncounterResult.Defeat; Message = "Defeat. The kaiju wins."; }
            else if (!enemies.Exists(enemy => enemy.Alive)) { Result = EncounterResult.Victory; Message = "Victory! The kaiju is defeated."; }
        }

        private void StartTurn(int draw = 5) { Player.Block = 0; Energy = 3; for (int i = 0; i < hand.Count; i++) handCosts[i] = hand[i].Cost; DrawCards(draw); Dispatch(CombatTrigger.TurnStart); }
        private void DrawCards(int count)
        {
            for (int i = 0; i < count && hand.Count < 10; i++)
            {
                if (playerDraw.Count == 0 && playerDiscard.Count > 0) { playerDraw.AddRange(playerDiscard); drawIds.AddRange(discardIds); playerDiscard.Clear(); discardIds.Clear(); ShufflePlayerDraw(); }
                if (playerDraw.Count == 0) break;
                int last = playerDraw.Count - 1; var card = playerDraw[last];
                handIds.Add(drawIds[last]); drawIds.RemoveAt(last); playerDraw.RemoveAt(last);
                hand.Add(card);
                handCosts.Add(card.Cost);
            }
        }
        private void ShufflePlayerDraw()
        {
            for (int i = playerDraw.Count - 1; i > 0; i--) { int j = random.Next(i + 1); (playerDraw[i], playerDraw[j]) = (playerDraw[j], playerDraw[i]); (drawIds[i], drawIds[j]) = (drawIds[j], drawIds[i]); }
        }
        private void ChooseEnemyIntent(Combatant enemy)
        {
            TryTake(enemy.Draw, enemy.Discard, out var first);
            if (!TryTake(enemy.Draw, enemy.Discard, out var second)) { enemy.Intent = first; return; }
            if (Preference(second) > Preference(first)) { enemy.Intent = second; enemy.Discard.Add(first); }
            else { enemy.Intent = first; enemy.Discard.Add(second); }
        }

        private void PlanEnemyTurn(Combatant enemy, int? initialDraw = null)
        {
            int energy = Math.Max(0, enemy.Definition.EnergyPerTurn);
            DrawEnemyCards(enemy, Math.Max(1, initialDraw ?? enemy.Definition.CardsPerTurn));
            while (true)
            {
                int best = -1;
                int bestPriority = int.MinValue;
                for (int i = 0; i < enemy.CardHand.Count; i++)
                {
                    var card = enemy.CardHand[i];
                    if (card.Cost > energy || !EnemyCardSupported(card)) continue;
                    if (!TryEnemyPriority(enemy, card, out int priority) || priority <= bestPriority) continue;
                    best = i; bestPriority = priority;
                }
                if (best < 0) break;
                var chosen = enemy.CardHand[best];
                enemy.CardHand.RemoveAt(best);
                enemy.Planned.Add(chosen);
                energy -= chosen.Cost;
                enemy.LastUsedTurn[chosen] = turn;
                enemy.ConsecutiveUses = enemy.PreviousCard == chosen ? enemy.ConsecutiveUses + 1 : 1;
                enemy.PreviousCard = chosen;
                foreach (var effect in chosen.Effects)
                {
                    if (effect.Type == CardEffect.Draw) DrawEnemyCards(enemy, effect.Amount);
                    if (effect.Type == CardEffect.Energy) energy += effect.Amount;
                }
            }
            enemy.PlannedEnergy = energy;
        }

        private void DrawEnemyCards(Combatant enemy, int count)
        {
            for (int i = 0; i < count && enemy.CardHand.Count < 10; i++)
            {
                if (!TryTake(enemy.CardDraw, enemy.CardDiscard, out var card)) break;
                enemy.CardHand.Add(card);
            }
        }

        private static bool EnemyCardSupported(CardDefinition card)
        {
            if (card.Type == CardType.Power || card.Unplayable) return false;
            foreach (var effect in card.Effects)
                if (effect.Type == CardEffect.CreateCard || effect.Type == CardEffect.DiscountHandThisTurn || ((effect.Type == CardEffect.Draw || effect.Type == CardEffect.Energy) && effect.Target != EffectTarget.Self && effect.Target != EffectTarget.Automatic)) return false;
            return true;
        }

        private bool TryEnemyPriority(Combatant enemy, CardDefinition card, out int priority)
        {
            priority = 0;
            bool hasRule = false;
            bool matched = false;
            foreach (var rule in enemy.Definition.Moveset)
            {
                if (rule == null || rule.Card != card) continue;
                hasRule = true;
                if (!Matches(enemy, rule)) continue;
                if (!matched || rule.Priority > priority) priority = rule.Priority;
                matched = true;
            }
            return !hasRule || matched;
        }

        private bool Matches(Combatant enemy, EnemyMoveRule rule)
        {
            bool used = enemy.LastUsedTurn.TryGetValue(rule.Card, out int lastTurn);
            if (rule.OncePerCombat && used) return false;
            if (used && rule.CooldownTurns > 0 && turn - lastTurn <= rule.CooldownTurns) return false;
            if (rule.MaxConsecutiveUses > 0 && enemy.PreviousCard == rule.Card && enemy.ConsecutiveUses >= rule.MaxConsecutiveUses) return false;
            switch (rule.Condition)
            {
                case EnemyCondition.HealthAtOrBelowPercent: return (long)enemy.Health * 100 <= (long)enemy.MaxHealth * rule.Threshold;
                case EnemyCondition.HealthAtOrAbovePercent: return (long)enemy.Health * 100 >= (long)enemy.MaxHealth * rule.Threshold;
                case EnemyCondition.TurnAtLeast: return turn >= rule.Threshold;
                case EnemyCondition.PlayerAttacksLastTurnAtLeast: return playerAttacksLastTurn >= rule.Threshold;
                case EnemyCondition.AlliesDefeatedAtLeast: return enemies.FindAll(other => other != enemy && !other.Alive).Count >= rule.Threshold;
                default: return true;
            }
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
