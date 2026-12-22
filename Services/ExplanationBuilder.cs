
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Smart_Lost_and_Found_Matching_System.Models;

namespace Smart_Lost_and_Found_Matching_System.Services
{
    public static class ExplanationBuilder
    {
        private const int CategoryWeight = 40;
        private const int ColorWeight = 25;
        private const int LocationWeight = 20;
        private const int DateWeight = 15;
        private const int TotalAttributes = 4;
        private const int MinQualifyingMatches = 3;

        public static string BuildSingleReportExplanation(
            IReadOnlyCollection<string> availableCategories,
            IReadOnlyCollection<string> availableColors,
            IReadOnlyCollection<string> availableLocations,
            IReadOnlyCollection<DateWindowOption> availableWindows,
            ItemReport lostReport,
            List<MatchResult> allEvaluatedItems,
            List<MatchResult> rankedTopItems,
            int requestedTopR)
        {
            var sb = new StringBuilder();

            AppendCountingPrinciple(
                sb,
                availableCategories,
                availableColors,
                availableLocations,
                availableWindows);

            AppendAttributeComparison(
                sb, lostReport, allEvaluatedItems);

            AppendScores(sb, allEvaluatedItems);

            AppendCombinationCheck(sb, allEvaluatedItems);

            int n = allEvaluatedItems.Count(
                m => m.IsQualifying);

            if (n == 0)
            {
                sb.AppendLine("No possible matches found.");
                return sb.ToString();
            }

            // Step 5: Permutation and Ranking
            AppendRanking(
                sb,
                n,
                rankedTopItems);

            // Step 6 is skipped in single-report mode.

            // Step 7: Rejected Items
            AppendRejectedItems(
                sb, allEvaluatedItems);

            return sb.ToString();
        }

        public static string BuildMultiReportExplanation(
            IReadOnlyCollection<string> availableCategories,
            IReadOnlyCollection<string> availableColors,
            IReadOnlyCollection<string> availableLocations,
            IReadOnlyCollection<DateWindowOption> availableWindows,
            List<ItemReport> lostReports,
            List<ItemReport> foundItems,
            List<MatchResult> allEvaluatedItems,
            OptimalPairingResult pairingResult)
        {
            var sb = new StringBuilder();

            var primaryLost = lostReports.First();

            AppendCountingPrinciple(
                sb,
                availableCategories,
                availableColors,
                availableLocations,
                availableWindows);

            AppendAttributeComparison(
                sb, primaryLost, allEvaluatedItems);

            AppendScores(sb, allEvaluatedItems);

            AppendCombinationCheck(sb, allEvaluatedItems);

            if (pairingResult.QualifyingPairsCount == 0 &&
                pairingResult.MaxTotalScore == 0)
            {
                sb.AppendLine("No possible matches found.");
                return sb.ToString();
            }

            // Step 5: Ranking
            int nQual = allEvaluatedItems.Count(
                m => m.IsQualifying);

            var rankedItems = RankingService.RankMatches(
                allEvaluatedItems,
                lostReports.Count,
                out long possibleRankings);

            AppendRanking(
                sb,
                nQual,
                rankedItems);

            // Step 6: Recursive Backtracking
            AppendPairings(
                sb,
                lostReports,
                foundItems,
                pairingResult);

            // Step 7: Rejected Items
            AppendRejectedItems(
                sb, allEvaluatedItems);

            return sb.ToString();
        }

