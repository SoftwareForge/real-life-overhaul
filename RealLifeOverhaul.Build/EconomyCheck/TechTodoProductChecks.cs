using System;
using System.Collections.Generic;
using RealLifeOverhaul.Tech;

// The to do list's rows of products, a studio's games and the data register (Tech/Todo/TodoProducts). Each state on the border day on and off. Run with --tech-todo.
internal static partial class Program
{
    private static void TodoProductRows()
    {
        TodoReady();
        TodoReadyModel();
        TodoReadyGame();
        TodoNoProduct();
        TodoRegister();
        TodoMilestone();
        TodoConcept();
        TodoPlaytest();
        TodoNobodyBuilds();
        TodoTickets();
        TodoBonus();
        TodoBonusAnswered();
    }

    // A studio with one game: a product of kind game with its game's record.
    private static TodoWorld TodoStudio(int engineering, int builders, out GameDev g, GamePhase phase = GamePhase.Production)
    {
        TodoWorld w = TodoWorldOf(FirmKind.Games, engineering, builders);
        w.Studio = new StudioFile { Seed = 3 };
        g = new GameDev { Id = 900, Place = "todo", Phase = (int)phase, Work = 1000, Plan = 1000, Done = 400, Budget = 10000000 };
        w.Studio.Games.Add(g);
        Product p = w.Firms.Products[0];
        p.Name = "Starfall";
        p.Stage = phase >= GamePhase.Live ? 1 : 0;
        w.Places[0].StudioPoints = 20;
        return w;
    }

