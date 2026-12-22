using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Smart_Lost_and_Found_Matching_System.Models;
using Smart_Lost_and_Found_Matching_System.Services;

namespace Smart_Lost_and_Found_Matching_System.Controllers
{
    public class HomeController : Controller
    {
        private static readonly List<string> Categories = new()
        {
            "Water Bottle", "Umbrella", "Books", "ID / Wallet",
            "Electronics", "Bag", "Clothing", "Keys", ItemReport.OtherOption
        };

        private static readonly List<string> Colors = new()
        {
            "Black", "Blue", "White", "Red", "Silver", "Green", "Yellow", ItemReport.OtherOption
        };

        private static readonly List<string> Locations = new()
        {
            "Library", "Gym", "Canteen/Lagoon", "Pool", "Main Building",
            "CEA", "Chapel", "Charlie Del Rosario", "North Wing", "South Wing", ItemReport.OtherOption
        };

        private static readonly List<DateWindowOption> Windows = new()
        {
            DateWindowOption.SameDay,
            DateWindowOption.Within3Days,
            DateWindowOption.Within7Days
        };

        [HttpGet]
        public IActionResult Index()
        {
            return View(CreateBaseViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(MatchingViewModel model, string? actionType)
        {
            PopulateDropdowns(model);
            model.LostReports ??= new List<ItemReport>();
            model.FoundItems ??= new List<ItemReport>();

            if (actionType == "addFound")
            {
                if (model.FoundItems.Count < InputValidator.MaxBatchCap)
                {
                    model.FoundItems.Add(new ItemReport
                    {
                        Id = $"F{model.FoundItems.Count + 1}",
                        Date = DateTime.Today
                    });
                }
                else
                {
                    model.ErrorMessage = $"Maximum of {InputValidator.MaxBatchCap} items allowed per run.";
                }
                return View(model);
            }

            if (actionType == "addLost")
            {
                if (model.LostReports.Count < InputValidator.MaxBatchCap)
                {
                    model.LostReports.Add(new ItemReport
                    {
                        Id = $"L{model.LostReports.Count + 1}",
                        Date = DateTime.Today,
                        Window = DateWindowOption.Within3Days
                    });
                }
                else
                {
                    model.ErrorMessage = $"Maximum of {InputValidator.MaxBatchCap} items allowed per run.";
                }
                return View(model);
            }

            if (actionType == "clear")
            {
                return View(CreateBaseViewModel());
            }

            if (model.IsMultiReportMode && model.LostReports.Count > 1)
            {
                for (int i = 0; i < model.LostReports.Count; i++)
                {
                    if (string.IsNullOrWhiteSpace(model.LostReports[i].Id))
                        model.LostReports[i].Id = $"L{i + 1}";
                }
                for (int j = 0; j < model.FoundItems.Count; j++)
                {
                    if (string.IsNullOrWhiteSpace(model.FoundItems[j].Id))
                        model.FoundItems[j].Id = $"F{j + 1}";
                }

                var multiValidation = InputValidator.ValidateMultiReportMode(model.LostReports, model.FoundItems);
                if (!multiValidation.IsValid)
                {
                    model.ErrorMessage = multiValidation.ErrorMessage;
                    return View(model);
                }

                var evaluatedAll = EvaluateAllItems(model.LostReports.First(), model.FoundItems);
                var pairingResult = BacktrackingService.FindBestPairing(
                    model.LostReports,
                    model.FoundItems,
                    (lost, found) => EvaluateAllItems(
                        lost,
                        new List<ItemReport> { found }).First());

                model.PairingResult = pairingResult;
                
                model.RankedResults = RankingService.RankMatches(
                    evaluatedAll,
                    model.LostReports.Count,
                    out long multiPossibleRankings);

                model.ExplanationText = ExplanationBuilder.BuildMultiReportExplanation(
                    model.AvailableCategories,
                    model.AvailableColors,
                    model.AvailableLocations,
                    model.AvailableWindows,
                    model.LostReports,
                    model.FoundItems,
                    evaluatedAll,
                    pairingResult);
                model.HasExecuted = true;

                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.LostReport.Id))
                model.LostReport.Id = "L1";

            for (int i = 0; i < model.FoundItems.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(model.FoundItems[i].Id))
                    model.FoundItems[i].Id = $"F{i + 1}";
            }

            var validation = InputValidator.ValidateSingleReportMode(model.LostReport, model.FoundItems, model.TopR);
            if (!validation.IsValid)
            {
                model.ErrorMessage = validation.ErrorMessage;
                return View(model);
            }

            var evaluated = EvaluateAllItems(model.LostReport, model.FoundItems);

            var ranked = RankingService.RankMatches(
                evaluated,
                model.TopR,
                out long possibleRankings);

            model.RankedResults = ranked
            .Concat(evaluated.Where(m => !m.IsQualifying))
            .ToList();
            model.ExplanationText = ExplanationBuilder.BuildSingleReportExplanation(
                model.AvailableCategories,
                model.AvailableColors,
                model.AvailableLocations,
                model.AvailableWindows,
                model.LostReport,
                evaluated,
                ranked,
                model.TopR);
            model.HasExecuted = true;

            return View(model);
        }

