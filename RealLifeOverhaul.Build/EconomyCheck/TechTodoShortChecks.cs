using System;
using System.Collections.Generic;
using RealLifeOverhaul.Tech;

// The roles a tech firm lacks and what is already being done about it (Tech/Todo/TechShort): the one source for who is missing, so the task list,
// the pages and Open Roles never disagree. Run with --tech-todo.
internal static partial class Program
{
    private static void TodoShort()
    {
        TodoShortGaps();
        TodoShortSameAsPage();
        TodoShortKinds();
        TodoShortAccepted();
        TodoShortAd();
        TodoShortManager();
        TodoShortRoleFits();
        TodoShortHarm();
        TodoShortNobody();
        TodoShortForecastsIt();
        TodoShortWithoutSector();
    }

    private static SectorPlace TodoShortFirm(FirmKind kind, SectorTeam team) => new SectorPlace { Place = "todo", Name = "Todo Ltd", Kind = (int)kind, Team = team, Products = 1 };

    private static Forecast TodoShortForecast(int builders = 0, int because = 0, int designers = 0, int becauseDesign = 0)
    {
        var f = new Forecast { Known = true };
        f.Short.Builders = builders;
        f.Short.Because = because;
        f.Short.Designers = designers;
        f.Short.BecauseDesign = becauseDesign;
        return f;
    }

    private static List<RoleShort> TodoShortRun(SectorPlace s, Forecast f, HiringFile h = null, ManagerPost post = null, bool there = true, int day = 210, bool sector = true)
    {
        var into = new List<RoleShort>();
        TechShort.Of(s, sector, f, h ?? new HiringFile(), post, there, day, into);
        return into;
    }

    private static RoleShort TodoShortOf(List<RoleShort> list, ShortRole role)
    {
        foreach (RoleShort r in list)
        {
            if (r.Role == role)
            {
                return r;
            }
        }
        return null;
    }

    private static JobAd TodoShortJob(int id, int role, int from = 200, int to = 219, string place = "todo") => new JobAd { Id = id, Place = place, Role = role, From = from, To = to };

    private static Applicant TodoShortApplicant(int id, int ad, ApplyStage stage, int start = 0) => new Applicant { Id = id, Ad = ad, Stage = (int)stage, Start = start };

    // Every gap of one firm at once; the first is the one the firm's page puts first (SectorViews.Next), and the others follow as the page's rules go.
    private static void TodoShortGaps()
    {
        var fmt = new SectorWords();
        var s = TodoShortFirm(FirmKind.Software, new SectorTeam { People = 9, Builders = 5, Support = 1 });
        s.Customers = 2000;
        s.SupportNeeded = 3;
        List<RoleShort> all = TodoShortRun(s, TodoShortForecast());
        bool order = all.Count == 5 && all[0].Role == ShortRole.Support && all[1].Role == ShortRole.Reliability && all[2].Role == ShortRole.Security && all[3].Role == ShortRole.Testers
            && all[4].Role == ShortRole.Sellers;
        Check(order, "todo short gaps: a firm lacking support, reliability, security, testers and sellers has all five at once, in the order its page names them (" + all.Count + ")");
        Check(all.Count == 5 && all[0].Count == 2 && all[1].Count == 1 && all[4].Place == "todo" && all[4].Firm == "Todo Ltd",
            "todo short gaps: support is exact (3 needed, 1 there), the rest are one each, with the firm and its place");
        bool same = true;
        string first = string.Empty;
        for (int step = 0; step < 6; step++)
        {
            List<RoleShort> now = TodoShortRun(s, TodoShortForecast());
            string key = SectorViews.Next(s, fmt, out _).Key;
            string want = now.Count > 0 ? "reallife_tech_mkt_next_gap_" + now[0].Role.ToString().ToLowerInvariant() : null;
            same &= want == null ? !key.Contains("next_gap_") : key == want;
            first += now.Count > 0 ? now[0].Role.ToString().Substring(0, 2) : "--";
            s.Team.Support = step == 0 ? 3 : s.Team.Support;
            s.Team.Reliability = step == 1 ? 1 : s.Team.Reliability;
            s.Team.Security = step == 2 ? 1 : s.Team.Security;
            s.Team.Testers = step == 3 ? 1 : s.Team.Testers;
            s.Team.Sellers = step == 4 ? 1 : s.Team.Sellers;
        }
        Check(same && first == "SuReSeTeSe--", "todo short gaps: the first of the list is always the gap the firm's page says next, and nothing is left when it says none (" + first + ")");
        Check(TodoShortRun(s, TodoShortForecast()).Count == 0, "todo short gaps: a firm with every role has none lacking");
    }

