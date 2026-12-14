using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Smart_Lost_and_Found_Matching_System.Models
{
    public enum DateWindowOption
    {
        SameDay = 0,
        Within3Days = 3,
        Within7Days = 7
    }

    public class ItemReport
    {
        public const string OtherOption = "Other";

        public string Id { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;
        public string? OtherCategory { get; set; }

        public string Color { get; set; } = string.Empty;
        public string? OtherColor { get; set; }

        public string Location { get; set; } = string.Empty;
        public string? OtherLocation { get; set; }

        public DateTime Date { get; set; } = DateTime.Today;
        public DateWindowOption Window { get; set; } = DateWindowOption.Within3Days;

        public string EffectiveCategory =>
            string.Equals(Category, OtherOption, StringComparison.OrdinalIgnoreCase)
                ? (OtherCategory?.Trim() ?? string.Empty)
                : Category;

        public string EffectiveColor =>
            string.Equals(Color, OtherOption, StringComparison.OrdinalIgnoreCase)
                ? (OtherColor?.Trim() ?? string.Empty)
                : Color;

        public string EffectiveLocation =>
            string.Equals(Location, OtherOption, StringComparison.OrdinalIgnoreCase)
                ? (OtherLocation?.Trim() ?? string.Empty)
                : Location;
    }

    public class MatchResult
    {
        public ItemReport FoundItem { get; set; } = new();
        public bool IsCategoryMatch { get; set; }
        public bool IsColorMatch { get; set; }
        public bool IsLocationMatch { get; set; }
        public bool IsDateMatch { get; set; }
        public int DaysDifference { get; set; }
        public string PatternDescription { get; set; } = string.Empty;

        public int MatchingAttributesCount =>
            (IsCategoryMatch ? 1 : 0) +
            (IsColorMatch ? 1 : 0) +
            (IsLocationMatch ? 1 : 0) +
            (IsDateMatch ? 1 : 0);

        public int Score =>
            (IsCategoryMatch ? 40 : 0) +
            (IsColorMatch ? 25 : 0) +
            (IsLocationMatch ? 20 : 0) +
            (IsDateMatch ? 15 : 0);

        public bool IsQualifying => MatchingAttributesCount >= 3;
    }

    public class OptimalPairingResult
    {
        public Dictionary<string, string> BestPairs { get; set; } = new();
        public Dictionary<(int LostIndex, int FoundIndex), int> ScoreTable { get; set; } = new();
        public int MaxTotalScore { get; set; }
        public int PairingsChecked { get; set; }
        public int QualifyingPairsCount { get; set; }
    }

    public class MatchingViewModel
    {
        public bool IsMultiReportMode { get; set; }

        public ItemReport LostReport { get; set; } = new() { Id = "L1", Date = DateTime.Today };

        public List<ItemReport> LostReports { get; set; } = new()
        {
            new ItemReport { Id = "L1", Date = DateTime.Today, Window = DateWindowOption.Within3Days },
            new ItemReport { Id = "L2", Date = DateTime.Today, Window = DateWindowOption.Within3Days },
            new ItemReport { Id = "L3", Date = DateTime.Today, Window = DateWindowOption.Within3Days }
        };

        public List<ItemReport> FoundItems { get; set; } = new()
        {
            new ItemReport { Id = "F1", Date = DateTime.Today }
        };

        [Range(1, 8)]
        public int TopR { get; set; } = 3;

        public List<string> AvailableCategories { get; set; } = new();
        public List<string> AvailableColors { get; set; } = new();
        public List<string> AvailableLocations { get; set; } = new();
        public List<DateWindowOption> AvailableWindows { get; set; } = new();

        public string? ErrorMessage { get; set; }
        public List<MatchResult> RankedResults { get; set; } = new();
        public OptimalPairingResult? PairingResult { get; set; }
        public string ExplanationText { get; set; } = string.Empty;
        public bool HasExecuted { get; set; }
    }
}