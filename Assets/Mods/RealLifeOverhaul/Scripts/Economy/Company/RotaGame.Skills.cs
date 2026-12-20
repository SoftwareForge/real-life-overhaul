using System;
using System.Collections.Generic;
using BigAmbitions.Characters.Skills;
using BigAmbitions.Items;
using Buildings;
using Buildings.Office;
using Entities;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// A station's profession in the business it stands in (RotaSkillRules): the skill a group is named and a hire priced by, and
    /// the skills whoever stands there needs. Read once a sheet into RotaSheet.StationSkill and StationSkills.
    /// </summary>
    internal static partial class RotaGame
    {
        private static readonly List<string> ItemSkill = new List<string>(32);
        private static readonly List<string[]> ItemTaken = new List<string[]>(32);

        // The skills a business hires for and those its building needs, as the game reads them for a station's skill, and whether
        // the game's office simulator counts its people (by primary skills only); a mod's type without a simulator is no office.
        private static void StationSkillsOf(BuildingRegistration reg, out string[] primary, out string[] building, out bool office)
        {
            BusinessType type = BusinessTypeHelper.GetData(reg);
            BuildingTypeData data = BuildingTypeHelper.GetData(reg);
            primary = type != null ? type.employeePrimarySkills : null;
            if (GameFirm(reg))
            {
                // The game's web agency or graphic designer run by the tech sector: the skills the sector seats there (customer service at the agency).
                string[] seated = Tech.SeatRules.DeskOf(Tech.FirmsGame.KindOf(reg.businessTypeName));
                primary = seated.Length > 0 ? seated : primary;
            }
            building = data != null ? data.requiredBuildingSkills : null;
            office = type != null && type.simulator is OfficeBusinessSimulator;
        }

        /// <summary>True if a business has a station somebody's skills fit, counting only the skills that count there (RotaSkillRules.Counts).</summary>
        public static bool Takes(BuildingRegistration reg, EmployeeInstance who)
        {
            List<Skill> has = who != null && who.characterData != null ? who.characterData.skills : null;
            if (reg == null || reg.itemInstances == null || has == null)
            {
                return false;
            }
            StationSkillsOf(reg, out string[] primary, out string[] building, out bool office);
            foreach (ItemInstance item in reg.itemInstances.Values)
            {
                Item data = item != null ? item.ItemCached : null;
                string[] skills = data != null && data.assignable ? data.suitableSkills : null;
                string[] tier = office && skills != null ? RotaSkillRules.Tier(skills, primary, building) : null;
                for (int k = 0; skills != null && k < skills.Length; k++)
                {
                    if (!RotaSkillRules.Counts(skills[k], tier, primary, building, office))
                    {
                        continue;   // a skill that does not count at this station
                    }
                    for (int j = 0; j < has.Count; j++)
                    {
                        if (has[j] != null && has[j].name == skills[k])
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>The skill a group of stations takes in this business, as the game names it: what to look for when hiring.</summary>
        public static string GroupSkill(RotaSheet sheet, int group)
        {
            for (int s = 0; s < sheet.Stations.Count && s < sheet.StationSkill.Count; s++)
            {
                string skill = sheet.Shop.Group[s] == group ? sheet.StationSkill[s] : null;
                if (!string.IsNullOrEmpty(skill))
                {
                    return Text(skill);
                }
            }
            return string.Empty;
        }

        // Their first skill the station takes in this business x satisfaction, as the game rates service; 0: no such skill.
        private static byte HowWell(EmployeeInstance e, string[] taken)
        {
            List<Skill> skills = e.characterData.skills;
            for (int i = 0; taken != null && i < skills.Count; i++)
            {
                if (skills[i] != null && RotaSkillRules.Has(taken, skills[i].name))
                {
                    return (byte)Mathf.Clamp(Mathf.RoundToInt(skills[i].value * Mathf.Clamp(e.satisfaction, 0f, 100f) * 0.01f), 1, 100);
                }
            }
            return 0;
        }

        // What an hour at a station costs before anybody is rostered: the mean wage of those who could stand there;
        // with nobody, the game's own wage for the station's skill at a middling value.
        private static int StationWage(RotaSheet sheet, int station)
        {
            int stations = sheet.Stations.Count, sum = 0, n = 0;
            for (int pass = 0; pass < 2 && n == 0; pass++)
            {
                // Those who stand there by their main skill; with none, those who can by a second one.
                for (int w = 0; w < sheet.Workers.Count; w++)
                {
                    if (sheet.Problem.Can[w * stations + station] != 0 && (pass == 1 || sheet.Problem.Side[w * stations + station] == 0))
                    {
                        sum += sheet.Problem.Worker[w].Wage;
                        n++;
                    }
                }
            }
            if (n > 0)
            {
                return sum / n;
            }
            try
            {
                // At today's prices, as the people's.
                return !string.IsNullOrEmpty(sheet.StationSkill[station])
                    ? CompanyCatalogue.Share(Mathf.RoundToInt(EmployeeHelper.CalculateHourlyWageForSkill(sheet.StationSkill[station], 50f) * 100f), Prices.Level)
                    : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }
    }
}
