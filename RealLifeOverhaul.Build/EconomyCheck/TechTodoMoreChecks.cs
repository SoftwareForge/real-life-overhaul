using System;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// The to do list's rows of the people at the firms (Tech/Todo/TodoPeople): raises, rivals' offers, what the game itself asks in Contacts, promotions, burnout, no
// desk or shift, and who leaves; and what a firm's manager takes over. Each state on the border day on and off. Run with --tech-todo.
internal static partial class Program
{
    private static void TodoMoreRows()
    {
        foreach ((string name, Action run) in new (string, Action)[]
        {
            ("raise", TodoRaise), ("rival offer", TodoRivalOffer), ("game offer", TodoGameOffer), ("complaint", TodoComplaint), ("manager away", TodoManagerAway), ("agree limit", TodoAgreeLimit),
            ("manager's rule", TodoManagerRule), ("promotion", TodoPromotion), ("burnout", TodoBurnout), ("no seat", TodoNoSeat), ("leaving", TodoLeaving), ("replaced", TodoReplaced),
            ("picks", TodoPicks), ("applicants", TodoApplicantRows), ("cannot start", TodoCannotStart), ("counter offer", TodoCounterOffer), ("rival bid", TodoRivalBid),
            ("empty ad", TodoEmptyAd), ("hiring manager", TodoHiringManager), ("centre's hiring", TodoCentreHiring),
            ("board question", TodoBoardQuestion), ("demand", TodoDemand), ("loan", TodoLoan), ("target", TodoTarget), ("term sheet", TodoTermSheet), ("round", TodoRound), ("bake-off", TodoBake),
            ("sale", TodoSale), ("buyer", TodoBuyer), ("listing", TodoListing), ("contract", TodoSoldContract), ("startups", TodoStartupRows),
            ("centre down", TodoCentreDown), ("review", TodoReview), ("cloud", TodoCloudRows), ("technicians", TodoTechnicians), ("growth", TodoGrowth)
        })
        {
            try
            {
                run();
            }
            catch (Exception e)
            {
                Check(false, "todo " + name + ": " + e.GetType().Name + " " + e.Message);   // the others still run
            }
        }
    }

    // One of the people at the firm, with nothing open.
    private static TodoPerson TodoStaff(TodoWorld w, string id, int role = TalentCatalogue.SoftwareEngineer, string place = "todo")
    {
        var m = new TodoPerson { Name = "Kim " + id, Main = 40, File = new Profile { Id = id, Role = role, Level = 1, Place = place, LevelDay = TodoDay } };
        w.People.Add(m);
        return m;
    }

