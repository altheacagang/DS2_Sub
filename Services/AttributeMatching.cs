
using System.Collections.Generic;
using Smart_Lost_and_Found_Matching_System.Models;

namespace Smart_Lost_and_Found_Matching_System.Services
{
    public class AttributeMatching
    {
        private const int CategoryWeight = 40;
        private const int ColorWeight = 25;
        private const int LocationWeight = 20;
        private const int DateWeight = 15;
        private const int MatchThreshold = 3;

        public List<string> MatchedAttributes(
            LostReport lost,
            FoundItem found)
        {
            List<string> matched = new List<string>();

            if (string.Equals(lost.Category.Trim(), found.Category.Trim(), StringComparison.OrdinalIgnoreCase))

                if (string.Equals(lost.Color.Trim(), found.Color.Trim(), StringComparison.OrdinalIgnoreCase))

                    if (string.Equals(lost.Location.Trim(), found.Location.Trim(), StringComparison.OrdinalIgnoreCase))

                        if (DateTime.TryParse(lost.Date, out DateTime lostDate) &&
                DateTime.TryParse(found.Date, out DateTime foundDate))
            {
                int days = (foundDate.Date - lostDate.Date).Days;

                if (days >= 0 && days <= lost.WindowDays)
                    matched.Add("Date");
            }

            return matched;
        }

        public List<string> GetDifferingAttributes(
            LostReport lost,
            FoundItem found)
        {
            List<string> different = new List<string>();

            List<string> matched = MatchedAttributes(lost, found);

            string[] attributes =
            {
                "Category",
                "Color",
                "Location",
                "Date"
            };

            foreach (string attribute in attributes)
            {
                if (!matched.Contains(attribute))
                    different.Add(attribute);
            }

            return different;
        }

        public int Score(List<string> matched)
        {
            int score = 0;

            if (matched.Contains("Category"))
                score += CategoryWeight;

            if (matched.Contains("Color"))
                score += ColorWeight;

            if (matched.Contains("Location"))
                score += LocationWeight;

            if (matched.Contains("Date"))
                score += DateWeight;

            return score;
        }

        public bool IsQualifiedMatch(List<string> matched)
        {
            return matched.Count >= MatchThreshold;
        }

        public MatchEvaluation EvaluateMatch(
            LostReport lost,
            FoundItem found)
        {
            List<string> matched = MatchedAttributes(lost, found);

            List<string> different = GetDifferingAttributes(lost, found);

            int score = Score(matched);

            bool qualified = IsQualifiedMatch(matched);

            return new MatchEvaluation
            {
                MatchedAttributes = matched,
                DifferingAttributes = different,
                MatchCount = matched.Count,
                Score = score,
                IsQualified = qualified,
                Result = qualified ? "Possible Match" : "Rejected"
            };
        }
    }

    public class MatchEvaluation
    {
        public List<string> MatchedAttributes { get; set; }
            = new List<string>();

        public List<string> DifferingAttributes { get; set; }
            = new List<string>();

        public int MatchCount { get; set; }

        public int Score { get; set; }

        public bool IsQualified { get; set; }

        public string Result { get; set; } = "Rejected";
    }
}
