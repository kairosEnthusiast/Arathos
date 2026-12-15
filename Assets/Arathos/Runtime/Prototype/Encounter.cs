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
        internal readonly List<CardDefinition> ActivePowers = new List<CardDefinition>();
        internal readonly List<TriggeredEffect> Triggers = new List<TriggeredEffect>();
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
        private readonly HashSet<string> runOwnedIds = new HashSet<string>();
        private readonly Dictionary<string, int> combatCosts = new Dictionary<string, int>();
        private readonly Dictionary<string, long> untilPlayedCosts = new Dictionary<string, long>();
        private readonly List<string> banishedIds = new List<string>();
        private readonly List<CardDefinition> playerExhaust = new List<CardDefinition>();
        private readonly List<string> exhaustIds = new List<string>();
        private readonly List<CardDefinition> activePowers = new List<CardDefinition>();
        private readonly List<TriggeredEffect> combatTriggers = new List<TriggeredEffect>();
        private readonly HashSet<Combatant> reportedDefeatedEnemies = new HashSet<Combatant>();
        private bool dispatchingTrigger;
        private readonly Queue<(CombatTrigger trigger, CardDefinition card)> pendingTriggers = new Queue<(CombatTrigger, CardDefinition)>();
        private CardDefinition resolvingCard;
        private int resolvingEffectIndex, resolvingTarget;
        private IReadOnlyCollection<int> resolvingTargets;
        public bool HasPendingChoice { get; private set; }
        public CardEffect PendingChoiceType => resolvingCard.Effects[resolvingEffectIndex].Type;
        public int PendingChoiceCount => Math.Min(ChoiceCards(PendingChoiceType).Count, IsHandChoice(PendingChoiceType) ? int.MaxValue : Math.Max(0, 10 - hand.Count));
        public int PendingChoiceRequired => Math.Min(PendingChoiceCount, resolvingCard.Effects[resolvingEffectIndex].SelectionCount);
        private const int MaxTriggerEventsPerChain = 256;
        private readonly List<CardDefinition> hand = new List<CardDefinition>();
        private readonly List<int> handCosts = new List<int>();
        private readonly List<Combatant> enemies = new List<Combatant>();
        private readonly IReadOnlyList<CardDefinition> handView, drawView, discardView;
        private readonly IReadOnlyList<Combatant> enemyView;
        private int turn = 1;
        private int playerAttacksThisTurn;
        private int playerCardsThisTurn;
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
        public string HandInstanceId(int index) => runOwnedIds.Contains(handIds[index]) ? handIds[index] : null;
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
            for (int i = 0; i < drawIds.Count; i++)
            {
                var id = drawIds[i];
                if (id == null) { drawIds[i] = NewTemporaryCardId(); continue; }
                if (string.IsNullOrWhiteSpace(id) || !uniqueRunIds.Add(id)) throw new ArgumentException("Card instance IDs are invalid or duplicated.", nameof(instanceIds));
                runOwnedIds.Add(id);
            }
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
                if (effect.Type == CardEffect.RemoveSpecificPower || effect.Type == CardEffect.CreateCard || IsPlayerPileEffect(effect.Type) || IsChoiceEffect(effect.Type))
                    throw new ArgumentException("This item start effect requires card effect data or an unsupported selection.");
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

        public static bool IsHandChoice(CardEffect type) => type == CardEffect.ChooseDiscardHand || type == CardEffect.ChooseExhaustHand || type == CardEffect.ChooseDiscountHand || type == CardEffect.ChooseIncreaseHandCost || type == CardEffect.ChooseDiscountCombat || type == CardEffect.ChooseIncreaseCostCombat || type == CardEffect.ChooseDiscountUntilPlayed || type == CardEffect.ChooseIncreaseCostUntilPlayed;
        public static bool IsChoiceEffect(CardEffect type) => IsHandChoice(type) || type == CardEffect.ChooseRetrieveDiscard || type == CardEffect.ChooseRetrieveExhaust;
        private static bool IsPlayerPileEffect(CardEffect type) => type == CardEffect.DiscountHandThisTurn || type == CardEffect.IncreaseHandCostThisTurn || type == CardEffect.RetrieveDiscardTop || type == CardEffect.RetrieveExhaustTop || type == CardEffect.ShuffleDiscardIntoDraw || type == CardEffect.DiscardDrawTop || type == CardEffect.MoveDiscardTopToDraw || type == CardEffect.ExhaustDrawTop || type == CardEffect.ExhaustDiscardTop || type == CardEffect.ShuffleDrawPile;
        public IReadOnlyList<CardDefinition> ChoiceCards(CardEffect type) => IsHandChoice(type) ? Hand : type == CardEffect.ChooseRetrieveDiscard ? DiscardPile : ExhaustPile;

        public bool Play(int index, int targetIndex = 0, IReadOnlyCollection<int> selectedTargets = null, int chosenCardIndex = -1, IReadOnlyCollection<int> chosenCardIndices = null)
        {
            if (HasPendingChoice || Result != EncounterResult.Ongoing || index < 0 || index >= hand.Count) return false;
            CardDefinition card = hand[index];
            int choices = 0; CardEffect choiceType = default;
            var chosen = new List<int>();
            foreach (var effect in card.Effects) if (IsChoiceEffect(effect.Type))
            {
                choices++;
                if (effect.RepeatCount != 1 || (effect.Target != EffectTarget.Self && effect.Target != EffectTarget.Automatic) || card.Type == CardType.Power)
                { Message = "Choice effects require Self, one repetition and a non-Power card."; return false; }
            }
            bool firstChoice = choices > 0 && IsChoiceEffect(card.Effects[0].Type) && card.Effects[0].Condition == EffectCondition.Always;
            if (firstChoice)
            {
                var choiceEffect = card.Effects[0];
                choiceType = choiceEffect.Type;
                var options = ChoiceCards(choiceType);
                bool handChoice = IsHandChoice(choiceType);
                int available = options.Count - (handChoice ? 1 : 0);
                if (!handChoice) available = Math.Min(available, 11 - hand.Count);
                if (chosenCardIndices != null) chosen.AddRange(chosenCardIndices);
                else if (chosenCardIndex >= 0) chosen.Add(chosenCardIndex);
                if (available <= 0) chosen.Clear();
                if (chosen.Count != Math.Min(Math.Max(0, available), choiceEffect.SelectionCount) || new HashSet<int>(chosen).Count != chosen.Count) { Message = "Select the required cards first."; return false; }
                foreach (int candidate in chosen)
                    if (candidate < 0 || candidate >= options.Count || (handChoice && candidate == index)) { Message = "Select valid cards."; return false; }
            }
            if (card.Unplayable) { Message = "This card cannot be played."; return false; }
            if (card.Type == CardType.Power) foreach (var trigger in card.TriggeredEffects) ValidateTrigger(trigger);
            if (handCosts[index] > Energy) { Message = "Not enough energy."; return false; }
            bool needsEnemy = false;
            foreach (var effect in card.Effects)
            {
                if (effect.Type == CardEffect.CreateCard && (!ValidGeneration(effect) || (effect.Target != EffectTarget.Self && effect.Target != EffectTarget.Automatic)))
                { Message = "Card creation requires a valid card or pool and Self target."; return false; }
                if (effect.Type == CardEffect.RemoveSpecificPower && (effect.PowerToRemove == null || effect.PowerToRemove.Type != CardType.Power))
                { Message = "Select a Power definition to remove."; return false; }
                if (IsPlayerPileEffect(effect.Type) && effect.Target != EffectTarget.Self && effect.Target != EffectTarget.Automatic)
                { Message = "Hand and pile effects require Self target."; return false; }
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
            untilPlayedCosts.Remove(instanceId);
            if (firstChoice && IsHandChoice(choiceType)) for (int i = 0; i < chosen.Count; i++) if (chosen[i] > index) chosen[i]--;
            playerCardsThisTurn++;
            if (card.Type == CardType.Power) activePowers.Add(card);
            if (card.Banish) { if (runOwnedIds.Contains(instanceId)) banishedIds.Add(instanceId); }
            else if (card.Type != CardType.Power)
            {
                if (card.Exhaust) { playerExhaust.Add(card); exhaustIds.Add(instanceId); } else { playerDiscard.Add(card); discardIds.Add(instanceId); }
            }
            foreach (var effect in card.Effects) if (effect.Type == CardEffect.Damage) { playerAttacksThisTurn++; break; }
            resolvingCard = card; resolvingTarget = targetIndex;
            resolvingTargets = selectedTargets == null ? null : new List<int>(selectedTargets);
            resolvingEffectIndex = 0;
            ContinueCard(firstChoice ? chosen : null);
            return true;
        }

        private void ContinueCard(List<int> firstChoice = null)
        {
            var card = resolvingCard;
            for (; resolvingEffectIndex < card.Effects.Count; resolvingEffectIndex++)
            {
                var effect = card.Effects[resolvingEffectIndex];
                if (IsChoiceEffect(effect.Type))
                {
                    if (!MatchesEffectCondition(effect, Player, Player)) continue;
                    if (firstChoice != null) { ApplyCardChoices(effect.Type, firstChoice, effect.Amount); firstChoice = null; continue; }
                    if (PendingChoiceRequired == 0) continue;
                    HasPendingChoice = true; Message = "Select cards to continue."; return;
                }
                var target = effect.Target;
                if (target == EffectTarget.Automatic) target = TargetsEnemy(effect.Type) ? EffectTarget.SelectedEnemy : EffectTarget.Self;
                if (target == EffectTarget.AllEnemies)
                {
                    foreach (var enemy in enemies) if (enemy.Alive) Apply(effect, enemy, Player);
                }
                else if (target == EffectTarget.SelectedEnemies)
                {
                    var unique = new HashSet<int>(resolvingTargets);
                    foreach (int targetId in unique) if (enemies[targetId].Alive) Apply(effect, enemies[targetId], Player);
                }
                else if (target == EffectTarget.SelectedEnemy) { if (enemies[resolvingTarget].Alive) Apply(effect, enemies[resolvingTarget], Player); }
                else Apply(effect, Player, Player);
            }
            if (card.Exhaust && !card.Banish && card.Type != CardType.Power) Dispatch(CombatTrigger.CardExhausted, card);
            Dispatch(CombatTrigger.CardPlayed, card);
            if (card.Type == CardType.Power && activePowers.Contains(card)) combatTriggers.AddRange(card.TriggeredEffects);
            Message = card.DisplayName + ": " + card.Description;
            UpdateResult();
            resolvingCard = null;
        }

        public bool SubmitPendingChoice(IReadOnlyCollection<int> selected)
        {
            if (!HasPendingChoice || selected == null || selected.Count != PendingChoiceRequired || new HashSet<int>(selected).Count != selected.Count) return false;
            foreach (int index in selected) if (index < 0 || index >= ChoiceCards(PendingChoiceType).Count) return false;
            var effect = resolvingCard.Effects[resolvingEffectIndex];
            HasPendingChoice = false;
            ApplyCardChoices(effect.Type, new List<int>(selected), effect.Amount);
            resolvingEffectIndex++;
            ContinueCard();
            return true;
        }

        private void ApplyCardChoices(CardEffect type, List<int> indices, int amount)
        {
            indices.Sort((a, b) => b.CompareTo(a));
            var moved = new List<CardDefinition>();
            foreach (int index in indices)
            {
            if (type == CardEffect.ChooseDiscountHand || type == CardEffect.ChooseIncreaseHandCost || type == CardEffect.ChooseDiscountCombat || type == CardEffect.ChooseIncreaseCostCombat || type == CardEffect.ChooseDiscountUntilPlayed || type == CardEffect.ChooseIncreaseCostUntilPlayed)
            {
                if (index >= hand.Count) return;
                bool discount = type == CardEffect.ChooseDiscountHand || type == CardEffect.ChooseDiscountCombat || type == CardEffect.ChooseDiscountUntilPlayed;
                handCosts[index] = discount ? Math.Max(0, handCosts[index] - amount) : (int)Math.Min(int.MaxValue, (long)handCosts[index] + amount);
                if (type == CardEffect.ChooseDiscountCombat || type == CardEffect.ChooseIncreaseCostCombat)
                {
                    int baseCost = combatCosts.TryGetValue(handIds[index], out int current) ? current : hand[index].Cost;
                    combatCosts[handIds[index]] = discount ? Math.Max(0, baseCost - amount) : (int)Math.Min(int.MaxValue, (long)baseCost + amount);
                }
                else if (type == CardEffect.ChooseDiscountUntilPlayed || type == CardEffect.ChooseIncreaseCostUntilPlayed)
                {
                    int baseCost = combatCosts.TryGetValue(handIds[index], out int current) ? current : hand[index].Cost;
                    long prior = CombatCost(handIds[index], hand[index]);
                    long updated = Math.Max(0, Math.Min(int.MaxValue, prior + (discount ? -(long)amount : amount)));
                    untilPlayedCosts[handIds[index]] = updated - baseCost;
                }
            }
            else if (type == CardEffect.ChooseDiscardHand || type == CardEffect.ChooseExhaustHand)
            {
                if (index >= hand.Count) return;
                var selected = hand[index]; string id = handIds[index];
                hand.RemoveAt(index); handIds.RemoveAt(index); handCosts.RemoveAt(index);
                if (type == CardEffect.ChooseDiscardHand) { playerDiscard.Add(selected); discardIds.Add(id); }
                else { playerExhaust.Add(selected); exhaustIds.Add(id); }
                moved.Add(selected);
            }
            else
            {
                var pile = type == CardEffect.ChooseRetrieveDiscard ? playerDiscard : playerExhaust;
                var ids = type == CardEffect.ChooseRetrieveDiscard ? discardIds : exhaustIds;
                if (index >= pile.Count || hand.Count >= 10) return;
                var selected = pile[index]; hand.Add(selected); handIds.Add(ids[index]); handCosts.Add(CombatCost(ids[index], selected)); pile.RemoveAt(index); ids.RemoveAt(index);
            }
            }
            foreach (var card in moved) Dispatch(type == CardEffect.ChooseDiscardHand ? CombatTrigger.CardDiscarded : CombatTrigger.CardExhausted, card);
        }

        public bool ReorderHand(int from, int to)
        {
            if (HasPendingChoice || Result != EncounterResult.Ongoing || from < 0 || from >= hand.Count || to < 0 || to >= hand.Count) return false;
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
            if (HasPendingChoice || Result != EncounterResult.Ongoing || item == null || item.Kind != ItemKind.Consumable || item.UseEffects.Count == 0) return false;
            foreach (var effect in item.UseEffects)
                if (effect == null || !Enum.IsDefined(typeof(CardEffect), effect.Type) || !Enum.IsDefined(typeof(ItemEffectTarget), effect.Target) || effect.Amount < 0 ||
                    effect.Type == CardEffect.CreateCard || effect.Type == CardEffect.RemoveSpecificPower || IsPlayerPileEffect(effect.Type) || IsChoiceEffect(effect.Type) ||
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
            if (!MatchesEffectCondition(effect, target, source)) return;
            for (int i = 0; i < effect.RepeatCount && target.Alive && source.Alive; i++)
            {
                if (effect.Type == CardEffect.CreateCard)
                {
                    if (target != Player || !ValidGeneration(effect)) continue;
                    for (int n = 0; n < effect.Amount; n++)
                    {
                        var generated = GenerateCard(effect);
                        string generatedId = NewTemporaryCardId();
                        if (effect.CreatedCardDestination == CreatedCardDestination.Hand && hand.Count < 10) { hand.Add(generated); handCosts.Add(generated.Cost); handIds.Add(generatedId); }
                        else if (effect.CreatedCardDestination == CreatedCardDestination.DrawPile) { playerDraw.Add(generated); drawIds.Add(generatedId); }
                        else { playerDiscard.Add(generated); discardIds.Add(generatedId); }
                    }
                }
                else if (effect.Type == CardEffect.DiscountHandThisTurn && target == Player)
                    for (int n = 0; n < handCosts.Count; n++) handCosts[n] = Math.Max(0, handCosts[n] - effect.Amount);
                else if (effect.Type == CardEffect.IncreaseHandCostThisTurn && target == Player)
                    for (int n = 0; n < handCosts.Count; n++) handCosts[n] = (int)Math.Min(int.MaxValue, (long)handCosts[n] + effect.Amount);
                else if (effect.Type == CardEffect.RetrieveDiscardTop && target == Player) RetrieveTop(playerDiscard, discardIds, effect.Amount);
                else if (effect.Type == CardEffect.RetrieveExhaustTop && target == Player) RetrieveTop(playerExhaust, exhaustIds, effect.Amount);
                else if (effect.Type == CardEffect.ShuffleDiscardIntoDraw && target == Player) { playerDraw.AddRange(playerDiscard); drawIds.AddRange(discardIds); playerDiscard.Clear(); discardIds.Clear(); ShufflePlayerDraw(); }
                else if (effect.Type == CardEffect.DiscardDrawTop && target == Player)
                {
                    for (int n = 0; n < effect.Amount && playerDraw.Count > 0; n++)
                    {
                        int last = playerDraw.Count - 1; var discarded = playerDraw[last];
                        playerDiscard.Add(discarded); discardIds.Add(drawIds[last]); playerDraw.RemoveAt(last); drawIds.RemoveAt(last);
                        Dispatch(CombatTrigger.CardDiscarded, discarded);
                    }
                }
                else if (effect.Type == CardEffect.MoveDiscardTopToDraw && target == Player)
                {
                    for (int n = 0; n < effect.Amount && playerDiscard.Count > 0; n++)
                    {
                        int last = playerDiscard.Count - 1; playerDraw.Add(playerDiscard[last]); drawIds.Add(discardIds[last]); playerDiscard.RemoveAt(last); discardIds.RemoveAt(last);
                    }
                }
                else if ((effect.Type == CardEffect.ExhaustDrawTop || effect.Type == CardEffect.ExhaustDiscardTop) && target == Player)
                {
                    var pile = effect.Type == CardEffect.ExhaustDrawTop ? playerDraw : playerDiscard;
                    var ids = effect.Type == CardEffect.ExhaustDrawTop ? drawIds : discardIds;
                    for (int n = 0; n < effect.Amount && pile.Count > 0; n++)
                    {
                        int last = pile.Count - 1; var exhausted = pile[last];
                        playerExhaust.Add(exhausted); exhaustIds.Add(ids[last]); pile.RemoveAt(last); ids.RemoveAt(last);
                        Dispatch(CombatTrigger.CardExhausted, exhausted);
                    }
                }
                else if (effect.Type == CardEffect.ShuffleDrawPile && target == Player) ShufflePlayerDraw();
                else if (effect.Type == CardEffect.RemoveSpecificPower) RemoveSpecificPower(target, effect.PowerToRemove, effect.Amount);
                else if (effect.Type == CardEffect.RemoveAllPowers)
                    RemovePowers(target);
                else ApplyEffect(effect.Type, effect.Amount, target, source);
            }
        }

        private bool MatchesEffectCondition(CardEffectEntry effect, Combatant target, Combatant source)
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
                case EffectCondition.EnergyAtLeast: matches = Energy >= effect.Threshold; break;
                case EffectCondition.HandCountAtLeast: matches = hand.Count >= effect.Threshold; break;
                case EffectCondition.DrawCountAtLeast: matches = playerDraw.Count >= effect.Threshold; break;
                case EffectCondition.DiscardCountAtLeast: matches = playerDiscard.Count >= effect.Threshold; break;
                case EffectCondition.ExhaustCountAtLeast: matches = playerExhaust.Count >= effect.Threshold; break;
                case EffectCondition.CardsPlayedThisTurnAtLeast: matches = playerCardsThisTurn >= effect.Threshold; break;
                case EffectCondition.SourceHasBlock: matches = source.Block > 0; break;
                case EffectCondition.TargetHasBlock: matches = target.Block > 0; break;
                default: matches = false; break;
            }
            return matches;
        }

        private static bool ValidGeneration(CardEffectEntry effect)
        {
            if (effect.GenerationMode == CardGenerationMode.Specific) return effect.CreatedCard != null;
            if (effect.GenerationMode != CardGenerationMode.RandomPool || effect.GeneratedCardPool.Count == 0) return false;
            foreach (var card in effect.GeneratedCardPool) if (card == null) return false;
            return true;
        }

        private CardDefinition GenerateCard(CardEffectEntry effect) => effect.GenerationMode == CardGenerationMode.Specific ? effect.CreatedCard : effect.GeneratedCardPool[random.Next(effect.GeneratedCardPool.Count)];

        private static void ValidateTrigger(TriggeredEffect trigger)
        {
            if (trigger == null || trigger.Effect == null || !Enum.IsDefined(typeof(CombatTrigger), trigger.Trigger) ||
                (trigger.Effect.Target != EffectTarget.Self && trigger.Effect.Target != EffectTarget.AllEnemies))
                throw new ArgumentException("Triggered effects must target Self or All Enemies.");
            if (IsChoiceEffect(trigger.Effect.Type)) throw new ArgumentException("Choice effects are not supported inside triggers.");
            if (trigger.Effect.Target == EffectTarget.AllEnemies && (trigger.Effect.Type == CardEffect.Draw || trigger.Effect.Type == CardEffect.Energy))
                throw new ArgumentException("Triggered draw and energy require Self.");
            if (trigger.Effect.Type == CardEffect.CreateCard && (trigger.Effect.Target != EffectTarget.Self || !ValidGeneration(trigger.Effect)))
                throw new ArgumentException("Triggered card creation requires a card and Self target.");
            if (trigger.Effect.Type == CardEffect.RemoveSpecificPower && (trigger.Effect.PowerToRemove == null || trigger.Effect.PowerToRemove.Type != CardType.Power))
                throw new ArgumentException("Remove Specific Power requires a Power definition.");
            if (IsPlayerPileEffect(trigger.Effect.Type) && trigger.Effect.Target != EffectTarget.Self)
                throw new ArgumentException("Hand and pile effects require Self target.");
        }

        private void Dispatch(CombatTrigger trigger, CardDefinition card = null)
        {
            pendingTriggers.Enqueue((trigger, card));
            if (dispatchingTrigger) return;
            dispatchingTrigger = true;
            try
            {
                int processed = 0;
                while (pendingTriggers.Count > 0)
                {
                    if (++processed > MaxTriggerEventsPerChain) { pendingTriggers.Clear(); throw new InvalidOperationException("Combat trigger chain exceeded 256 events; check for a loop."); }
                    var current = pendingTriggers.Dequeue();
                    foreach (var entry in combatTriggers.ToArray())
                    {
                        if (entry.Trigger != current.trigger || (entry.CardTypeFilter != CardType.Unspecified && (current.card == null || current.card.Type != entry.CardTypeFilter))) continue;
                        var effect = entry.Effect;
                        if (effect.Target == EffectTarget.Self) Apply(effect, Player, Player);
                        else foreach (var enemy in enemies) if (enemy.Alive) Apply(effect, enemy, Player);
                    }
                }
            }
            finally { dispatchingTrigger = false; pendingTriggers.Clear(); }
            ReportDefeatedEnemies();
        }

        private void ReportDefeatedEnemies()
        {
            foreach (var enemy in enemies)
                if (!enemy.Alive && reportedDefeatedEnemies.Add(enemy)) Dispatch(CombatTrigger.EnemyDefeated);
        }

        private void ApplyEffect(CardEffect type, int value, Combatant target, Combatant source)
        {
            int amount = Math.Max(0, value);
            int playerHealthBefore = Player.Health;
            int playerBlockBefore = Player.Block;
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
                case CardEffect.LoseHealth: target.Health = Math.Max(0, target.Health - (target.Intangible > 0 && amount > 0 ? 1 : amount)); break;
                case CardEffect.RemoveAllPowers: RemovePowers(target); break;
                case CardEffect.RemoveDebuffs:
                    target.Weakness = target.Vulnerable = target.Frail = target.Poison = target.Doom = 0;
                    target.Strength = Math.Max(0, target.Strength); target.Dexterity = Math.Max(0, target.Dexterity); break;
                case CardEffect.RemoveBuffs:
                    target.Artifact = target.Thorns = target.Intangible = target.Regen = 0;
                    target.Strength = Math.Min(0, target.Strength); target.Dexterity = Math.Min(0, target.Dexterity); break;
                case CardEffect.Draw: if (target == Player) DrawCards(amount); break;
                case CardEffect.Energy: if (target == Player) Energy += amount; break;
            }
            if (Player.Health < playerHealthBefore) Dispatch(CombatTrigger.PlayerDamaged);
            if (Player.Block > playerBlockBefore) Dispatch(CombatTrigger.BlockGained);
            ReportDefeatedEnemies();
        }

        private void RemovePowers(Combatant target)
        {
            if (target == Player)
            {
                foreach (var power in activePowers) foreach (var trigger in power.TriggeredEffects) combatTriggers.Remove(trigger);
                activePowers.Clear();
            }
            else { target.ActivePowers.Clear(); target.Triggers.Clear(); }
        }

        private void RemoveSpecificPower(Combatant target, CardDefinition definition, int count)
        {
            if (definition == null || definition.Type != CardType.Power) throw new ArgumentException("Remove Specific Power requires a Power definition.");
            var powers = target == Player ? activePowers : target.ActivePowers;
            var triggers = target == Player ? combatTriggers : target.Triggers;
            for (int i = 0; i < count && powers.Remove(definition); i++)
                foreach (var trigger in definition.TriggeredEffects) triggers.Remove(trigger);
        }

        public void EndTurn()
        {
            if (HasPendingChoice || Result != EncounterResult.Ongoing) return;
            var cardsAtEndOfTurn = hand.ToArray();
            foreach (var card in cardsAtEndOfTurn)
            {
                foreach (var effect in card.EndOfTurnEffects)
                {
                    if (effect == null || IsChoiceEffect(effect.Type) || (effect.Target != EffectTarget.Self && effect.Target != EffectTarget.Automatic && effect.Target != EffectTarget.AllEnemies))
                        throw new ArgumentException("End-of-turn card effects require Self or All Enemies and cannot require a choice.");
                    if (effect.Target == EffectTarget.AllEnemies)
                    {
                        if (effect.Type == CardEffect.Draw || effect.Type == CardEffect.Energy || effect.Type == CardEffect.CreateCard || IsPlayerPileEffect(effect.Type))
                            throw new ArgumentException("Hand and pile effects require Self target.");
                        foreach (var enemy in enemies) if (enemy.Alive) Apply(effect, enemy, Player);
                    }
                    else Apply(effect, Player, Player);
                    if (!Player.Alive) break;
                }
                if (!Player.Alive) break;
            }
            UpdateResult();
            if (Result != EncounterResult.Ongoing) return;
            var exhausted = new List<CardDefinition>();
            var discarded = new List<CardDefinition>();
            for (int i = hand.Count - 1; i >= 0; i--)
            {
                var card = hand[i];
                if (card.Ethereal) { hand.RemoveAt(i); handCosts.RemoveAt(i); exhaustIds.Add(handIds[i]); handIds.RemoveAt(i); playerExhaust.Add(card); exhausted.Add(card); }
                else if (!card.Retain) { hand.RemoveAt(i); handCosts.RemoveAt(i); discardIds.Add(handIds[i]); handIds.RemoveAt(i); playerDiscard.Add(card); discarded.Add(card); }
            }
            foreach (var card in exhausted) Dispatch(CombatTrigger.CardExhausted, card);
            foreach (var card in discarded) Dispatch(CombatTrigger.CardDiscarded, card);
            Dispatch(CombatTrigger.TurnEnd);
            TickRegen(Player);
            bool hadWeakness = Player.Weakness > 0, hadVulnerable = Player.Vulnerable > 0;
            bool hadFrail = Player.Frail > 0, hadIntangible = Player.Intangible > 0;
            foreach (var enemy in enemies)
            {
                if (!enemy.Alive) continue;
                enemy.Block = 0;
                TickPoison(enemy);
                ReportDefeatedEnemies();
                if (!enemy.Alive) continue;
                DispatchEnemy(enemy, CombatTrigger.TurnStart);
                if (!enemy.Alive || !Player.Alive) break;
                if (enemy.Definition != null)
                {
                    foreach (var card in enemy.Planned)
                    {
                        if (!enemy.Alive || !Player.Alive) break;
                        foreach (var effect in card.Effects)
                        {
                            // Draw and energy were accounted for while committing the visible plan.
                            if (effect.Type == CardEffect.Draw || effect.Type == CardEffect.Energy) continue;
                            if (effect.Type == CardEffect.CreateCard)
                            {
                                if (!MatchesEffectCondition(effect, enemy, enemy)) continue;
                                for (int repeat = 0; repeat < effect.RepeatCount; repeat++)
                                    for (int copy = 0; copy < effect.Amount; copy++)
                                    {
                                        var generated = GenerateCard(effect);
                                        if (effect.CreatedCardDestination == CreatedCardDestination.Hand && enemy.CardHand.Count < 10) enemy.CardHand.Add(generated);
                                        else if (effect.CreatedCardDestination == CreatedCardDestination.DrawPile) enemy.CardDraw.Add(generated);
                                        else enemy.CardDiscard.Add(generated);
                                    }
                                continue;
                            }
                            var target = effect.Target;
                            if (target == EffectTarget.Automatic) target = TargetsEnemy(effect.Type) ? EffectTarget.SelectedEnemy : EffectTarget.Self;
                            Apply(effect, target == EffectTarget.Self ? enemy : Player, enemy);
                            if (!enemy.Alive || !Player.Alive) break;
                        }
                        DispatchEnemy(enemy, CombatTrigger.CardPlayed, card);
                        if (card.Exhaust && card.Type != CardType.Power) DispatchEnemy(enemy, CombatTrigger.CardExhausted, card);
                        if (card.Type == CardType.Power) { enemy.ActivePowers.Add(card); enemy.Triggers.AddRange(card.TriggeredEffects); }
                    }
                    foreach (var card in enemy.Planned)
                        if (card.Type == CardType.Power) { }
                        else if (card.Exhaust || card.Banish) enemy.CardExhaust.Add(card); else enemy.CardDiscard.Add(card);
                    enemy.Planned.Clear();
                    foreach (var card in enemy.CardHand.ToArray())
                    {
                        foreach (var effect in card.EndOfTurnEffects)
                        {
                            if (effect == null || IsChoiceEffect(effect.Type) || (effect.Target != EffectTarget.Self && effect.Target != EffectTarget.Automatic && effect.Target != EffectTarget.AllEnemies) || effect.Type == CardEffect.Energy || IsPlayerPileEffect(effect.Type) || ((effect.Type == CardEffect.Draw || effect.Type == CardEffect.CreateCard) && effect.Target == EffectTarget.AllEnemies) || (effect.Type == CardEffect.CreateCard && !ValidGeneration(effect)))
                                throw new ArgumentException("Enemy end-of-turn effects require supported effects and targets.");
                            if (effect.Type == CardEffect.Draw || effect.Type == CardEffect.CreateCard)
                            {
                                if (!MatchesEffectCondition(effect, enemy, enemy)) continue;
                                for (int repeat = 0; repeat < effect.RepeatCount; repeat++)
                                {
                                    if (effect.Type == CardEffect.Draw) DrawEnemyCards(enemy, effect.Amount);
                                    else for (int copy = 0; copy < effect.Amount; copy++)
                                    {
                                        var generated = GenerateCard(effect);
                                        if (effect.CreatedCardDestination == CreatedCardDestination.Hand && enemy.CardHand.Count < 10) enemy.CardHand.Add(generated);
                                        else if (effect.CreatedCardDestination == CreatedCardDestination.DrawPile) enemy.CardDraw.Add(generated);
                                        else enemy.CardDiscard.Add(generated);
                                    }
                                }
                            }
                            else Apply(effect, effect.Target == EffectTarget.AllEnemies ? Player : enemy, enemy);
                            if (!enemy.Alive || !Player.Alive) break;
                        }
                        if (!enemy.Alive || !Player.Alive) break;
                    }
                    for (int i = enemy.CardHand.Count - 1; i >= 0; i--)
                    {
                        var card = enemy.CardHand[i];
                        if (card.Ethereal) { enemy.CardHand.RemoveAt(i); enemy.CardExhaust.Add(card); DispatchEnemy(enemy, CombatTrigger.CardExhausted, card); }
                        else if (!card.Retain) { enemy.CardHand.RemoveAt(i); enemy.CardDiscard.Add(card); }
                    }
                    DispatchEnemy(enemy, CombatTrigger.TurnEnd);
                }
                else
                {
                    int previousHealth = Player.Health;
                    switch (enemy.Intent)
                    {
                        case Move.Strike: DealAttack(enemy, Player, 6); break;
                        case Move.HeavyStrike: DealAttack(enemy, Player, 10); break;
                        case Move.Guard: enemy.Block += BlockAmount(enemy, 6); break;
                    }
                    if (Player.Health < previousHealth) Dispatch(CombatTrigger.PlayerDamaged);
                    ReportDefeatedEnemies();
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
            ReportDefeatedEnemies();
            if (Player.Alive && Player.Doom >= Player.Health && Player.Doom > 0) Player.Health = 0;
            UpdateResult();
            if (Result != EncounterResult.Ongoing) return;
            Player.Block = 0;
            int healthBeforePoison = Player.Health;
            TickPoison(Player);
            // Poison is HP loss, so it participates in player damage triggers.
            if (Player.Health < healthBeforePoison) Dispatch(CombatTrigger.PlayerDamaged);
            UpdateResult();
            if (Result != EncounterResult.Ongoing) return;
            playerAttacksLastTurn = playerAttacksThisTurn;
            playerAttacksThisTurn = 0;
            playerCardsThisTurn = 0;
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

        private static string NewTemporaryCardId() => "temporary-" + Guid.NewGuid().ToString("N");
        private int CombatCost(string id, CardDefinition card)
        {
            long cost = combatCosts.TryGetValue(id, out int overridden) ? overridden : card.Cost;
            if (untilPlayedCosts.TryGetValue(id, out long delta)) cost += delta;
            return (int)Math.Max(0, Math.Min(int.MaxValue, cost));
        }
        private void StartTurn(int draw = 5) { Player.Block = 0; Energy = 3; for (int i = 0; i < hand.Count; i++) handCosts[i] = CombatCost(handIds[i], hand[i]); DrawCards(draw); Dispatch(CombatTrigger.TurnStart); }
        private void DrawCards(int count)
        {
            for (int i = 0; i < count && hand.Count < 10; i++)
            {
                if (playerDraw.Count == 0 && playerDiscard.Count > 0) { playerDraw.AddRange(playerDiscard); drawIds.AddRange(discardIds); playerDiscard.Clear(); discardIds.Clear(); ShufflePlayerDraw(); }
                if (playerDraw.Count == 0) break;
                int last = playerDraw.Count - 1; var card = playerDraw[last];
                handIds.Add(drawIds[last]); drawIds.RemoveAt(last); playerDraw.RemoveAt(last);
                hand.Add(card);
                handCosts.Add(CombatCost(handIds[handIds.Count - 1], card));
                Dispatch(CombatTrigger.CardDrawn, card);
            }
        }
        private void RetrieveTop(List<CardDefinition> pile, List<string> ids, int count)
        {
            for (int i = 0; i < count && pile.Count > 0 && hand.Count < 10; i++)
            {
                int last = pile.Count - 1;
                var card = pile[last]; hand.Add(card); handIds.Add(ids[last]); handCosts.Add(CombatCost(ids[last], card));
                pile.RemoveAt(last); ids.RemoveAt(last);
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

        private void DispatchEnemy(Combatant enemy, CombatTrigger trigger, CardDefinition card = null)
        {
            if (!enemy.Alive) return;
            foreach (var entry in enemy.Triggers.ToArray())
            {
                if (entry.Trigger != trigger || (entry.CardTypeFilter != CardType.Unspecified && (card == null || card.Type != entry.CardTypeFilter))) continue;
                if (entry.Effect.Target == EffectTarget.Self) Apply(entry.Effect, enemy, enemy);
                else if (Player.Alive) Apply(entry.Effect, Player, enemy);
            }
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
            if (card.Unplayable) return false;
            if (card.Type == CardType.Power)
            {
                foreach (var entry in card.TriggeredEffects)
                {
                    if (entry == null || entry.Effect == null || (entry.Trigger != CombatTrigger.TurnStart && entry.Trigger != CombatTrigger.TurnEnd && entry.Trigger != CombatTrigger.CardPlayed && entry.Trigger != CombatTrigger.CardExhausted)) return false;
                    if (entry.Effect.Target != EffectTarget.Self && entry.Effect.Target != EffectTarget.AllEnemies) return false;
                    if (entry.Effect.Type == CardEffect.Draw || entry.Effect.Type == CardEffect.Energy || entry.Effect.Type == CardEffect.CreateCard || IsPlayerPileEffect(entry.Effect.Type) || IsChoiceEffect(entry.Effect.Type)) return false;
                    if (entry.Effect.Type == CardEffect.RemoveSpecificPower && (entry.Effect.PowerToRemove == null || entry.Effect.PowerToRemove.Type != CardType.Power)) return false;
                }
            }
            foreach (var effect in card.Effects)
            {
                if (effect.Type == CardEffect.CreateCard && (!ValidGeneration(effect) || (effect.Target != EffectTarget.Self && effect.Target != EffectTarget.Automatic))) return false;
                if (effect.Type == CardEffect.RemoveSpecificPower && (effect.PowerToRemove == null || effect.PowerToRemove.Type != CardType.Power)) return false;
                if (IsPlayerPileEffect(effect.Type) || IsChoiceEffect(effect.Type) || ((effect.Type == CardEffect.Draw || effect.Type == CardEffect.Energy) && effect.Target != EffectTarget.Self && effect.Target != EffectTarget.Automatic)) return false;
            }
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
