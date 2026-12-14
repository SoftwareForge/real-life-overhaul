using System;
using System.Collections.Generic;
using System.Diagnostics;
using RealLifeOverhaul.Tech;

// The to do list's own rules (Tech/Todo/TodoRules): what is grouped, how the rows are ordered, the badge, the words for a row's day, the firms' summaries and
// the ids that stay between two builds. Run with --tech-todo.
internal static partial class Program
{
    private const int TodoToday = 10;

    private static void TodoListRules()
    {
        TodoKinds();
        TodoOrder();
        TodoLate();
        TodoGroups();
        TodoGroupRow();
        TodoBadge();
        TodoWhen();
        TodoDoneGoes();
        TodoFirms();
        TodoAt();
        TodoTwice();
        TodoSpeed();
        TodoWhenTexts();
    }

    private static TechTask TodoRow(TodoKind kind, TodoUrgency urgency, string place, string subject, int day = -1, string firm = null, string name = null, int count = 1)
    {
        var t = new TechTask { Id = TodoRules.Id(kind, place, subject), Kind = kind, Urgency = urgency, Place = place, Firm = firm ?? ("Firm " + place), Day = day, Count = count };
        t.What = new ViewLine { Key = "what_" + subject, Tone = urgency == TodoUrgency.Now ? ViewTone.Bad : ViewTone.Warn };
        t.Main = new TodoPress { Key = "main_" + subject, Act = TodoAct.Person, Tab = 2, Arg = 7, Place = place, Pick = "person_" + subject };
        t.Tab = 2;
        t.Pick = "person_" + subject;
        if (name != null)
        {
            t.Names.Add(name);
        }
        return t;
    }

    private static TodoList TodoListOf(params TechTask[] tasks)
    {
        var list = new TodoList();
        list.Tasks.AddRange(tasks);
        return list;
    }

    private static string TodoIds(TodoList list)
    {
        var ids = new List<string>();
        foreach (TechTask t in list.Tasks)
        {
            ids.Add(t.Id);
        }
        return string.Join(",", ids);
    }

    private static List<TechTask> TodoRaises(string place, int n, int firstDay = 20)
    {
        var all = new List<TechTask>();
        for (int i = 0; i < n; i++)
        {
            all.Add(TodoRow(TodoKind.Raise, TodoUrgency.Decide, place, "r" + i, firstDay + i, null, "Person " + (char)('A' + i)));
        }
        return all;
    }

    private static void TodoOrder()
    {
        TechTask lateB = TodoRow(TodoKind.ContractLate, TodoUrgency.Now, "b", "late5", 5, "Beta");
        TechTask lateA = TodoRow(TodoKind.ContractLate, TodoUrgency.Now, "a", "late3", 3, "Alpha");
        TechTask soon = TodoRow(TodoKind.NobodyCanWork, TodoUrgency.Now, "a", "soon", 12, "Alpha");
        TechTask soonB = TodoRow(TodoKind.NobodyCanWork, TodoUrgency.Now, "b", "soon", 12, "Beta");
        TechTask ongoing = TodoRow(TodoKind.CostsUnpaid, TodoUrgency.Now, "a", "owed", -1, "Alpha");
        ongoing.Ongoing = true;
        TechTask decide = TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "offer", 11, "Alpha");
        TechTask decideNone = TodoRow(TodoKind.TermSheet, TodoUrgency.Decide, "a", "sheet", -1, "Alpha");
        TechTask later = TodoRow(TodoKind.ReadyToLaunch, TodoUrgency.Later, "a", "launch", -1, "Alpha");
        TechTask laterDay = TodoRow(TodoKind.Register, TodoUrgency.Later, "a", "reg", 14, "Alpha");
        TechTask under = TodoRow(TodoKind.RoleLacking, TodoUrgency.UnderWay, "a", "role", 10, "Alpha");
        TechTask[] all = { later, under, soonB, decideNone, lateB, ongoing, laterDay, decide, soon, lateA };

        TodoList list = TodoListOf(all);
        TodoRules.Finish(list, TodoToday);
        string want = string.Join(",", new[] { lateA.Id, lateB.Id, soon.Id, soonB.Id, ongoing.Id, decide.Id, decideNone.Id, laterDay.Id, later.Id, under.Id });
        Check(TodoIds(list) == want, "todo order: Now before Decide before Later before Under way, late first, then day with none last, then firm (" + TodoIds(list) + ")");

