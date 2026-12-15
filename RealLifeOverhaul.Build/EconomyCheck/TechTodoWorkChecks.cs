using System;
using System.Collections.Generic;
using RealLifeOverhaul.Tech;

// The to do list's rows of contracts (Tech/Todo/TodoWork): offers and tenders with their pitches, late, slipping and unhappy contracts. Each state on the border
// day on and off. Run with --tech-todo.
internal static partial class Program
{
    private const int TodoDay = 212;   // a Tuesday

    private static void TodoContracts()
    {
        TodoOffer();
        TodoOfferVerdict();
        TodoOfferNeeds();
        TodoTender();
        TodoOfferAndPitch();
        TodoPitchHandled();
        TodoContractLate();
        TodoContractSlips();
        TodoServiceUnhappy();
    }

    // A world of one firm, "todo", with a usual week of so many points from so many people; registered, and with a product on sale if its kind makes any.
    private static TodoWorld TodoWorldOf(FirmKind kind, int engineering, int builders, params Contract[] work)
    {
        var w = new TodoWorld { Day = TodoDay, Firms = new FirmsFile { Seed = 3 },
            Hiring = new HiringFile(), Format = new TodoWords(), Rate = cents => "$" + cents / 100 + "." + (cents % 100).ToString("00") };
        TodoPlaceIn(w, kind, "todo", engineering, builders);
        w.Firms.Contracts.AddRange(work);
        if (FirmsCatalogue.MakesProducts[(int)kind] != 0)
        {
            ProductKind made = kind == FirmKind.AiLab ? ProductKind.Model : kind == FirmKind.Games ? ProductKind.Game : ProductKind.Saas;
            w.Firms.Products.Add(new Product { Id = 900, Place = "todo", Name = "Ledgerly", Stage = 1, Features = 5, Kind = (int)made });
        }
        return w;
    }

    private static TodoPlace TodoPlaceIn(TodoWorld w, FirmKind kind, string place, int engineering, int builders)
    {
        Firm f = TodoFirm(engineering, 0, 0, builders, 0);
        f.Place = place;
        f.Kind = (int)kind;
        f.RegisteredUntil = 5000;
        w.Firms.Firms.Add(f);
        var p = new TodoPlace { File = f, Firm = new SectorPlace { Place = place, Name = place == "todo" ? "Todo Ltd" : "Firm " + place, Kind = (int)kind, IdleWords = "Closed." } };
        p.Firm.Team = new SectorTeam { People = builders, Builders = builders };
        w.Places.Add(p);
        return p;
    }

    private static Contract TodoOffered(int id, WorkKind kind, int points, int end, string place = "todo") => new Contract
    {
        Id = id, Place = place, Kind = (int)kind, Client = "Client " + id, Points = points, Value = 500000, End = end, Stage = (int)WorkStage.Offered
    };

    // What the director works out for a build.
    private static void TodoRead(TodoWorld w)
    {
        foreach (TodoPlace p in w.Places)
        {
            p.Ask = new ForecastAsk
            {
                File = p.File, Firms = w.Firms, Day = w.Day, Builders = p.Firm.Team.Builders + p.Firm.Team.Ml, Designers = p.Firm.Team.Designers, Crew = p.Firm.Crew, Sector = w.Sector != null
            };
            p.Forecast = FirmForecast.Run(p.Ask);
            p.Short.Clear();
            TechShort.Of(p.Firm, w.Sector != null, p.Forecast, w.Hiring, p.Post, p.ManagerAway == null, w.Day, p.Short, p.Ask.Crew);
        }
    }