    // The firm's page and this list share one rule for who is missing: over many firms, the first of the list is the page's gap, and no list means the page has none.
    private static void TodoShortSameAsPage()
    {
        var fmt = new SectorWords();
        int firms = 0, agree = 0;
        for (int kind = 0; kind < (int)FirmKind.Count; kind++)
        {
            for (int n = 0; n < 3 * 3 * 64; n++)
            {
                var s = TodoShortFirm((FirmKind)kind, new SectorTeam
                {
                    People = 9, Builders = new[] { 0, 2, 5 }[n % 3], Support = (n / 3) % 2 * 2, Reliability = (n / 6) % 2, Security = (n / 12) % 2, Testers = (n / 24) % 2, Sellers = (n / 48) % 2
                });
                s.Customers = new[] { 0L, 10L, 2000L }[n / 3 % 3];
                s.SupportNeeded = n / 9 % 2 * 2;
                string key = SectorViews.Next(s, fmt, out _).Key;
                bool gap = key.Contains("next_gap_");
                if (!gap && !key.Contains("next_selling") && !key.Contains("next_working"))
                {
                    continue;
                }
                firms++;
                List<RoleShort> list = TodoShortRun(s, TodoShortForecast());
                agree += gap ? list.Count > 0 && key.EndsWith("next_gap_" + list[0].Role.ToString().ToLowerInvariant(), StringComparison.Ordinal) ? 1 : 0 : list.Count == 0 ? 1 : 0;
            }
        }
        Check(firms > 500 && agree == firms, "todo short same as page: the page's next gap is the first of the list and a page with none has an empty list (" + agree + " of " + firms + ")");
    }