    private static TodoWorld TodoPeopleWorld(out Profile p)
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2);
        p = TodoStaff(w, "e1").File;
        return w;
    }

    private static void TodoNamed(TodoWorld w, int duties, string away = null)
    {
        w.Places[0].Post = new ManagerPost { Place = "todo", Id = "boss", Name = "Anna Reyes", Duties = duties };
        w.Places[0].ManagerName = "Anna Reyes";
        w.Places[0].ManagerAway = away;
    }

    private static void TodoRaise()
    {
        TodoWorld w = TodoPeopleWorld(out Profile p);
        Check(TodoBuild(w).Tasks.Count == 0, "todo raise: somebody with nothing open has no row");
        p.RaiseAsk = 500;
        p.AskEnd = TodoDay + 7;
        TechTask t = TodoFind(TodoBuild(w), TodoKind.Raise, "e1");
        Check(TodoIs(t, TodoAct.GiveRise, TodoAct.Person, TodoAct.RefuseRise) && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay + 6 && t.Main.Arg == 500 && t.Main.Pick == "pro:e1"
            && t.Refuse.Pick == "pro:e1" && t.Other.Pick == "pro:e1" && t.Tab == TodoRules.TabRoles && t.Names[0] == "Kim e1" && TodoSays(t, "what_raise", "Kim e1", "5%")
            && TodoSays(t, "leave_raise", (TodoDay + 6).ToString()) && TodoSays(t, "who_you"), "todo raise: given or refused right from the list, to the day before it counts as refused ("
            + TodoTold(t) + ")");
        p.RecognisedDay = TodoDay - WageRules.PeriodDays + 1;
        t = TodoFind(TodoBuild(w), TodoKind.Raise, "e1");
        Check(TodoIs(t, TodoAct.Person, null, TodoAct.RefuseRise) && t.Main.Pick == "pro:e1" && TodoSays(t, "raise_soon", "Kim e1", WageRules.PeriodDays.ToString()),
            "todo raise: so soon after the last one it is not given from the list, the page opens and the row says why (" + TodoTold(t) + ")");
        p.RecognisedDay--;
        t = TodoFind(TodoBuild(w), TodoKind.Raise, "e1");
        Check(TodoIs(t, TodoAct.GiveRise, TodoAct.Person, TodoAct.RefuseRise) && !TodoSays(t, "raise_soon"), "todo raise: from the day a rise may be given again it is (" + TodoTold(t) + ")");
        p.AskEnd = TodoDay + 1;
        Check(TodoFind(TodoBuild(w), TodoKind.Raise, "e1")?.Day == TodoDay, "todo raise: tomorrow's morning refuses it, so today is the last day");
        p.AskEnd = 0;
        t = TodoFind(TodoBuild(w), TodoKind.Raise, "e1");
        Check(t != null && t.Day == -1 && TodoSays(t, "leave_raise_free"), "todo raise: an old save's request with no end has no day (" + TodoTold(t) + ")");
        p.Place = "a shop";
        Check(TodoBuild(w).Tasks.Count == 0, "todo raise: none of people at a business that is no tech firm");
    }

    private static void TodoRivalOffer()
    {
        TodoWorld w = TodoPeopleWorld(out Profile p);
        p.PoachBp = 1500;
        p.PoachDay = TodoDay;
        p.PoachBy = "Vector";
        p.RaiseAsk = 500;
        p.AskEnd = TodoDay + 5;
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.RivalOffer, "e1");
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.MatchRival, TodoAct.Person, TodoAct.LetGo) && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay && t.Main.Pick == "pro:e1"
            && TodoSays(t, "about_rivaloffer", "Vector", "15%"), "todo rival offer: one row on its last day; the raise asked for waits behind it, as on their page (" + TodoTold(t) + ")");
        p.PoachBy = string.Empty;
        Check(TodoSays(TodoFind(TodoBuild(w), TodoKind.RivalOffer, "e1"), "about_rivaloffer", "reallife_todo_a_rival"), "todo rival offer: a rival whose name was not kept is called a rival");
        w.Day++;
        list = TodoBuild(w);
        Check(TodoCountOf(list, TodoKind.RivalOffer) == 0 && TodoCountOf(list, TodoKind.Raise) == 1, "todo rival offer: none the day after (" + TodoIds(list) + ")");
    }

    private static void TodoGameOffer()
    {
        TodoWorld w = TodoPeopleWorld(out Profile p);
        p.GameOffer = true;
        TechTask t = TodoFind(TodoBuild(w), TodoKind.GameOffer, "e1");
        Check(TodoIs(t, TodoAct.Person) && t.Main.Pick == "pro:e1" && t.Urgency == TodoUrgency.Decide && t.Day == -1 && TodoSays(t, "who_contacts") && TodoSays(t, "what_gameoffer", "Kim e1"),
            "todo game offer: answered in Contacts, the button opens their page (" + TodoTold(t) + ")");
        p.PoachBp = 1500;
        p.PoachDay = TodoDay + 2;
        TodoList list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && list.Tasks[0].Kind == TodoKind.GameOffer, "todo game offer: it alone decides while the sector's own offer is open too (" + TodoIds(list) + ")");
        p.PoachBp = 0;
        p.NoticeEnd = TodoDay + 3;
        p.Leaving = (int)LeaveKind.Poached;
        list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && list.Tasks[0].Kind == TodoKind.GameOffer, "todo game offer: it calls a notice for the sector's offer off (" + TodoIds(list) + ")");
        p.Leaving = (int)LeaveKind.BurntOut;
        list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && list.Tasks[0].Kind == TodoKind.Leaving, "todo game offer: any other notice stands (" + TodoIds(list) + ")");
    }

    private static void TodoComplaint()
    {
        TodoWorld w = TodoPeopleWorld(out Profile p);
        string[] about = { null, "mood", "skill", "idle", "demands", "other" };
        for (int i = 1; i < about.Length; i++)
        {
            p.Gripe = i;
            TechTask t = TodoFind(TodoBuild(w), TodoKind.GameComplaint, "e1");
            Check(TodoIs(t, TodoAct.Person) && t.Urgency == TodoUrgency.Decide && TodoSays(t, "who_contacts") && TodoSays(t, "about_gripe_" + about[i], "Kim e1"),
                "todo complaint: " + i + " says what it is about (" + TodoTold(t) + ")");
        }
        p.Gripe = 0;
        Check(TodoBuild(w).Tasks.Count == 0, "todo complaint: none without one");
    }

    private static void TodoManagerAway()
    {
        TodoWorld w = TodoPeopleWorld(out Profile p);
        p.RaiseAsk = 500;
        p.AskEnd = TodoDay + 2;
        Profile b = TodoStaff(w, "e2").File;
        b.PoachBp = TalentCatalogue.PoachPremiumBp;
        b.PoachDay = TodoDay + 1;
        TodoNamed(w, FirmManagerCatalogue.DutyRaises);
        TodoList list = TodoBuild(w);
        Check(list.Tasks.Count == 0 && list.Handled == 2, "todo manager away: at work with the duty the manager answers both tomorrow: counted, no rows (" + TodoIds(list) + ", " + list.Handled + ")");
        foreach (string away in new[] { TodoPeople.AwaySick, TodoPeople.AwayNotice, TodoPeople.AwayGone })
        {
            w.Places[0].ManagerAway = away;
            list = TodoBuild(w);
            TechTask raise = TodoFind(list, TodoKind.Raise, "e1"), offer = TodoFind(list, TodoKind.RivalOffer, "e2");
            string key = away.Substring("reallife_todo_".Length);
            Check(list.Handled == 0 && TodoSays(raise, key, "Anna Reyes") && raise.Who.Key == away && TodoSays(offer, key, "Anna Reyes") && offer.Who.Key == away,
                "todo manager away: " + key + ": rows that say why (" + TodoTold(raise) + "; " + TodoTold(offer) + ")");
        }
        w.Places[0].ManagerAway = null;
        p.AskEnd = TodoDay + 1;
        b.PoachDay = TodoDay;
        list = TodoBuild(w);
        Check(list.Handled == 0 && list.Tasks.Count == 2 && TodoSays(list.Tasks[0], "who_you"), "todo manager away: on the last day the manager's morning would come too late: rows ("
            + TodoIds(list) + ")");
        p.AskEnd = TodoDay + 2;
        b.PoachDay = TodoDay + 1;
        w.Places[0].Post.Duties = FirmManagerCatalogue.DutiesAll & ~FirmManagerCatalogue.DutyRaises;
        Check(TodoBuild(w).Handled == 0, "todo manager away: nothing is counted without the duty");
        w.Places[0].Post.Duties = FirmManagerCatalogue.DutyRaises;
        w.Places[0].Post.Id = "e1";
        list = TodoBuild(w);
        Check(list.Handled == 1 && TodoFind(list, TodoKind.Raise, "e1") != null, "todo manager away: the manager's own raise is the player's to answer (" + TodoIds(list) + ")");
    }

    private static void TodoAgreeLimit()
    {
        TodoWorld w = TodoPeopleWorld(out Profile p);
        p.RaiseAsk = FirmManagerCatalogue.RaiseCeilingBp;
        p.AskEnd = TodoDay + 7;
        TodoNamed(w, FirmManagerCatalogue.DutyRaises);
        Check(TodoBuild(w).Handled == 1, "todo agree limit: a raise at the manager's limit is theirs");
        p.RaiseAsk++;
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.Raise, "e1");
        Check(list.Handled == 0 && TodoSays(t, "over_limit", "Anna Reyes", "6%") && TodoSays(t, "who_you"), "todo agree limit: over it the row says what they may agree alone (" + TodoTold(t) + ")");
        w.AgreeBp = p.RaiseAsk;
        Check(TodoBuild(w).Handled == 1, "todo agree limit: the player's own limit, where higher, is theirs too");
        w.AgreeBp = 0;
        p.RaiseAsk = 0;
        p.PoachBp = TalentCatalogue.PoachPremiumBp + 1;
        p.PoachDay = TodoDay + 2;
        t = TodoFind(TodoBuild(w), TodoKind.RivalOffer, "e1");
        Check(TodoSays(t, "over_limit", "Anna Reyes", w.Format.Mille(TalentCatalogue.PoachPremiumBp / 10)), "todo agree limit: the same for a rival's offer (" + TodoTold(t) + ")");
    }

    // The one rule the director and the list ask: TechDirector.ManagerHandles said these words before it became FirmManagerRules.Agrees.
    private static void TodoManagerRule()
    {
        int asked = 0, wrong = 0;
        foreach (int duties in new[] { 0, FirmManagerCatalogue.DutyRaises, FirmManagerCatalogue.DutiesAll })
        {
            foreach (string id in new[] { "boss", "e1" })
            {
                foreach (int ask in new[] { 0, 1, 600, 601, 900, 901 })
                {
                    foreach (int limit in new[] { 0, 900 })
                    {
                        foreach (int risen in new[] { -1000, TodoDay - 1 })
                        {
                            for (int there = 0; there < 2; there++)
                            {
                                var post = new ManagerPost { Id = "boss", Duties = duties };
                                var p = new Profile { Id = id, RaiseAsk = ask, RecognisedDay = risen, PoachBp = ask, PoachDay = TodoDay };
                                bool answers = post.Has(FirmManagerCatalogue.DutyRaises) && post.Id != p.Id && there == 1;
                                bool was = answers && p.RaiseAsk > 0 && p.RaiseAsk <= FirmManagerRules.Ceiling(limit) && TalentRules.CanRise(p, TodoDay);
                                bool offer = answers && TalentRules.OfferOpen(p, TodoDay) && FirmManagerRules.Match(p.PoachBp, FirmManagerRules.OfferCeiling(limit));
                                asked++;
                                wrong += was != FirmManagerRules.Agrees(post, there == 1, p, limit, TodoDay) || offer != FirmManagerRules.Matches(post, there == 1, p, false, limit, TodoDay)
                                    || FirmManagerRules.Matches(post, there == 1, p, true, limit, TodoDay) ? 1 : 0;
                            }
                        }
                    }
                }
            }
        }
        Check(wrong == 0 && !FirmManagerRules.Agrees(null, true, new Profile { RaiseAsk = 1 }, 0, TodoDay), "todo manager's rule: the helper answers as the director's own words did (" + wrong + " of "
            + asked + " differ)");
        string director = ModSource(@"Tech\TechDirector.Manager.cs");
        Check(director.Contains("return FirmManagerRules.Agrees(post, ManagerNameAt(p.Place) != null, p, limit, Save.Day);") && director.Contains("FirmManagerRules.Matches(post, true, p, "),
            "todo manager's rule: the director asks the same helper for raises and for rivals' offers");
    }

    private static void TodoPromotion()
    {
        TodoWorld w = TodoPeopleWorld(out Profile p);
        int days = TalentCatalogue.Scaled(TalentCatalogue.PromoteDaysInLevel, w.Year);
        p.Rating = TalentCatalogue.PromoteRating;
        p.LevelDay = TodoDay - days;
        w.People[0].Main = TalentCatalogue.LevelSkillLeast[2];
        TechTask g = TodoBuild(w).Tasks.Count == 1 ? TodoBuild(w).Tasks[0] : null;
        Check(g != null && g.Kind == TodoKind.Promotion && g.Group && g.Count == 1 && g.Urgency == TodoUrgency.Later && TodoIs(g, TodoAct.Person) && g.Main.Pick == "pro:e1" && g.Names[0] == "Kim e1",
            "todo promotion: one row a firm even for one, and it opens their page (" + TodoTold(g) + ")");
        Check(TodoSays(g, "about_promotion", "Kim e1") && g.Parts.Count == 1 && TodoLine(g.Parts[0], "what_promotion", "Kim e1"), "todo promotion: one alone keeps its level and rise to read");
        p.LevelDay++;
        Check(TodoBuild(w).Tasks.Count == 0, "todo promotion: none a day too early at their level");
        p.LevelDay--;
        p.RecognisedDay = TodoDay - 1;
        Check(TodoBuild(w).Tasks.Count == 0, "todo promotion: none while a rise would come too soon, as their page has no button then");
    }

    private static void TodoBurnout()
    {
        TodoWorld w = TodoPeopleWorld(out Profile p);
        p.Burnout = 500;
        TodoStaff(w, "e2").File.Burnout = 700;
        TodoList list = TodoBuild(w);
        TechTask g = list.Tasks.Count == 1 ? list.Tasks[0] : null;
        Check(g != null && g.Kind == TodoKind.Burnout && g.Group && g.Count == 2 && g.Names.Count == 2 && g.Pick == null && g.Picks.Contains("pro:e2") && TodoIs(g, TodoAct.Person)
            && g.Main.Pick == null,
            "todo burnout: one row for both, which opens the team (" + TodoTold(g) + ")");
        Check(g != null && g.About == null && g.Parts.Count == 2 && TodoLine(g.Parts[0], "what_burnout", "Kim e1") && TodoLine(g.Parts[1], "what_burnout", "Kim e2"),
            "todo burnout: of two each has its own line, and the figures of neither stand for both");
        p.Burnout = 499;
        Check(TodoBuild(w).Tasks[0].Count == 1, "todo burnout: not below half");
    }

    private static void TodoNoSeat()
    {
        TodoWorld w = TodoPeopleWorld(out Profile p);
        w.People[0].NoDesk = true;
        TechTask t = TodoFind(TodoBuild(w), TodoKind.NoSeat, "desk:e1");
        Check(TodoIs(t, TodoAct.Desk, TodoAct.Person) && t.Main.Pick == null && t.Main.Place == "todo" && t.Other.Pick == "pro:e1" && t.Urgency == TodoUrgency.Now && t.Ongoing && t.Day == -1
            && TodoSays(t, "what_nodesk", "Kim e1") && TodoSays(t, "who_office"), "todo no seat: no desk is red and leads to the office (" + TodoTold(t) + ")");
        w.People[0].NoDesk = false;
        w.People[0].NoShift = true;
        t = TodoFind(TodoBuild(w), TodoKind.NoSeat, "shift:e1");
        Check(TodoIs(t, TodoAct.Rota, TodoAct.Person) && t.Main.Key == "reallife_tech_button_rota" && TodoSays(t, "what_noshift", "Kim e1") && TodoSays(t, "who_you"),
            "todo no seat: no shift opens the rota ("
            + TodoTold(t) + ")");
        w.Places[0].Firm.Idle = (int)Idle.NoShifts;
        Check(TodoCountOf(TodoBuild(w), TodoKind.NoSeat) == 0, "todo no seat: none where nobody has a shift and the firm's one row says so");
        w.Places[0].Firm.Idle = (int)Idle.NoStations;
        Check(TodoCountOf(TodoBuild(w), TodoKind.NoSeat) == 1, "todo no seat: that the firm lacks desks does not speak for a missing shift");
        w.Places[0].Firm.Idle = 0;
        for (int i = 2; i < 5; i++)
        {
            TodoStaff(w, "e" + i).NoDesk = true;
        }
        TodoList list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && list.Tasks[0].Group && list.Tasks[0].Count == 4 && list.Tasks[0].What.Key == "reallife_todo_noseat_many", "todo no seat: four without either are one row ("
            + TodoIds(list) + ")");
        w.People.RemoveRange(1, 3);
        p.NoticeEnd = TodoDay + 30;
        Check(TodoBuild(w).Tasks.Count == 0, "todo no seat: nobody on notice is given a seat");
    }

    private static void TodoLeaving()
    {
        TodoWorld w = TodoPeopleWorld(out Profile p);
        p.NoticeEnd = TodoDay + 7;
        p.Leaving = (int)LeaveKind.Resigned;
        p.RaiseAsk = 500;
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.Leaving, "e1");
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.NewAd, TodoAct.Person) && t.Main.Arg == TalentCatalogue.SoftwareEngineer && t.Main.Place == "todo" && t.Urgency == TodoUrgency.Now
            && t.Day == TodoDay + 7 && TodoSays(t, "about_leaving", "Kim e1", (TodoDay + 7).ToString()),
            "todo leaving: a week before they go, with the ad for their place, and no other row of theirs ("
            + TodoTold(t) + ")");
        p.NoticeEnd++;
        Check(TodoBuild(w).Tasks.Count == 0, "todo leaving: not earlier");
        p.NoticeEnd = TodoDay;
        Check(TodoFind(TodoBuild(w), TodoKind.Leaving, "e1")?.Day == TodoDay, "todo leaving: to the last day");
        foreach (LeaveKind own in new[] { LeaveKind.LaidOff, LeaveKind.Dismissed })
        {
            p.Leaving = (int)own;
            Check(TodoBuild(w).Tasks.Count == 0, "todo leaving: none for somebody the player sent away, " + own);
        }
    }

    private static void TodoReplaced()
    {
        TodoWorld w = TodoPeopleWorld(out Profile p);
        p.NoticeEnd = TodoDay + 5;
        Profile b = TodoStaff(w, "e2").File;
        b.NoticeEnd = TodoDay + 6;
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 190, 205));
        w.Hiring.Applicants.Add(TodoShortApplicant(1, 1, ApplyStage.Accepted, TodoDay + 3));
        TodoList list = TodoBuild(w);
        TechTask one = TodoFind(list, TodoKind.Leaving, "e1"), two = TodoFind(list, TodoKind.Leaving, "e2");
        Check(one?.Urgency == TodoUrgency.UnderWay && TodoIs(one, TodoAct.Person) && TodoSays(one, "under_starts", (TodoDay + 3).ToString()) && two?.Urgency == TodoUrgency.Now
            && TodoIs(two, TodoAct.NewAd, TodoAct.Person), "todo replaced: one hire who starts covers one of two who leave (" + TodoTold(one) + "; " + TodoTold(two) + ")");
        w.Hiring.Applicants.Clear();
        w.Hiring.Ads[0].To = TodoDay + 1;
        list = TodoBuild(w);
        one = TodoFind(list, TodoKind.Leaving, "e1");
        Check(one?.Urgency == TodoUrgency.UnderWay && TodoIs(one, TodoAct.Applicants, TodoAct.Person) && TodoSays(one, "under_ad"), "todo replaced: under way with an ad out (" + TodoTold(one) + ")");
        w.Hiring.Ads.Clear();
        TodoNamed(w, FirmManagerCatalogue.DutyHire);
        one = TodoFind(TodoBuild(w), TodoKind.Leaving, "e1");
        Check(one?.Urgency == TodoUrgency.UnderWay && TodoIs(one, TodoAct.Person) && TodoSays(one, "under_replace") && TodoSays(one, "who_name", "Anna Reyes"),
            "todo replaced: a manager with the hiring duty fills the place once it is free (" + TodoTold(one) + ")");
        w.Places[0].ManagerAway = TodoPeople.AwaySick;
        Check(TodoFind(TodoBuild(w), TodoKind.Leaving, "e1")?.Urgency == TodoUrgency.Now, "todo replaced: not while the manager is away");
        w.Places[0].Post = null;
        // a role none of the forecast's kinds of people has
        p.Role = TalentCatalogue.ProductManager;
        w.Hiring.Ads.Add(TodoShortJob(2, TalentCatalogue.ProductManager, 205, TodoDay + 4));
        one = TodoFind(TodoBuild(w), TodoKind.Leaving, "e1");
        Check(one?.Urgency == TodoUrgency.UnderWay && TodoIs(one, TodoAct.Applicants, TodoAct.Person) && TodoSays(one, "under_ad", (TodoDay + 4).ToString()),
            "todo replaced: an ad for exactly their role counts for any role (" + TodoTold(one) + ")");
        w.Hiring.Ads[0].To = TodoDay;
        one = TodoFind(TodoBuild(w), TodoKind.Leaving, "e1");
        Check(one?.Urgency == TodoUrgency.Now && one.Main.Arg == TalentCatalogue.ProductManager, "todo replaced: and not once it has ended (" + TodoTold(one) + ")");
    }

    // What the rows write as a pick is what today's pages read.
    private static void TodoPicks()
    {
        string tech = ModSource(@"Tech\Firms\TechApp.cs"), exits = ModSource(@"Tech\TechDirector.Exits.cs");
        foreach (string pick in new[] { TodoRules.CapPick, TodoRules.StartupPick, TodoRules.CentrePick, TodoRules.CloudPick })
        {
            Check(tech.Contains("\"" + pick + "\""), "todo picks: " + pick + " is a row of the Tech app's");
        }
        Check(exits.Contains("ExitRow = \"" + TodoRules.ExitPick + "\""), "todo picks: " + TodoRules.ExitPick + " is the exits page's");
        Check(ModSource(@"Tech\People\RolesApp.Team.cs").Contains("TeamRow = \"" + TodoRules.PersonPick + "\"") && ModSource(@"Tech\People\RolesApp.Hiring.cs").Contains("ApplicantRow = \""
            + TodoRules.ApplicantPick + "\""), "todo picks: a person's and an applicant's page in Open Roles");
        string sessions = ModSource(@"Wiring\Wiring.BoardLinks.cs") + ModSource(@"Wiring\Wiring.BakeLinks.cs") + ModSource(@"Wiring\Wiring.ExitLinks.cs");
        foreach (string id in new[] { TodoMoney.BoardDesk, TodoMoney.BakeDesk, TodoExits.OfferDesk, TodoExits.RoadDesk })
        {
            Check(sessions.Contains("\"" + id + "\""), "todo picks: " + id + " is a desk session's id");
        }
    }
}
