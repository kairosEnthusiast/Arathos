using System;

namespace Arathos.Cards
{
    public readonly struct ClubEnergyResult
    {
        public int Energy { get; }
        public int BonusPoints { get; }

        public ClubEnergyResult(int energy, int bonusPoints)
        {
            Energy = energy;
            BonusPoints = bonusPoints;
        }
    }

    public static class ClubEnergy
    {
        public static ClubEnergyResult Apply(int energy, int maximum, int clubPoints)
        {
            if (maximum < 0) throw new ArgumentOutOfRangeException(nameof(maximum));
            if (energy < 0 || energy > maximum) throw new ArgumentOutOfRangeException(nameof(energy));
            if (clubPoints < 0) throw new ArgumentOutOfRangeException(nameof(clubPoints));

            int gained = Math.Min(maximum - energy, clubPoints);
            return new ClubEnergyResult(energy + gained, clubPoints - gained);
        }
    }
}
