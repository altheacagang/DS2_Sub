using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartLostAndFound
{
    public sealed class MatchableItem
    {
        public string Id { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public int Score { get; set; }
        public DateTime FoundDate { get; set; }
    }

    public sealed class PairingAssignment
    {
        public int LostIndex { get; set; }
        public int FoundIndex { get; set; }
        public int PairScore { get; set; }
        public bool IsQualifying => PairScore > 0;
    }

    public sealed class BestPairingResult
    {
        public List<PairingAssignment> Assignments { get; set; } = new();
        public int TotalScore { get; set; }
        public int QualifyingPairsCount { get; set; }
        public long TotalPermutationsChecked { get; set; }
    }

    public static class PermutationAndBacktrackingEngine
    {
        public const int MaxPairingCap = 8;

        public static long Factorial(int n)
        {
            if (n < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(n), "n must be 0 or greater.");
            }

            long result = 1;
            for (int i = 2; i <= n; i++)
            {
                result *= i;
            }
            return result;
        }

        // P(n, r) = n! / (n - r)!
        public static long CalculatePermutationsPnr(int n, int r)
        {
            if (n <= 0 || r <= 0)
            {
                return 0;
            }

            if (r > n)
            {
                r = n;
            }

            return Factorial(n) / Factorial(n - r);
        }

        // P(n, n) = n!
        public static long CalculatePermutationsPnn(int n)
        {
            if (n <= 0)
            {
                return 0;
            }

            if (n > MaxPairingCap)
            {
                throw new InvalidOperationException($"Error: Maximum cap of {MaxPairingCap} items exceeded.");
            }

            return Factorial(n);
        }

        // Ranks qualifying items (3 or 4 matching attributes):
        // 1st: Score descending | 2nd (tie-breaker): closest foundDate to lostDate ascending | Top R
        public static List<MatchableItem> RankQualifyingItems(
            IEnumerable<MatchableItem> qualifyingItems,
            DateTime lostDate,
            int topR)
        {
            if (qualifyingItems == null || topR <= 0)
            {
                return new List<MatchableItem>();
            }

            return qualifyingItems
                .OrderByDescending(item => item.Score)
                .ThenBy(item => Math.Abs((item.FoundDate.Date - lostDate.Date).TotalDays))
                .Take(topR)
                .ToList();
        }

        // Recursive backtracking for one-to-one pairings using precomputed n x n scoreTable
        // (non-qualifying pairs must already have score = 0 in scoreTable).
        public static BestPairingResult FindBestOneToOnePairing(int[,] scoreTable)
        {
            if (scoreTable == null)
            {
                throw new ArgumentNullException(nameof(scoreTable));
            }

            int n = scoreTable.GetLength(0);
            if (n != scoreTable.GetLength(1))
            {
                throw new ArgumentException("scoreTable must be a square n x n matrix.");
            }

            if (n > MaxPairingCap)
            {
                throw new InvalidOperationException($"Error: Maximum cap of {MaxPairingCap} items exceeded.");
            }

            if (n == 0)
            {
                return new BestPairingResult
                {
                    Assignments = new List<PairingAssignment>(),
                    TotalScore = 0,
                    QualifyingPairsCount = 0,
                    TotalPermutationsChecked = 0
                };
            }

            bool[] usedFound = new bool[n];
            int[] currentPairing = new int[n];
            int[] bestPairing = new int[n];
            int maxTotalScore = -1;
            int maxQualifyingPairs = -1;

            void Backtrack(int reportIndex, int currentScore, int currentQualifyingCount)
            {
                if (reportIndex == n)
                {
                    bool isBetter =
                        currentScore > maxTotalScore ||
                        (currentScore == maxTotalScore && currentQualifyingCount > maxQualifyingPairs);

                    if (isBetter)
                    {
                        maxTotalScore = currentScore;
                        maxQualifyingPairs = currentQualifyingCount;
                        Array.Copy(currentPairing, bestPairing, n);
                    }
                    return;
                }

                for (int foundIndex = 0; foundIndex < n; foundIndex++)
                {
                    if (!usedFound[foundIndex])
                    {
                        usedFound[foundIndex] = true;
                        currentPairing[reportIndex] = foundIndex;

                        int pairScore = Math.Max(0, scoreTable[reportIndex, foundIndex]);
                        int nextQualifyingCount = currentQualifyingCount + (pairScore > 0 ? 1 : 0);

                        Backtrack(reportIndex + 1, currentScore + pairScore, nextQualifyingCount);

                        usedFound[foundIndex] = false;
                    }
                }
            }

            Backtrack(0, 0, 0);

            var assignments = new List<PairingAssignment>(n);
            for (int i = 0; i < n; i++)
            {
                int fIdx = bestPairing[i];
                assignments.Add(new PairingAssignment
                {
                    LostIndex = i,
                    FoundIndex = fIdx,
                    PairScore = Math.Max(0, scoreTable[i, fIdx])
                });
            }

            return new BestPairingResult
            {
                Assignments = assignments,
                TotalScore = Math.Max(0, maxTotalScore),
                QualifyingPairsCount = Math.Max(0, maxQualifyingPairs),
                TotalPermutationsChecked = Factorial(n)
            };
        }

        // Helper when your team passes LostReport and FoundItem objects + a scoring delegate
        public static BestPairingResult FindBestOneToOnePairing<TLost, TFound>(
            IReadOnlyList<TLost> lostReports,
            IReadOnlyList<TFound> foundItems,
            Func<TLost, TFound, int> qualifyingScoreSelector)
        {
            if (lostReports == null || foundItems == null || qualifyingScoreSelector == null)
            {
                throw new ArgumentNullException("Inputs and score selector cannot be null.");
            }

            if (lostReports.Count != foundItems.Count)
            {
                throw new ArgumentException("Lost reports and found items must have the same count.");
            }

            int n = lostReports.Count;
            if (n > MaxPairingCap)
            {
                throw new InvalidOperationException($"Error: Maximum cap of {MaxPairingCap} items exceeded.");
            }

            int[,] scoreTable = new int[n, n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    scoreTable[i, j] = Math.Max(0, qualifyingScoreSelector(lostReports[i], foundItems[j]));
                }
            }

            return FindBestOneToOnePairing(scoreTable);
        }

        // Quick verification against PDF Examples A, B, and C
        public static string RunSampleChecks()
        {
            var lostDateB = new DateTime(2026, 12, 5);
            var rankedB = RankQualifyingItems(
                new[]
                {
                    new MatchableItem { Id = "Y", Label = "Umbrella Black Dec 9", Score = 80, FoundDate = new DateTime(2026, 12, 9) },
                    new MatchableItem { Id = "X", Label = "Umbrella Black Dec 6", Score = 80, FoundDate = new DateTime(2026, 12, 6) }
                },
                lostDateB,
                topR: 2
            );

            int[,] exampleCMatrix =
            {
                { 100,  80,   0 }, // L1 -> F1, F2, F3
                {  85,   0,  75 }, // L2 -> F1, F2, F3
                {   0,  60, 100 }  // L3 -> F1, F2, F3
            };
            BestPairingResult bestC = FindBestOneToOnePairing(exampleCMatrix);

            string summary =
                $"Example B Top 1: {rankedB.First().Id} | " +
                $"Example C Total Score: {bestC.TotalScore} | " +
                $"Permutations Checked: {bestC.TotalPermutationsChecked}";

            return summary;
        }
    }
}