    // The list as the director builds it. A world is of one build, so its meetings are handed on to a new one.
    private static TodoList TodoBuild(TodoWorld from)
    {
        var w = new TodoWorld
        {
            Day = from.Day, Firms = from.Firms, Studio = from.Studio, Sector = from.Sector, Hiring = from.Hiring, Desks = from.Desks, Format = from.Format, Venture = from.Venture, Exits = from.Exits,
            Terms = from.Terms, Infra = from.Infra, AgreeBp = from.AgreeBp, PayrollFull = from.PayrollFull, LicenceCents = from.LicenceCents, OwedWords = from.OwedWords, Rate = from.Rate
        };
        w.Places.AddRange(from.Places);
        w.People.AddRange(from.People);
        foreach (KeyValuePair<string, int> m in from.Mbps)
        {
            w.Mbps[m.Key] = m.Value;
        }
        w.Sessions.AddRange(from.Sessions);
        TodoRead(w);
        var list = new TodoList();
        RealLifeOverhaul.Tech.TodoWork.Add(w, list);   // the checks have a TodoWork of their own
        TodoPeople.Add(w, list);
        TodoMoney.Add(w, list);
        TodoInfra.Add(w, list);
        TodoMeetings.Add(w, list);
        foreach (TechTask t in list.Tasks)
        {
            TodoNote(t);
        }
        TodoRules.Finish(list, w.Day);
        return list;
    }

    private static TechTask TodoFind(TodoList list, TodoKind kind, string subject = null, string place = "todo") => list.Find(TodoRules.Id(kind, place, subject));

    private static int TodoCountOf(TodoList list, TodoKind kind)
    {
        int n = 0;
        foreach (TechTask t in list.Tasks)
        {
            n += t.Kind == kind ? 1 : 0;
        }
        return n;
    }

    private static string TodoPairsOf(ViewLine l) => l == null ? "none" : l.Key + "(" + (l.Pairs == null ? string.Empty : string.Join(",", l.Pairs)) + ")";

    // A line of the row says this text with these values.
    private static bool TodoSays(TechTask t, string key, params string[] values)
    {
        if (t == null)
        {
            return false;
        }
        var lines = new List<ViewLine>(t.WhoLines) { t.What, t.How, t.Who, t.About, t.Leave };
        foreach (ViewLine l in lines)
        {
            if (TodoLine(l, key, values))
            {
                return true;
            }
        }
        return false;
    }

    private static bool TodoLine(ViewLine l, string key, params string[] values) =>
        l != null && l.Key == "reallife_todo_" + key && Array.TrueForAll(values, v => l.Pairs != null && Array.IndexOf(l.Pairs, v) >= 0);

    private static string TodoTold(TechTask t)
    {
        if (t == null)
        {
            return "no row";
        }
        string s = t.Id + " " + t.Urgency + " " + t.Day + ": " + TodoPairsOf(t.What) + " " + TodoPairsOf(t.How) + " " + TodoPairsOf(t.Who) + " " + TodoPairsOf(t.About) + " " + TodoPairsOf(t.Leave);
        foreach (ViewLine l in t.WhoLines)
        {
            s += " / " + TodoPairsOf(l);
        }
        return s + " [" + t.Main?.Act + " " + t.Other?.Act + " " + t.Refuse?.Act + "]";
    }

    private static SessionWait TodoWaits(TodoWorld w, string session, bool delegated = false, string manager = null, string place = "todo")
    {
        var s = new SessionWait
        {
            Place = place, Session = session, Title = "Title of " + session, Minutes = 25, Delegable = !session.StartsWith("tech_", StringComparison.Ordinal), Delegated = delegated, Manager = manager
        };
        w.Sessions.Add(s);
        return s;
    }

    private static bool TodoIs(TechTask t, TodoAct main, TodoAct? other = null, TodoAct? refuse = null) => t != null && t.Main != null && t.Main.Act == main && t.Other?.Act == other
        && t.Refuse?.Act == refuse;