        // STEP 1: COUNTING PRINCIPLE
        private static void AppendCountingPrinciple(
            StringBuilder sb,
            IReadOnlyCollection<string> availableCategories,
            IReadOnlyCollection<string> availableColors,
            IReadOnlyCollection<string> availableLocations,
            IReadOnlyCollection<DateWindowOption> availableWindows)
        {
            int categoryCount = availableCategories.Count(
                c => !string.Equals(
                    c,
                    ItemReport.OtherOption,
                    StringComparison.OrdinalIgnoreCase));

            int colorCount = availableColors.Count(
                c => !string.Equals(
                    c,
                    ItemReport.OtherOption,
                    StringComparison.OrdinalIgnoreCase));

            int locationCount = availableLocations.Count(
                l => !string.Equals(
                    l,
                    ItemReport.OtherOption,
                    StringComparison.OrdinalIgnoreCase));

            int dateWindowCount = availableWindows.Count;

            int fixedOne = 1;
            int hundred = 100;

            long totalProfiles =
                (long)categoryCount *
                colorCount *
                locationCount *
                dateWindowCount;

            long narrowed =
                (long)fixedOne *
                fixedOne *
                locationCount *
                dateWindowCount;

            double narrowedPercent = totalProfiles > 0
                ? ((double)narrowed / totalProfiles) * hundred
                : 0.0;

            sb.AppendLine(
                "Step 1: Counting Principle: Total = n1 x n2 x ... x nk");

            sb.AppendLine(
                "   Formula: Total profiles = categoryCount x colorCount x locationCount x dateWindowCount");

            sb.AppendLine(
                $"   Total profiles = {categoryCount} x {colorCount} x {locationCount} x {dateWindowCount} = {totalProfiles}");

            sb.AppendLine(
                "   Formula: Category and color fixed = 1 x 1 x locationCount x dateWindowCount");

            sb.AppendLine(
                $"   Category and color fixed: {fixedOne} x {fixedOne} x {locationCount} x {dateWindowCount} = {narrowed}");

            sb.AppendLine(
                $"   Search space narrowed to {narrowedPercent:0.#}%");

            sb.AppendLine();
        }

        // STEP 2: ATTRIBUTE COMPARISON
        private static void AppendAttributeComparison(
            StringBuilder sb,
            ItemReport lostReport,
            List<MatchResult> allEvaluatedItems)
        {
            int windowDays = (int)lostReport.Window;

            sb.AppendLine(
                "Step 2: Attribute Comparison Table");

            foreach (var item in allEvaluatedItems)
            {
                var found = item.FoundItem;

                int daysAfter =
                    (found.Date.Date - lostReport.Date.Date).Days;

                int catPoints =
                    item.IsCategoryMatch ? CategoryWeight : 0;

                int colPoints =
                    item.IsColorMatch ? ColorWeight : 0;

                int locPoints =
                    item.IsLocationMatch ? LocationWeight : 0;

                int datePoints =
                    item.IsDateMatch ? DateWeight : 0;

                sb.AppendLine(
                    $"   Found Item: {found.Id} (compared with {lostReport.Id})");

                sb.AppendLine(
                    "   Attribute | Lost | Found | Match? | Points");

                sb.AppendLine(
                    $"   Category  | {lostReport.EffectiveCategory} | {found.EffectiveCategory} | {(item.IsCategoryMatch ? "Yes" : "No")} | {catPoints}");

                sb.AppendLine(
                    $"   Color     | {lostReport.EffectiveColor} | {found.EffectiveColor} | {(item.IsColorMatch ? "Yes" : "No")} | {colPoints}");

                sb.AppendLine(
                    $"   Location  | {lostReport.EffectiveLocation} | {found.EffectiveLocation} | {(item.IsLocationMatch ? "Yes" : "No")} | {locPoints}");

                sb.AppendLine(
                    $"   Date      | {lostReport.Date:MMM dd} | {found.Date:MMM dd} | {(item.IsDateMatch ? "Yes" : "No")} | {datePoints}");

                sb.AppendLine(
                    $"   Date check: found {daysAfter} day(s) after lost date. Window: {windowDays} day(s)");

                sb.AppendLine();
            }
        }

        // STEP 3: SCORE
        private static void AppendScores(
            StringBuilder sb,
            List<MatchResult> allEvaluatedItems)
        {
            sb.AppendLine(
                "Step 3: Score = sum of the weights of the matching attributes");

            sb.AppendLine(
                "   Formula: Score = CategoryWeight + ColorWeight + LocationWeight + DateWeight (for matched attributes)");

            foreach (var item in allEvaluatedItems)
            {
                var pointsList = new List<string>();

                if (item.IsCategoryMatch)
                    pointsList.Add(CategoryWeight.ToString());

                if (item.IsColorMatch)
                    pointsList.Add(ColorWeight.ToString());

                if (item.IsLocationMatch)
                    pointsList.Add(LocationWeight.ToString());

                if (item.IsDateMatch)
                    pointsList.Add(DateWeight.ToString());

                string sumExpression =
                    pointsList.Count > 0
                    ? string.Join(" + ", pointsList)
                    : "0";

                sb.AppendLine(
                    $"   {item.FoundItem.Id}: Score = {sumExpression} = {item.Score}");
            }

            sb.AppendLine();
        }