    // Each role has its own test: only software and AI labs need reliability, a firm with products needs testers from four builders, work or a software firm needs sellers.
    private static void TodoShortKinds()
    {
        var team = new SectorTeam { People = 9, Builders = 5, Support = 1 };
        var consult = TodoShortFirm(FirmKind.Consultancy, team);
        consult.Customers = 2000;
        List<RoleShort> c = TodoShortRun(consult, TodoShortForecast());
        Check(TodoShortOf(c, ShortRole.Reliability) == null && TodoShortOf(c, ShortRole.Sellers) != null && TodoShortOf(c, ShortRole.Security) != null && TodoShortOf(c, ShortRole.Testers) != null,
            "todo short kinds: a consultancy needs no reliability people, but security, testers (it makes a product) and sellers");
        var games = TodoShortFirm(FirmKind.Games, new SectorTeam { People = 2, Builders = 2 });
        Check(TodoShortRun(games, TodoShortForecast()).Count == 0, "todo short kinds: a games studio takes no work and needs no sellers; nothing lacks");
        var ai = TodoShortFirm(FirmKind.AiLab, new SectorTeam { People = 2, Ml = 2 });
        ai.Customers = 10;
        Check(TodoShortOf(TodoShortRun(ai, TodoShortForecast()), ShortRole.Reliability) != null, "todo short kinds: an AI lab with customers and nobody for reliability lacks them");
        var design = TodoShortFirm(FirmKind.Design, new SectorTeam { People = 6, Designers = 6, Builders = 5 });
        List<RoleShort> d = TodoShortRun(design, TodoShortForecast());
        Check(d.Count == 1 && d[0].Role == ShortRole.Sellers, "todo short kinds: a design studio makes no product, so no testers; its work wants sellers");
        var quiet = TodoShortFirm(FirmKind.Software, new SectorTeam { People = 5, Builders = 3, Sellers = 1, Reliability = 1 });
        quiet.Customers = 1000;
        Check(TodoShortRun(quiet, TodoShortForecast()).Count == 0, "todo short kinds: three builders need no testers yet, 1000 customers need no security");
        var forecast = TodoShortForecast(3, 11, 2, 12);
        List<RoleShort> w = TodoShortRun(TodoShortFirm(FirmKind.Design, new SectorTeam { People = 3, Designers = 3, Sellers = 1 }), forecast);
        RoleShort b = TodoShortOf(w, ShortRole.Builders), de = TodoShortOf(w, ShortRole.Designers);
        Check(w.Count == 2 && b != null && b.Count == 3 && b.Contract == 11 && de != null && de.Count == 2 && de.Contract == 12 && w[0] == b,
            "todo short kinds: the forecast's builders and designers come first, each with the contract that makes it short");
        Forecast unknown = TodoShortForecast(3, 11, 2, 12);
        unknown.Known = false;
        Check(TodoShortRun(TodoShortFirm(FirmKind.Design, new SectorTeam { People = 3, Designers = 3, Sellers = 1 }), unknown).Count == 0,
            "todo short kinds: before a firm's usual week is known nobody is called short");
        Forecast twenty = TodoShortForecast(FirmForecast.MostPeople + 1, 11);
        RoleShort many = TodoShortOf(TodoShortRun(TodoShortFirm(FirmKind.Software, new SectorTeam { People = 3, Builders = 3, Sellers = 1 }), twenty), ShortRole.Builders);
        Check(many != null && many.Count == FirmForecast.MostPeople + 1, "todo short kinds: 20 or more stays 21");
    }

