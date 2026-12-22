
using System;
using System.Collections.Generic;
using System.Linq;
using Smart_Lost_and_Found_Matching_System.Models;

namespace Smart_Lost_and_Found_Matching_System.Services
{
    public static class RankingService
    {
        // P(n, r) = n! / (n - r)!
        public static long Permutation(int n, int r)
        {
            if (n < 0 || r < 0)
                throw new ArgumentException(
                    "Values must be 0 or greater.");

            if (r > n)
                return 0;

            return CountingCombinations.Factorial(n) /
                   CountingCombinations.Factorial(n - r);
        }

        public static List<MatchResult> RankMatches(
            List<MatchResult> matchResults,
            int topR,
            out long possibleRankings)
        {
            if (topR < 1)
                throw new ArgumentException(
                    "Top results must be at least 1.");

            var qualifyingItems = matchResults
                .Where(item => item.IsQualifying)
                .ToList();

            int n = qualifyingItems.Count;

            if (n == 0)
            {
                possibleRankings = 0;
                return new List<MatchResult>();
            }

            int r = Math.Min(topR, n);

            possibleRankings = Permutation(n, r);

            return qualifyingItems
                .OrderByDescending(item => item.Score)
                .ThenBy(item => Math.Abs(item.DaysDifference))
                .Take(r)
                .ToList();
        }
    }
}
