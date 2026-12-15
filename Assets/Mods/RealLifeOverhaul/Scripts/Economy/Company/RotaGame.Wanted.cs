using System.Collections.Generic;
using BigAmbitions.Items;
using Buildings;
using Entities;

namespace RealLifeOverhaul.Economy
{
    /// <summary>The roles a place's stations take and somebody's main role, as the game names them, for filling a staff gap (GapWants).</summary>
    internal static partial class RotaGame
    {
        private static readonly List<ItemInstance> WantedItems = new List<ItemInstance>(32);

        /// <summary>
        /// The roles the place's stations take (RotaSkillRules.Taken), each once, as the game names them. With no station read,
        /// the skills its business type hires for: a warehouse's drivers stand at no station.
        /// </summary>
        public static void StationRoles(BuildingRegistration reg, List<string> into)
        {
            into.Clear();
            if (reg == null)
            {
                return;
            }
            StationSkillsOf(reg, out string[] primary, out string[] building, out bool office);
            WantedItems.Clear();
            reg.GetAssignableItems(WantedItems);
            for (int i = 0; i < WantedItems.Count; i++)
            {
                Item data = WantedItems[i] != null ? WantedItems[i].ItemCached : null;
                string[] taken = data != null ? RotaSkillRules.Taken(data.suitableSkills, primary, building, office) : null;
                for (int k = 0; taken != null && k < taken.Length; k++)
                {
                    string role = Text(taken[k]);
                    if (role.Length > 0 && !into.Contains(role))
                    {
                        into.Add(role);
                    }
                }
            }
            WantedItems.Clear();
            bool none = into.Count == 0;
            for (int k = 0; none && primary != null && k < primary.Length; k++)
            {
                string role = Text(primary[k]);
                if (role.Length > 0 && !into.Contains(role))
                {
                    into.Add(role);
                }
            }
        }

        /// <summary>Somebody's main role, as the game names it; empty for none.</summary>
        public static string MainRole(EmployeeInstance e)
        {
            return e != null && e.characterData != null && e.characterData.skills != null && e.characterData.skills.Count > 0 && e.characterData.skills[0] != null
                ? Text(e.characterData.skills[0].name)
                : string.Empty;
        }
    }
}
