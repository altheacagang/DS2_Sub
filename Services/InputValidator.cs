using System;
using System.Collections.Generic;
using Smart_Lost_and_Found_Matching_System.Models;

namespace Smart_Lost_and_Found_Matching_System.Services
{
    public static class InputValidator
    {
        public const int MaxBatchCap = 8;

        public static (bool IsValid, string ErrorMessage) ValidateSingleReportMode(
            ItemReport? lostReport, List<ItemReport>? foundItems, int topR)
        {
            if (lostReport == null)
                return (false, "Error: Lost report details are missing.");

            if (string.IsNullOrWhiteSpace(lostReport.EffectiveCategory) ||
                string.IsNullOrWhiteSpace(lostReport.EffectiveColor) ||
                string.IsNullOrWhiteSpace(lostReport.EffectiveLocation))
                return (false, "Validation Error: Empty fields detected. Please complete Category, Color, and Location (including any 'Other' custom text) for the Lost Report.");

            if (lostReport.Date.Date > DateTime.Today)
                return (false, "Validation Error: Lost date cannot be in the future.");

            if (foundItems == null || foundItems.Count == 0)
                return (false, "Error: Please add at least one Found Item.");

            if (foundItems.Count > MaxBatchCap)
                return (false, $"Error: Maximum of {MaxBatchCap} items allowed per run.");

            for (int i = 0; i < foundItems.Count; i++)
            {
                var item = foundItems[i];
                string itemLabel = string.IsNullOrWhiteSpace(item.Id) ? $"#{i + 1}" : item.Id;

                if (string.IsNullOrWhiteSpace(item.EffectiveCategory) ||
                    string.IsNullOrWhiteSpace(item.EffectiveColor) ||
                    string.IsNullOrWhiteSpace(item.EffectiveLocation))
                    return (false, $"Validation Error: Empty fields detected in Found Item {itemLabel} (please fill in any 'Other' custom text).");

                if (item.Date.Date > DateTime.Today)
                    return (false, $"Validation Error: Found date cannot be in the future for Found Item {itemLabel}.");

                if (item.Date.Date < lostReport.Date.Date)
                    return (false, $"Validation Error: Found date cannot be before lost date for Found Item {itemLabel}.");
            }

            if (topR < 1 || topR > foundItems.Count)
                return (false, $"Error: 'Top R' must be between 1 and {foundItems.Count}.");

            return (true, string.Empty);
        }

        public static (bool IsValid, string ErrorMessage) ValidateMultiReportMode(
            List<ItemReport>? lostReports, List<ItemReport>? foundItems)
        {
            if (lostReports == null || lostReports.Count == 0 || foundItems == null || foundItems.Count == 0)
                return (false, "Error: Empty fields detected. Both Lost Reports and Found Items lists must contain items.");

            if (lostReports.Count > MaxBatchCap || foundItems.Count > MaxBatchCap)
                return (false, $"Error: Maximum of {MaxBatchCap} items allowed per run.");

            if (lostReports.Count != foundItems.Count)
                return (false, $"Error: Multi-report pairing requires equal counts of Lost Reports ({lostReports.Count}) and Found Items ({foundItems.Count}).");

            for (int i = 0; i < lostReports.Count; i++)
            {
                var l = lostReports[i];
                string lLabel = string.IsNullOrWhiteSpace(l.Id) ? $"L{i + 1}" : l.Id;
                if (string.IsNullOrWhiteSpace(l.EffectiveCategory) ||
                    string.IsNullOrWhiteSpace(l.EffectiveColor) ||
                    string.IsNullOrWhiteSpace(l.EffectiveLocation))
                    return (false, $"Validation Error: Empty fields detected in Lost Report {lLabel} (please fill in any 'Other' custom text).");
                if (l.Date.Date > DateTime.Today)
                    return (false, $"Validation Error: Lost date cannot be in the future for {lLabel}.");
            }

            for (int j = 0; j < foundItems.Count; j++)
            {
                var f = foundItems[j];
                string fLabel = string.IsNullOrWhiteSpace(f.Id) ? $"F{j + 1}" : f.Id;
                if (string.IsNullOrWhiteSpace(f.EffectiveCategory) ||
                    string.IsNullOrWhiteSpace(f.EffectiveColor) ||
                    string.IsNullOrWhiteSpace(f.EffectiveLocation))
                    return (false, $"Validation Error: Empty fields detected in Found Item {fLabel} (please fill in any 'Other' custom text).");
                if (f.Date.Date > DateTime.Today)
                    return (false, $"Validation Error: Found date cannot be in the future for {fLabel}.");

                foreach (var l in lostReports)
                {
                    if (f.Date.Date < l.Date.Date)
                        return (false, $"Validation Error: Found date for {fLabel} cannot be before lost date for {l.Id}.");
                }
            }

            return (true, string.Empty);
        }
    }
}