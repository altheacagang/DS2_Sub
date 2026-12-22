
using System.Collections.Generic;

namespace Smart_Lost_and_Found_Matching_System.Services
{
    public class CountingCombinations
    {
        private const int Categories = 8;
        private const int Colors = 7;
        private const int Locations = 10;
        private const int DateWindows = 3;
        private const int TotalAttributes = 4;
        private const int MatchThreshold = 3;

        public int CountPossibleProfiles()
        {
            return Categories * Colors * Locations * DateWindows;
        }

        public int CountFixedCategoryAndColorProfiles()
        {
            return 1 * 1 * Locations * DateWindows;
        }

        public double CalculateSearchSpacePercentage()
        {
            return (double)CountFixedCategoryAndColorProfiles()
                / CountPossibleProfiles() * 100;
        }

        public int CountRemainingProfiles(
            int categoryChoices,
            int colorChoices,
            int locationChoices,
            int dateWindowChoices)
        {
            return categoryChoices * colorChoices *
                locationChoices * dateWindowChoices;
        }

        public long Factorial(int n)
        {
            if (n < 0)
                return 0;

            long result = 1;

            for (int i = 1; i <= n; i++)
            {
                result *= i;
            }

            return result;
        }

        public long Combination(int n, int r)
        {
            if (n < 0 || r < 0 || r > n)
                return 0;

            return Factorial(n) /
                (Factorial(r) * Factorial(n - r));
        }

        public int CountMatchingPatterns()
        {
            int total = 0;

            for (int r = MatchThreshold; r <= TotalAttributes; r++)
            {
                total += (int)Combination(TotalAttributes, r);
            }

            return total;
        }

        public Dictionary<int, long> GetCombinationPatterns()
        {
            Dictionary<int, long> patterns =
                new Dictionary<int, long>();

            for (int r = 0; r <= TotalAttributes; r++)
            {
                patterns.Add(r, Combination(TotalAttributes, r));
            }

            return patterns;
        }
    }
}