    // Accepted people who have not started take their number off; at nothing the row is gone; "20 or more" is not counted down; whichever ad brought them.
    private static void TodoShortAccepted()
    {
        SectorPlace s = TodoShortFirm(FirmKind.Software, new SectorTeam { People = 3, Builders = 3, Sellers = 1 });
        Forecast two = TodoShortForecast(2, 9);
        var h = new HiringFile();
        h.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 190, 205));
        h.Applicants.Add(TodoShortApplicant(1, 1, ApplyStage.Accepted, 214));
        RoleShort one = TodoShortOf(TodoShortRun(s, two, h), ShortRole.Builders);
        Check(one != null && one.Count == 1 && one.Starting == 1 && one.StartDay == 214 && one.Contract == 9,
            "todo short accepted: two short with one accepted is one short, the hire starting on day 214");
        h.Applicants.Add(TodoShortApplicant(2, 1, ApplyStage.Accepted, 216));
        Check(TodoShortOf(TodoShortRun(s, two, h), ShortRole.Builders) == null, "todo short accepted: two accepted cover two short and the row is gone");
        Check(TechShort.Starters(h, "todo", ShortRole.Builders, 210, out int first) == 2 && first == 214, "todo short accepted: the helper still says two start, the first on day 214");
        Check(TechShort.Starters(h, "todo", ShortRole.Builders, 220, out first) == 2 && first == 220,
            "todo short accepted: people whose day has come and who have not started yet still count, as starting today");
        Check(TechShort.Starters(h, "elsewhere", ShortRole.Builders, 210, out first) == 0 && first == 0 && TechShort.Starters(h, "todo", ShortRole.Designers, 210, out first) == 0,
            "todo short accepted: a hire for another place or another kind of role does not count");
        Check(TechShort.Starters(null, "todo", ShortRole.Builders, 210, out first) == 0, "todo short accepted: nothing is known without hiring");
        var three = TodoShortForecast(3, 9);
        RoleShort left = TodoShortOf(TodoShortRun(s, three, h), ShortRole.Builders);
        Check(left != null && left.Count == 1 && left.Starting == 2 && !left.UnderWay, "todo short accepted: three short with two accepted is one short and not under way (they are not an ad)");
        var plenty = TodoShortForecast(FirmForecast.MostPeople + 1, 9);
        Check(TodoShortOf(TodoShortRun(s, plenty, h), ShortRole.Builders).Count == FirmForecast.MostPeople + 1, "todo short accepted: 20 or more stays 21 whatever the number of starters");
        h.Applicants[1].Stage = (int)ApplyStage.Started;
        Check(TodoShortOf(TodoShortRun(s, two, h), ShortRole.Builders).Count == 1, "todo short accepted: one who has started is already on the team the forecast counted, not a starter");
        h.Ads.Clear();
        Check(TodoShortOf(TodoShortRun(s, three, h), ShortRole.Builders).Count == 3, "todo short accepted: a hire whose ad is gone has been withdrawn and does not count");
        var other = new HiringFile();
        other.Ads.Add(TodoShortJob(5, TalentCatalogue.Sre));
        other.Applicants.Add(TodoShortApplicant(8, 5, ApplyStage.Accepted, 213));
        Check(TodoShortOf(TodoShortRun(s, two, other), ShortRole.Builders).Count == 1, "todo short accepted: a site reliability engineer builds too, whatever the ad that brought them");
        SectorPlace sup = TodoShortFirm(FirmKind.Software, new SectorTeam { People = 3, Builders = 3, Support = 1, Sellers = 1 });
        sup.Customers = 10;
        sup.SupportNeeded = 3;
        var support = new HiringFile();
        support.Ads.Add(TodoShortJob(6, TalentCatalogue.CustomerSuccess));
        support.Applicants.Add(TodoShortApplicant(9, 6, ApplyStage.Accepted, 215));
        RoleShort need = TodoShortOf(TodoShortRun(sup, TodoShortForecast(), support), ShortRole.Support);
        Check(need != null && need.Count == 1 && need.Starting == 1, "todo short accepted: support is counted down exactly, two missing with one accepted is one");
    }

    // An open ad or search for that kind of role at that place makes the row under way; when it ends the row is as before.
    private static void TodoShortAd()
    {
        SectorPlace s = TodoShortFirm(FirmKind.Software, new SectorTeam { People = 3, Builders = 3, Sellers = 1 });
        Forecast f = TodoShortForecast(2, 9);
        var h = new HiringFile();
        JobAd ad = TodoShortJob(1, TalentCatalogue.SoftwareEngineer);
        ad.Posts = 2;
        h.Ads.Add(ad);
        h.Applicants.Add(TodoShortApplicant(1, 1, ApplyStage.New));
        h.Applicants.Add(TodoShortApplicant(2, 1, ApplyStage.Shortlisted));
        h.Applicants.Add(TodoShortApplicant(3, 1, ApplyStage.Countered));
        h.Applicants.Add(TodoShortApplicant(4, 1, ApplyStage.Rejected));
        RoleShort r = TodoShortOf(TodoShortRun(s, f, h, day: 210), ShortRole.Builders);
        Check(r != null && r.UnderWay && r.AdUntil == 219 && r.Applicants == 3 && r.LooksName == null,
            "todo short ad: an open ad makes the row under way, with its last day and the applicants still to decide on (" + r?.Applicants + ")");
        Check(!TodoShortOf(TodoShortRun(s, f, h, day: 219), ShortRole.Builders).UnderWay && TodoShortOf(TodoShortRun(s, f, h, day: 219), ShortRole.Builders).AdUntil == 0,
            "todo short ad: on the day it ends the ad no longer counts, and the row is as before");
        Check(!TodoShortOf(TodoShortRun(s, f, h, day: 199), ShortRole.Builders).UnderWay, "todo short ad: an ad that has not begun is not open yet");
        JobAd later = TodoShortJob(2, TalentCatalogue.SoftwareEngineer, 205, 230);
        h.Ads.Add(later);
        Check(TodoShortOf(TodoShortRun(s, f, h, day: 210), ShortRole.Builders).AdUntil == 230, "todo short ad: with two ads the row runs until the later one ends");
        h.Ads.RemoveAt(1);
        h.Ads[0].Place = "elsewhere";
        Check(!TodoShortOf(TodoShortRun(s, f, h), ShortRole.Builders).UnderWay, "todo short ad: an ad at another place does not count");
        h.Ads[0].Place = "todo";
        h.Ads[0].Role = TalentCatalogue.ItSupport;
        Check(!TodoShortOf(TodoShortRun(s, f, h), ShortRole.Builders).UnderWay, "todo short ad: an ad for a role of another kind does not count");
        h.Ads[0].Role = TalentCatalogue.SoftwareEngineer;
        h.Ads[0].Search = true;
        h.Ads[0].Due = 215;
        Check(TodoShortOf(TodoShortRun(s, f, h), ShortRole.Builders).UnderWay, "todo short ad: a search firm's brief counts as well");
        h.Ads[0].Search = false;
        h.Ads[0].Posts = 1;
        h.Applicants.Add(TodoShortApplicant(5, 1, ApplyStage.Accepted, 214));
        RoleShort full = TodoShortOf(TodoShortRun(s, f, h), ShortRole.Builders);
        Check(full.Count == 1 && !full.UnderWay && full.AdUntil == 0, "todo short ad: an ad whose posts are all taken brings nobody more, so one still short is not under way by it");
        var gap = TodoShortFirm(FirmKind.Software, new SectorTeam { People = 3, Builders = 3 });
        var sellers = new HiringFile();
        sellers.Ads.Add(TodoShortJob(3, TalentCatalogue.SalesExecutive));
        RoleShort seller = TodoShortOf(TodoShortRun(gap, TodoShortForecast(), sellers), ShortRole.Sellers);
        Check(seller != null && seller.UnderWay && seller.AdUntil == 219, "todo short ad: the same goes for the other roles");
    }

    // The Tech manager's ad is the manager looking, not the player's; away, an ad that is still open is the player's again.
    private static void TodoShortManager()
    {
        SectorPlace s = TodoShortFirm(FirmKind.Software, new SectorTeam { People = 3, Builders = 3, Sellers = 1 });
        Forecast f = TodoShortForecast(2, 9);
        var h = new HiringFile();
        h.Ads.Add(TodoShortJob(7, TalentCatalogue.SoftwareEngineer));
        h.Applicants.Add(TodoShortApplicant(1, 7, ApplyStage.New));
        var post = new ManagerPost { Place = "todo", Name = "Ada", Duties = FirmManagerCatalogue.DutyHire };
        post.Ads.Add(7);
        RoleShort looks = TodoShortOf(TodoShortRun(s, f, h, post, true), ShortRole.Builders);
        Check(looks.LooksName == "Ada" && looks.AdUntil == 0 && looks.Applicants == 0 && looks.UnderWay,
            "todo short manager: the manager with the hiring duty at work is looking, by name; it is not the player's ad");
        RoleShort away = TodoShortOf(TodoShortRun(s, f, h, post, false), ShortRole.Builders);
        Check(away.LooksName == null && away.AdUntil == 219 && away.Applicants == 1 && away.UnderWay, "todo short manager: with the manager away the ad that is still open is the player's again");
        post.Duties = FirmManagerCatalogue.DutiesAll & ~FirmManagerCatalogue.DutyHire;
        RoleShort noDuty = TodoShortOf(TodoShortRun(s, f, h, post, true), ShortRole.Builders);
        Check(noDuty.LooksName == null && noDuty.AdUntil == 219, "todo short manager: without the hiring duty the manager's name stays out of it");
        post.Duties = FirmManagerCatalogue.DutyHire;
        post.Ads.Clear();
        Check(TodoShortOf(TodoShortRun(s, f, h, post, true), ShortRole.Builders).LooksName == null, "todo short manager: an ad that is not among the manager's is the player's");
        post.Ads.Add(7);
        h.Ads[0].To = 210;
        RoleShort ended = TodoShortOf(TodoShortRun(s, f, h, post, true), ShortRole.Builders);
        Check(ended.LooksName == null && !ended.UnderWay, "todo short manager: the manager's ad that has ended is not looking any more");
        Check(TodoShortOf(TodoShortRun(s, f, h, null, true), ShortRole.Builders).LooksName == null, "todo short manager: a firm with no manager has none looking");
    }

    // A new ad starts with a role that fits what the firm does.
    private static void TodoShortRoleFits()
    {
        bool fits = true, builds = true, designs = true, ids = true;
        for (int kind = 0; kind < (int)FirmKind.Count; kind++)
        {
            for (int k = 0; k <= (int)ShortRole.Sellers; k++)
            {
                var role = (ShortRole)k;
                int id = new RoleShort { Role = role }.RoleFor(kind);
                ids &= id >= 0 && id < TalentCatalogue.RoleCount;
                RoleDef def = TalentCatalogue.Role(id);
                fits &= TechShort.Fits(role, def);
                builds &= role != ShortRole.Builders || kind == (int)FirmKind.Design || FirmsRules.WorksFor(def, (FirmKind)kind);
                designs &= role != ShortRole.Designers || !FirmsRules.Takes((FirmKind)kind, WorkKind.Branding) || FirmsRules.CanDo(def, WorkKind.Branding) && FirmsRules.WorksFor(def, (FirmKind)kind);
            }
        }
        Check(ids && fits, "todo short role fits: every role a new ad starts with is a real role of its kind");
        Check(builds, "todo short role fits: builders are asked for in a role that builds what the firm builds or takes on");
        Check(designs, "todo short role fits: designers are asked for in a role that can do the branding of a firm that takes it");
        Check(new RoleShort { Role = ShortRole.Builders }.RoleFor((int)FirmKind.AiLab) == TalentCatalogue.MlEngineer
            && new RoleShort { Role = ShortRole.Builders }.RoleFor((int)FirmKind.Security) == TalentCatalogue.SecurityAnalyst
            && new RoleShort { Role = ShortRole.Builders }.RoleFor((int)FirmKind.WebAgency) == TalentCatalogue.SoftwareEngineer,
            "todo short role fits: builders come from the roles a firm of the kind wants first, a software engineer where it has none");
        Check(TechShort.Fits(ShortRole.Reliability, TalentCatalogue.Role(TalentCatalogue.DevOps)) && !TechShort.Fits(ShortRole.Builders, TalentCatalogue.Role(TalentCatalogue.QaTester))
            && TechShort.Fits(ShortRole.Testers, TalentCatalogue.Role(TalentCatalogue.QaTester)) && !TechShort.Fits(ShortRole.Support, TalentCatalogue.Role(TalentCatalogue.Technician)),
            "todo short role fits: a devops engineer is for reliability, a tester is not a builder, a technician is no support");
    }

    private static void TodoShortHarm()
    {
        SectorPlace s = TodoShortFirm(FirmKind.Design, new SectorTeam { People = 3, Designers = 3, Builders = 1, Sellers = 1 });
        Forecast f = TodoShortForecast(1, 4, 2, 5);
        f.Work.Add(new WorkAhead { Id = 4, Finish = 240, Late = false, Threatened = true });
        f.Work.Add(new WorkAhead { Id = 5, Finish = 240, Late = true });
        List<RoleShort> list = TodoShortRun(s, f);
        Check(!TodoShortOf(list, ShortRole.Builders).Harm && TodoShortOf(list, ShortRole.Designers).Harm,
            "todo short harm: a shortage is harm when the contract it is because of is already late, not when it is only threatened");
        var soft = TodoShortFirm(FirmKind.Software, new SectorTeam { People = 9, Builders = 5, Support = 1 });
        soft.Customers = 2000;
        soft.SupportNeeded = 3;
        List<RoleShort> gaps = TodoShortRun(soft, TodoShortForecast());
        Check(TodoShortOf(gaps, ShortRole.Support).Harm && !TodoShortOf(gaps, ShortRole.Reliability).Harm && !TodoShortOf(gaps, ShortRole.Security).Harm && !TodoShortOf(gaps, ShortRole.Testers).Harm
            && !TodoShortOf(gaps, ShortRole.Sellers).Harm, "todo short harm: too little support makes customers leave faster, the other roles are lacking but not harmful by the rules");
    }

    // Builders have no need of their own; only when no product still being built gets any points (the owner's own hours count) is one builder missing.
    private static void TodoShortNobody()
    {
        var s = TodoShortFirm(FirmKind.Software, new SectorTeam { People = 2, Sellers = 1, Support = 1 });
        Forecast f = TodoShortForecast();
        f.Products.Add(new ProductAhead { Id = 31, Next = -1, Launch = -1 });
        RoleShort r = TodoShortOf(TodoShortRun(s, f), ShortRole.Builders);
        Check(r != null && r.Count == 1 && r.Product == 31 && r.Contract == 0 && !r.Harm, "todo short nobody: a product that gets no points and has no builders lacks one, named by the product");
        s.Team.Ml = 1;
        Check(TodoShortOf(TodoShortRun(s, f), ShortRole.Builders) == null, "todo short nobody: an ML person builds");
        s.Team.Ml = 0;
        f.Products[0] = new ProductAhead { Id = 31, Next = 220, Launch = -1, PerDay = 6 };
        Check(TodoShortOf(TodoShortRun(s, f), ShortRole.Builders) == null, "todo short nobody: with no builders but points for a product (the owner builds) none is missing");
        f.Products.Add(new ProductAhead { Id = 32, Next = -1, Launch = -1 });
        Check(TodoShortOf(TodoShortRun(s, f), ShortRole.Builders) == null, "todo short nobody: one product with points is enough");
        f.Products[0] = new ProductAhead { Id = 31, Next = -1, Launch = -1, Finished = true };
        RoleShort other = TodoShortOf(TodoShortRun(s, f), ShortRole.Builders);
        Check(other != null && other.Product == 32, "todo short nobody: a product with nothing left to build is passed over for one that is not");
        f.Products.RemoveAt(1);
        Check(TodoShortOf(TodoShortRun(s, f), ShortRole.Builders) == null, "todo short nobody: nothing left to build needs no builder");
        f.Products[0] = new ProductAhead { Id = 31, Next = -1, Launch = -1 };
        f.Known = false;
        Check(TodoShortOf(TodoShortRun(s, f), ShortRole.Builders) == null, "todo short nobody: before the usual week is known the points are not known either, so nothing is said");
        f.Known = true;
        var h = new HiringFile();
        h.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer));
        h.Applicants.Add(TodoShortApplicant(1, 1, ApplyStage.Accepted, 215));
        Check(TodoShortOf(TodoShortRun(s, f, h), ShortRole.Builders) == null, "todo short nobody: with a builder accepted somebody builds soon");
        f.Short.Builders = 2;
        f.Short.Because = 9;
        RoleShort both = TodoShortOf(TodoShortRun(s, f), ShortRole.Builders);
        Check(both.Count == 2 && both.Product == 31 && both.Contract == 9, "todo short nobody: with the forecast short as well it is the forecast's number, named by both");
    }

    // The forecast's own words for it: an owner who builds alone gives the product points, a firm with nobody gives none, and what has nothing left to build says so.
    private static void TodoShortForecastsIt()
    {
        Func<int, ProductKind, int, bool, ForecastAsk> make = (own, kind, features, sector) =>
        {
            ForecastAsk a = TodoAsk(TodoFirm(own, 0, 0, 0, 0, own), 212, 0, 0);
            a.Sector = sector;
            a.Firms.Products.Add(TodoProduct(5, kind, 100, features, 0));
            return a;
        };
        var s = TodoShortFirm(FirmKind.Software, new SectorTeam { People = 1, Sellers = 1, Support = 1 });
        Forecast alone = FirmForecast.Run(make(8, ProductKind.Saas, 3, false));
        Check(alone.Products[0].PerDay > 0 && !alone.Products[0].Finished && TodoShortOf(TodoShortRun(s, alone), ShortRole.Builders) == null,
            "todo short forecasts it: the owner's own hours give a product points, so no builder is missing");
        Forecast nobody = FirmForecast.Run(make(0, ProductKind.Saas, 3, false));
        RoleShort missing = TodoShortOf(TodoShortRun(s, nobody), ShortRole.Builders);
        Check(nobody.Products[0].PerDay == 0 && missing != null && missing.Product == 5, "todo short forecasts it: with nobody's points the product is the one shortage");
        Forecast full = FirmForecast.Run(make(0, ProductKind.Saas, FirmsCatalogue.FeaturesMost, false));
        Check(full.Products[0].Finished && TodoShortOf(TodoShortRun(s, full), ShortRole.Builders) == null, "todo short forecasts it: a product at its limit of features has nothing left to build");
        Forecast sector = FirmForecast.Run(make(0, ProductKind.Saas, FirmsCatalogue.FeaturesMost, true));
        Check(!sector.Products[0].Finished, "todo short forecasts it: under the sector there is no limit of 24 features, a product always has a next one");
        ForecastAsk game = make(0, ProductKind.Game, 0, false);
        game.Firms.Products[0].Stage = 1;
        Forecast sold = FirmForecast.Run(game);
        ForecastAsk building = make(0, ProductKind.Game, 0, false);
        Check(sold.Products[0].Finished && !FirmForecast.Run(building).Products[0].Finished && TodoShortOf(TodoShortRun(s, sold), ShortRole.Builders) == null,
            "todo short forecasts it: a game on sale has nothing left to build, one in the making has");
    }

    // The sector off: builders, designers and support only, from the facts the caller fills; no firm, nothing.
    private static void TodoShortWithoutSector()
    {
        var s = TodoShortFirm(FirmKind.Software, new SectorTeam { People = 9, Builders = 5, Support = 1 });
        s.Customers = 2000;
        s.SupportNeeded = 3;
        Forecast f = TodoShortForecast(2, 9, 1, 8);
        List<RoleShort> off = TodoShortRun(s, f, sector: false);
        Check(off.Count == 3 && off[0].Role == ShortRole.Builders && off[1].Role == ShortRole.Designers && off[2].Role == ShortRole.Support && off[2].Count == 2
            && off[0].Place == "todo" && off[0].Firm == "Todo Ltd",
            "todo short without sector: builders, designers and support are said, the other four roles are left out (" + off.Count + ")");
        List<RoleShort> on = TodoShortRun(s, f, sector: true);
        Check(on.Count == 7 && on[2].Role == ShortRole.Support, "todo short without sector: with the sector on all seven show, the first three the same");
        var into = new List<RoleShort>();
        TechShort.Of(null, true, f, null, null, false, 210, into);
        TechShort.Of(null, false, f, null, null, false, 210, into);
        TechShort.Of(s, false, null, null, null, false, 210, into);
        Check(into.Count == 0, "todo short without sector: with no firm or no forecast nothing is said, and nothing fails");
    }
}
