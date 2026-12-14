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

            // Step 1: Counting Principle (excludes "Other" custom trigger from fixed option count)
            int categoryCount = availableCategories.Count(c => !string.Equals(c, ItemReport.OtherOption, StringComparison.OrdinalIgnoreCase));
            int colorCount = availableColors.Count(c => !string.Equals(c, ItemReport.OtherOption, StringComparison.OrdinalIgnoreCase));
            int locationCount = availableLocations.Count(l => !string.Equals(l, ItemReport.OtherOption, StringComparison.OrdinalIgnoreCase));
            int dateWindowCount = availableWindows.Count;
            int fixedOne = 1;
            int hundred = 100;

            long totalProfiles = (long)categoryCount * colorCount * locationCount * dateWindowCount;
            long narrowed = (long)fixedOne * fixedOne * locationCount * dateWindowCount;
            double narrowedPercent = totalProfiles > 0 ? ((double)narrowed / totalProfiles) * hundred : 0.0;

            sb.AppendLine("Step 1: Counting Principle: Total = n1 x n2 x ... x nk");
            sb.AppendLine("   Formula: Total profiles = categoryCount x colorCount x locationCount x dateWindowCount");
            sb.AppendLine($"   Total profiles = {categoryCount} x {colorCount} x {locationCount} x {dateWindowCount} = {totalProfiles}");
            sb.AppendLine("   Formula: Category and color fixed = 1 x 1 x locationCount x dateWindowCount");
            sb.AppendLine($"   Category and color fixed: {fixedOne} x {fixedOne} x {locationCount} x {dateWindowCount} = {narrowed}");
            sb.AppendLine($"   Search space narrowed to {narrowedPercent:0.#}%");
            sb.AppendLine();

            // Step 2: Attribute Comparison Table (one table per found item)
            int windowDays = (int)lostReport.Window;
            sb.AppendLine("Step 2: Attribute Comparison Table");

            foreach (var item in allEvaluatedItems)
            {
                var found = item.FoundItem;
                int daysAfter = (found.Date.Date - lostReport.Date.Date).Days;
                int catPoints = item.IsCategoryMatch ? CategoryWeight : 0;
                int colPoints = item.IsColorMatch ? ColorWeight : 0;
                int locPoints = item.IsLocationMatch ? LocationWeight : 0;
                int datePoints = item.IsDateMatch ? DateWeight : 0;

                sb.AppendLine($"   Found Item: {found.Id}");
                sb.AppendLine("   Attribute | Lost | Found | Match? | Points");
                sb.AppendLine($"   Category  | {lostReport.EffectiveCategory} | {found.EffectiveCategory} | {(item.IsCategoryMatch ? "Yes" : "No")} | {catPoints}");
                sb.AppendLine($"   Color     | {lostReport.EffectiveColor} | {found.EffectiveColor} | {(item.IsColorMatch ? "Yes" : "No")} | {colPoints}");
                sb.AppendLine($"   Location  | {lostReport.EffectiveLocation} | {found.EffectiveLocation} | {(item.IsLocationMatch ? "Yes" : "No")} | {locPoints}");
                sb.AppendLine($"   Date      | {lostReport.Date:MMM dd} | {found.Date:MMM dd} | {(item.IsDateMatch ? "Yes" : "No")} | {datePoints}");
                sb.AppendLine($"   Date check: found {daysAfter} day(s) after lost date. Window: {windowDays} day(s)");
                sb.AppendLine();
            }

            // Step 3: Score = sum of the weights of the matching attributes
            sb.AppendLine("Step 3: Score = sum of the weights of the matching attributes");
            sb.AppendLine("   Formula: Score = CategoryWeight + ColorWeight + LocationWeight + DateWeight (for matched attributes)");
            foreach (var item in allEvaluatedItems)
            {
                var pointsList = new List<string>();
                if (item.IsCategoryMatch) pointsList.Add(CategoryWeight.ToString());
                if (item.IsColorMatch) pointsList.Add(ColorWeight.ToString());
                if (item.IsLocationMatch) pointsList.Add(LocationWeight.ToString());
                if (item.IsDateMatch) pointsList.Add(DateWeight.ToString());

                string sumExpression = pointsList.Count > 0 ? string.Join(" + ", pointsList) : "0";
                sb.AppendLine($"   {item.FoundItem.Id}: Score = {sumExpression} = {item.Score}");
            }
            sb.AppendLine();

            // Step 4: Combination Check
            long combThreshold = Combinations(TotalAttributes, MinQualifyingMatches);
            long combAll = Combinations(TotalAttributes, TotalAttributes);
            long qualifyingPatterns = combThreshold + combAll;
            long patternSpace = (long)Math.Pow(2, TotalAttributes);

            sb.AppendLine($"Step 4: Combination Check: C({TotalAttributes},{MinQualifyingMatches}) + C({TotalAttributes},{TotalAttributes}) = {qualifyingPatterns}");
            sb.AppendLine($"   Formula: Qualifying patterns = C(n, r) + C(n, n) out of 2^n");
            foreach (var item in allEvaluatedItems)
            {
                int matchCount = item.MatchingAttributesCount;
                var matched = new List<string>();
                var differed = new List<string>();

                if (item.IsCategoryMatch) matched.Add("Category"); else differed.Add("Category");
                if (item.IsColorMatch) matched.Add("Color"); else differed.Add("Color");
                if (item.IsLocationMatch) matched.Add("Location"); else differed.Add("Location");
                if (item.IsDateMatch) matched.Add("Date"); else differed.Add("Date");

                string matchedText = matched.Count > 0 ? string.Join(", ", matched) : "None";
                string differedText = differed.Count > 0 ? string.Join(", ", differed) : "None";

                sb.AppendLine($"   [{item.FoundItem.Id}] Attributes matched: {matchCount} of {TotalAttributes}");
                sb.AppendLine($"   [{item.FoundItem.Id}] Qualifying patterns: C({TotalAttributes},{MinQualifyingMatches}) + C({TotalAttributes},{TotalAttributes}) = {combThreshold} + {combAll} = {qualifyingPatterns} out of {patternSpace}");
                sb.AppendLine($"   [{item.FoundItem.Id}] Pattern matched: {matchedText}");

                if (matchCount >= MinQualifyingMatches)
                {
                    sb.AppendLine($"   [{item.FoundItem.Id}] Differed: {differedText}");
                    sb.AppendLine($"   [{item.FoundItem.Id}] Result: Possible Match");
                }
                else
                {
                    sb.AppendLine($"   [{item.FoundItem.Id}] Result: Rejected (needs at least {MinQualifyingMatches})");
                }
            }
            sb.AppendLine();

            // Rule 4: Zero qualifying items stops at Step 4
            var qualifyingItems = allEvaluatedItems.Where(m => m.IsQualifying).ToList();
            if (qualifyingItems.Count == 0)
            {
                sb.AppendLine("No possible matches found.");
                return sb.ToString();
            }

            // Step 5: Ranking: P(n, r) = n! / (n - r)
            int n = qualifyingItems.Count;
            int r = Math.Min(requestedTopR, n);
            long possibleLists = Permutations(n, r);

            sb.AppendLine("Step 5: Ranking: P(n, r) = n! / (n - r)");
            sb.AppendLine("   Formula: P(n, r) = n! / (n - r)!");
            sb.AppendLine($"   Qualifying items: n = {n}");
            sb.AppendLine($"   Possible ranked lists: P({n},{r}) = {possibleLists}");
            sb.AppendLine("   Sorted by score (highest first).");
            sb.AppendLine("   Ties broken by closest date.");

            for (int i = 0; i < rankedTopItems.Count; i++)
            {
                var item = rankedTopItems[i];
                int rankNumber = i + 1;
                int absDays = Math.Abs(item.DaysDifference);
                sb.AppendLine($"   Rank {rankNumber}: {item.FoundItem.Id} | Score: {item.Score} | Abs days diff: {absDays}");
            }
            sb.AppendLine();

            // Step 7: Rejected Items (Step 6 skipped for single lost report)
            var rejectedItems = allEvaluatedItems.Where(m => !m.IsQualifying).ToList();
            sb.AppendLine("Step 7: Rejected Items");
            if (rejectedItems.Count == 0)
            {
                sb.AppendLine("   None");
            }
            else
            {
                foreach (var item in rejectedItems)
                {
                    sb.AppendLine($"   {item.FoundItem.Id} rejected: only {item.MatchingAttributesCount} of {TotalAttributes} attributes matched (needs at least {MinQualifyingMatches})");
                }
            }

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

            int categoryCount = availableCategories.Count(c => !string.Equals(c, ItemReport.OtherOption, StringComparison.OrdinalIgnoreCase));
            int colorCount = availableColors.Count(c => !string.Equals(c, ItemReport.OtherOption, StringComparison.OrdinalIgnoreCase));
            int locationCount = availableLocations.Count(l => !string.Equals(l, ItemReport.OtherOption, StringComparison.OrdinalIgnoreCase));
            int dateWindowCount = availableWindows.Count;
            int fixedOne = 1;
            int hundred = 100;

            long totalProfiles = (long)categoryCount * colorCount * locationCount * dateWindowCount;
            long narrowed = (long)fixedOne * fixedOne * locationCount * dateWindowCount;
            double narrowedPercent = totalProfiles > 0 ? ((double)narrowed / totalProfiles) * hundred : 0.0;

            sb.AppendLine("Step 1: Counting Principle: Total = n1 x n2 x ... x nk");
            sb.AppendLine("   Formula: Total profiles = categoryCount x colorCount x locationCount x dateWindowCount");
            sb.AppendLine($"   Total profiles = {categoryCount} x {colorCount} x {locationCount} x {dateWindowCount} = {totalProfiles}");
            sb.AppendLine("   Formula: Category and color fixed = 1 x 1 x locationCount x dateWindowCount");
            sb.AppendLine($"   Category and color fixed: {fixedOne} x {fixedOne} x {locationCount} x {dateWindowCount} = {narrowed}");
            sb.AppendLine($"   Search space narrowed to {narrowedPercent:0.#}%");
            sb.AppendLine();

            int windowDays = (int)primaryLost.Window;
            sb.AppendLine("Step 2: Attribute Comparison Table");

            foreach (var item in allEvaluatedItems)
            {
                var found = item.FoundItem;
                int daysAfter = (found.Date.Date - primaryLost.Date.Date).Days;
                int catPoints = item.IsCategoryMatch ? CategoryWeight : 0;
                int colPoints = item.IsColorMatch ? ColorWeight : 0;
                int locPoints = item.IsLocationMatch ? LocationWeight : 0;
                int datePoints = item.IsDateMatch ? DateWeight : 0;

                sb.AppendLine($"   Found Item: {found.Id} (compared with {primaryLost.Id})");
                sb.AppendLine("   Attribute | Lost | Found | Match? | Points");
                sb.AppendLine($"   Category  | {primaryLost.EffectiveCategory} | {found.EffectiveCategory} | {(item.IsCategoryMatch ? "Yes" : "No")} | {catPoints}");
                sb.AppendLine($"   Color     | {primaryLost.EffectiveColor} | {found.EffectiveColor} | {(item.IsColorMatch ? "Yes" : "No")} | {colPoints}");
                sb.AppendLine($"   Location  | {primaryLost.EffectiveLocation} | {found.EffectiveLocation} | {(item.IsLocationMatch ? "Yes" : "No")} | {locPoints}");
                sb.AppendLine($"   Date      | {primaryLost.Date:MMM dd} | {found.Date:MMM dd} | {(item.IsDateMatch ? "Yes" : "No")} | {datePoints}");
                sb.AppendLine($"   Date check: found {daysAfter} day(s) after lost date. Window: {windowDays} day(s)");
                sb.AppendLine();
            }

            sb.AppendLine("Step 3: Score = sum of the weights of the matching attributes");
            sb.AppendLine("   Formula: Score = CategoryWeight + ColorWeight + LocationWeight + DateWeight (for matched attributes)");
            foreach (var item in allEvaluatedItems)
            {
                var pointsList = new List<string>();
                if (item.IsCategoryMatch) pointsList.Add(CategoryWeight.ToString());
                if (item.IsColorMatch) pointsList.Add(ColorWeight.ToString());
                if (item.IsLocationMatch) pointsList.Add(LocationWeight.ToString());
                if (item.IsDateMatch) pointsList.Add(DateWeight.ToString());

                string sumExpression = pointsList.Count > 0 ? string.Join(" + ", pointsList) : "0";
                sb.AppendLine($"   {item.FoundItem.Id}: Score = {sumExpression} = {item.Score}");
            }
            sb.AppendLine();

            long combThreshold = Combinations(TotalAttributes, MinQualifyingMatches);
            long combAll = Combinations(TotalAttributes, TotalAttributes);
            long qualifyingPatterns = combThreshold + combAll;
            long patternSpace = (long)Math.Pow(2, TotalAttributes);

            sb.AppendLine($"Step 4: Combination Check: C({TotalAttributes},{MinQualifyingMatches}) + C({TotalAttributes},{TotalAttributes}) = {qualifyingPatterns}");
            sb.AppendLine($"   Formula: Qualifying patterns = C(n, r) + C(n, n) out of 2^n");
            foreach (var item in allEvaluatedItems)
            {
                int matchCount = item.MatchingAttributesCount;
                var matched = new List<string>();
                var differed = new List<string>();

                if (item.IsCategoryMatch) matched.Add("Category"); else differed.Add("Category");
                if (item.IsColorMatch) matched.Add("Color"); else differed.Add("Color");
                if (item.IsLocationMatch) matched.Add("Location"); else differed.Add("Location");
                if (item.IsDateMatch) matched.Add("Date"); else differed.Add("Date");

                string matchedText = matched.Count > 0 ? string.Join(", ", matched) : "None";
                string differedText = differed.Count > 0 ? string.Join(", ", differed) : "None";

                sb.AppendLine($"   [{item.FoundItem.Id}] Attributes matched: {matchCount} of {TotalAttributes}");
                sb.AppendLine($"   [{item.FoundItem.Id}] Qualifying patterns: C({TotalAttributes},{MinQualifyingMatches}) + C({TotalAttributes},{TotalAttributes}) = {combThreshold} + {combAll} = {qualifyingPatterns} out of {patternSpace}");
                sb.AppendLine($"   [{item.FoundItem.Id}] Pattern matched: {matchedText}");

                if (matchCount >= MinQualifyingMatches)
                {
                    sb.AppendLine($"   [{item.FoundItem.Id}] Differed: {differedText}");
                    sb.AppendLine($"   [{item.FoundItem.Id}] Result: Possible Match");
                }
                else
                {
                    sb.AppendLine($"   [{item.FoundItem.Id}] Result: Rejected (needs at least {MinQualifyingMatches})");
                }
            }
            sb.AppendLine();

            if (pairingResult.QualifyingPairsCount == 0 && pairingResult.MaxTotalScore == 0)
            {
                sb.AppendLine("No possible matches found.");
                return sb.ToString();
            }

            int nQual = allEvaluatedItems.Count(m => m.IsQualifying);
            int rRank = Math.Min(lostReports.Count, nQual);
            long possibleLists = Permutations(nQual, rRank);

            sb.AppendLine("Step 5: Ranking: P(n, r) = n! / (n - r)");
            sb.AppendLine("   Formula: P(n, r) = n! / (n - r)!");
            sb.AppendLine($"   Qualifying items: n = {nQual}");
            sb.AppendLine($"   Possible ranked lists: P({nQual},{rRank}) = {possibleLists}");
            sb.AppendLine("   Sorted by score (highest first).");
            sb.AppendLine("   Ties broken by closest date.");

            var sortedQual = allEvaluatedItems
                .Where(m => m.IsQualifying)
                .OrderByDescending(m => m.Score)
                .ThenBy(m => Math.Abs(m.DaysDifference))
                .ToList();

            for (int i = 0; i < sortedQual.Count; i++)
            {
                int rankNumber = i + 1;
                int absDays = Math.Abs(sortedQual[i].DaysDifference);
                sb.AppendLine($"   Rank {rankNumber}: {sortedQual[i].FoundItem.Id} | Score: {sortedQual[i].Score} | Abs days diff: {absDays}");
            }
            sb.AppendLine();

            int nPair = lostReports.Count;
            long expectedFactorial = Factorial(nPair);

            sb.AppendLine("Step 6: Pairings: P(n, n) = n!");
            sb.AppendLine("   Formula: P(n, n) = n!");
            sb.AppendLine($"   Pairings checked: {pairingResult.PairingsChecked}");
            sb.AppendLine($"   Expected n!: {nPair}! = {expectedFactorial}");
            if (pairingResult.PairingsChecked == expectedFactorial)
            {
                sb.AppendLine("   All pairings were checked.");
            }

            for (int i = 0; i < nPair; i++)
            {
                string lostId = lostReports[i].Id;
                string foundId = pairingResult.BestPairs.TryGetValue(lostId, out var fId) ? fId : foundItems[i].Id;
                int foundIdx = foundItems.FindIndex(f => f.Id == foundId);
                int pairScore = (foundIdx >= 0 && pairingResult.ScoreTable.TryGetValue((i, foundIdx), out var sc)) ? sc : 0;
                sb.AppendLine($"   {lostId} -> {foundId} (Score: {pairScore})");
            }
            sb.AppendLine($"   Best total score: {pairingResult.MaxTotalScore}");
            sb.AppendLine();

            var rejectedItems = allEvaluatedItems.Where(m => !m.IsQualifying).ToList();
            sb.AppendLine("Step 7: Rejected Items");
            if (rejectedItems.Count == 0)
            {
                sb.AppendLine("   None");
            }
            else
            {
                foreach (var item in rejectedItems)
                {
                    sb.AppendLine($"   {item.FoundItem.Id} rejected: only {item.MatchingAttributesCount} of {TotalAttributes} attributes matched (needs at least {MinQualifyingMatches})");
                }
            }

            return sb.ToString();
        }

        private static long Factorial(int num)
        {
            if (num <= 1) return 1;
            long result = 1;
            for (int i = 2; i <= num; i++)
                result *= i;
            return result;
        }

        private static long Combinations(int n, int r)
        {
            if (r < 0 || r > n) return 0;
            return Factorial(n) / (Factorial(r) * Factorial(n - r));
        }

        private static long Permutations(int n, int r)
        {
            if (r < 0 || r > n) return 0;
            return Factorial(n) / (Factorial(n - r));
        }
    }
}