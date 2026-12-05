using System;
using Arathos.Cards;
using NUnit.Framework;
using UnityEngine;

namespace Arathos.Tests
{
    public class DeckTests
    {
        private CardDefinition first;
        private CardDefinition second;

        [SetUp]
        public void SetUp()
        {
            first = ScriptableObject.CreateInstance<CardDefinition>();
            second = ScriptableObject.CreateInstance<CardDefinition>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(first);
            UnityEngine.Object.DestroyImmediate(second);
        }

        [Test]
        public void DrawAndDiscardKeepCopiesSeparateAndRecycleExplicitly()
        {
            var deck = new Deck(new[] { first, first, second });
            Assert.That(deck.TryDraw(out var drawn), Is.True);
            Assert.That(drawn, Is.SameAs(second));
            deck.Discard(drawn);
            Assert.That(deck.DrawCount, Is.EqualTo(2));
            Assert.That(deck.DiscardCount, Is.EqualTo(1));
            deck.ReturnDiscardsToDrawPile();
            Assert.That(deck.DrawCount, Is.EqualTo(3));
            Assert.That(deck.DiscardCount, Is.Zero);
            Assert.That(deck.TryDraw(out drawn), Is.True);
            Assert.That(drawn, Is.SameAs(second));
        }

        [Test]
        public void EmptyDrawDoesNotAutomaticallyRecycleDiscards()
        {
            var deck = new Deck(new[] { first });
            deck.TryDraw(out var card);
            deck.Discard(card);
            Assert.That(deck.TryDraw(out card), Is.False);
            Assert.That(card, Is.Null);
            Assert.That(deck.DiscardCount, Is.EqualTo(1));
        }

        [Test]
        public void RejectsNullCards()
        {
            Assert.Throws<ArgumentNullException>(() => new Deck(null));
            Assert.Throws<ArgumentException>(() => new Deck(new CardDefinition[] { null }));
            Assert.Throws<ArgumentNullException>(() => new Deck(Array.Empty<CardDefinition>()).Discard(null));
        }
    }
}