        var back = new List<TechTask>(all);
        back.Reverse();
        var other = new TodoList();
        other.Tasks.AddRange(back);
        TodoRules.Finish(other, TodoToday);
        Check(TodoIds(other) == want, "todo order: the same whatever order the collectors added them in");

        TechTask a = TodoRow(TodoKind.CostsUnpaid, TodoUrgency.Now, "a", "idb", -1, "Same");
        TechTask b = TodoRow(TodoKind.CostsUnpaid, TodoUrgency.Now, "a", "ida", -1, "Same");
        TodoList ties = TodoListOf(a, b);
        TodoRules.Finish(ties, TodoToday);
        Check(ties.Tasks[0] == b && ties.Tasks[1] == a, "todo order: the same urgency, day and firm, and the id decides");

        TechTask first = TodoRow(TodoKind.CostsUnpaid, TodoUrgency.Now, "a", "same", -1, "Same");
        TechTask second = TodoRow(TodoKind.CostsUnpaid, TodoUrgency.Now, "a", "same", -1, "Same");
        TodoList twin = TodoListOf(first, second);
        TodoRules.Finish(twin, TodoToday);
        Check(twin.Tasks[0] == first && twin.Tasks[1] == second, "todo order: two rows alike in everything keep the order they came in");
    }

    // The spec's states by name: dropping one fails here.
    private static void TodoKinds()
    {
        string[] states =
        {
            "Offer", "Tender", "NobodyCanWork", "ContractLate", "ContractFailing", "ContractUnhappy", "ContractSlipping",
            "SupportShort", "NobodyBuilds", "TicketsUnanswered", "Milestone", "HitBonus", "ReadyToLaunch", "NoProduct", "ConceptWaits", "Playtest", "Register",
            "NoSeat", "Leaving", "RivalOffer", "GameOffer", "Raise", "GameComplaint", "Promotion", "Burnout",
            "HireCannotStart", "CounterOffer", "RivalBid", "Applicants", "AdEndedEmpty", "RoleLacking",
            "SessionOutage", "SessionIncident", "SessionSpike", "SessionScope", "SessionRevision", "SessionDue", "SessionFounding", "SessionNoDesks",
            "RepayDemand", "TargetMissed", "SaleNotDone", "ListingBlocked", "Strike", "HandOverStuck", "TermSheet", "RoundOpen", "BoardQuestion", "DirectorLoan", "OfferToBuy", "BakeOff",
            "Roadshow", "FoundersAsk", "FollowOn",
            "CentreDown", "CostsUnpaid", "LicenceEnded", "LicenceEnds", "TooFewTechnicians", "ReviewDue", "GrowthBlocked"
        };
        var missing = new List<string>();
        foreach (string name in states)
        {
            if (!Enum.IsDefined(typeof(TodoKind), name))
            {
                missing.Add(name);
            }
        }
        Check(missing.Count == 0 && states.Length == 61 && Enum.GetNames(typeof(TodoKind)).Length >= states.Length,
            "todo kinds: every state of the spec's table has its kind (missing: " + string.Join(",", missing) + ")");
    }

    private static void TodoLate()
    {
        TechTask slipping = TodoRow(TodoKind.NobodyCanWork, TodoUrgency.Now, "a", "s", TodoToday - 2);
        TechTask register = TodoRow(TodoKind.Register, TodoUrgency.Later, "a", "r", TodoToday - 1);
        TechTask offer = TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "o", TodoToday - 1);
        TechTask dueToday = TodoRow(TodoKind.Register, TodoUrgency.Later, "a", "t", TodoToday);
        TechTask noDay = TodoRow(TodoKind.Register, TodoUrgency.Later, "a", "n", -1);
        TechTask told = TodoRow(TodoKind.Offer, TodoUrgency.Now, "a", "told", TodoToday + 3);
        told.Late = true;
        TodoRules.Finish(TodoListOf(slipping, register, offer, dueToday, noDay, told), TodoToday);
        Check(slipping.Late && register.Late, "todo late: a kind whose day is a due day is late once the day has gone by");
        Check(!offer.Late, "todo late: the last day to act on an offer is not a due day: a gone one is no late row");
        Check(!dueToday.Late && !noDay.Late, "todo late: not on the day itself, not without a day");
        Check(told.Late, "todo late: what the collector says stays");
        Check(TodoRules.DueDay(TodoKind.ContractLate) && TodoRules.DueDay(TodoKind.NobodyCanWork) && TodoRules.DueDay(TodoKind.Register)
            && !TodoRules.DueDay(TodoKind.TermSheet) && !TodoRules.DueDay(TodoKind.Raise), "todo late: the kinds with a due day");
        Check(!TodoRules.DueDay(TodoKind.ContractSlipping) && !TodoRules.DueDay(TodoKind.DirectorLoan),
            "todo late: a project past its day is a late contract, never a slipping one, and a loan's day is the last to act");
    }

    private static void TodoGroups()
    {
        TodoList three = TodoListOf(TodoRaises("a", 3).ToArray());
        TodoRules.Finish(three, TodoToday);
        Check(TodoRules.GroupFrom == 4 && three.Tasks.Count == 3 && !three.Tasks[0].Group, "todo groups: 3 raises at one firm stay 3 rows");

        TodoList four = TodoListOf(TodoRaises("a", 4).ToArray());
        TodoRules.Finish(four, TodoToday);
        Check(four.Tasks.Count == 1 && four.Tasks[0].Group && four.Tasks[0].Count == 4 && four.Tasks[0].Day == 20, "todo groups: 4 become one row with count 4 and the earliest day");

        var mixed = TodoRaises("a", 5);
        mixed.AddRange(TodoRaises("b", 3));
        mixed.Add(TodoRow(TodoKind.Leaving, TodoUrgency.Now, "a", "l1", 15));
        TodoList places = TodoListOf(mixed.ToArray());
        TodoRules.Finish(places, TodoToday);
        Check(places.Tasks.Count == 5 && CountOf(places, TodoKind.Raise, true) == 1 && CountOf(places, TodoKind.Raise, false) == 3,
            "todo groups: counted at one place of one kind, so 5 at a and 3 at b give a group and 3 rows");

        var rivals = new List<TechTask>();
        var late = new List<TechTask>();
        for (int i = 0; i < 7; i++)
        {
            rivals.Add(TodoRow(TodoKind.RivalOffer, TodoUrgency.Decide, "a", "v" + i, 20 + i));
            late.Add(TodoRow(TodoKind.ContractLate, TodoUrgency.Now, "a", "c" + i, 5 + i));
        }
        TodoList never = TodoListOf(rivals.ToArray());
        never.Tasks.AddRange(late);
        never.Tasks.Add(TodoRow(TodoKind.GameOffer, TodoUrgency.Decide, "a", "g1"));
        TodoRules.Finish(never, TodoToday);
        Check(never.Tasks.Count == 15, "todo groups: 7 rival offers and 7 late contracts stay 15 rows with the game's offer, however many (" + never.Tasks.Count + ")");

        foreach (TodoKind always in new[] { TodoKind.Promotion, TodoKind.Burnout, TodoKind.Applicants })
        {
            TodoList one = TodoListOf(TodoRow(always, TodoUrgency.Later, "a", "p1", -1, null, "Ann"));
            one.Tasks[0].About = new ViewLine { Key = "about_p1" };
            TodoRules.Finish(one, TodoToday);
            Check(one.Tasks.Count == 1 && one.Tasks[0].Group && one.Tasks[0].Count == 1 && one.Tasks[0].Id == TodoRules.Id(always, "a", "*"), "todo groups: one " + always + " is a group row");
            Check(one.Tasks[0].About?.Key == "about_p1" && one.Tasks[0].Parts.Count == 1 && one.Tasks[0].Parts[0].Key == "what_p1", "todo groups: a " + always + " alone keeps its own words");
        }
        TodoList twoPlaces = TodoListOf(TodoRow(TodoKind.Promotion, TodoUrgency.Later, "a", "p1"), TodoRow(TodoKind.Promotion, TodoUrgency.Later, "a", "p2"),
            TodoRow(TodoKind.Promotion, TodoUrgency.Later, "b", "p3"));
        TodoRules.Finish(twoPlaces, TodoToday);
        Check(twoPlaces.Tasks.Count == 2 && twoPlaces.Tasks[0].Count + twoPlaces.Tasks[1].Count == 3, "todo groups: promotions are one row a firm");

        var open = TodoRaises("a", 3);
        for (int i = 0; i < 3; i++)
        {
            TechTask u = TodoRow(TodoKind.Raise, TodoUrgency.UnderWay, "a", "u" + i, 30 + i);
            open.Add(u);
        }
        TodoList apart = TodoListOf(open.ToArray());
        TodoRules.Finish(apart, TodoToday);
        Check(apart.Tasks.Count == 6, "todo groups: 3 open and 3 under way are not 6 of a kind");
        var fourUnder = new List<TechTask>();
        for (int i = 0; i < 4; i++)
        {
            fourUnder.Add(TodoRow(TodoKind.Raise, TodoUrgency.UnderWay, "a", "u" + i, 30 + i));
        }
        fourUnder.AddRange(TodoRaises("a", 2));
        TodoList underGroup = TodoListOf(fourUnder.ToArray());
        TodoRules.Finish(underGroup, TodoToday);
        TechTask grouped = underGroup.Tasks.Find(t => t.Group);
        Check(underGroup.Tasks.Count == 3 && grouped != null && grouped.Urgency == TodoUrgency.UnderWay && grouped.Count == 4 && grouped.Id != TodoRules.Id(TodoKind.Raise, "a", "*"),
            "todo groups: 4 under way make a group of their own, under another id than the open ones");
    }

    private static int CountOf(TodoList list, TodoKind kind, bool groups)
    {
        int n = 0;
        foreach (TechTask t in list.Tasks)
        {
            if (t.Kind == kind && t.Group == groups)
            {
                n++;
            }
        }
        return n;
    }

    private static void TodoGroupRow()
    {
        var parts = TodoRaises("a", 8, 30);
        parts[5].Day = 12;
        parts[5].Urgency = TodoUrgency.Now;
        parts[5].Late = true;
        parts[2].Count = 3;
        parts[5].How = new ViewLine { Key = "how_f" };
        parts[5].Leave = new ViewLine { Key = "leave_f" };
        parts[5].Who = new ViewLine { Key = "who_f", Pairs = new[] { "a", "1" } };
        parts[0].How = new ViewLine { Key = "how_a" };
        parts[0].Who = new ViewLine { Key = "who_a" };
        parts[0].About = new ViewLine { Key = "about_a" };
        parts[0].Names.Add("Aaron");
        TodoList list = TodoListOf(parts.ToArray());
        TodoRules.Finish(list, TodoToday);
        TechTask g = list.Tasks[0];
        Check(list.Tasks.Count == 1 && g.Group && g.Kind == TodoKind.Raise && g.Place == "a" && g.Firm == "Firm a" && g.Id == TodoRules.Id(TodoKind.Raise, "a", "*"),
            "todo group: one row of the kind at the place, with the firm and an id of kind and place");
        Check(g.Urgency == TodoUrgency.Now && g.Day == 12 && g.Late && g.Count == 10,
            "todo group: the most urgent urgency, the earliest day, late if a part is, the full count (" + g.Urgency + " " + g.Day + " " + g.Count + ")");
        Check(string.Join(",", g.Names) == "Person F,Aaron,Person A,Person B,Person C,Person D", "todo group: the first six names by day then name (" + string.Join(",", g.Names) + ")");
        Check(string.Join(",", g.Parts.ConvertAll(l => l.Key)) == "what_r5,what_r0,what_r1,what_r2,what_r3,what_r4", "todo group: the short lines of six parts in the order of the names ("
            + string.Join(",", g.Parts.ConvertAll(l => l.Key)) + ")");
        Check(g.What != null && g.What.Key == "reallife_todo_raise_many" && g.What.Pairs.Length == 4 && g.What.Pairs[0] == "count" && g.What.Pairs[1] == "10" && g.What.Pairs[2] == "firm"
            && g.What.Pairs[3] == "Firm a", "todo group: the words are the kind's own 'many' text with the count and the firm");
        Check(g.Main != null && g.Main.Act == TodoAct.Open && g.Main.Tab == 2 && g.Main.Pick == null && g.Main.Place == "a" && g.Tab == 2 && g.Pick == null
            && g.Main.Key == "reallife_todo_open", "todo group: parts dealt with on different pages: the button opens the place, not the first person (" + g.Main?.Pick + ")");
        Check(g.Other == null && g.Refuse == null && g.About == null, "todo group: no yes or no, and the box lists the names, so no figures of one part");
        Check(g.How.Key == "how_f" && g.Leave.Key == "leave_f" && g.Who.Key == "who_f", "todo group: how, who and what happens are the first part's, the most urgent then earliest");
        Check(g.Picks.Count == 8 && g.Picks[0] == "person_r5" && g.Picks.Contains("person_r7") && list.At(2, "person_r3") == g && list.At(2, "person_nobody") == null && list.At(2, null) == null,
            "todo group: it keeps the picks of all its parts, and a notice about any of them finds the row (" + g.Picks.Count + ")");

        var same = TodoRaises("a", 4);
        foreach (TechTask s in same)
        {
            s.Pick = "firm_a";
        }
        TodoList together = TodoListOf(same.ToArray());
        TodoRules.Finish(together, TodoToday);
        Check(together.Tasks[0].Pick == "firm_a" && together.Tasks[0].Main.Pick == "firm_a" && together.Tasks[0].Picks.Count == 1 && together.At(2, "firm_a") == together.Tasks[0],
            "todo group: parts dealt with on one page keep it");
        Check(together.Tasks[0].How == null && together.Tasks[0].Who == null, "todo group: nothing to take where the parts say nothing");

        TodoList apps = TodoListOf(TodoRow(TodoKind.Applicants, TodoUrgency.Decide, "a", "ads", 25, null, "Ad 1"));
        TodoRules.Finish(apps, TodoToday);
        Check(apps.Tasks[0].Main.Act == TodoAct.Applicants && apps.Tasks[0].Main.Key == "reallife_todo_applicants" && apps.Tasks[0].What.Key == "reallife_todo_applicants_many",
            "todo group: applicants open their own page");

        var later = TodoRaises("a", 4);
        later[0].Day = -1;
        later[0].Ongoing = true;
        TodoList noDay = TodoListOf(later.ToArray());
        TodoRules.Finish(noDay, TodoToday);
        Check(noDay.Tasks[0].Day == 21 && !noDay.Tasks[0].Ongoing, "todo group: a part with no day does not set the day");
        foreach (TechTask p in later)
        {
            p.Day = -1;
        }
        TodoList none = TodoListOf(later.ToArray());
        TodoRules.Finish(none, TodoToday);
        Check(none.Tasks[0].Day == -1 && none.Tasks[0].Ongoing, "todo group: with no day at all it is ongoing where a part is");

        Check(TodoRules.ManyKey(TodoKind.Promotion) == "reallife_todo_promotion_many" && TodoRules.ManyKey(TodoKind.ReadyToLaunch) == "reallife_todo_readytolaunch_many",
            "todo group: the key of the 'many' text is a rule of the kind's name");
    }

    private static void TodoBadge()
    {
        TodoList list = TodoListOf(TodoRow(TodoKind.CostsUnpaid, TodoUrgency.Now, "a", "1"), TodoRow(TodoKind.CentreDown, TodoUrgency.Now, "a", "2"),
            TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "3"),
            TodoRow(TodoKind.ReadyToLaunch, TodoUrgency.Later, "a", "4"), TodoRow(TodoKind.RoleLacking, TodoUrgency.UnderWay, "a", "5"));
        Check(list.Badge == 3, "todo badge: Now and Decide only (" + list.Badge + ")");
        var raises = TodoRaises("a", 5);
        raises.Add(TodoRow(TodoKind.CostsUnpaid, TodoUrgency.Now, "a", "x"));
        TodoList grouped = TodoListOf(raises.ToArray());
        TodoRules.Finish(grouped, TodoToday);
        Check(grouped.Badge == 2, "todo badge: a group counts as one row (" + grouped.Badge + ")");
        Check(new TodoList().Badge == 0, "todo badge: nothing is none");
    }

    private static string TodoWhenOf(TechTask t, int day = TodoToday)
    {
        ViewLine l = TodoRules.When(t, day);
        return l.Key + "|" + l.Tone + "|" + (l.Pairs == null ? string.Empty : string.Join(",", l.Pairs));
    }

    private static void TodoWhen()
    {
        TechTask late = TodoRow(TodoKind.ContractLate, TodoUrgency.Now, "a", "l", TodoToday - 2);
        late.Late = true;
        TechTask one = TodoRow(TodoKind.ContractLate, TodoUrgency.Now, "a", "l1", TodoToday - 1);
        one.Late = true;
        Check(TodoWhenOf(late) == "reallife_todo_when_late|Bad|days,2", "todo when: 2 days late, red (" + TodoWhenOf(late) + ")");
        Check(TodoWhenOf(one) == "reallife_todo_when_late_one|Bad|", "todo when: one day late in the singular (" + TodoWhenOf(one) + ")");
        Check(TodoWhenOf(TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "t", TodoToday)) == "reallife_todo_when_today|Warn|", "todo when: today, orange");
        Check(TodoWhenOf(TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "m", TodoToday + 1)) == "reallife_todo_when_tomorrow|Warn|", "todo when: tomorrow, orange");
        Check(TodoWhenOf(TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "i", TodoToday + 5)) == "reallife_todo_when_in|Plain|days,5", "todo when: in 5 days, plain");
        TechTask ongoing = TodoRow(TodoKind.CostsUnpaid, TodoUrgency.Now, "a", "o");
        ongoing.Ongoing = true;
        Check(TodoWhenOf(ongoing) == "reallife_todo_when_ongoing|Warn|", "todo when: ongoing, orange");
        Check(TodoWhenOf(TodoRow(TodoKind.ReadyToLaunch, TodoUrgency.Later, "a", "f")) == "reallife_todo_when_free|Plain|", "todo when: when you like, the plainest tone (the views have no grey)");
        TechTask gone = TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "g", TodoToday - 3);
        Check(TodoWhenOf(gone) == "reallife_todo_when_today|Warn|", "todo when: a day gone by that is not late reads as today");
        TechTask noDayLate = TodoRow(TodoKind.ContractLate, TodoUrgency.Now, "a", "nd");
        noDayLate.Late = true;
        Check(TodoWhenOf(noDayLate) == "reallife_todo_when_late_one|Bad|", "todo when: late without a day reads as one day at least");

        TodoList list = TodoListOf(TodoRow(TodoKind.Register, TodoUrgency.Later, "a", "r", TodoToday - 4));
        TodoRules.Finish(list, TodoToday);
        Check(TodoWhenOf(list.Tasks[0]) == "reallife_todo_when_late|Bad|days,4", "todo when: a row Finish made late says how many days");
        Check(TodoWhenOf(list.Tasks[0], TodoToday + 1) == "reallife_todo_when_late|Bad|days,5", "todo when: and counts on with the days");
    }

    private static List<TechTask> TodoBuild(bool withDone)
    {
        var all = new List<TechTask>();
        all.Add(TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "c1", 15));
        all.Add(TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "c2", 16));
        if (withDone)
        {
            all.Add(TodoRow(TodoKind.Tender, TodoUrgency.Decide, "b", "t1", 17));
        }
        all.AddRange(TodoRaises("a", 5));
        all.Add(TodoRow(TodoKind.CostsUnpaid, TodoUrgency.Now, "b", "owed"));
        return all;
    }

    private static void TodoDoneGoes()
    {
        TodoList first = TodoListOf(TodoBuild(true).ToArray()), again = TodoListOf(TodoBuild(true).ToArray()), without = TodoListOf(TodoBuild(false).ToArray());
        TodoRules.Finish(first, TodoToday);
        TodoRules.Finish(again, TodoToday);
        TodoRules.Finish(without, TodoToday);
        string tender = TodoRules.Id(TodoKind.Tender, "b", "t1");
        Check(TodoIds(first) == TodoIds(again) && first.Find(tender) != null, "todo done: the same state gives the same ids in the same order");
        Check(without.Find(tender) == null && without.Tasks.Count == first.Tasks.Count - 1, "todo done: the one done is gone, and Find gives null");
        var rest = new List<string>(TodoIds(first).Split(','));
        rest.Remove(tender);
        Check(string.Join(",", rest) == TodoIds(without), "todo done: the others keep their ids and their order");
        Check(first.Find(TodoRules.Id(TodoKind.Raise, "a", "*")) != null && first.Find(TodoRules.Id(TodoKind.Raise, "a", "*")).Group, "todo done: a group is found by the id of its kind and place");
        Check(first.Find(null) == null && first.Find("nothing") == null && TodoRules.Id(TodoKind.Offer, "a", "c1") == "Offer|a|c1" && TodoRules.Id(TodoKind.Raise, "a") == "Raise|a|",
            "todo done: an id is the kind's name, the place and the subject");
    }

    private static void TodoFirms()
    {
        var parts = TodoRaises("a", 4);
        parts.Add(TodoRow(TodoKind.CostsUnpaid, TodoUrgency.Now, "a", "owed", -1, "Alpha"));
        parts[0].Firm = parts[1].Firm = parts[2].Firm = parts[3].Firm = "Alpha";
        parts.Add(TodoRow(TodoKind.ReadyToLaunch, TodoUrgency.Later, "a", "launch", -1, "Alpha"));
        parts.Add(TodoRow(TodoKind.RoleLacking, TodoUrgency.UnderWay, "a", "role", -1, "Alpha"));
        parts.Add(TodoRow(TodoKind.ReadyToLaunch, TodoUrgency.Later, "c", "launch", -1, "Gamma"));
        parts.Add(TodoRow(TodoKind.CentreDown, TodoUrgency.Now, "dc", "down", -1, "Data centre"));
        TodoList list = TodoListOf(parts.ToArray());
        list.Firms.Add(new TodoFirm { Place = "a", Name = "Alpha" });
        list.Firms.Add(new TodoFirm { Place = "b", Name = "Beta", Now = 9, Decide = 9, Other = 9, Why = new ViewLine { Key = "old" } });
        list.Firms.Add(new TodoFirm { Place = "c", Name = "Gamma" });
        list.Handled = 3;
        TodoRules.Finish(list, TodoToday);
        TodoFirm a = TodoFirmOf(list, "a"), b = TodoFirmOf(list, "b"), c = TodoFirmOf(list, "c"), dc = TodoFirmOf(list, "dc");
        Check(list.Firms.Count == 4 && list.Firms[0].Place == "a" && list.Firms[1].Place == "b" && list.Firms[2].Place == "c" && list.Firms[3].Place == "dc",
            "todo firms: the collector's entries keep their order and a place with tasks but no entry follows");
        Check(a.Now == 1 && a.Decide == 1 && a.Other == 2 && a.Name == "Alpha",
            "todo firms: rows a firm has, by urgency, a group as one, the rest (Later and Under way) as other (" + a.Now + " " + a.Decide + " " + a.Other + ")");
        Check(a.Why != null && a.Why.Key == "what_owed", "todo firms: why is the most urgent row's words");
        Check(b.Now == 0 && b.Decide == 0 && b.Other == 0 && b.Why == null && b.Name == "Beta", "todo firms: a firm with nothing to do is fine, and old figures are not kept");
        Check(c.Other == 1 && c.Now == 0 && c.Why == null, "todo firms: a firm with only things that can wait is fine too");
        Check(dc.Name == "Data centre" && dc.Now == 1, "todo firms: a place without an entry is named by its tasks' firm");
        Check(list.Handled == 3, "todo firms: what the managers handle is the collector's");
        var empty = new TodoList();
        TodoRules.Finish(empty, TodoToday);
        Check(empty.Tasks.Count == 0 && empty.Firms.Count == 0 && empty.Badge == 0, "todo firms: an empty list stays empty");
    }

    private static TodoFirm TodoFirmOf(TodoList list, string place)
    {
        foreach (TodoFirm f in list.Firms)
        {
            if (f.Place == place)
            {
                return f;
            }
        }
        return default(TodoFirm);
    }

    private static void TodoAt()
    {
        TechTask x = TodoRow(TodoKind.Offer, TodoUrgency.Decide, "a", "x", 14);
        TechTask y = TodoRow(TodoKind.Offer, TodoUrgency.Now, "a", "y", 13);
        y.Tab = x.Tab = 1;
        y.Pick = x.Pick = "contract_9";
        TechTask z = TodoRow(TodoKind.Offer, TodoUrgency.Later, "a", "z");
        z.Tab = 1;
        z.Pick = "contract_3";
        TodoList list = TodoListOf(x, y, z);
        TodoRules.Finish(list, TodoToday);
        Check(list.At(1, "contract_9") == y && list.At(1, "contract_3") == z, "todo at: the first row in order whose page is that tab and pick");
        Check(list.At(1, "contract_4") == null && list.At(0, "contract_9") == null && list.At(1, null) == null, "todo at: none when no row is there");
    }

    private static void TodoTwice()
    {
        var all = TodoBuild(true);
        all.AddRange(TodoRaises("b", 4));
        all.Add(TodoRow(TodoKind.Promotion, TodoUrgency.Later, "a", "p1", -1, null, "Pat"));
        var late = TodoRow(TodoKind.Register, TodoUrgency.Later, "a", "r", TodoToday - 3);
        all.Add(late);
        TodoList list = TodoListOf(all.ToArray());
        list.Firms.Add(new TodoFirm { Place = "a", Name = "Firm a" });
        TodoRules.Finish(list, TodoToday);
        string ids = TodoIds(list), firms = TodoFirmsText(list);
        int rows = list.Tasks.Count, badge = list.Badge;
        TodoRules.Finish(list, TodoToday);
        Check(TodoIds(list) == ids && TodoFirmsText(list) == firms && list.Tasks.Count == rows && list.Badge == badge && list.Tasks.Find(t => t.Group && t.Count > 5) == null,
            "todo twice: finishing a finished list changes nothing, no group of groups, no figure counted twice");
    }

    private static string TodoFirmsText(TodoList list)
    {
        var s = new List<string>();
        foreach (TodoFirm f in list.Firms)
        {
            s.Add(f.Place + ":" + f.Name + ":" + f.Now + "/" + f.Decide + "/" + f.Other + ":" + (f.Why == null ? "-" : f.Why.Key));
        }
        return string.Join(";", s);
    }

    private static void TodoSpeed()
    {
        TodoList Make()
        {
            var list = new TodoList();
            for (int i = 0; i < 600; i++)
            {
                TodoKind kind = i % 3 == 0 ? TodoKind.Raise : i % 3 == 1 ? TodoKind.Leaving : TodoKind.ReadyToLaunch;
                list.Tasks.Add(TodoRow(kind, (TodoUrgency)(i % 4), "p" + (i % 40), "s" + i, i % 50, null, "Name " + i));
            }
            return list;
        }
        TodoRules.Finish(Make(), TodoToday);
        double best = double.MaxValue;   // the best of several runs, so a busy machine does not fail it
        for (int run = 0; run < 7; run++)
        {
            TodoList timed = Make();
            var watch = Stopwatch.StartNew();
            TodoRules.Finish(timed, TodoToday);
            watch.Stop();
            best = Math.Min(best, watch.Elapsed.TotalMilliseconds);
        }
        Check(best < 10, "todo speed: 600 tasks at 40 places are finished in under 10 ms (best " + best + " ms)");
    }

    private static void TodoWhenTexts()
    {
        string[] keys = { "late", "late_one", "today", "tomorrow", "in", "ongoing", "free" };
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            foreach (string k in keys)
            {
                string text = LocaleText(code, "reallife_todo_when_" + k);
                bool days = k == "late" || k == "in";
                Check(!string.IsNullOrEmpty(text) && text.Contains("{days}") == days && text.IndexOf('\u2013') < 0 && text.IndexOf('\u2014') < 0 && text.Length <= 30,
                    "todo texts: when " + k + " is written in " + code + (days ? " with the days" : string.Empty) + " and is short (" + text + ")");
            }
            foreach (string k in new[] { "reallife_todo_open", "reallife_todo_applicants" })
            {
                string text = LocaleText(code, k);
                Check(!string.IsNullOrEmpty(text) && text.Length <= 30 && text.IndexOf('\u2013') < 0 && text.IndexOf('\u2014') < 0, "todo texts: " + k + " is written in " + code + " (" + text + ")");
            }
        }
        string english = LocaleText("en", "reallife_todo_when_today");
        Check(LocaleText("pt", "reallife_todo_when_today") != english && LocaleText("zh-cn", "reallife_todo_when_today") != english,
            "todo texts: Portuguese and Chinese are no English copies");
    }
}