    private static void TodoOffer()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoOffered(1, WorkKind.Website, 100, TodoDay));
        TechTask t = TodoFind(TodoBuild(w), TodoKind.Offer, "1");
        Check(t != null && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay && t.Firm == "Todo Ltd" && t.Tab == TodoRules.TabContracts && t.Pick == "work:1",
            "todo offer: a row on its last day (" + TodoTold(t) + ")");
        Check(TodoIs(t, TodoAct.Take, null, TodoAct.Decline) && t.Main.Pick == "work:1" && t.Refuse.Pick == "work:1",
            "todo offer: taken or declined right from the list, no pitch when no session waits");
        w.Day = TodoDay + 1;
        Check(TodoCountOf(TodoBuild(w), TodoKind.Offer) == 0, "todo offer: none once its last day has gone");
        w.Day = TodoDay;
        w.Firms.Contracts[0].Stage = (int)WorkStage.Declined;
        Check(TodoBuild(w).Tasks.Count == 0, "todo offer: none once it was answered, and a firm with nothing to do has no row");
        w.Firms.Contracts[0].Stage = (int)WorkStage.Offered;
        w.Firms.Contracts[0].Place = "another";
        Check(TodoBuild(w).Tasks.Count == 0, "todo offer: none at a place that is not among the firms");
    }

    private static void TodoOfferVerdict()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoOffered(1, WorkKind.Website, 12, TodoDay + 3));
        TechTask t = TodoFind(TodoBuild(w), TodoKind.Offer, "1");
        int finish = FirmForecast.With(w.Places[0].Ask, w.Firms.Contracts[0], out int due).Of(1).Finish;
        Check(finish > TodoDay && finish <= due && due == TodoDay + 20 && TodoSays(t, "can_done", finish.ToString(), due.ToString()),
            "todo offer verdict: done in time, with the day at today's pace (" + TodoTold(t) + ")");
        w.Firms.Contracts[0].Points = 100;
        t = TodoFind(TodoBuild(w), TodoKind.Offer, "1");
        Check(TodoSays(t, "can_late", (TodoDay + 21).ToString()) && !TodoSays(t, "can_short"),
            "todo offer verdict: a day late over the weekend whatever the people, so nobody is called short (" + TodoTold(t) + ")");
        w.Firms.Contracts[0].Points = 400;
        t = TodoFind(TodoBuild(w), TodoKind.Offer, "1");
        Check(TodoSays(t, "can_late") && TodoSays(t, "can_short"), "todo offer verdict: too much work is done after its day, and the people short with it are named (" + TodoTold(t) + ")");
        w.Firms.Contracts[0].Points = 40000;
        t = TodoFind(TodoBuild(w), TodoKind.Offer, "1");
        Check(TodoSays(t, "can_never"), "todo offer verdict: not finished at this pace (" + TodoTold(t) + ")");
        w.Firms.Contracts[0].Points = 100;
        w.Firms.Contracts[0].Kind = (int)WorkKind.Managed;
        t = TodoFind(TodoBuild(w), TodoKind.Offer, "1");
        Check(TodoSays(t, "can_serve") && TodoSays(t, "about_offer_monthly"), "todo offer verdict: a service gets its daily work, and its price is a month's (" + TodoTold(t) + ")");
        w.Firms.Contracts.Insert(0, TodoWork(2, WorkKind.Integration, 4000, 0, TodoDay - 5, TodoDay + 30));
        t = TodoFind(TodoBuild(w), TodoKind.Offer, "1");
        Check(TodoSays(t, "can_serve_not"), "todo offer verdict: a service behind a project that takes every point does not (" + TodoTold(t) + ")");
        w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoOffered(1, WorkKind.Website, 100, TodoDay + 3));
        Array.Clear(w.Places[0].File.Week.Days, 0, 7);
        t = TodoFind(TodoBuild(w), TodoKind.Offer, "1");
        Check(TodoSays(t, "can_unknown"), "todo offer verdict: before the first working day nothing is promised (" + TodoTold(t) + ")");
    }

    private static void TodoOfferNeeds()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoOffered(1, WorkKind.Website, 100, TodoDay + 3));
        w.Firms.Contracts[0].NeedSecurity = 500;
        w.Firms.Contracts[0].NeedReliability = 300;
        w.Places[0].Firm.Crew = new Crew { Security = 500, Reliability = 289 };
        TechTask t = TodoFind(TodoBuild(w), TodoKind.Offer, "1");
        Check(TodoIs(t, TodoAct.Open, null, TodoAct.Decline) && t.Main.Pick == "work:1" && TodoSays(t, "needs_reliability", "30%", "28%") && !TodoSays(t, "needs_security"),
            "todo offer needs: a client that asks for more than the firm has cannot be taken, and the row says what is missing (" + TodoTold(t) + ")");
        w.Places[0].Firm.Crew = new Crew { Security = 499, Reliability = 300 };
        t = TodoFind(TodoBuild(w), TodoKind.Offer, "1");
        Check(TodoSays(t, "needs_security", "50%") && !TodoSays(t, "needs_reliability"), "todo offer needs: the same for security (" + TodoTold(t) + ")");
        w.Places[0].Firm.Crew = new Crew { Security = 500, Reliability = 300 };
        Check(TodoIs(TodoFind(TodoBuild(w), TodoKind.Offer, "1"), TodoAct.Take, null, TodoAct.Decline), "todo offer needs: exactly what is asked is enough");
    }

    private static void TodoTender()
    {
        Contract tender = TodoOffered(1, WorkKind.Website, 100, TodoDay + 4, string.Empty);
        tender.Stage = (int)WorkStage.Tender;
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2, tender);
        TechTask t = TodoFind(TodoBuild(w), TodoKind.Tender, "1");
        Check(TodoIs(t, TodoAct.Open, null, TodoAct.Decline) && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay + 4 && t.Main.Tab == TodoRules.TabContracts && t.Main.Pick == "work:1"
            && TodoSays(t, "can_days", "20"), "todo tender: the bid needs a choice, so the button opens it (" + TodoTold(t) + ")");
        TodoPlaceIn(w, FirmKind.Consultancy, "b", 16, 2);
        Check(TodoCountOf(TodoBuild(w), TodoKind.Tender) == 1, "todo tender: one row, not one at every firm that could bid");
        w.Firms.Contracts.Insert(0, TodoWork(2, WorkKind.Integration, 4000, 0, TodoDay - 5, TodoDay + 30));
        t = TodoFind(TodoBuild(w), TodoKind.Tender, "1", "b");
        Check(t != null && t.Firm == "Firm b", "todo tender: it stands at the firm with people to spare");
        tender.Stage = (int)WorkStage.Bid;
        Check(TodoCountOf(TodoBuild(w), TodoKind.Tender) == 0, "todo tender: none once the bid is in");
        tender.Stage = (int)WorkStage.Tender;
        tender.Kind = (int)WorkKind.Branding;
        Check(TodoCountOf(TodoBuild(w), TodoKind.Tender) == 0, "todo tender: none for work no firm of the player's takes");
        tender.Kind = (int)WorkKind.Website;
        w.Day = TodoDay + 5;
        Check(TodoCountOf(TodoBuild(w), TodoKind.Tender) == 0, "todo tender: none once its last day has gone");
    }

    private static void TodoOfferAndPitch()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoOffered(1, WorkKind.Website, 100, TodoDay + 3), TodoOffered(2, WorkKind.Website, 100, TodoDay + 3));
        SessionWait s = TodoWaits(w, "firm_pitch");
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.Offer, "1"), second = TodoFind(list, TodoKind.Offer, "2");
        Check(list.Tasks.Count == 2 && TodoIs(t, TodoAct.Take, TodoAct.Desk, TodoAct.Decline) && t.Other.Key == "reallife_todo_pitch" && t.Other.Place == "todo" && TodoSays(t, "pitch_note"),
            "todo offer and pitch: one row with both buttons and what a pitch can do (" + TodoTold(t) + ")");
        Check(second.Other == null && !TodoSays(second, "pitch_note"), "todo offer and pitch: the session answers the first offer, so only that row has it");
        s.DesksMissing = 1;
        list = TodoBuild(w);
        Check(list.Tasks.Count == 2 && TodoFind(list, TodoKind.Offer, "1").Other == null, "todo offer and pitch: without desks for it the offer stands alone");
        s.DesksMissing = 0;
        s.Delegated = true;
        t = TodoFind(TodoBuild(w), TodoKind.Offer, "1");
        Check(TodoSays(t, "who_away"), "todo offer and pitch: handed over but the manager is not at work: a row that says so (" + TodoTold(t) + ")");
        // a web agency's own pitch, and a tender answered by a consultancy's pitch when there is no offer
        w = TodoWorldOf(FirmKind.WebAgency, 16, 2, TodoOffered(1, WorkKind.Website, 100, TodoDay + 3));
        TodoWaits(w, "firm_clientpitch");
        list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && TodoIs(list.Tasks[0], TodoAct.Take, TodoAct.Desk, TodoAct.Decline), "todo offer and pitch: the same with a web agency's client pitch (" + TodoIds(list) + ")");
        w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoOffered(1, WorkKind.Website, 100, TodoDay + 3, string.Empty));
        w.Firms.Contracts[0].Stage = (int)WorkStage.Tender;
        TodoWaits(w, "firm_pitch");
        list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && list.Tasks[0].Kind == TodoKind.Tender && TodoIs(list.Tasks[0], TodoAct.Open, TodoAct.Desk, TodoAct.Decline),
            "todo offer and pitch: a tender with the pitch that answers it (" + TodoIds(list) + ")");
        // the pitch of the second firm answers the tender, so it stands there
        TodoPlaceIn(w, FirmKind.Consultancy, "b", 16, 2);
        w.Sessions[0].Place = "b";
        list = TodoBuild(w);
        Check(TodoCountOf(list, TodoKind.Tender) == 1 && TodoIs(TodoFind(list, TodoKind.Tender, "1", "b"), TodoAct.Open, TodoAct.Desk, TodoAct.Decline),
            "todo offer and pitch: a tender stands at the firm whose pitch is due (" + TodoIds(list) + ")");
    }

    private static void TodoPitchHandled()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoOffered(1, WorkKind.Website, 100, TodoDay + 1));
        TodoWaits(w, "firm_pitch", true, "Anna Reyes");
        TodoList list = TodoBuild(w);
        Check(list.Tasks.Count == 0 && list.Handled == 1, "todo pitch handled: the manager at work pitches today, before the last day: counted, no row (" + TodoIds(list) + ", " + list.Handled + ")");
        w.Firms.Contracts[0].End = TodoDay;
        list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && list.Handled == 0 && list.Tasks[0].Kind == TodoKind.Offer, "todo pitch handled: on the last day itself it is a row (" + TodoIds(list) + ")");
        // due on a later day, as the firm's page says
        w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoOffered(1, WorkKind.Website, 100, TodoDay + 2), TodoOffered(2, WorkKind.Website, 100, TodoDay + 2));
        w.Places[0].DeskManager = "Anna Reyes";
        w.Places[0].Firm.Due.Add(new SectorDue { Kind = SectorRules.DeskPitch, Days = 1, Delegated = true });
        list = TodoBuild(w);
        Check(list.Handled == 1 && list.Tasks.Count == 1 && list.Tasks[0].Id == TodoRules.Id(TodoKind.Offer, "todo", "2"),
            "todo pitch handled: one pitch a day, so tomorrow's takes the first and the second would be answered on its last day: a row (" + TodoIds(list) + ")");
        w.Places[0].DeskManager = null;
        list = TodoBuild(w);
        Check(list.Handled == 0 && list.Tasks.Count == 2, "todo pitch handled: nobody at work there who could, so both are rows");
        w.Places[0].DeskManager = "Anna Reyes";
        w.Places[0].Firm.Due[0] = new SectorDue { Kind = SectorRules.DeskPitch, Days = 1 };
        Check(TodoBuild(w).Handled == 0, "todo pitch handled: not when the pitches were never handed over");
    }

    private static void TodoContractLate()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 211));
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.ContractLate, "7");
        Check(t != null && t.Urgency == TodoUrgency.Now && t.Late && t.Day == 211 && t.Tab == TodoRules.TabContracts && t.Pick == "work:7",
            "todo late: a row the day after its due day (" + TodoTold(t) + ")");
        Check(TodoIs(t, TodoAct.NewAd, TodoAct.Open) && t.Main.Arg == new RoleShort { Role = ShortRole.Builders }.RoleFor((int)FirmKind.Consultancy) && t.Other.Pick == "work:7",
            "todo late: short of people, so the button starts the ad and the other opens the contract (" + TodoTold(t) + ")");
        Check(TodoSays(t, "late_by", "149", "240", "211", "227") && TodoSays(t, "leave_late", "2%", "232") && TodoSays(t, "does_web"),
            "todo late: what is done, the day at today's pace, what a day costs and when the client gives up (" + TodoTold(t) + ")");
        Check(TodoCountOf(list, TodoKind.ContractSlipping) == 0, "todo late: no second row that it will be late");
        w.Day = 211;
        Check(TodoCountOf(TodoBuild(w), TodoKind.ContractLate) == 0, "todo late: none on the due day itself");
        w = TodoWorldOf(FirmKind.Consultancy, 60, 2, TodoWork(7, WorkKind.Integration, 240, 149, 190, 210));
        t = TodoFind(TodoBuild(w), TodoKind.ContractLate, "7");
        Check(TodoIs(t, TodoAct.Open) && t.Urgency == TodoUrgency.Now && TodoSays(t, "late_by") && TodoSays(t, "does_builders"),
            "todo late: nobody short, so the button opens the contract and no ad (" + TodoTold(t) + ")");
        Array.Clear(w.Places[0].File.Week.Days, 0, 7);
        t = TodoFind(TodoBuild(w), TodoKind.ContractLate, "7");
        Check(TodoIs(t, TodoAct.Open) && TodoSays(t, "late_unknown"), "todo late: before the first working day it stays and no day is promised (" + TodoTold(t) + ")");
        w = TodoWorldOf(FirmKind.Consultancy, 0, 0, TodoWork(7, WorkKind.Website, 240, 149, 190, 210));
        Check(TodoSays(TodoFind(TodoBuild(w), TodoKind.ContractLate, "7"), "late_never"), "todo late: with nobody it is not finished at this pace");
        Contract branding = TodoWork(7, WorkKind.Branding, 240, 149, 190, 210);
        branding.Deal = (int)ClientKind.Government;
        w = TodoWorldOf(FirmKind.Design, 16, 2, branding);
        t = TodoFind(TodoBuild(w), TodoKind.ContractLate, "7");
        Check(TodoIs(t, TodoAct.NewAd, TodoAct.Open) && t.Main.Arg == TalentCatalogue.UxDesigner && TodoSays(t, "does_designers") && TodoSays(t, "leave_late", "3%"),
            "todo late: branding asks for designers, at its client's own terms (" + TodoTold(t) + ")");
    }

    private static void TodoContractSlips()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 220));
        TechTask t = TodoFind(TodoBuild(w), TodoKind.ContractSlipping, "7");
        Check(TodoIs(t, TodoAct.NewAd, TodoAct.Open) && t.Urgency == TodoUrgency.Later && t.Day == 220 && !t.Late && TodoSays(t, "slip_by", "220", "227"),
            "todo slipping: will be late at today's pace (" + TodoTold(t) + ")");
        w.Firms.Contracts[0].Due = 227;
        Check(TodoBuild(w).Tasks.Count == 0, "todo slipping: none when it is done on its due day");
        w.Firms.Contracts[0].Due = 220;
        Array.Clear(w.Places[0].File.Week.Days, 0, 7);
        Check(TodoBuild(w).Tasks.Count == 0, "todo slipping: none before the first working day");
        w = TodoWorldOf(FirmKind.Consultancy, 0, 0, TodoWork(7, WorkKind.Website, 240, 149, 190, 220));
        Check(TodoSays(TodoFind(TodoBuild(w), TodoKind.ContractSlipping, "7"), "slip_never"), "todo slipping: not finished at this pace");
    }

    private static Contract TodoService(int satisfaction) => new Contract
    {
        Id = 8, Place = "todo", Kind = (int)WorkKind.Managed, Client = "Client 8", Value = 400000, Start = 150, LastBilled = 210, End = 500, Satisfaction = satisfaction, Stage = (int)WorkStage.Active
    };

    private static void TodoServiceUnhappy()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoService(449));
        TechTask t = TodoFind(TodoBuild(w), TodoKind.ContractUnhappy, "8");
        Check(TodoIs(t, TodoAct.Rota, TodoAct.Open) && t.Urgency == TodoUrgency.Now && t.Ongoing && t.Day == -1 && TodoSays(t, "unhappy_weekend", "44%") && TodoSays(t, "how_weekend"),
            "todo service: unhappy under 450; five days of work lose to the weekend, so somebody must work then (" + TodoTold(t) + ")");
        Contract gone = TodoService(499);
        for (int d = TodoDay + 1; d <= TodoDay + 7; d++)
        {
            FirmsRules.Work(gone, new Firm(), FirmWeek.Working(FirmWeek.Index(d - 1)) ? 2 : 0, d, null);
        }
        Check(gone.Satisfaction < 499, "todo service: the rules themselves take more on two idle days than five worked ones bring (" + gone.Satisfaction + ")");
        w.Firms.Contracts[0].Satisfaction = 330;
        w.Day = TodoDay + 4;   // a Saturday
        t = TodoFind(TodoBuild(w), TodoKind.ContractFailing, "8");
        Check(TodoIs(t, TodoAct.Rota, TodoAct.Open) && TodoSays(t, "unhappy_weekend") && TodoSays(t, "leave_failing"),
            "todo service: lost over this weekend, and the same way out (" + TodoTold(t) + ")");
        w.Day = TodoDay;
        w.Firms.Contracts[0].Satisfaction = 449;
        w.Places[0].File.Week.Saw(6, new Crew { Engineering = 8 }, 2, 0);
        t = TodoFind(TodoBuild(w), TodoKind.ContractUnhappy, "8");
        Check(TodoIs(t, TodoAct.Open) && t.Urgency == TodoUrgency.Now && TodoSays(t, "unhappy_gets", "44%"), "todo service: with Saturdays worked it recovers by itself (" + TodoTold(t) + ")");
        w.Firms.Contracts[0].Satisfaction = 450;
        Check(TodoBuild(w).Tasks.Count == 0, "todo service: none at 450");
        // a project in front takes every point: 40 a day are lost, so 449 is under 300 after four days
        w.Firms.Contracts[0].Satisfaction = 449;
        w.Firms.Contracts.Insert(0, TodoWork(2, WorkKind.Integration, 8000, 3000, TodoDay - 5, TodoDay + 40));
        TodoList list = TodoBuild(w);
        t = TodoFind(list, TodoKind.ContractFailing, "8");
        Check(TodoIs(t, TodoAct.NewAd, TodoAct.Open) && t.Urgency == TodoUrgency.Now && t.Day == TodoDay + 3 && TodoSays(t, "leave_failing", "216") && TodoSays(t, "unhappy_short", "0", "2")
            && TodoCountOf(list, TodoKind.ContractUnhappy) == 0, "todo service: without its work it goes under 300 on day 216, one row (" + TodoTold(t) + ")");
        w.Firms.Contracts[1].Satisfaction = 450;
        Check(TodoCountOf(TodoBuild(w), TodoKind.ContractFailing) == 0, "todo service: no row at 450 however it goes on");
        w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoService(449));
        w.Places[0].Firm.Idle = (int)Idle.NetOutage;
        t = TodoFind(TodoBuild(w), TodoKind.ContractFailing, "8");
        Check(TodoIs(t, TodoAct.Internet, TodoAct.Open) && t.Day == TodoDay + 3 && TodoSays(t, "unhappy_cause"),
            "todo service: a closed firm gives it nothing, and the row names the cause (" + TodoTold(t) + ")");
        w.Places[0].Firm.Idle = 0;
        Array.Clear(w.Places[0].File.Week.Days, 0, 7);
        t = TodoFind(TodoBuild(w), TodoKind.ContractUnhappy, "8");
        Check(TodoIs(t, TodoAct.Open) && TodoSays(t, "unhappy_unknown"), "todo service: before the first working day it is unhappy and no day is named (" + TodoTold(t) + ")");
    }
}
