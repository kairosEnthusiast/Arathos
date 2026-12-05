using System;
using Arathos.Cards;
using NUnit.Framework;

namespace Arathos.Tests
{
    public class ClubBonusTests
    {
        [TestCase(4, 1, new[] { 4 })]
        [TestCase(3, 2, new[] { 2, 1 })]
        [TestCase(5, 3, new[] { 3, 1, 1 })]
        [TestCase(0, 2, new[] { 0, 0 })]
        public void SplitsEvenlyWithRemainderOnFirstEffect(int points, int count, int[] expected)
        {
            Assert.That(ClubBonus.Split(points, count), Is.EqualTo(expected));
        }

        [Test]
        public void RejectsInvalidInputs()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ClubBonus.Split(-1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClubBonus.Split(1, 0));
        }
    }
}
