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
        /// The station's skills the business staffs, in the item's order: whoever stands there needs one. The item's own array when
        /// the business staffs them all (no copy), null for none. A lawyer at a graphic designer's takes no desk, as the game's office
        /// counts only its primary skills (OfficeBusinessSimulator).
        /// </summary>
        public static string[] Taken(string[] suitable, string[] primary, string[] building)
        {
            int n = 0;
            for (int i = 0; suitable != null && i < suitable.Length; i++)
            {
                n += Staffs(suitable[i], primary, building) ? 1 : 0;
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
                if (Staffs(suitable[i], primary, building))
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

        /// <summary>True if the business takes people of this skill on (Complaint.BuildingContainsEmployeeSkill).</summary>
        public static bool Staffs(string skill, string[] primary, string[] building)
        {
            return Has(primary, skill) || Has(building, skill);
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
