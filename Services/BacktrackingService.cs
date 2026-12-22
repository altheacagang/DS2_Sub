
using System;
using System.Collections.Generic;
using Smart_Lost_and_Found_Matching_System.Models;

namespace Smart_Lost_and_Found_Matching_System.Services
{
    public static class BacktrackingService
    {
        public static OptimalPairingResult FindBestPairing(
            List<ItemReport> lostReports,
            List<ItemReport> foundItems,
            Func<ItemReport, ItemReport, MatchResult> evaluate)
        {
            int n = lostReports.Count;

            if (n != foundItems.Count)
                throw new ArgumentException(
                    "Lost reports and found items must have equal counts.");

            if (n > InputValidator.MaxBatchCap)
                throw new ArgumentException(
                    $"Maximum of {InputValidator.MaxBatchCap} items allowed.");

            var result = new OptimalPairingResult();

            if (n == 0)
                return result;

            int[,] scoreTable = new int[n, n];

            // Build the score table
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    MatchResult match = evaluate(
                        lostReports[i], foundItems[j]);

                    int score = match.IsQualifying
                        ? match.Score
                        : 0;

                    scoreTable[i, j] = score;
                    result.ScoreTable[(i, j)] = score;
                }
            }

            bool[] usedFound = new bool[n];

            int[] currentPairing = new int[n];
            int[] bestPairing = new int[n];

            int maxTotalScore = -1;
            int maxQualifyingPairs = -1;
            int pairingsChecked = 0;

            // Recursive backtracking
            void Backtrack(
                int reportIndex,
                int currentScore,
                int currentQualifyingCount)
            {
                if (reportIndex == n)
                {
                    pairingsChecked++;

                    if (currentScore > maxTotalScore ||
                        (currentScore == maxTotalScore &&
                         currentQualifyingCount > maxQualifyingPairs))
                    {
                        maxTotalScore = currentScore;
                        maxQualifyingPairs = currentQualifyingCount;

                        Array.Copy(
                            currentPairing,
                            bestPairing,
                            n);
                    }

                    return;
                }

                for (int foundIndex = 0;
                     foundIndex < n;
                     foundIndex++)
                {
                    if (!usedFound[foundIndex])
                    {
                        usedFound[foundIndex] = true;

                        currentPairing[reportIndex] =
                            foundIndex;

                        int pairScore =
                            scoreTable[reportIndex, foundIndex];

                        int nextQualifyingCount =
                            currentQualifyingCount +
                            (pairScore > 0 ? 1 : 0);

                        Backtrack(
                            reportIndex + 1,
                            currentScore + pairScore,
                            nextQualifyingCount);

                        usedFound[foundIndex] = false;
                    }
                }
            }

            Backtrack(0, 0, 0);

            // Store the best pairing
            for (int i = 0; i < n; i++)
            {
                int j = bestPairing[i];

                result.BestPairs[lostReports[i].Id] =
                    foundItems[j].Id;
            }

            result.MaxTotalScore = maxTotalScore;
            result.QualifyingPairsCount = maxQualifyingPairs;
            result.PairingsChecked = pairingsChecked;

            return result;
        }
    }
}