        private readonly AttributeMatching _matching = new();

        private MatchEvaluation Evaluate(ItemReport lost, ItemReport found)
        {
            return _matching.EvaluateMatch(
                new LostReport
                {
                    Category = lost.EffectiveCategory,
                    Color = lost.EffectiveColor,
                    Location = lost.EffectiveLocation,
                    Date = lost.Date.ToString("yyyy-MM-dd"),
                    WindowDays = (int)lost.Window
                },
                new FoundItem
                {
                    Category = found.EffectiveCategory,
                    Color = found.EffectiveColor,
                    Location = found.EffectiveLocation,
                    Date = found.Date.ToString("yyyy-MM-dd")
                });
        }

        private List<MatchResult> EvaluateAllItems(ItemReport lost, List<ItemReport> founds)
        {
            var results = new List<MatchResult>();
            foreach (var f in founds)
            {
                var e = Evaluate(lost, f);

                string diffText = e.DifferingAttributes.Count == 0
                    ? "none differed"
                    : $"{string.Join(", ", e.DifferingAttributes)} differed";

                results.Add(new MatchResult
                {
                    FoundItem = f,
                    IsCategoryMatch = e.MatchedAttributes.Contains("Category"),
                    IsColorMatch = e.MatchedAttributes.Contains("Color"),
                    IsLocationMatch = e.MatchedAttributes.Contains("Location"),
                    IsDateMatch = e.MatchedAttributes.Contains("Date"),
                    DaysDifference = (f.Date.Date - lost.Date.Date).Days,
                    PatternDescription = e.MatchCount > 0
                        ? $"matched on {string.Join(", ", e.MatchedAttributes)}; {diffText}"
                        : $"no attributes matched; {diffText}"
                });
            }
            return results;
        }

        private OptimalPairingResult SolvePairingsStub(List<ItemReport> losts, List<ItemReport> founds)
        {
            int n = losts.Count;
            var scoreTable = new Dictionary<(int LostIndex, int FoundIndex), int>();
            var qualTable = new Dictionary<(int LostIndex, int FoundIndex), bool>();

            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    int daysDiff = (founds[j].Date.Date - losts[i].Date.Date).Days;
                    bool dateOk = daysDiff >= 0 && daysDiff <= (int)losts[i].Window;
                    bool catOk = string.Equals(losts[i].EffectiveCategory, founds[j].EffectiveCategory, StringComparison.OrdinalIgnoreCase);
                    bool colOk = string.Equals(losts[i].EffectiveColor, founds[j].EffectiveColor, StringComparison.OrdinalIgnoreCase);
                    bool locOk = string.Equals(losts[i].EffectiveLocation, founds[j].EffectiveLocation, StringComparison.OrdinalIgnoreCase);

                    int matches = (catOk ? 1 : 0) + (colOk ? 1 : 0) + (locOk ? 1 : 0) + (dateOk ? 1 : 0);
                    bool qual = matches >= 3;
                    int score = qual
                        ? (catOk ? 40 : 0) + (colOk ? 25 : 0) + (locOk ? 20 : 0) + (dateOk ? 15 : 0)
                        : 0;

                    scoreTable[(i, j)] = score;
                    qualTable[(i, j)] = qual;
                }
            }

            int bestScore = -1;
            int bestQualCount = -1;
            int[] bestAssignment = new int[n];
            int[] currentAssignment = new int[n];
            bool[] usedFound = new bool[n];
            int checkedCount = 0;

            void Permute(int idx, int currentScore, int currentQualCount)
            {
                if (idx == n)
                {
                    checkedCount++;
                    if (currentScore > bestScore || (currentScore == bestScore && currentQualCount > bestQualCount))
                    {
                        bestScore = currentScore;
                        bestQualCount = currentQualCount;
                        Array.Copy(currentAssignment, bestAssignment, n);
                    }
                    return;
                }

                for (int j = 0; j < n; j++)
                {
                    if (!usedFound[j])
                    {
                        usedFound[j] = true;
                        currentAssignment[idx] = j;
                        Permute(
                            idx + 1,
                            currentScore + scoreTable[(idx, j)],
                            currentQualCount + (qualTable[(idx, j)] ? 1 : 0));
                        usedFound[j] = false;
                    }
                }
            }

            Permute(0, 0, 0);

            var bestPairs = new Dictionary<string, string>();
            for (int i = 0; i < n; i++)
            {
                bestPairs[losts[i].Id] = founds[bestAssignment[i]].Id;
            }

            return new OptimalPairingResult
            {
                BestPairs = bestPairs,
                ScoreTable = scoreTable,
                MaxTotalScore = Math.Max(0, bestScore),
                PairingsChecked = checkedCount,
                QualifyingPairsCount = Math.Max(0, bestQualCount)
            };
        }

        private MatchingViewModel CreateBaseViewModel()
        {
            var vm = new MatchingViewModel();
            PopulateDropdowns(vm);
            return vm;
        }

        private void PopulateDropdowns(MatchingViewModel vm)
        {
            vm.AvailableCategories = Categories;
            vm.AvailableColors = Colors;
            vm.AvailableLocations = Locations;
            vm.AvailableWindows = Windows;
        }

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}