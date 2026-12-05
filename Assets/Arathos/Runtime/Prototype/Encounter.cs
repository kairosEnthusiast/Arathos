using System;
using System.Collections.Generic;

namespace Arathos.Prototype
{
    public enum Move { Strike, Guard, HeavyStrike }
    public enum EncounterResult { Ongoing, Victory, Defeat }

    public sealed class Encounter
    {
        private readonly Random random;
        private readonly List<Move> playerDraw = new List<Move>();
        private readonly List<Move> playerDiscard = new List<Move>();
        private readonly List<Move> enemyDraw = new List<Move>();
        private readonly List<Move> enemyDiscard = new List<Move>();
        private readonly List<Move> hand = new List<Move>();
        private readonly IReadOnlyList<Move> handView;
        private readonly IReadOnlyList<Move> drawView;
        private readonly IReadOnlyList<Move> discardView;

        public const int PlayerMaxHealth = 50;
        public int EnemyMaxHealth { get; }
        public string EnemyName { get; }
        public int PlayerHealth { get; private set; } = PlayerMaxHealth;
        public int EnemyHealth { get; private set; }
        public int PlayerBlock { get; private set; }
        public int EnemyBlock { get; private set; }
        public int Energy { get; private set; }
        public int DrawCount => playerDraw.Count;
        public int DiscardCount => playerDiscard.Count;
        public IReadOnlyList<Move> Hand => handView;
        public IReadOnlyList<Move> DrawPile => drawView;
        public IReadOnlyList<Move> DiscardPile => discardView;
        public Move EnemyIntent { get; private set; }
        public EncounterResult Result { get; private set; }
        public string Message { get; private set; }

        public static Move[] StartingDeck() => new[] { Move.Strike, Move.Strike, Move.Strike, Move.Strike, Move.Strike, Move.Guard, Move.Guard, Move.Guard, Move.Guard, Move.HeavyStrike };

        public Encounter(int seed) : this(seed, StartingDeck(), PlayerMaxHealth) { }

        public Encounter(int seed, IEnumerable<Move> deck, int health, string enemyName = "Kaiju", int enemyMaxHealth = 55)
        {
            if (deck == null) throw new ArgumentNullException(nameof(deck));
            if (health < 1 || health > PlayerMaxHealth) throw new ArgumentOutOfRangeException(nameof(health));
            if (enemyMaxHealth < 1) throw new ArgumentOutOfRangeException(nameof(enemyMaxHealth));
            random = new Random(seed);
            EnemyName = enemyName;
            EnemyMaxHealth = enemyMaxHealth;
            EnemyHealth = enemyMaxHealth;
            PlayerHealth = health;
            handView = hand.AsReadOnly();
            drawView = playerDraw.AsReadOnly();
            discardView = playerDiscard.AsReadOnly();
            playerDraw.AddRange(deck);
            enemyDraw.AddRange(new[] { Move.Strike, Move.Strike, Move.HeavyStrike, Move.Guard });
            Shuffle(playerDraw);
            Shuffle(enemyDraw);
            ChooseEnemyIntent();
            StartTurn();
            Message = "The kaiju approaches. Play cards, then end your turn.";
        }

        public static int Cost(Move move) => move == Move.HeavyStrike ? 2 : 1;

        public bool Play(int index)
        {
            if (Result != EncounterResult.Ongoing || index < 0 || index >= hand.Count) return false;
            Move move = hand[index];
            int cost = Cost(move);
            if (cost > Energy) { Message = "Not enough energy."; return false; }
            Energy -= cost;
            hand.RemoveAt(index);
            playerDiscard.Add(move);
            switch (move)
            {
                case Move.Strike: DamageEnemy(6); Message = "Strike deals 6 damage."; break;
                case Move.HeavyStrike: DamageEnemy(11); Message = "Heavy strike deals 11 damage."; break;
                case Move.Guard: PlayerBlock += 5; Message = "Guard grants 5 block."; break;
            }
            if (EnemyHealth == 0) { Result = EncounterResult.Victory; Message = "Victory! The kaiju is defeated."; }
            return true;
        }

        public void EndTurn()
        {
            if (Result != EncounterResult.Ongoing) return;
            playerDiscard.AddRange(hand);
            hand.Clear();
            EnemyBlock = 0;
            switch (EnemyIntent)
            {
                case Move.Strike: DamagePlayer(6); Message = "The kaiju attacks for 6."; break;
                case Move.HeavyStrike: DamagePlayer(10); Message = "The kaiju attacks for 10."; break;
                case Move.Guard: EnemyBlock += 6; Message = "The kaiju gains 6 block."; break;
            }
            enemyDiscard.Add(EnemyIntent);
            if (PlayerHealth == 0) { Result = EncounterResult.Defeat; Message = "Defeat. The kaiju wins."; return; }
            ChooseEnemyIntent();
            StartTurn();
        }

        private void StartTurn()
        {
            PlayerBlock = 0;
            Energy = 3;
            for (int i = 0; i < 5; i++)
            {
                if (!TryTake(playerDraw, playerDiscard, out var card)) break;
                hand.Add(card);
            }
        }

        private void ChooseEnemyIntent()
        {
            TryTake(enemyDraw, enemyDiscard, out var first);
            if (!TryTake(enemyDraw, enemyDiscard, out var second)) { EnemyIntent = first; return; }
            // The kaiju favors attacks; the unused card is discarded.
            if (Preference(second) > Preference(first)) { EnemyIntent = second; enemyDiscard.Add(first); }
            else { EnemyIntent = first; enemyDiscard.Add(second); }
        }

        private static int Preference(Move move) => move == Move.HeavyStrike ? 2 : move == Move.Strike ? 1 : 0;

        private bool TryTake(List<Move> draw, List<Move> discard, out Move card)
        {
            if (draw.Count == 0 && discard.Count > 0) { draw.AddRange(discard); discard.Clear(); Shuffle(draw); }
            if (draw.Count == 0) { card = default; return false; }
            int index = draw.Count - 1;
            card = draw[index];
            draw.RemoveAt(index);
            return true;
        }

        private void Shuffle(List<Move> cards)
        {
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (cards[i], cards[j]) = (cards[j], cards[i]);
            }
        }

        private void DamageEnemy(int damage)
        {
            int absorbed = Math.Min(EnemyBlock, damage);
            EnemyBlock -= absorbed;
            EnemyHealth = Math.Max(0, EnemyHealth - (damage - absorbed));
        }

        private void DamagePlayer(int damage)
        {
            int absorbed = Math.Min(PlayerBlock, damage);
            PlayerBlock -= absorbed;
            PlayerHealth = Math.Max(0, PlayerHealth - (damage - absorbed));
        }
    }
}
