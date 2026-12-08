using System;
using RealLifeOverhaul.Economy;

// A station's profession (RotaSkillRules, RotaGame.Skills.cs) by the game's own rule (BusinessEmployeeGenerator.CalculateNeededSkillForce):
// the first of the item's skills the business type hires for, else the first its building type needs, else none (not staffed,
// as BuildingRegistration.GetAssignableItems leaves it out). An office desk that lists Lawyer first is a Graphic Designer's at a
// graphic designer's, a lawyer there stands at no desk, and a hire for it is priced as a Graphic Designer.
internal static partial class Program
{
    private const string SkLawyer = "ba:skill_lawyer", SkDesigner = "ba:skill_graphicdesigner", SkTravel = "ba:skill_travelagent", SkProgrammer = "ba:skill_programmer";
    private const string SkService = "ba:skill_customerservice", SkCleaning = "ba:skill_cleaning", SkGuard = "ba:skill_securityguard";

    private static void RotaStationSkillChecks()
    {
        RotaStationSkillPick();
        RotaStationSkillTaken();
        RotaStationSkillSources();
    }

    private static void RotaStationSkillPick()
    {
        string[] desk = { SkLawyer, SkDesigner, SkTravel, SkProgrammer };
        string[] office = { SkCleaning };
        Check(RotaSkillRules.Pick(desk, new[] { SkDesigner }, office) == SkDesigner, "station skill: an office desk listing Lawyer first is a Graphic Designer's at a graphic designer's");
        Check(RotaSkillRules.Pick(desk, new[] { SkTravel }, office) == SkTravel, "station skill: the same desk is a Travel Agent's at a travel agency");
        Check(RotaSkillRules.Pick(desk, new[] { SkLawyer }, office) == SkLawyer, "station skill: and a Lawyer's at a law firm");
        Check(RotaSkillRules.Pick(desk, new[] { SkProgrammer, SkDesigner }, office) == SkDesigner,
            "station skill: of several the business hires for, the desk's own first one is taken (the game walks the item's list)");
        Check(RotaSkillRules.Pick(new[] { SkCleaning }, new[] { SkService }, new[] { SkCleaning, SkGuard }) == SkCleaning,
            "station skill: a skill the business type does not hire for falls back to the building's (a shop's cleaner)");
        Check(RotaSkillRules.Pick(new[] { SkCleaning, SkService }, new[] { SkService }, new[] { SkCleaning }) == SkService,
            "station skill: the business type's skills come before the building's, whatever the item's order");
        Check(RotaSkillRules.Pick(new[] { SkCleaning }, new[] { SkService, SkCleaning }, null) == SkCleaning,
            "station skill: a mod-made business type that hires cleaners itself (the car dealership) is read the same way");
        Check(RotaSkillRules.Pick(desk, new[] { SkService }, new[] { SkCleaning }) == null, "station skill: a station whose skills match neither list has none: not staffed");
        Check(RotaSkillRules.Pick(null, new[] { SkService }, null) == null && RotaSkillRules.Pick(desk, null, null) == null && RotaSkillRules.Pick(new string[0], new[] { SkService }, office) == null
                && RotaSkillRules.Pick(new string[] { null }, new string[] { null }, null) == null,
            "station skill: no lists, empty lists or empty entries give none, without an exception");
    }

    private static void RotaStationSkillTaken()
    {
        string[] desk = { SkLawyer, SkDesigner, SkTravel, SkProgrammer };
        string[] taken = RotaSkillRules.Taken(desk, new[] { SkDesigner }, new[] { SkCleaning });
        Check(taken != null && taken.Length == 1 && taken[0] == SkDesigner && !RotaSkillRules.Has(taken, SkLawyer),
            "station skill: who stands at a graphic designer's desk: a Graphic Designer, never a lawyer employed there (OfficeBusinessSimulator counts primary skills only)");
        string[] till = { SkService };
        Check(ReferenceEquals(RotaSkillRules.Taken(till, new[] { SkService }, new[] { SkCleaning }), till),
            "station skill: a shop's till keeps its own list (no copy): its crew is the one it was");
        string[] cleaner = { SkCleaning }, guard = { SkGuard, SkLawyer };
        Check(ReferenceEquals(RotaSkillRules.Taken(cleaner, new[] { SkService }, new[] { SkCleaning, SkGuard }), cleaner)
                && RotaSkillRules.Taken(guard, new[] { SkService }, new[] { SkCleaning, SkGuard }) is string[] g && g.Length == 1 && g[0] == SkGuard,
            "station skill: a station with no skill the business type hires for counts the building's (a shop's cleaner, a guard)");
        string[] staged = RotaSkillRules.Taken(new[] { SkService, SkLawyer, SkDesigner, SkCleaning }, new[] { SkDesigner }, new[] { SkService, SkCleaning });
        Check(staged != null && staged.Length == 1 && staged[0] == SkDesigner,
            "station skill: a desk with a primary skill counts only primary skills, as the game's office does: no customer service hand or cleaner at a designer's desk");
        string[] order = RotaSkillRules.Taken(new[] { SkProgrammer, SkLawyer, SkDesigner }, new[] { SkDesigner, SkProgrammer }, new[] { SkLawyer });
        Check(order != null && order.Length == 2 && order[0] == SkProgrammer && order[1] == SkDesigner, "station skill: the skills that count keep the item's order");
        Check(RotaSkillRules.Tier(new[] { SkLawyer, SkDesigner }, new[] { SkDesigner }, new[] { SkCleaning })[0] == SkDesigner
                && RotaSkillRules.Tier(new[] { SkCleaning }, new[] { SkDesigner }, new[] { SkCleaning })[0] == SkCleaning && RotaSkillRules.Tier(null, null, null) == null,
            "station skill: the list that counts is staged as the station's skill is picked");
        Check(RotaSkillRules.Taken(desk, new[] { SkService }, new[] { SkCleaning }) == null && RotaSkillRules.Taken(null, new[] { SkService }, null) == null,
            "station skill: a station with no skill the business staffs takes nobody");
        Check(RotaSkillRules.Has(null, SkService) == false && RotaSkillRules.Has(till, null) == false && RotaSkillRules.Has(till, SkService),
            "station skill: a skill is looked for safely");
    }

