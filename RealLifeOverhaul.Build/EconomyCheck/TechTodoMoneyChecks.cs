using System;
using RealLifeOverhaul.Tech;

// The to do list's rows of money (Tech/Todo/TodoMoney, TodoExits, TodoStartups): the board's question and demand, the founder's loan, the target, a round and its
// term sheets, a head to head, the sale and the listing of a firm, and the startups the player has money in. Each state on the border day on and off. Run with --tech-todo.
internal static partial class Program
{
    private static TodoWorld TodoFunded(out Cap c)
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2);
        w.Venture = new VentureFile();
        w.Exits = new ExitFile();
        w.Terms = new TermFile();
        c = new Cap { Place = "todo" };
        c.Acc.Open = true;
        w.Venture.Caps.Add(c);
        return w;
    }

    // A row of the Funding tab with the pick of that page.
    private static bool TodoMoneyPage(TechTask t, string pick) => t != null && t.Tab == TodoRules.TabFunding && t.Pick == pick && t.Firm == "Todo Ltd";

    private static void TodoBoardQuestion()
    {
        TodoWorld w = TodoFunded(out Cap c);
        Check(TodoBuild(w).Tasks.Count == 0, "todo board question: a firm in order has no row");
        c.Acc.Step = StartupMoney.StepAsked;
        c.Acc.Taken = 500000;
        c.Acc.AskDay = TodoDay - MoneyCatalogue.QuestionDays + 1;
        TechTask t = TodoFind(TodoBuild(w), TodoKind.BoardQuestion);
        Check(TodoIs(t, TodoAct.Open) && TodoMoneyPage(t, "cap:todo") && t.Main.Tab == TodoRules.TabFunding && t.Main.Pick == "cap:todo" && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay
            && TodoSays(t, "about_question", "$5000"), "todo board question: the last day to answer, before silence counts (" + TodoTold(t) + ")");
        SessionWait s = TodoWaits(w, TodoMoney.BoardDesk);
        TodoList list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && TodoIs(list.Tasks[0], TodoAct.Open, TodoAct.Desk) && list.Tasks[0].Other.Pick == s.Session, "todo board question: its meeting is the same row's second button ("
            + TodoIds(list) + ")");
        s.DesksMissing = 1;
        list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && TodoIs(list.Tasks[0], TodoAct.Open), "todo board question: without desks for it the page alone (" + TodoIds(list) + ")");
        c.Acc.Wound = true;
        w.Sessions.Clear();
        Check(TodoBuild(w).Tasks.Count == 0, "todo board question: none once the firm is wound up");
    }

    private static void TodoDemand()
    {
        TodoWorld w = TodoFunded(out Cap c);
        c.Acc.Step = StartupMoney.StepDemand;
        c.Acc.Taken = 500000;
        c.Acc.StepDay = TodoDay - MoneyCatalogue.DemandDays + 1;
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.RepayDemand);
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Open) && TodoMoneyPage(t, "cap:todo") && t.Urgency == TodoUrgency.Now && t.Day == TodoDay && TodoSays(t, "what_repay", "$5000"),
            "todo demand: red, with the sum and the last day before the board acts (" + TodoTold(t) + ")");
        c.Acc.Step = StartupMoney.StepRemoved;
        Check(TodoBuild(w).Tasks.Count == 0, "todo demand: none once the board has acted");
    }

    private static void TodoLoan()
    {
        TodoWorld w = TodoFunded(out Cap c);
        c.Acc.Loan = 1000000;
        c.Acc.LoanDay = TodoDay + 14 - MoneyCatalogue.LoanDays;
        TechTask t = TodoFind(TodoBuild(w), TodoKind.DirectorLoan);
        Check(TodoIs(t, TodoAct.Open) && TodoMoneyPage(t, "cap:todo") && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay + 14
            && TodoSays(t, "about_loan", w.Format.Money(StartupMoney.LoanOwed(c, TodoDay)), (TodoDay + 14).ToString()), "todo loan: two weeks before it is due, with its interest (" + TodoTold(t)
            + ")");
        c.Acc.LoanDay++;
        Check(TodoBuild(w).Tasks.Count == 0, "todo loan: not earlier");
        c.Acc.LoanDay = TodoDay - 100;
        c.Acc.Loan = 0;
        Check(TodoBuild(w).Tasks.Count == 0, "todo loan: none once it is repaid");
    }

    private static void TodoTarget()
    {
        TodoWorld w = TodoFunded(out Cap c);
        c.BoardSeats = 3;
        c.VcSeats = 2;
        c.TargetMrr = 1000000;
        c.TargetDay = TodoDay + 15;
        w.Firms.Products.Add(new Product { Id = 900, Place = "todo", Name = "Ledgerly", Stage = 1, Features = 5, Users = 100 });
        long month = FirmsRules.Arr(w.Firms, "todo") / 12;
        TechTask t = TodoFind(TodoBuild(w), TodoKind.TargetMissed);
        Check(month > 0 && month < c.TargetMrr && TodoIs(t, TodoAct.Open) && TodoMoneyPage(t, "cap:todo") && t.Urgency == TodoUrgency.Now && t.Day == TodoDay + 14
            && TodoSays(t, "about_target", w.Format.Money(month), w.Format.Money(c.TargetMrr), w.Format.Money(c.TargetMrr - month)) && TodoSays(t, "leave_target"),
            "todo target: two weeks before the board looks, with what is missing (" + TodoTold(t) + ")");
        c.Misses = 1;
        Check(TodoSays(TodoFind(TodoBuild(w), TodoKind.TargetMissed), "leave_target_ceo"), "todo target: a second miss costs the player the post where the investors have the majority");
        c.VcSeats = 1;
        Check(TodoSays(TodoFind(TodoBuild(w), TodoKind.TargetMissed), "leave_target"), "todo target: and only there");
        c.TargetDay++;
        Check(TodoCountOf(TodoBuild(w), TodoKind.TargetMissed) == 0, "todo target: not earlier");
        c.TargetDay--;
        c.TargetMrr = month;
        Check(TodoCountOf(TodoBuild(w), TodoKind.TargetMissed) == 0, "todo target: none with the revenue at the target");
        c.TargetMrr = month + 100;
        Check(TodoCountOf(TodoBuild(w), TodoKind.TargetMissed) == 1, "todo target: a dollar short is short");
        c.VcSeats = 0;
        Check(TodoCountOf(TodoBuild(w), TodoKind.TargetMissed) == 0, "todo target: none without investors on the board");
    }

    private static void TodoTermSheet()
    {
        TodoWorld w = TodoFunded(out Cap c);
        c.RaiseUntil = TodoDay + 5;
        w.Places[0].VcMeets = true;
        c.Sheets.Add(new TermSheet { Vc = 1, Amount = 50000000, Pre = 200000000, Lapse = TodoDay + 3 });
        c.Sheets.Add(new TermSheet { Vc = 2, Amount = 70000000, Pre = 200000000, Lapse = TodoDay });
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.TermSheet);
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Open) && TodoMoneyPage(t, "cap:todo") && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay
            && TodoSays(t, "about_sheet", VentureCatalogue.Firms[2].Name, "$700000") && TodoSays(t, "sheets_more", "1"),
            "todo term sheet: one row a firm, the one that lapses first and how many more ("
            + TodoTold(t) + "; " + TodoIds(list) + ")");
        c.Sheets[1].Lapse--;
        t = TodoFind(TodoBuild(w), TodoKind.TermSheet);
        Check(t?.Day == TodoDay + 3 && !TodoSays(t, "sheets_more"), "todo term sheet: one that has lapsed is none (" + TodoTold(t) + ")");
        w.Exits.Exit("todo", true).Stage = ListStage.Listed;
        Check(TodoBuild(w).Tasks.Count == 0, "todo term sheet: none for a firm on the stock market");
    }

    private static void TodoRound()
    {
        TodoWorld w = TodoFunded(out Cap c);
        c.RaiseUntil = TodoDay;
        c.Meetings = VentureCatalogue.VcMeetingsMost - 1;
        w.Places[0].VcMeets = true;
        TechTask t = TodoFind(TodoBuild(w), TodoKind.RoundOpen);
        Check(TodoIs(t, TodoAct.Open) && TodoMoneyPage(t, "cap:todo") && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay && TodoSays(t, "about_round", "1"),
            "todo round: on its last day with a meeting left (" + TodoTold(t) + ")");
        c.Meetings++;
        Check(TodoBuild(w).Tasks.Count == 0, "todo round: none with every meeting held");
        c.Meetings--;
        w.Places[0].VcMeets = false;
        Check(TodoBuild(w).Tasks.Count == 0, "todo round: none if no investor would meet the firm");
        w.Places[0].VcMeets = true;
        c.RaiseUntil--;
        Check(TodoBuild(w).Tasks.Count == 0, "todo round: none once it is over");
    }

    private static void TodoBake()
    {
        TodoWorld w = TodoFunded(out _);
        var b = new BakeOff { Id = 4, Customer = "Dock Foods", Opened = TodoDay - 3, Closes = TodoDay + 1, Value = 3000000 };
        w.Places[0].Bake = b;
        Check(TodoBuild(w).Tasks.Count == 0, "todo bake-off: none while no meeting waits, since the game's own look has no other way in");
        SessionWait s = TodoWaits(w, TodoMoney.BakeDesk);
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.BakeOff);
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Desk) && t.Main.Pick == s.Session && TodoMoneyPage(t, "cap:todo") && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay
            && TodoSays(t, "about_bake", "Dock Foods", "$30000") && TodoSays(t, "how_session", "25"),
            "todo bake-off: to the day before it is decided, at the desk and nowhere else (" + TodoTold(t) + "; " + TodoIds(list) + ")");
        s.Delegated = true;
        s.Manager = "Anna Reyes";
        list = TodoBuild(w);
        Check(list.Tasks.Count == 0 && list.Handled == 1, "todo bake-off: a manager who holds the meeting enters the firm (" + TodoIds(list) + ", " + list.Handled + ")");
        s.Delegated = false;
        b.Closes = TodoDay;
        Check(TodoCountOf(TodoBuild(w), TodoKind.BakeOff) == 0, "todo bake-off: none on the day that decided it");
        b.Closes = TodoDay + 1;
        b.Entries.Add(new BakeEntry { Place = "todo" });
        Check(TodoCountOf(TodoBuild(w), TodoKind.BakeOff) == 0, "todo bake-off: none once the firm is in");
        b.Entries[0].Place = "x";
        b.Entries.AddRange(new[] { new BakeEntry { Place = "y" }, new BakeEntry { Place = "z" }, new BakeEntry { Place = "q" } });
        Check(TodoCountOf(TodoBuild(w), TodoKind.BakeOff) == 0, "todo bake-off: none with no place left");
    }

    private static ExitOffer TodoBid(int id, int lapse, int kind = 0) => new ExitOffer { Id = id, Kind = kind, Name = "Buyer " + id, Price = 100000000, Made = TodoDay - 5, Lapse = lapse };

    private static void TodoSale()
    {
        TodoWorld w = TodoFunded(out _);
        FirmExit e = w.Exits.Exit("todo", true);
        e.Offers.Add(TodoBid(5, TodoDay));
        e.Offers.Add(TodoBid(6, TodoDay + 3, 1));
        e.Agreed = new ExitAgreed { Offer = 5, Price = 90000000, Lapse = TodoDay, Name = "Buyer 5" };
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.SaleNotDone);
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Open) && TodoMoneyPage(t, "exits:todo") && t.Urgency == TodoUrgency.Now && t.Day == TodoDay && TodoSays(t, "how_sale_out")
            && TodoSays(t, "who_outside")
            && TodoSays(t, "about_sale", "Buyer 5", "$900000"), "todo sale: agreed and not done, on its last day; the other offers wait (" + TodoTold(t) + "; " + TodoIds(list) + ")");
        w.Places[0].HandRefusal = "reallife_sale_why_inside";
        Check(TodoSays(TodoFind(TodoBuild(w), TodoKind.SaleNotDone), "how_sale_out"), "todo sale: being inside is what stepping out ends");
        w.Places[0].HandRefusal = "reallife_sale_why_busy";
        t = TodoFind(TodoBuild(w), TodoKind.SaleNotDone);
        Check(TodoSays(t, "how_sale_out") && !TodoSays(t, "waits"), "todo sale: the game being busy is nothing the player can clear (" + TodoTold(t) + ")");
        w.Places[0].HandRefusal = "reallife_sale_why_vehicle";
        t = TodoFind(TodoBuild(w), TodoKind.SaleNotDone);
        Check(TodoSays(t, "how_sale_clear") && TodoSays(t, "waits", "reallife_terms_wait_vehicle"), "todo sale: anything else in the way is named (" + TodoTold(t) + ")");
        w.Day++;
        list = TodoBuild(w);
        Check(TodoCountOf(list, TodoKind.SaleNotDone) == 0, "todo sale: none once it has lapsed (" + TodoIds(list) + ")");
    }

    private static void TodoBuyer()
    {
        TodoWorld w = TodoFunded(out _);
        FirmExit e = w.Exits.Exit("todo", true);
        e.Offers.Add(TodoBid(6, TodoDay + 3, 1));
        e.Offers.Add(TodoBid(5, TodoDay));
        SessionWait s = TodoWaits(w, TodoExits.OfferDesk);
        TodoList list = TodoBuild(w);
        TechTask buys = TodoFind(list, TodoKind.OfferToBuy, "5"), team = TodoFind(list, TodoKind.OfferToBuy, "6");
        Check(list.Tasks.Count == 2 && TodoIs(buys, TodoAct.Open, TodoAct.Desk) && buys.Other.Pick == s.Session && TodoMoneyPage(buys, "exits:todo") && buys.Day == TodoDay
            && buys.Urgency == TodoUrgency.Decide && TodoSays(buys, "about_buy", "Buyer 5", "$1000000"), "todo buyer: the offer the desk works on has the meeting (" + TodoTold(buys) + "; "
            + TodoIds(list) + ")");
        Check(TodoIs(team, TodoAct.Open) && TodoSays(team, "about_hire", "Buyer 6"), "todo buyer: one for the team says so (" + TodoTold(team) + ")");
        w.Day++;
        list = TodoBuild(w);
        Check(TodoFind(list, TodoKind.OfferToBuy, "5") == null && TodoFind(list, TodoKind.OfferToBuy, "6") != null, "todo buyer: none once it has lapsed (" + TodoIds(list) + ")");
    }

    private static void TodoListing()
    {
        TodoWorld w = TodoFunded(out Cap c);
        FirmExit e = w.Exits.Exit("todo", true);
        e.Stage = ListStage.Bankers;
        e.BankName = "Granite Bank";
        TechTask t = TodoFind(TodoBuild(w), TodoKind.Roadshow);
        Check(TodoIs(t, TodoAct.Open) && TodoMoneyPage(t, "exits:todo") && t.Urgency == TodoUrgency.Later && t.Day == -1 && TodoSays(t, "about_road", "Granite Bank"),
            "todo listing: the roadshow is next (" + TodoTold(t) + ")");
        TodoWaits(w, TodoExits.RoadDesk);
        TodoList list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && TodoIs(list.Tasks[0], TodoAct.Open, TodoAct.Desk), "todo listing: it can be held at the desk too, in one row (" + TodoIds(list) + ")");
        w.Sessions.Clear();
        e.Stage = ListStage.Roadshow;
        e.PriceDay = TodoDay + 1;
        Check(TodoBuild(w).Tasks.Count == 0, "todo listing: nothing to do while the book waits for its day");
        c.Acc.Taken = 250000;
        t = TodoFind(TodoBuild(w), TodoKind.ListingBlocked);
        Check(TodoIs(t, TodoAct.Open) && TodoMoneyPage(t, "cap:todo") && t.Urgency == TodoUrgency.Now && t.Day == TodoDay && TodoSays(t, "about_listing_taken", "$2500"),
            "todo listing: money owed to the investors would call it off tomorrow (" + TodoTold(t) + ")");
        c.Acc.Taken = 0;
        c.Acc.Step = StartupMoney.StepDemand;
        c.Acc.StepDay = TodoDay;
        t = TodoFind(TodoBuild(w), TodoKind.ListingBlocked);
        Check(TodoSays(t, "about_listing_board"), "todo listing: so would a demand of the board's still open (" + TodoTold(t) + ")");
    }

    private static void TodoSoldContract()
    {
        TodoWorld w = TodoFunded(out Cap c);
        c.RaiseUntil = TodoDay + 5;
        w.Places[0].VcMeets = true;
        var d = new TermDeal { Id = 1, Kind = TermKind.Boss, Place = "todo", Firm = "Todo Ltd", Buyer = "Vector", Mrr0 = 1000000, Review = TodoDay + 20, EndDay = TodoDay + 400 };
        w.Terms.Deals.Add(d);
        Check(TodoBuild(w).Tasks.Count == 0, "todo contract: a firm that is another's raises no money, and without a strike there is nothing to do");
        d.Strikes = 1;
        w.Places[0].File.Revenue30 = 650000;
        TechTask t = TodoFind(TodoBuild(w), TodoKind.Strike);
        Check(TodoIs(t, TodoAct.Open) && TodoMoneyPage(t, "exits:todo") && t.Main.Pick == "exits:todo" && t.Urgency == TodoUrgency.Now && t.Day == TodoDay + 19
            && TodoSays(t, "about_strike", "Vector", "$6500", "$7000"),
            "todo contract: one strike, and the takings are still under the least (" + TodoTold(t) + ")");
        w.Places[0].File.Revenue30 = 700000;
        Check(TodoBuild(w).Tasks.Count == 0, "todo contract: none with the takings back at the least");
        d.State = TermState.Dismissed;
        w.Places[0].HandRefusal = "reallife_sale_why_vehicle";
        t = TodoFind(TodoBuild(w), TodoKind.HandOverStuck);
        Check(TodoIs(t, TodoAct.Open) && TodoMoneyPage(t, "exits:todo") && t.Urgency == TodoUrgency.Now && t.Ongoing && t.Day == -1
            && TodoSays(t, "waits", "reallife_terms_wait_vehicle") && TodoSays(t, "about_handover", "Vector"),
            "todo contract: over, and something keeps the firm from passing on (" + TodoTold(t) + ")");
        w.Places[0].HandRefusal = "reallife_sale_why_busy";
        Check(TodoBuild(w).Tasks.Count == 0, "todo contract: the game being busy is nothing the player can end");
        w.Places[0].HandRefusal = null;
        Check(TodoBuild(w).Tasks.Count == 0, "todo contract: nothing in the way, the next day hands it over");
    }

    private static void TodoStartupRows()
    {
        TodoWorld w = TodoFunded(out _);
        var s = new Startup { Id = 12, Name = "Brightly", Founder = "Mo Adeyemi", Ask = new TermSheet { Amount = 20000000, Pre = 90000000, Lapse = TodoDay } };
        w.Venture.Startups.Add(s);
        TechTask t = TodoFind(TodoBuild(w), TodoKind.FoundersAsk, null, "start:12");
        Check(TodoIs(t, TodoAct.Open) && t.Firm == "Brightly" && t.Tab == TodoRules.TabStartups && t.Pick == "start:12" && t.Main.Tab == TodoRules.TabStartups && t.Main.Pick == "start:12"
            && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay && TodoSays(t, "about_ask", "Mo Adeyemi", "$200000"), "todo startups: what the founders ask, on its last day (" + TodoTold(t) + ")");
        s.State = (int)StartupState.Failed;
        Check(TodoBuild(w).Tasks.Count == 0, "todo startups: none of one that has failed");
        s.State = (int)StartupState.Running;
        s.Ask.Lapse--;
        Check(TodoBuild(w).Tasks.Count == 0, "todo startups: none once the ask has lapsed");
        s.Ask = null;
        s.Holders.Add(new Holder { Kind = (int)HolderKind.Founders, Shares = 9000 });
        s.Holders.Add(new Holder { Kind = (int)HolderKind.Angel, Shares = 1000, ProRata = true });
        s.Holders.Add(new Holder { Kind = (int)HolderKind.Vc, Shares = 5000 });
        s.BeforeMine = 1000;
        s.BeforeTotal = 10000;
        s.Post = 150000000;
        s.RoundDay = TodoDay - VentureCatalogue.ProRataDays;
        t = TodoFind(TodoBuild(w), TodoKind.FollowOn, null, "start:12");
        Check(TodoIs(t, TodoAct.Open) && t.Tab == TodoRules.TabStartups && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay
            && TodoSays(t, "about_follow", w.Format.Money(VentureRules.FollowOnAmount(s))), "todo startups: more money keeps the player's share, on the last day (" + TodoTold(t) + ")");
        s.RoundDay--;
        Check(TodoBuild(w).Tasks.Count == 0, "todo startups: none the day after");
    }
}
