using System;
using System.Collections.Generic;

// The game's web agency and graphic designer in the rota (Scripts/Economy/Company/RotaGame.TechWork.cs, Wiring/Wiring.RotaTechLinks.cs): the owner's design studio
// (2026-12-15, 22 people at 14 desks) was planned for its walk-in customers alone, and five designers its contracts need came out as surplus. While the tech sector
// runs, those two game types are planned as work like the sector's own; the managers keep a shop's tasks and the page says why. Proved from the sources and the texts.
internal static partial class Program
{
    private static void RotaTechWorkChecks()
    {
        string game = ModSource(@"Economy\Company\RotaGame.cs"), work = ModSource(@"Economy\Company\RotaGame.TechWork.cs");
        string links = ModSource(@"Wiring\Wiring.RotaTechLinks.cs"), company = ModSource(@"Wiring\CompanyLinks.cs"), bridges = ModSource(@"Economy\Company\CompanyGame.cs");
        string managers = ModSource(@"Economy\Company\CompanyDirector.Managers.cs"), plans = ModSource(@"Economy\Company\CompanyApp.RotaPlans.cs");
        Check(InOrder(game, "place.GameFirm = GameFirm(reg);", "place.Type = place.GameFirm ? RotaType.Work : TypeOf(reg);") && game.Contains("public bool GameFirm;"),
            "rota design firms: a game firm the tech sector works is planned as work, every desk every open hour, so nobody its contracts need is surplus");
        Check(MemberText(work, "private static bool GameFirm(BuildingRegistration reg)").Contains("CompanyBridges.TechWork != null && CompanyBridges.TechWork(reg)")
              && bridges.Contains("public static Func<BuildingRegistration, bool> TechWork;") && company.Contains("CompanyBridges.TechWork = RotaTechLinks.Works;"),
            "rota design firms: the company asks the tech sector through its bridge (null: planned as before)");
        string works = MemberText(links, "internal static bool Works(BuildingRegistration at)");
        Check(works.Contains("TechDirector.Instance != null") && works.Contains("GoingPublic.Mine(at)") && works.Contains("!TechTypes.Is(at.businessTypeName)")
              && works.Contains("FirmsGame.KindOf(at.businessTypeName) >= 0") && works.Contains("catch (Exception e)"),
            "rota design firms: only the game's two firm types and only while the tech sector runs (off, a design studio is planned for its customers as before)");
        Check(managers.Contains("(p.Type == RotaType.Customers || p.GameFirm) && mp.Shop != null ? ManagedKind.Shop"),
            "rota design firms: its managers keep a shop's tasks (its customers still come)");
        Check(plans.Contains("at.Type == RotaType.Headquarters ? \"reallife_rota_hq\" : at.GameFirm ? \"reallife_rota_tech_work\""),
            "rota design firms: the rota page says its people work the firm's contracts, not that no customers come");
        bool words = true;
        foreach (string lang in new[] { "en", "pt", "zh-cn" })
        {
            Dictionary<string, string> w = Words(System.IO.Path.Combine(LocalesFolder(), lang + ".json"));
            words &= w.TryGetValue("reallife_rota_tech_work", out string text) && text.Length > 20 && text.IndexOf('\u2014') < 0 && text.IndexOf('\u2013') < 0;
        }
        Check(words, "rota design firms: the page's line in English, Portuguese and Chinese, without dashes");
    }
}
