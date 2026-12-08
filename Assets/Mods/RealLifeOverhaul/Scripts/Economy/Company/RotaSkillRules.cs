namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The profession a station is staffed by in a business, by the game's own rule (BusinessEmployeeGenerator.CalculateNeededSkillForce):
    /// the first of the item's skills the business type hires for (employeePrimarySkills), else the first its building type needs
    /// (requiredBuildingSkills), else none: the game lists no such station as assignable (BuildingRegistration.GetAssignableItems).
    /// An office desk lists every office profession; at a graphic designer's it is a Graphic Designer's desk.
    /// </summary>
    internal static class RotaSkillRules
    {
        /// <summary>The station's skill in this business, or null: not one it staffs.</summary>
        public static string Pick(string[] suitable, string[] primary, string[] building)
        {
            return First(suitable, primary) ?? First(suitable, building);
        }

        /// <summary>
        /// At a business the game's office simulator runs: the list whose skills count at a station, staged as Pick. The business
        /// type's when the item lists one of them (OfficeBusinessSimulator counts only those), else the building type's.
        /// </summary>
        public static string[] Tier(string[] suitable, string[] primary, string[] building)
        {
            return First(suitable, primary) != null ? primary : building;
        }

        /// <summary>
        /// True if a worker's skill counts at a station. At an office (<paramref name="office"/>, <paramref name="tier"/> from Tier)
        /// only the tier's skills do; anywhere else every skill the business staffs (primary or building), as the game's retail
        /// simulator, service rating and schedule take any of the item's skills (EmployeeInstance.GetCustomerSatisfaction).
        /// </summary>
        public static bool Counts(string skill, string[] tier, string[] primary, string[] building, bool office)
        {
            return office ? Has(tier, skill) : Has(primary, skill) || Has(building, skill);
        }

        /// <summary>
        /// The station's skills whoever stands there needs one of (Counts), in the item's order. The item's own array when all
        /// count (no copy), null for none. A lawyer at a graphic designer's takes no desk; a customer service hand neither, at an office.
        /// </summary>
        public static string[] Taken(string[] suitable, string[] primary, string[] building, bool office)
        {
            string[] tier = office ? Tier(suitable, primary, building) : null;
            int n = 0;
            for (int i = 0; suitable != null && i < suitable.Length; i++)
            {
                n += Counts(suitable[i], tier, primary, building, office) ? 1 : 0;
            }
            if (n == 0)
            {
                return null;
            }
            if (n == suitable.Length)
            {
                return suitable;
            }
            var taken = new string[n];
            for (int i = 0, k = 0; i < suitable.Length; i++)
            {
                if (Counts(suitable[i], tier, primary, building, office))
                {
                    taken[k++] = suitable[i];
                }
            }
            return taken;
        }

        /// <summary>True if a list holds a skill; false for none.</summary>
        public static bool Has(string[] list, string skill)
        {
            if (list == null || skill == null)
            {
                return false;
            }
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] == skill)
                {
                    return true;
                }
            }
            return false;
        }

        // The item's first skill in a list, or null.
        private static string First(string[] suitable, string[] list)
        {
            for (int i = 0; suitable != null && i < suitable.Length; i++)
            {
                if (Has(list, suitable[i]))
                {
                    return suitable[i];
                }
            }
            return null;
        }
    }
}
