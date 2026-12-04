
using System.Collections.Generic;

namespace Smart_Lost_and_Found_Matching_System.Models
{
    public static class AttributeLists
    {
        public static readonly List<string> Categories = new List<string>
        {
            "Identification Card",
            "Umbrella",
            "Mini Fan",
            "Water Bottles",
            "Books",
            "Ballpens",
            "Clothing",
            "Gadgets"
        };

        public static readonly List<string> Colors = new List<string>
        {
            "Black",
            "White",
            "Blue",
            "Red",
            "Green",
            "Yellow",
            "Gray"
        };

        public static readonly List<string> Locations = new List<string>
        {
            "Library",
            "Canteen / Lagoon",
            "Main Building",
            "Restrooms",
            "CEA",
            "COC",
            "Gym",
            "Pool",
            "Charlie",
            "CHK"
        };

        public static readonly List<string> DateWindows = new List<string>
        {
            "Same day",
            "Within 3 days",
            "Within 7 days"
        };
    }
}
