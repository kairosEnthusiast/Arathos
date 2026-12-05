using System;

namespace Arathos.Cards
{
    public static class ClubBonus
    {
        // The caller supplies effect types in their trigger order, with no duplicates.
        public static int[] Split(int points, int effectCount)
        {
            if (points < 0) throw new ArgumentOutOfRangeException(nameof(points));
            if (effectCount < 1) throw new ArgumentOutOfRangeException(nameof(effectCount));

            var bonuses = new int[effectCount];
            for (int i = 0; i < effectCount; i++)
                bonuses[i] = points / effectCount;
            bonuses[0] += points % effectCount;
            return bonuses;
        }
    }
}
