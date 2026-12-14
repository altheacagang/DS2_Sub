
using System;
using System.Diagnostics;
using Smart_Lost_and_Found_Matching_System.Services;
using Smart_Lost_and_Found_Matching_System.Models;

namespace Smart_Lost_and_Found_Matching_System
{
    public class M2Test
    {
        public static void Run()
        {
            CountingCombinations counting = new CountingCombinations();
            AttributeMatching matching = new AttributeMatching();

            LostReport lost = new LostReport
            {
                Category = "Water Bottles",
                Color = "Blue",
                Location = "Library",
                Date = "2026-12-01",
                WindowDays = 3
            };

            FoundItem found = new FoundItem
            {
                Category = "Water Bottles",
                Color = "Blue",
                Location = "Library",
                Date = "2026-12-05"
            };

            var matched = matching.MatchedAttributes(lost, found);
            var different = matching.GetDifferingAttributes(lost, found);

            Debug.WriteLine("=== NEW M2 TEST ===");

            Debug.WriteLine("Matched Attributes: " + string.Join(", ", matched));
            Debug.WriteLine("Number of Matches: " + matched.Count);
            Debug.WriteLine("Score: " + matching.Score(matched));
            Debug.WriteLine("Qualified: " + matching.IsQualifiedMatch(matched));
            Debug.WriteLine("Differing Attributes: " + string.Join(", ", different));

            Debug.WriteLine("--- COUNTING TEST ---");

            Debug.WriteLine("Total Profiles: " + counting.CountPossibleProfiles());
            Debug.WriteLine("Fixed Profiles: " + counting.CountFixedCategoryAndColorProfiles());
            Debug.WriteLine("Search Space: " + counting.CalculateSearchSpacePercentage().ToString("F2") + "%");

            Debug.WriteLine("--- COMBINATION TEST ---");

            for (int r = 0; r <= 4; r++)
            {
                Debug.WriteLine(
                    "C(4," + r + ") = " + counting.Combination(4, r));
            }

            Debug.WriteLine("Factorial(5): " + counting.Factorial(5));
            Debug.WriteLine("Qualifying Patterns: " + counting.CountMatchingPatterns());

            Debug.WriteLine("=== END TEST ===");
        }
    }
}