    // The game-facing side: every rota read of a station's skills goes through the station's skill of the sheet.
    private static void RotaStationSkillSources()
    {
        string game = CompanySource("RotaGame.cs"), read = CompanySource("RotaGame.Read.cs"), deep = CompanySource("RotaGame.Deep.cs");
        string demands = CompanySource("RotaGame.Demands.cs"), skills = CompanySource("RotaGame.Skills.cs"), director = CompanySource("CompanyDirector.Rota.cs");
        Check(CompanyMethod(skills, "private static void StationSkillsOf(").Contains("type.employeePrimarySkills") && CompanyMethod(skills, "private static void StationSkillsOf(").Contains("data.requiredBuildingSkills")
                && skills.Contains("BusinessTypeHelper.GetData(reg)") && skills.Contains("BuildingTypeHelper.GetData(reg)"),
            "station skill: the sheet's skills are read with the business type's and the building type's lists");
        Check(!game.Contains("suitableSkills") && !deep.Contains("suitableSkills") && !demands.Contains("suitableSkills") && !director.Contains("suitableSkills"),
            "station skill: the group's name, a hire's wage, a demand's stations and another business's fit read no item's raw skill list");
        Check(!read.Contains("suitableSkills[0]") && !read.Contains("skills[0]") && !deep.Contains("skills[0]") && !skills.Contains("skills[0]"),
            "station skill: nothing takes an item's first skill any more");
        Check(CompanyMethod(skills, "public static string GroupSkill(RotaSheet sheet, int group)").Contains("sheet.StationSkill[s]"),
            "station skill: a group is named by its stations' skill in this business (\"1 Graphic Designer short\", not \"1 Lawyer short\")");
        Check(CompanyMethod(deep, "public static void ReadDeep(RotaSheet sheet, int market)").Contains("CalculateHourlyWageForSkill(sheet.StationSkill[s], RotaLadder.HireSkill)"),
            "station skill: a hire's going wage is that of the station's skill");
        Check(CompanyMethod(skills, "private static int StationWage(RotaSheet sheet, int station)").Contains("CalculateHourlyWageForSkill(sheet.StationSkill[station], 50f)"),
            "station skill: a station nobody can stand at is priced at its skill's wage");
        Check(CompanyMethod(skills, "private static byte HowWell(EmployeeInstance e, string[] taken)").Contains("RotaSkillRules.Has(taken, skills[i].name)")
                && read.Contains("HowWell(e, sheet.StationSkills[s])"),
            "station skill: a worker counts at a station only by a skill the business staffs");
        Check(demands.Contains("Info.skillsRequired = sheet.StationSkills[s]"), "station skill: a demand for stations is asked with the skills the business staffs");
        Check(InOrder(CompanyMethod(read, "private static void ReadStations(RotaSheet sheet, BuildingRegistration reg)"), "StationSkillsOf(", "RotaSkillRules.Taken(data.suitableSkills, primary, building)", "if (taken != null)",
                "RotaSkillRules.Pick(data.suitableSkills, primary, building)", "sheet.StationSkill.Add(", "sheet.StationSkills.Add("),
            "station skill: a station with no skill the business staffs is not planned; the others keep their skill beside them");
        Check(InOrder(CompanyMethod(skills, "public static bool Takes(BuildingRegistration reg, EmployeeInstance who)"), "data.assignable", "RotaSkillRules.Tier(skills, primary, building)",
                "if (!RotaSkillRules.Has(tier, skills[k]))", "continue;", "for (int j = 0; j < has.Count; j++)"),
            "station skill: another business's fit counts the skills that count at its stations, checked once a skill");
        Check(CompanyMethod(CompanySource("CompanyDirector.SurveyJob.cs"), "private void SurveyRelease()").Contains("_surveySheet.StationSkill.Clear()")
                && CompanyMethod(CompanySource("CompanyDirector.SurveyJob.cs"), "private void SurveyRelease()").Contains("_surveySheet.StationSkills.Clear()"),
            "station skill: a survey's sheet lets its stations' skills go with its stations");
        Check(director.Contains("RotaGame.Takes(p.Reg, who)") && skills.Contains("data.assignable"), "station skill: another business's fit for somebody is a station it staffs with their skill");
    }
}
