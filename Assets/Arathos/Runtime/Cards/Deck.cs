using System;
using System.Collections.Generic;

namespace Arathos.Cards
{
    // Piles belong to a single encounter; card definitions remain shared assets.
    public sealed class Deck
    {
        private readonly List<CardDefinition> drawPile;
        private readonly List<CardDefinition> discardPile = new List<CardDefinition>();

        public int DrawCount => drawPile.Count;
        public int DiscardCount => discardPile.Count;

        public Deck(IEnumerable<CardDefinition> cards)
        {
            if (cards == null) throw new ArgumentNullException(nameof(cards));
            drawPile = new List<CardDefinition>(cards);
            if (drawPile.Exists(card => card == null))
                throw new ArgumentException("A deck cannot contain null cards.", nameof(cards));
        }

        // The end of the list is the top of the draw pile.
        public bool TryDraw(out CardDefinition card)
        {
            if (drawPile.Count == 0)
            {
                card = null;
                return false;
            }

            int index = drawPile.Count - 1;
            card = drawPile[index];
            drawPile.RemoveAt(index);
            return true;
        }

        public void Discard(CardDefinition card)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));
            discardPile.Add(card);
        }

        public void ShuffleDrawPile(Random random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            for (int i = drawPile.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (drawPile[i], drawPile[j]) = (drawPile[j], drawPile[i]);
            }
        }

        public void ReturnDiscardsToDrawPile()
        {
            drawPile.AddRange(discardPile);
            discardPile.Clear();
        }
    }
}