        // STEP 4: COMBINATION CHECK
        private static void AppendCombinationCheck(
            StringBuilder sb,
            List<MatchResult> allEvaluatedItems)
        {
            long combThreshold =
                CountingCombinations.Combination(
                    TotalAttributes,
                    MinQualifyingMatches);

            long combAll =
                CountingCombinations.Combination(
                    TotalAttributes,
                    TotalAttributes);

            long qualifyingPatterns =
                combThreshold + combAll;

            long patternSpace =
                (long)Math.Pow(2, TotalAttributes);

            sb.AppendLine(
                $"Step 4: Combination Check: C({TotalAttributes},{MinQualifyingMatches}) + C({TotalAttributes},{TotalAttributes}) = {qualifyingPatterns}");

            sb.AppendLine(
                "   Formula: Qualifying patterns = C(n, r) + C(n, n) out of 2^n");

            foreach (var item in allEvaluatedItems)
            {
                int matchCount =
                    item.MatchingAttributesCount;

                var matched = new List<string>();
                var differed = new List<string>();

                if (item.IsCategoryMatch)
                    matched.Add("Category");
                else
                    differed.Add("Category");

                if (item.IsColorMatch)
                    matched.Add("Color");
                else
                    differed.Add("Color");

                if (item.IsLocationMatch)
                    matched.Add("Location");
                else
                    differed.Add("Location");

                if (item.IsDateMatch)
                    matched.Add("Date");
                else
                    differed.Add("Date");

                string matchedText =
                    matched.Count > 0
                    ? string.Join(", ", matched)
                    : "None";

                string differedText =
                    differed.Count > 0
                    ? string.Join(", ", differed)
                    : "None";

                sb.AppendLine(
                    $"   [{item.FoundItem.Id}] Attributes matched: {matchCount} of {TotalAttributes}");

                sb.AppendLine(
                    $"   [{item.FoundItem.Id}] Qualifying patterns: C({TotalAttributes},{MinQualifyingMatches}) + C({TotalAttributes},{TotalAttributes}) = {combThreshold} + {combAll} = {qualifyingPatterns} out of {patternSpace}");

                sb.AppendLine(
                    $"   [{item.FoundItem.Id}] Pattern matched: {matchedText}");

                sb.AppendLine(
                    $"   [{item.FoundItem.Id}] Differed: {differedText}");

                if (item.IsQualifying)
                {
                    sb.AppendLine(
                        $"   [{item.FoundItem.Id}] Result: Possible Match");
                }
                else
                {
                    sb.AppendLine(
                        $"   [{item.FoundItem.Id}] Result: Rejected (needs at least {MinQualifyingMatches})");
                }
            }

            sb.AppendLine();
        }

        // STEP 5: PERMUTATION AND RANKING
        private static void AppendRanking(
            StringBuilder sb,
            int n,
            List<MatchResult> rankedItems)
        {
            int r = rankedItems.Count;

            sb.AppendLine(
                "Step 5: Ranking: P(n, r) = n! / (n - r)!");

            sb.AppendLine(
                "   Formula: P(n, r) = n! / (n - r)!");

            sb.AppendLine(
                $"   Qualifying items: n = {n}");

            sb.AppendLine(
                $"   Ranked results: r = {r}");

            if (n == 0)
            {
                sb.AppendLine(
                    "   No qualifying items for this lost report.");

                sb.AppendLine();
                return;
            }

            long possibleLists =
                RankingService.Permutation(n, r);

            long numerator =
                CountingCombinations.Factorial(n);

            long denominator =
                CountingCombinations.Factorial(n - r);

            sb.AppendLine(
                $"   P({n},{r}) = {n}! / ({n} - {r})!");

            sb.AppendLine(
                $"   P({n},{r}) = {numerator} / {denominator}");

            sb.AppendLine(
                $"   Possible ranked lists: P({n},{r}) = {possibleLists}");

            sb.AppendLine(
                "   Sorted by score (highest first).");

            sb.AppendLine(
                "   Ties broken by closest date.");

            for (int i = 0; i < rankedItems.Count; i++)
            {
                var item = rankedItems[i];

                int rankNumber = i + 1;

                int absDays =
                    Math.Abs(item.DaysDifference);

                sb.AppendLine(
                    $"   Rank {rankNumber}: {item.FoundItem.Id} | Score: {item.Score} | Abs days diff: {absDays}");
            }

            sb.AppendLine();
        }

