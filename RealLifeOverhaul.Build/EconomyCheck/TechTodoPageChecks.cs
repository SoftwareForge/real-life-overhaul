using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// A contract's first page and its row in the table (Tech/Todo/WorkPage): where it stands, when it is done and what it lacks, with the button of its task on the to do
// list. Run with --tech-todo.
internal static partial class Program
{
    private const string OverKey = "reallife_tech_over_", OverDone = "reallife_tech_col_progress", OverDue = "reallife_tech_col_due", OverExpected = "reallife_tech_col_expected";
    private const string OverGets = OverKey + "gets", OverSatisfied = "reallife_tech_col_satisfaction", OverWork = "reallife_tech_col_work";

    private static readonly HashSet<string> OverKeysSeen = new HashSet<string>(StringComparer.Ordinal);
    private static TodoList _overList;   // the list the last page was made beside

    private static void TodoPages()
    {
        WorkPageLate();
        WorkPageOnTime();
        WorkPageThreatened();
        WorkPageUnderWay();
        WorkPageIdle();
        WorkPageUnknown();
        WorkPageService();
        WorkPageOffer();
        WorkPageTender();
        WorkPageEnded();
        WorkPageWorked();
        WorkPageBar();       // TechTodoPageAgreeChecks.cs
        WorkPageBidder();
        WorkPageOwner();
        WorkPageColumns();
        WorkPageCells();
        WorkPageSources();
        WorkPageTexts();
    }

    private static OverPage OverOf(TodoWorld w, int id, WorkedOn worked = null, string place = "todo")
    {
        _overList = TodoBuild(w);
        OverPage page = WorkPage.Of(w, _overList, w.At(place), w.Firms.ContractOf(id), "Website build", worked);
        OverNote(new ViewLine { Key = page.Chip }, false);
        foreach (OverCard card in page.Cards)
        {
            OverNote(new ViewLine { Key = card.TitleKey }, false);
            Check(card.Parts.Count > 0, "work page: " + card.TitleKey + " is not empty");
            foreach (OverPart part in card.Parts)
            {
                OverNote(part.LabelKey != null ? new ViewLine { Key = part.LabelKey } : null, false);
                OverNote(part.Says, part.Kind == OverKind.Line || part.Kind == OverKind.Note);
                Check(part.Value != null || part.Says != null, "work page: " + card.TitleKey + " has no part that says nothing");
            }
        }
        foreach (TodoPress p in new[] { page.Main, page.Other, page.Refuse })
        {
            OverNote(p != null ? new ViewLine { Key = p.Key, Pairs = p.Pairs } : null, false);
        }
        Check(page.Other != null && page.Other.Act == TodoAct.Open && page.Other.Arg == OverPage.Second && page.Other.Pick == "work:" + id && page.Other.Key == OverKey + "details",
            "work page: the grey button is always the second page");
        Check(page.Main == null || page.Main.Act != TodoAct.Open, "work page: the green button never leads to the page it stands on");
        return page;
    }

    private static void OverNote(ViewLine l, bool sentence)
    {
        TodoNote(l, sentence);
        if (l != null)
        {
            OverKeysSeen.Add(l.Key);
        }
    }

    // A card's row or bar by its label, or its line or note by what it says.
    private static OverPart OverPartOf(OverPage page, string card, string key)
    {
        OverCard c = OverCardOf(page, card);
        return c?.Parts.Find(p => p.Kind == OverKind.Row || p.Kind == OverKind.Bar ? p.LabelKey == key : p.Says?.Key == key);
    }

    private static OverCard OverCardOf(OverPage page, string card) => page.Cards.Find(c => c.TitleKey == OverKey + card);

    private static string OverTold(OverPage page)
    {
        string s = page.Title + " [" + page.Chip + " " + page.ChipTone + "]";
        foreach (OverCard c in page.Cards)
        {
            s += " | " + c.TitleKey.Replace(OverKey, string.Empty) + ":";
            foreach (OverPart p in c.Parts)
            {
                s += " " + (p.LabelKey ?? p.Label) + "=" + (p.Value ?? TodoPairsOf(p.Says)) + (p.Kind == OverKind.Bar ? " at " + p.Share : string.Empty) + " " + p.Tone + ",";
            }
        }
        return s + " [" + page.Main?.Act + " " + page.Other?.Act + " " + page.Refuse?.Act + "]";
    }

