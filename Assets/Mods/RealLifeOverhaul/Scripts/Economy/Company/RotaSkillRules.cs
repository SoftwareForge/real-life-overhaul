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
        /// The list whose skills count at a station, staged as Pick: the business type's when the item lists one of them (the game's
        /// office counts only those, OfficeBusinessSimulator), else the building type's (a shop's cleaner or guard).
        /// </summary>
        public static string[] Tier(string[] suitable, string[] primary, string[] building)
        {
            return First(suitable, primary) != null ? primary : building;
        }

        /// <summary>
        /// The station's skills whoever stands there needs one of, in the item's order (of the Tier list). The item's own array when
        /// all count (no copy), null for none. A lawyer or a customer service hand at a graphic designer's takes no desk.
        /// </summary>
        public static string[] Taken(string[] suitable, string[] primary, string[] building)
        {
            string[] tier = Tier(suitable, primary, building);
            int n = 0;
            for (int i = 0; suitable != null && i < suitable.Length; i++)
            {
                n += Has(tier, suitable[i]) ? 1 : 0;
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
                if (Has(tier, suitable[i]))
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