        // STEP 6: RECURSIVE BACKTRACKING
        private static void AppendPairings(
            StringBuilder sb,
            List<ItemReport> lostReports,
            List<ItemReport> foundItems,
            OptimalPairingResult pairingResult)
        {
            int n = lostReports.Count;

            long expectedFactorial =
                CountingCombinations.Factorial(n);

            sb.AppendLine(
                "Step 6: Pairings: P(n, n) = n!");

            sb.AppendLine(
                "   Formula: P(n, n) = n! / (n - n)! = n!");

            sb.AppendLine(
                $"   Lost reports: {lostReports.Count}");

            sb.AppendLine(
                $"   Found items: {foundItems.Count}");

            sb.AppendLine(
                $"   Maximum allowed: {InputValidator.MaxBatchCap}");

            sb.AppendLine(
                $"   Expected n!: {n}! = {expectedFactorial}");

            sb.AppendLine(
                $"   Pairings checked: {pairingResult.PairingsChecked}");

            if (pairingResult.PairingsChecked ==
                expectedFactorial)
            {
                sb.AppendLine(
                    "   All pairings were checked.");
            }

            sb.AppendLine();
            sb.AppendLine("   Score Table:");

            sb.Append("   Lost / Found");

            foreach (var found in foundItems)
            {
                sb.Append($" | {found.Id}");
            }

            sb.AppendLine();

            for (int i = 0; i < lostReports.Count; i++)
            {
                sb.Append($"   {lostReports[i].Id}");

                for (int j = 0; j < foundItems.Count; j++)
                {
                    int score =
                        pairingResult.ScoreTable.TryGetValue(
                            (i, j), out var value)
                        ? value
                        : 0;

                    sb.Append($" | {score}");
                }

                sb.AppendLine();
            }

            sb.AppendLine();
            sb.AppendLine("   Best Pairing:");

            for (int i = 0; i < n; i++)
            {
                string lostId = lostReports[i].Id;

                if (!pairingResult.BestPairs.TryGetValue(
                    lostId, out var foundId))
                {
                    sb.AppendLine(
                        $"   {lostId} -> No qualifying match (Score: 0)");

                    continue;
                }

                int foundIndex = foundItems.FindIndex(
                    f => f.Id == foundId);

                int pairScore = 0;

                if (foundIndex >= 0)
                {
                    pairingResult.ScoreTable.TryGetValue(
                        (i, foundIndex),
                        out pairScore);
                }

                if (pairScore > 0)
                {
                    sb.AppendLine(
                        $"   {lostId} -> {foundId} (Score: {pairScore})");
                }
                else
                {
                    sb.AppendLine(
                        $"   {lostId} -> No qualifying match (Score: 0)");
                }
            }

            sb.AppendLine(
                $"   Qualifying pairs: {pairingResult.QualifyingPairsCount}");

            sb.AppendLine(
                $"   Best total score: {pairingResult.MaxTotalScore}");

            sb.AppendLine();
        }

        // STEP 7: REJECTED ITEMS
        private static void AppendRejectedItems(
            StringBuilder sb,
            List<MatchResult> allEvaluatedItems)
        {
            var rejectedItems = allEvaluatedItems
                .Where(m => !m.IsQualifying)
                .ToList();

            sb.AppendLine("Step 7: Rejected Items");

            if (rejectedItems.Count == 0)
            {
                sb.AppendLine("   None");
                return;
            }

            foreach (var item in rejectedItems)
            {
                sb.AppendLine(
                    $"   {item.FoundItem.Id} rejected: only {item.MatchingAttributesCount} of {TotalAttributes} attributes matched (needs at least {MinQualifyingMatches})");
            }
        }
    }
}