    // A part's tone, and what it says: the figure, or the key with these values.
    private static bool OverSays(OverPart p, CellTone tone, string says, params string[] values) => p != null && p.Tone == tone
        && (p.Value == says || p.Says != null && p.Says.Key == says && Array.TrueForAll(values, v => p.Says.Pairs != null && Array.IndexOf(p.Says.Pairs, v) >= 0));

    private static void WorkPageLate()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 210));
        OverPage p = OverOf(w, 7);
        TechTask t = TodoFind(_overList, TodoKind.ContractLate, "7");
        Check(p.Title == "Client 7" && p.Subtitle == "Website build, Todo Ltd" && p.Chip == OverKey + "late" && p.ChipTone == CellTone.Red,
            "work page late: the client, the work with the firm, late in red (" + OverTold(p) + ")");
        OverPart done = OverPartOf(p, "stands", OverDone), gets = OverPartOf(p, "needs", OverGets);
        Check(done.Kind == OverKind.Bar && done.Share == 620 && OverSays(done, CellTone.Orange, OverKey + "done_of", "62%", "149", "240"), "work page late: the bar with percent and points");
        Check(OverSays(OverPartOf(p, "stands", OverDue), CellTone.Red, OverKey + "day_late", "day 210", "2"), "work page late: due in red, with the days since");
        Check(OverSays(OverPartOf(p, "stands", OverExpected), CellTone.Red, "day 227"), "work page late: expected in red (" + OverTold(p) + ")");
        Check(gets.Kind == OverKind.Bar && gets.Share == 9 * 1000 / 19 && OverSays(gets, CellTone.Red, OverKey + "gets_of", "9", "19"),
            "work page late: 9 points a working day against the 19 that would be in time");
        Check(OverSays(OverPartOf(p, "needs", OverKey + "short"), CellTone.Red, OverKey + "short", "reallife_todo_role_builders_many"), "work page late: short of so many engineers");
        Check(OverPartOf(p, "needs", "reallife_todo_does_web") != null, "work page late: and who does such work");
        Check(p.Main == t.Main && p.Main.Act == TodoAct.NewAd && p.Refuse == null, "work page late: the green button is the task's own; giving it up is only on the second page");
        w.Day = 211;
        Check(OverSays(OverPartOf(OverOf(w, 7), "stands", OverDue), CellTone.Red, OverKey + "day_late_one", "day 210"), "work page late: one day late");
        w.Day = 210;
        p = OverOf(w, 7);
        Check(OverSays(OverPartOf(p, "stands", OverDue), CellTone.Plain, "day 210") && p.Chip == OverKey + "slips", "work page late: not late on the due day itself");
        // late and done within the week: nobody is asked for
        w = TodoWorldOf(FirmKind.Consultancy, 60, 2, TodoWork(7, WorkKind.Integration, 240, 149, 190, 210));
        p = OverOf(w, 7);
        Check(p.Chip == OverKey + "late" && p.Main == null && OverSays(OverPartOf(p, "needs", OverKey + "covered"), CellTone.Green, OverKey + "covered")
            && OverPartOf(p, "needs", OverGets)?.Tone == CellTone.Green && OverPartOf(p, "stands", OverExpected)?.Tone == CellTone.Red,
            "work page late: soon done without more people (" + OverTold(p) + ")");
        w = TodoWorldOf(FirmKind.Design, 16, 2, TodoWork(7, WorkKind.Branding, 240, 149, 190, 210));
        p = OverOf(w, 7);
        Check(p.Main.Act == TodoAct.NewAd && p.Main.Arg == TalentCatalogue.UxDesigner && OverPartOf(p, "needs", "reallife_todo_does_designers") != null
            && OverPartOf(p, "needs", OverKey + "short").Says.Pairs[1].Contains("designers"), "work page late: branding is short of designers (" + OverTold(p) + ")");
    }

    // The first is in time, the second is not: what the firm lacks is none of the first one's business.
    private static void WorkPageOnTime()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(8, WorkKind.Website, 30, 10, 205, 227), TodoWork(7, WorkKind.Website, 240, 149, 190, 213));
        OverPage p = OverOf(w, 8);
        OverPart expected = OverPartOf(p, "stands", OverExpected);
        Check(w.Places[0].Short.Count > 0 && TodoFind(_overList, TodoKind.ContractSlipping, "8") == null, "work page on time: the firm is short, and not because of this one");
        Check(p.Chip == OverKey + "on_time" && p.ChipTone == CellTone.Green && p.Main == null && p.Refuse == null, "work page on time: in green, Details is the only button (" + OverTold(p) + ")");
        Check(OverSays(OverPartOf(p, "stands", OverDue), CellTone.Plain, "day 227") && OverSays(expected, CellTone.Plain, "day " + w.Places[0].Forecast.Of(8).Finish),
            "work page on time: due and expected plain, by the firm's forecast");
        Check(OverSays(OverPartOf(p, "needs", OverKey + "covered"), CellTone.Green, OverKey + "covered") && OverPartOf(p, "needs", OverKey + "short") == null,
            "work page on time: covered, however much others lack");
        // due on a weekend it is done the Monday after with any number of people: the list is silent, and the page says why the day is orange
        w.Firms.ContractOf(8).Due = 225;
        p = OverOf(w, 8);
        Check(OverSays(OverPartOf(p, "stands", OverExpected), CellTone.Orange, "day 226") && OverPartOf(p, "needs", OverKey + "covered") != null && p.ChipTone == CellTone.Plain && p.Main == null
            && OverSays(OverPartOf(p, "needs", OverKey + "time_why"), CellTone.Plain, OverKey + "time_why"), "work page on time: a day later whatever the people (" + OverTold(p) + ")");
    }

    private static void WorkPageThreatened()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 220));
        OverPage p = OverOf(w, 7);
        Check(p.Chip == OverKey + "slips" && p.ChipTone == CellTone.Orange && OverSays(OverPartOf(p, "stands", OverDue), CellTone.Plain, "day 220")
            && OverSays(OverPartOf(p, "stands", OverExpected), CellTone.Orange, "day 227"), "work page threatened: will be late in orange, due still plain (" + OverTold(p) + ")");
        Check(OverPartOf(p, "needs", OverKey + "short")?.Tone == CellTone.Orange && OverPartOf(p, "needs", OverGets)?.Tone == CellTone.Orange && p.Main.Act == TodoAct.NewAd,
            "work page threatened: short in orange, and the ad");
        // four and more are one row of the list, whose button opens the tab: each page still has the button of its own contract
        for (int i = 10; i < 14; i++)
        {
            w.Firms.Contracts.Add(TodoWork(i, WorkKind.Website, 240, 149, 190, 220));
        }
        p = OverOf(w, 11);
        TechTask group = _overList.At(TodoRules.TabContracts, "work:11");
        Check(group != null && group.Group && p.Main != null && p.Main.Act == TodoAct.NewAd && p.Chip == OverKey + "slips",
            "work page threatened: of a group the contract's own button (" + OverTold(p) + ")");
        // no number of people saves it: the client gives up before
        w = TodoWorldOf(FirmKind.Consultancy, 1, 1, TodoWork(7, WorkKind.Website, 400000, 0, 211, 212));
        p = OverOf(w, 7);
        Check(OverSays(OverPartOf(p, "stands", OverExpected), CellTone.Orange, OverKey + "never") && OverPartOf(p, "needs", OverKey + "time_why") != null && p.Main == null,
            "work page threatened: not at this pace, and more people would not help (" + OverTold(p) + ")");
    }

    private static void WorkPageUnderWay()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 210));
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 205, 219));
        OverPage p = OverOf(w, 7);
        Check(OverSays(OverPartOf(p, "needs", "reallife_todo_under_ad"), CellTone.Grey, "reallife_todo_under_ad", "219") && OverPartOf(p, "needs", OverKey + "short") == null
            && p.Main.Act == TodoAct.Applicants && p.Main.Arg == 1 && p.Chip == OverKey + "late", "work page under way: the task's words in grey and its button, still late (" + OverTold(p) + ")");
        w.Hiring.Ads[0].To = 206;
        w.Hiring.Applicants.Add(TodoShortApplicant(1, 1, ApplyStage.Accepted, 216));
        w.Hiring.Applicants.Add(TodoShortApplicant(2, 1, ApplyStage.Accepted, 218));
        p = OverOf(w, 7);
        Check(OverPartOf(p, "needs", "reallife_todo_under_starts") != null && p.Main == null, "work page under way: hired, so there is nothing to press (" + OverTold(p) + ")");
    }

    private static void WorkPageIdle()
    {
        const string why = "Closed: no internet plan.";
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 240));
        w.Places[0].Firm.Idle = (int)Idle.NetNone;
        w.Places[0].Firm.IdleWords = why;
        OverPage p = OverOf(w, 7, new WorkedOn { Why = why });
        Check(p.Chip == OverKey + "idle" && p.ChipTone == CellTone.Red && OverPartOf(p, "needs", OverGets) == null
            && OverSays(OverPartOf(p, "needs", "reallife_todo_about_idle"), CellTone.Red, "reallife_todo_about_idle", why), "work page idle: the reason in words and no bar (" + OverTold(p) + ")");
        Check(OverSays(OverPartOf(p, "stands", OverExpected), CellTone.Orange, OverKey + "never") && OverSays(OverPartOf(p, "stands", OverDue), CellTone.Plain, "day 240"),
            "work page idle: no day is promised");
        Check(p.Main != null && p.Main == TodoFind(_overList, TodoKind.NobodyCanWork).Main && p.Main.Act == TodoAct.Internet, "work page idle: without a task of its own, the button of the firm's");
        Check(OverPartOf(p, "worked", OverKey + "nobody")?.Tone == CellTone.Plain, "work page idle: the reason is not said twice");
        w.Firms.Contracts[0].Due = 210;
        p = OverOf(w, 7);
        Check(p.Chip == OverKey + "late" && p.Main == TodoFind(_overList, TodoKind.ContractLate, "7").Main && OverPartOf(p, "stands", OverExpected)?.Tone == CellTone.Red,
            "work page idle: late all the same (" + OverTold(p) + ")");
    }

    private static void WorkPageUnknown()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 220));
        Array.Clear(w.Places[0].File.Week.Days, 0, 7);
        OverPage p = OverOf(w, 7);
        Check(OverSays(OverPartOf(p, "stands", OverExpected), CellTone.Plain, OverKey + "unknown") && p.Chip == "reallife_tech_stage_active" && p.ChipTone == CellTone.Plain && p.Main == null,
            "work page unknown: known after the first working day, and nothing is called late or on time (" + OverTold(p) + ")");
        Check(OverPartOf(p, "needs", OverGets) == null && OverPartOf(p, "needs", OverKey + "covered") == null && OverPartOf(p, "needs", "reallife_todo_does_web") != null,
            "work page unknown: no bar and no verdict, only who does it");
        w.Firms.Contracts[0] = TodoService(700);
        p = OverOf(w, 8);
        Check(OverPartOf(p, "needs", OverKey + "unknown") != null && OverPartOf(p, "needs", OverGets) == null, "work page unknown: a service says it where its needs stand (" + OverTold(p) + ")");
    }

    private static void WorkPageService()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoService(700));
        OverPage p = OverOf(w, 8);
        OverPart bar = OverPartOf(p, "stands", OverSatisfied);
        Check(bar.Kind == OverKind.Bar && bar.Share == 700 && OverSays(bar, CellTone.Plain, "70%") && OverSays(OverPartOf(p, "stands", OverKey + "month"), CellTone.Plain, "$4000")
            && OverSays(OverPartOf(p, "stands", OverKey + "until"), CellTone.Plain, "day 500") && OverPartOf(p, "stands", OverExpected) == null,
            "work page service: satisfaction as the bar, what it bills a month and until when (" + OverTold(p) + ")");
        Check(p.Chip == "reallife_tech_stage_active" && p.ChipTone == CellTone.Green && OverSays(OverPartOf(p, "needs", OverGets), CellTone.Green, OverKey + "gets_of", "2")
            && OverPartOf(p, "needs", OverKey + "covered") != null && p.Main == null, "work page service: it gets its work, so it is covered");
        w.Firms.Contracts[0].Satisfaction = 449;
        p = OverOf(w, 8);
        Check(p.Chip == OverKey + "unhappy" && p.ChipTone == CellTone.Red && OverPartOf(p, "stands", OverSatisfied)?.Tone == CellTone.Red && p.Main.Act == TodoAct.Rota
            && OverPartOf(p, "needs", "reallife_todo_how_weekend") != null && OverPartOf(p, "needs", OverKey + "covered") == null,
            "work page service: unhappy for the weekends, and the rota (" + OverTold(p) + ")");
        w.Firms.Contracts.Insert(0, TodoWork(2, WorkKind.Integration, 8000, 3000, TodoDay - 5, TodoDay + 40));
        p = OverOf(w, 8);
        Check(p.Chip == OverKey + "failing" && p.Main.Act == TodoAct.NewAd && OverPartOf(p, "needs", OverGets).Share == 0 && OverPartOf(p, "needs", OverKey + "short") != null,
            "work page service: about to leave without its work (" + OverTold(p) + ")");
        w.Firms.Contracts[1].Satisfaction = 700;
        p = OverOf(w, 8);
        Check(OverSays(OverPartOf(p, "needs", OverKey + "less_why"), CellTone.Orange, OverKey + "less_why") && p.Main == null && p.ChipTone == CellTone.Plain,
            "work page service: content still and without its work, it is not called covered (" + OverTold(p) + ")");
    }

    private static void WorkPageOffer()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoOffered(1, WorkKind.Website, 12, TodoDay + 3));
        Contract o = w.Firms.Contracts[0];
        OverPage p = OverOf(w, 1);
        Check(p.Chip == "reallife_tech_stage_offered" && p.ChipTone == CellTone.Orange && p.Subtitle == "Website build, Todo Ltd"
            && OverSays(OverPartOf(p, "stands", "reallife_tech_col_value"), CellTone.Plain, "$5000") && OverSays(OverPartOf(p, "stands", OverWork), CellTone.Plain, OverKey + "points", "12")
            && OverSays(OverPartOf(p, "stands", OverKey + "answer"), CellTone.Plain, "day 215"), "work page offer: what it pays, how much work, the last day to answer (" + OverTold(p) + ")");
        Check(OverPartOf(p, "could", "reallife_todo_can_done")?.Tone == CellTone.Green && OverCardOf(p, "needs") == null && OverCardOf(p, "worked") == null,
            "work page offer: whether the firm can do it, with the task's words");
        Check(p.Main == TodoFind(_overList, TodoKind.Offer, "1").Main && p.Main.Act == TodoAct.Take && p.Refuse.Act == TodoAct.Decline && p.Refuse.Pick == "work:1",
            "work page offer: take it on, or decline in red");
        o.Points = 400;
        o.End = TodoDay;
        p = OverOf(w, 1);
        Check(OverPartOf(p, "could", "reallife_todo_can_late")?.Tone == CellTone.Orange && OverPartOf(p, "could", "reallife_todo_can_short")?.Tone == CellTone.Orange
            && OverPartOf(p, "stands", OverKey + "answer")?.Tone == CellTone.Orange, "work page offer: too much work for the people, and today is the last day, in orange (" + OverTold(p) + ")");
        o.NeedSecurity = 900;
        p = OverOf(w, 1);
        Check(p.Main == null && OverPartOf(p, "could", "reallife_todo_needs_security")?.Tone == CellTone.Orange && p.Refuse != null,
            "work page offer: what the client asks and the firm lacks, and no button that would be refused (" + OverTold(p) + ")");
        o.NeedSecurity = 0;
        o.End = TodoDay + 1;
        TodoWaits(w, "firm_pitch", true, "Anna Reyes");
        p = OverOf(w, 1);
        Check(_overList.Tasks.Count == 0 && p.Main != null && p.Main.Act == TodoAct.Take, "work page offer: left to the manager, it can still be taken here");
        w.Firms.Contracts[0] = TodoOffered(1, WorkKind.Managed, 0, TodoDay + 3);
        p = OverOf(w, 1);
        Check(OverSays(OverPartOf(p, "stands", OverKey + "month"), CellTone.Plain, "$5000") && OverSays(OverPartOf(p, "stands", OverWork), CellTone.Plain, OverKey + "points_day", "2")
            && OverPartOf(p, "could", "reallife_todo_can_serve")?.Tone == CellTone.Green, "work page offer: a service pays by the month (" + OverTold(p) + ")");
    }

    private static void WorkPageTender()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoOffered(1, WorkKind.Website, 12, TodoDay + 3, string.Empty));
        Contract t = w.Firms.Contracts[0];
        t.Stage = (int)WorkStage.Tender;
        OverPage p = OverOf(w, 1);
        Check(p.Chip == "reallife_tech_stage_tender" && p.Main == null && p.Refuse.Act == TodoAct.Decline && OverPartOf(p, "could", "reallife_todo_can_days")?.Tone == CellTone.Green,
            "work page tender: the green button is the bid's, drawn with its choices (" + OverTold(p) + ")");
        TodoPlaceIn(w, FirmKind.Consultancy, "b", 1, 1);
        t.Points = 100;
        p = OverOf(w, 1, null, "b");
        Check(p.Subtitle == "Website build" && OverPartOf(p, "could", "reallife_todo_can_never")?.Tone == CellTone.Orange, "work page tender: the words are the chosen firm's (" + OverTold(p) + ")");
        p = OverOf(w, 1, null, "none");
        Check(p.Subtitle == "Website build" && OverCardOf(p, "could") == null && p.Refuse != null, "work page tender: no firm that takes it, and it can still be declined");
        t.Stage = (int)WorkStage.Bid;
        t.Place = "todo";
        t.Bid = 450000;
        p = OverOf(w, 1);
        Check(p.Subtitle == "Website build, Todo Ltd" && p.Chip == "reallife_tech_stage_bid" && p.ChipTone == CellTone.Plain
            && OverSays(OverPartOf(p, "stands", OverKey + "bid"), CellTone.Plain, "$4500")
            && OverSays(OverPartOf(p, "stands", OverKey + "decided"), CellTone.Plain, "day 215") && OverPartOf(p, "could", "reallife_todo_can_days") != null && p.Main == null && p.Refuse == null,
            "work page bid: the bid, its day, whether the firm can do it, and nothing to press (" + OverTold(p) + ")");
    }

    private static void WorkPageEnded()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 240, 190, 210), TodoService(280));
        Contract c = w.Firms.Contracts[0];
        c.Stage = (int)WorkStage.Done;
        c.Paid = 90000;
        c.Owed = 30000;
        OverPage p = OverOf(w, 7);
        Check(p.Chip == "reallife_tech_stage_done" && p.ChipTone == CellTone.Green && OverSays(OverPartOf(p, "stands", OverKey + "paid"), CellTone.Plain, "$900")
            && OverSays(OverPartOf(p, "stands", OverKey + "owed"), CellTone.Plain, "$300") && p.Cards.Count == 1 && p.Main == null && p.Refuse == null,
            "work page done: what it paid and still owes, short (" + OverTold(p) + ")");
        w.Firms.Contracts[1].Stage = (int)WorkStage.Failed;
        p = OverOf(w, 8);
        Check(p.Chip == "reallife_tech_stage_failed" && p.ChipTone == CellTone.Red && OverSays(OverPartOf(p, "stands", OverSatisfied), CellTone.Plain, "28%"),
            "work page failed: a service with what its client felt (" + OverTold(p) + ")");
        c.Stage = (int)WorkStage.Lost;
        c.Bid = 80000;
        p = OverOf(w, 7);
        Check(p.Chip == "reallife_tech_stage_lost" && OverSays(OverPartOf(p, "stands", OverKey + "bid"), CellTone.Plain, "$800") && OverPartOf(p, "stands", OverKey + "paid") == null,
            "work page lost: the bid and the value (" + OverTold(p) + ")");
        c.Stage = (int)WorkStage.Declined;
        c.Bid = c.Owed = 0;
        Check(OverOf(w, 7).Cards[0].Parts.Count == 1, "work page declined: the value alone");
        c.Stage = (int)WorkStage.Active;
        p = OverOf(w, 7, null, "gone");
        Check(p.Chip == OverKey + "late" && p.Cards.Count == 1 && p.Main == null, "work page: a contract whose firm is not among the firms says what its record says (" + OverTold(p) + ")");
    }

    private static void WorkPageWorked()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 220));
        var worked = new WorkedOn();
        for (int i = 0; i < 6; i++)
        {
            worked.People.Add(new KeyValuePair<string, int>("Person " + i, 8 - i));
        }
        List<OverPart> parts = OverCardOf(OverOf(w, 7, worked), "worked").Parts;
        Check(parts.Count == 5 && parts[0].Label == "Person 0" && OverSays(parts[0], CellTone.Plain, OverKey + "hours", "8") && OverSays(parts[4], CellTone.Plain, "reallife_tech_work_more", "2"),
            "work page worked: four names with their hours, and how many more");
        worked.People.RemoveRange(4, 2);
        Check(OverCardOf(OverOf(w, 7, worked), "worked").Parts.Count == 4, "work page worked: exactly four need no more");
        OverPart off = OverPartOf(OverOf(w, 7, new WorkedOn { Why = "A day off.", DayOff = true }), "worked", "reallife_tech_contract_nobody");
        OverPart away = OverPartOf(OverOf(w, 7, new WorkedOn { Why = "All sick." }), "worked", "reallife_tech_contract_nobody");
        Check(OverSays(off, CellTone.Plain, "reallife_tech_contract_nobody", "A day off.") && away?.Tone == CellTone.Orange, "work page worked: nobody is said plainly, after a day off without alarm");
        w.Firms.Contracts[0].Start = TodoDay;
        Check(OverCardOf(OverOf(w, 7, worked), "worked") == null, "work page worked: taken on today, there was nothing to work on yesterday");
    }
}
