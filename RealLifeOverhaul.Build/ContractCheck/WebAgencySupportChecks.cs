// Customer service at the game's web development agency (EconomyCheck WebAgencySupportChecks.cs holds the rules): the rota reads
// the sector's seated skills for a game office the sector runs, not the type's own list. The rule also runs on broken copies.
internal static partial class Program
{
    private static void WebAgencySupportChecks(string scripts)
    {
        Section("customer service on the rota at the game's web development agency (Economy/Company/RotaGame.Skills.cs, Tech/Firms/SeatRules.DeskOf)");
        string skills = Read(scripts, "Economy/Company/RotaGame.Skills.cs");
        if (skills == null)
        {
            Check(false, "the rota's skill source is not where it was (Economy/Company/RotaGame.Skills.cs)");
            return;
        }
        Check(RotaSeatsSector(skills), "the rota stands at a game office the sector runs whoever the sector seats there, its type's own list otherwise");
        Check(!RotaSeatsSector(skills.Replace("if (GameFirm(reg))", "if (false)")), "the rota rule rejects reading the sector's list for no business");
        Check(!RotaSeatsSector(skills.Replace("Tech.SeatRules.DeskOf(", "Tech.SeatRules.PrimaryOf(")), "the rota rule rejects the type's own list, which leaves customer service out");
        Check(!RotaSeatsSector(skills.Replace("primary = seated.Length > 0 ? seated : primary;", "primary = seated;")), "the rota rule rejects an empty list put over the type's own");
    }

    private static bool RotaSeatsSector(string skills)
    {
        string of = Body(skills, "private static void StationSkillsOf(BuildingRegistration reg, out string[] primary, out string[] building, out bool office)");
        return of != null && of.Contains("if (GameFirm(reg))") && of.Contains("Tech.SeatRules.DeskOf(Tech.FirmsGame.KindOf(reg.businessTypeName))")
               && of.Contains("primary = seated.Length > 0 ? seated : primary;")
               && of.IndexOf("type.employeePrimarySkills", System.StringComparison.Ordinal) < of.IndexOf("if (GameFirm(reg))", System.StringComparison.Ordinal);
    }
}