    private static void TodoReady()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Software, 16, 2);
        Product p = w.Firms.Products[0];
        p.Stage = 0;
        p.Features = FirmsCatalogue.LaunchFeatures;
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.ReadyToLaunch, "900");
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Launch, TodoAct.Open) && t.Urgency == TodoUrgency.Later && t.Day == -1 && t.Main.Pick == "prod:900" && t.Tab == TodoRules.TabProducts
            && TodoSays(t, "what_ready", "Ledgerly"), "todo ready: launched right from the list (" + TodoTold(t) + ")");
        p.Features--;
        Check(TodoBuild(w).Tasks.Count == 0, "todo ready: none a feature before");
        p.Features++;
        p.Stage = 1;
        Check(TodoBuild(w).Tasks.Count == 0, "todo ready: none once it is on sale");
    }

    private static void TodoReadyModel()
    {
        TodoWorld w = TodoWorldOf(FirmKind.AiLab, 16, 2);
        Product p = w.Firms.Products[0];
        p.Stage = 0;
        p.Features = FirmsCatalogue.LaunchFeatures;
        SessionWait s = TodoWaits(w, "firm_launch");
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.ReadyToLaunch, "900");
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Launch, TodoAct.Desk) && t.Other.Pick == "firm_launch", "todo ready: a model and its launch at the desk are one row (" + TodoIds(list) + ")");
        s.DesksMissing = 2;
        list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && TodoIs(list.Tasks[0], TodoAct.Launch, TodoAct.Open), "todo ready: without desks for it the launch is still one row");
        s.DesksMissing = 0;
        s.Delegated = true;
        s.Manager = "Anna Reyes";
        list = TodoBuild(w);
        Check(list.Tasks.Count == 0 && list.Handled == 1, "todo ready: the manager at work launches it at the desk: counted, no row (" + TodoIds(list) + ")");
        // a model on sale whose new generation can be shown: only the session speaks of it
        s.Delegated = false;
        p.Stage = 1;
        list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && list.Tasks[0].Kind == TodoKind.SessionDue, "todo ready: a model on sale has the meeting's own row (" + TodoIds(list) + ")");
    }

    private static void TodoReadyGame()
    {
        TodoWorld w = TodoStudio(16, 2, out GameDev g, GamePhase.Ready);
        g.CertUntil = TodoDay;
        TodoList list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && TodoIs(TodoFind(list, TodoKind.ReadyToLaunch, "900"), TodoAct.Launch, TodoAct.Open),
            "todo ready: a game whose certification is through (" + TodoIds(list) + ")");
        g.CertUntil = TodoDay + 1;
        Check(TodoBuild(w).Tasks.Count == 0, "todo ready: none while it is being certified");
        g.CertUntil = 0;
        g.ReleaseDay = TodoDay + 1;
        Check(TodoBuild(w).Tasks.Count == 0, "todo ready: none with a release day ahead");
        g.ReleaseDay = TodoDay;
        TechTask t = TodoFind(TodoBuild(w), TodoKind.ReadyToLaunch, "900");
        Check(t != null && TodoSays(t, "about_ready") && TodoSays(t, "leave_ready"), "todo ready: on the release day it is one (" + TodoTold(t) + ")");
        g.Early = true;
        g.Launched = TodoDay - 60;
        w.Firms.Products[0].Stage = 1;
        t = TodoFind(TodoBuild(w), TodoKind.ReadyToLaunch, "900");
        Check(TodoIs(t, TodoAct.Launch, TodoAct.Open) && TodoSays(t, "about_ready_early", "Starfall") && TodoSays(t, "leave_ready_early", "75%"),
            "todo ready: a game in early access already sells, and its full release waits (" + TodoTold(t) + ")");
    }

    private static void TodoNoProduct()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Software, 16, 2);
        w.Firms.Products.Clear();
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.NoProduct);
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Open) && t.Urgency == TodoUrgency.Later && t.Main.Pick == "newprod:todo" && t.Main.Tab == TodoRules.TabProducts,
            "todo no product: the button opens the choice of a new one (" + TodoTold(t) + ")");
        w.Firms.Products.Add(new Product { Id = 1, Place = "todo", Stage = 2 });
        Check(TodoBuild(w).Tasks.Count == 1, "todo no product: a withdrawn one is none");
        w.Firms.Products[0].Stage = 0;
        Check(TodoBuild(w).Tasks.Count == 0, "todo no product: one being built is one");
        w.Firms.Products.Clear();
        w.Places[0].Firm.Team = default(SectorTeam);
        Check(TodoFind(TodoBuild(w), TodoKind.NoProduct) == null, "todo no product: none at a firm without people");
        TodoWorld games = TodoWorldOf(FirmKind.Games, 16, 2);
        games.Firms.Products.Clear();
        Check(TodoSays(TodoFind(list, TodoKind.NoProduct), "leave_noproduct_work") && TodoSays(TodoFind(TodoBuild(games), TodoKind.NoProduct), "leave_noproduct"),
            "todo no product: a firm that takes contracts lives from them, a studio earns nothing");
        Check(TodoBuild(TodoWorldOf(FirmKind.Design, 16, 2)).Tasks.Count == 0, "todo no product: none at a firm that makes none");
        w = TodoWorldOf(FirmKind.Software, 16, 2);
        w.Firms.Products.Clear();
        for (int i = 0; i < FirmsCatalogue.ProductsMost; i++)
        {
            w.Firms.Products.Add(new Product { Id = i + 1, Place = "elsewhere", Stage = 1 });
        }
        Check(TodoFind(TodoBuild(w), TodoKind.NoProduct) != null, "todo no product: still asked with many products at the other firms, as the limit is each firm's own");
    }

    private static void TodoRegister()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Software, 16, 2);
        Firm f = w.Places[0].File;
        f.RegisteredUntil = TodoDay + 7;
        TechTask t = TodoFind(TodoBuild(w), TodoKind.Register, "ending");
        Check(TodoIs(t, TodoAct.Register) && t.Urgency == TodoUrgency.Later && t.Day == TodoDay + 7 && !t.Late && TodoSays(t, "about_register", "$" + FirmsCatalogue.RegisterFee / 100),
            "todo register: ends in seven days (" + TodoTold(t) + ")");
        f.RegisteredUntil++;
        Check(TodoBuild(w).Tasks.Count == 0, "todo register: none eight days before");
        f.RegisteredUntil = TodoDay + 1;
        Check(TodoFind(TodoBuild(w), TodoKind.Register, "ending") != null, "todo register: still ending on the day before");
        f.RegisteredUntil = TodoDay;
        TodoList list = TodoBuild(w);
        t = TodoFind(list, TodoKind.Register, "ended");
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Register) && t.Urgency == TodoUrgency.Later && TodoSays(t, "what_register_ended") && TodoSays(t, "leave_register"),
            "todo register: ended, as another row than the one before (" + TodoTold(t) + ")");
        f.RegisteredUntil = 0;
        t = TodoFind(TodoBuild(w), TodoKind.Register, "ended");
        Check(t != null && t.Day == -1 && !t.Late && TodoSays(t, "what_register_never"), "todo register: a firm that never joined is not late (" + TodoTold(t) + ")");
    }

    private static void TodoMilestone()
    {
        TodoWorld w = TodoStudio(16, 2, out GameDev g);
        g.Milestone = 0;
        g.MilestoneDay = TodoDay - 9;
        Check(TodoBuild(w).Tasks.Count == 0, "todo milestone: no row while the review cannot be held");
        SessionWait s = TodoWaits(w, "studio_milestone", false, "Anna Reyes");
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.Milestone, "900");
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Desk, TodoAct.HandSession) && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay && t.Tab == TodoRules.TabProducts && t.Pick == "prod:900"
            && TodoSays(t, "who_either", "Anna Reyes") && TodoSays(t, "how_session", "25") && TodoSays(t, "hand_note") && TodoSays(t, "leave_milestone", (TodoDay + 1).ToString()),
            "todo milestone: one row with its review, on the last day before the team goes on by itself (" + TodoTold(t) + ")");
        Check(StudioRules.Lapsed(g, TodoDay + 1) && !StudioRules.Lapsed(g, TodoDay), "todo milestone: that is the studio's own last day");
        s.DesksMissing = 2;
        list = TodoBuild(w);
        t = list.Tasks[0];
        Check(list.Tasks.Count == 1 && t.Kind == TodoKind.Milestone && t.Main.Key == "reallife_todo_office" && TodoSays(t, "about_nodesks", "2") && TodoSays(t, "how_desks"),
            "todo milestone: desks missing for it are said in its row (" + TodoTold(t) + ")");
        s.DesksMissing = 0;
        s.Delegated = true;
        list = TodoBuild(w);
        Check(list.Tasks.Count == 0 && list.Handled == 1, "todo milestone: the manager at work holds it");
        s.Manager = null;
        t = TodoFind(TodoBuild(w), TodoKind.Milestone, "900");
        Check(TodoIs(t, TodoAct.Desk) && TodoSays(t, "who_away"), "todo milestone: the manager is not at work, so it is a row that says so (" + TodoTold(t) + ")");
        g.Milestone = -1;
        w.Sessions.Clear();
        Check(TodoBuild(w).Tasks.Count == 0, "todo milestone: none once it was held");
    }

    private static void TodoConcept()
    {
        TodoWorld w = TodoStudio(16, 2, out GameDev g);
        w.Studio.Drafts.Add(new GameDraft { Place = "todo", Name = "Moonlit" });
        Check(TodoBuild(w).Tasks.Count == 0, "todo concept: no row while the pitch cannot be held");
        TodoWaits(w, "studio_pitch");
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.ConceptWaits);
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Desk) && t.Urgency == TodoUrgency.Later && t.Pick == "newprod:todo", "todo concept: one row with its pitch (" + TodoTold(t) + ")");
        w.Sessions.Clear();
        w.Desks = false;
        t = TodoFind(TodoBuild(w), TodoKind.ConceptWaits);
        Check(TodoIs(t, TodoAct.Open) && t.Main.Pick == "newprod:todo" && t.Main.Tab == TodoRules.TabProducts, "todo concept: without desk sessions it is approved on its page (" + TodoTold(t) + ")");
        w.Studio.Drafts.Clear();
        Check(TodoBuild(w).Tasks.Count == 0, "todo concept: none without one");
        w.Firms.Products.Clear();
        w.Studio.Games.Clear();
        w.Studio.Drafts.Add(new GameDraft { Place = "todo" });
        list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && list.Tasks[0].Kind == TodoKind.ConceptWaits, "todo concept: a studio with nothing but a concept does not also have no product (" + TodoIds(list) + ")");
    }

    private static void TodoPlaytest()
    {
        TodoWorld w = TodoStudio(16, 2, out GameDev g);
        g.Hidden = 200;
        Check(StudioRules.PlaytestWorth(g) && TodoBuild(w).Tasks.Count == 0, "todo playtest: no row while it cannot be held");
        TodoWaits(w, "studio_playtest");
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.Playtest, "900");
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Desk) && t.Urgency == TodoUrgency.Later, "todo playtest: one row with its session (" + TodoTold(t) + ")");
        g.Hidden = 0;
        list = TodoBuild(w);
        Check(TodoCountOf(list, TodoKind.Playtest) == 0, "todo playtest: none when few bugs hide in it (" + TodoIds(list) + ")");
    }

    private static void TodoNobodyBuilds()
    {
        TodoWorld w = TodoStudio(0, 0, out GameDev g);
        w.Places[0].Firm.Team.People = 1;
        w.Places[0].StudioPoints = 0;
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.NobodyBuilds);
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.NewAd, TodoAct.Open) && t.Urgency == TodoUrgency.Now && t.Ongoing && t.Pick == "prod:900" && TodoSays(t, "what_nobodybuilds", "Starfall"),
            "todo nobody builds: one row for the game, and none beside it for the missing engineer (" + TodoTold(t) + "; " + TodoIds(list) + ")");
        w.Places[0].StudioPoints = -1;
        Check(TodoFind(TodoBuild(w), TodoKind.NobodyBuilds) == null, "todo nobody builds: not known before the first day since loading");
        w.Places[0].StudioPoints = 1;
        Check(TodoFind(TodoBuild(w), TodoKind.NobodyBuilds) == null, "todo nobody builds: a point is somebody");
        w.Places[0].StudioPoints = 0;
        g.Phase = (int)GamePhase.Ready;
        g.CertUntil = TodoDay + 9;
        Check(TodoFind(TodoBuild(w), TodoKind.NobodyBuilds) == null, "todo nobody builds: a finished game needs nobody");
        g.Phase = (int)GamePhase.Production;
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 205, 219));
        t = TodoFind(TodoBuild(w), TodoKind.NobodyBuilds);
        Check(t != null && t.Urgency == TodoUrgency.UnderWay && TodoIs(t, TodoAct.Applicants, TodoAct.Open), "todo nobody builds: under way with an ad out (" + TodoTold(t) + ")");
        w = TodoStudio(16, 2, out g);
        w.Places[0].StudioPoints = 0;
        Check(TodoBuild(w).Tasks.Count == 0, "todo nobody builds: after a day off the people of a usual day still build");
        w.Places[0].Firm.Team = new SectorTeam { People = 1 };
        Array.Clear(w.Places[0].File.Week.Days, 0, 7);
        Check(TodoFind(TodoBuild(w), TodoKind.NobodyBuilds) == null, "todo nobody builds: nothing is said before the first working day");
    }

    private static void TodoTickets()
    {
        TodoWorld w = TodoStudio(16, 2, out GameDev g, GamePhase.Live);
        w.Places[0].Firm.Team.Support = 1;
        w.Places[0].StudioTickets = StudioRules.Answers(1);
        Check(TodoBuild(w).Tasks.Count == 0, "todo tickets: none while the people there answer them all");
        w.Places[0].StudioTickets++;
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.TicketsUnanswered);
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.NewAd) && t.Urgency == TodoUrgency.Now && t.Ongoing && t.Main.Arg == TalentCatalogue.CustomerSuccess && t.Tab == TodoRules.TabRoles
            && TodoSays(t, "about_tickets", "61", "60"), "todo tickets: one more than they can answer (" + TodoTold(t) + ")");
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.CustomerSuccess, 205, 219));
        t = TodoFind(TodoBuild(w), TodoKind.TicketsUnanswered);
        Check(t.Urgency == TodoUrgency.UnderWay && TodoIs(t, TodoAct.Applicants) && TodoSays(t, "under_ad", "219"), "todo tickets: under way with an ad out (" + TodoTold(t) + ")");
        w.Hiring.Ads[0].To = 210;
        w.Hiring.Applicants.Add(TodoShortApplicant(1, 1, ApplyStage.Accepted, 214));
        t = TodoFind(TodoBuild(w), TodoKind.TicketsUnanswered);
        Check(t.Urgency == TodoUrgency.UnderWay && TodoSays(t, "under_starts", "214"), "todo tickets: under way while the one needed has still to start (" + TodoTold(t) + ")");
    }

    private static void TodoBonus()
    {
        TodoWorld w = TodoStudio(16, 2, out GameDev g, GamePhase.Live);
        g.Launched = TodoDay - 89;
        g.Score = StudioCatalogue.HitScore;
        g.Net = 900000000;
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.HitBonus, "900");
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Bonus, TodoAct.Bonus, TodoAct.Bonus) && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay && t.Main.Pick == "prod:900"
            && t.Main.Arg == 1 && t.Other.Arg == 2 && t.Refuse.Arg == 0, "todo bonus: both levels and none, up to the day before it is paid (" + TodoTold(t) + ")");
        Check(Array.IndexOf(t.Main.Pairs, "5%") > 0 && Array.IndexOf(t.Other.Pairs, "10%") > 0 && !StudioRules.BonusDue(g, TodoDay) && StudioRules.BonusDue(g, TodoDay + 1),
            "todo bonus: the buttons say how much, the day is the studio's own");
        g.Score = StudioCatalogue.HitScore - 1;
        g.Net = 0;
        Check(TodoBuild(w).Tasks.Count == 0, "todo bonus: none for a game that is no hit");
        g.Score = StudioCatalogue.HitScore;
        g.Bonus = 1;
        Check(TodoBuild(w).Tasks.Count == 0, "todo bonus: none with a level set on the game's page");
        g.Bonus = 0;
        g.BonusDone = true;
        Check(TodoBuild(w).Tasks.Count == 0, "todo bonus: none once the day has passed");
    }

    // "No bonus" is an answer too: it is kept, and saved as the last of the game's record.
    private static void TodoBonusAnswered()
    {
        TodoWorld w = TodoStudio(16, 2, out GameDev g, GamePhase.Live);
        g.Launched = TodoDay - 10;
        g.Score = StudioCatalogue.HitScore;
        Check(TodoBuild(w).Tasks.Count == 1, "todo bonus answered: asked before");
        g.BonusAsked = true;
        Check(TodoBuild(w).Tasks.Count == 0, "todo bonus answered: not asked again after no bonus");
        string line = StudioStore.Write(w.Studio);
        Check(StudioStore.Read(line, out int version).Games[0].BonusAsked && version == StudioStore.Version, "todo bonus answered: kept in the save");
        g.BonusAsked = false;
        string without = StudioStore.Write(w.Studio);
        Check(!StudioStore.Read(without, out _).Games[0].BonusAsked, "todo bonus answered: and no answer stays none");
        // an older save's record ends one field sooner
        int at = line.Length - 1;
        while (at > 0 && line[at] == without[without.Length - line.Length + at])
        {
            at--;
        }
        Check(line.Length == without.Length && line[at] == '1' && without[at] == '0', "todo bonus answered: one field tells them apart");
        string old = line.Remove(at - 1, 2);
        StudioFile back = StudioStore.Read(old, out _);
        Check(back.Games.Count == 1 && !back.Games[0].BonusAsked && back.Games[0].Daily == g.Daily && back.Games[0].Launched == g.Launched,
            "todo bonus answered: a save from before has no answer and loses nothing");
        string desk = ModSource(@"Tech\TechDirector.StudioDesk.cs");
        int bonus = desk.IndexOf("case StudioAct.Bonus:", StringComparison.Ordinal), next = desk.IndexOf("case StudioAct.Leads:", StringComparison.Ordinal);
        Check(bonus > 0 && next > bonus && desk.Substring(bonus, next - bonus).Contains("g.BonusAsked = true;", StringComparison.Ordinal), "todo bonus answered: the game's page answers it too");
    }
}
