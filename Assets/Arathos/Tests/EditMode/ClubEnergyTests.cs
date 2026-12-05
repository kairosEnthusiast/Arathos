using System;
using Arathos.Cards;
using NUnit.Framework;

namespace Arathos.Tests
{
    public class ClubEnergyTests
    {
        [TestCase(2, 10, 4, 6, 0)]
        [TestCase(8, 10, 5, 10, 3)]
        [TestCase(10, 10, 4, 10, 4)]
        public void AppliesEnergyAndReturnsOverflow(int energy, int maximum, int points, int expectedEnergy, int expectedBonus)
        {
            var result = ClubEnergy.Apply(energy, maximum, points);
            Assert.That(result.Energy, Is.EqualTo(expectedEnergy));
            Assert.That(result.BonusPoints, Is.EqualTo(expectedBonus));
        }

        [Test]
        public void RejectsInvalidValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ClubEnergy.Apply(11, 10, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClubEnergy.Apply(0, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClubEnergy.Apply(0, 10, -1));
        }
    }
}
