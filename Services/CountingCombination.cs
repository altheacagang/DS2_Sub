
namespace Smart_Lost_and_Found_Matching_System.Services
{
    public class CountingCombinations
    {
        private const int Categories = 8;
        private const int Colors = 7;
        private const int Locations = 10;
        private const int DateWindows = 3;

        private const int TotalAttributes = 4;

       
        public static int CountPossibleProfiles()
        {
            return Categories * Colors * Locations * DateWindows;
        }

        public static int CountRemainingProfiles(
            int matchedCategories,
            int matchedColors,
            int matchedLocations,
            int matchedDateWindows)
        {
            return matchedCategories
                * matchedColors
                * matchedLocations
                * matchedDateWindows;
        }

        public static long Factorial(int n)
        {
            if (n < 0)
                throw new System.ArgumentException(
                    "Factorial is not defined for negative numbers.");

            long result = 1;

            for (int i = 1; i <= n; i++)
            {
                result *= i;
            }

            return result;
        }

        public static long Combination(int n, int r)
        {
            if (n < 0 || r < 0 || r > n)
                throw new System.ArgumentException(
                    "Invalid combination values.");

            return Factorial(n) /
                   (Factorial(r) * Factorial(n - r));
        }

        public static long CountMatchingPatterns()
        {
            return Combination(TotalAttributes, 3)
                 + Combination(TotalAttributes, 4);
        }
    }
}
