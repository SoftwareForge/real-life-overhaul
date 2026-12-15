using System;
using RealLifeOverhaul.Tech;

// The to do list of the Tech app, its first piece: what a firm's usual week brings (Tech/Todo/FirmWeek), kept by weekday and saved
// with the firm. Run alone with --tech-todo.
internal static partial class Program
{
    private static void TechTodo()
    {
        TodoWeekKeeps();
        TodoWeekKnown();
        TodoWeekNobodyThen();
        TodoWeekOwner();
        TodoWeekBuilders();
        TodoWeekSaved();
        TodoWeekOldSave();
        TodoWeekHook();
        TodoForecast();   // TechTodoForecastChecks.cs
        TodoShort();   // TechTodoShortChecks.cs
        TodoSessions();   // TechTodoSessionChecks.cs
        TodoListRules();   // TechTodoListChecks.cs
        TodoContracts();   // TechTodoWorkChecks.cs
        TodoCauses();   // TechTodoCauseChecks.cs
        TodoHiring();   // TechTodoHireChecks.cs
        TodoProductRows();   // TechTodoProductChecks.cs
        TodoMeetingRows();   // TechTodoMeetingChecks.cs
        TodoMoreRows();   // TechTodoMoreChecks.cs, and with it TechTodoSeekerChecks.cs, TechTodoMoneyChecks.cs, TechTodoInfraChecks.cs
        TodoTab();   // TechTodoTabChecks.cs
        TodoNotices();   // TechTodoNoticeChecks.cs
        TodoPages();   // TechTodoPageChecks.cs
        TodoProductPages();   // TechTodoProductPageChecks.cs
        TodoFirmPages();   // TechTodoFirmPageChecks.cs
        TodoRolesPages();   // TechTodoRolesChecks.cs, TechTodoRolesPageChecks.cs
        TodoPlanner();   // TechTodoPlannerChecks.cs
        TodoWorkTexts();   // TechTodoTextChecks.cs, after the others: it reads the words they came across
    }

    // Day 1 is a Monday: 2 a Tuesday, 3 a Wednesday, 6 a Saturday, 0 and 7 a Sunday.
    private static void TodoWeekKeeps()
    {
        var w = new FirmWeek();
        Check(!w.Known && w.On(2, 3, 0, 0, 0).Engineering == 0, "todo week: a firm that has seen no day knows nothing and brings nothing");
        w.Saw(2, new Crew { Engineering = 90, Design = 40, Web = 10, Testing = 12 }, 3, 2);
        Check(w.Known && w.Days[2].Seen && w.Days[2].Engineering == 90 && w.Days[2].Builders == 3 && w.Days[2].Designers == 2, "todo week: a seen Tuesday is kept with its people");
        Crew same = w.On(9, 3, 2, 0, 0);
        Check(same.Engineering == 90 && same.Design == 40 && same.Web == 10 && same.Testing == 12, "todo week: a later Tuesday with the same people brings the same");
        Crew more = w.On(16, 4, 2, 0, 0);
        Check(more.Engineering == 120 && more.Design == 40, "todo week: one more builder makes the engineering 90 x 4 / 3, the design unchanged");
        Crew hired = w.On(9, 3, 2, 3, 2);
        Check(hired.Engineering == 180 && hired.Design == 80 && hired.Web == 20 && hired.Testing == 12, "todo week: people still to start count like those there, testing as seen");
        Crew fewer = w.On(9, 1, 1, 0, 0);
        Check(fewer.Engineering == 30 && fewer.Design == 20, "todo week: fewer people bring less");
        Crew wed = w.On(3, 3, 2, 0, 0);
        Check(wed.Engineering == 90 && wed.Design == 40 && wed.Web == 10 && wed.Testing == 12, "todo week: an unseen Wednesday brings what the one seen day brought");
        Check(w.On(6, 3, 2, 0, 0).Engineering == 0 && w.On(7, 3, 2, 0, 0).Design == 0 && w.On(0, 3, 2, 0, 0).Testing == 0, "todo week: an unseen weekend day brings nothing");
        Check(w.On(-5, 3, 2, 0, 0).Engineering == 90 && w.On(-5, 3, 2, 0, 0).Design == 40, "todo week: a day before the first reads as its weekday (-5 is a Wednesday)");
        w.Saw(4, new Crew { Engineering = 20 }, 1, 2);
        Check(w.On(5, 3, 2, 0, 0).Engineering == 75 && w.On(3, 3, 2, 0, 0).Engineering == 75 && w.On(3, 6, 2, 0, 0).Engineering == 150,
            "todo week: an unseen day brings the average of the seen days, each scaled to the people now");
        w.Saw(5, default(Crew), 3, 2);
        Check(w.On(1, 3, 2, 0, 0).Engineering == 75, "todo week: a seen day that brought nothing is left out of the average");
        w.Saw(9, new Crew { Engineering = 66 }, 3, 2);
        Check(w.Days[2].Engineering == 66 && w.On(16, 3, 2, 0, 0).Engineering == 66, "todo week: the last such day wins");
        var weekend = new FirmWeek();
        weekend.Saw(6, new Crew { Engineering = 16 }, 2, 0);
        Check(weekend.On(13, 2, 0, 0, 0).Engineering == 16 && weekend.On(7, 2, 0, 0, 0).Engineering == 0 && weekend.On(1, 2, 0, 0, 0).Engineering == 16,
            "todo week: a worked Saturday returns on Saturdays, a Sunday stays empty");
    }

    // Loaded on a Saturday, the week has seen only an idle Saturday or Sunday: that tells nothing yet. A working day does, even an idle one, and so does a worked weekend.
    private static void TodoWeekKnown()
    {
        var w = new FirmWeek();
        w.Saw(6, default(Crew), 3, 2);
        w.Saw(7, default(Crew), 3, 2);
        Check(!w.Known, "todo week known: a weekend that brought nothing does not make the week known");
        var back = new FirmWeek();
        FirmWeek.Read(w.Write(), back);
        Check(!back.Known && back.On(6, 3, 2, 0, 0).Engineering == 0 && back.On(1, 3, 2, 0, 0).Engineering == 0, "todo week known: such a week comes back from the save as unknown");
        w.Saw(1, default(Crew), 3, 2);
        Check(w.Known, "todo week known: a Monday makes it known, whatever it brought");
        var worked = new FirmWeek();
        worked.Saw(6, new Crew { Testing = 4 }, 0, 0);
        Check(worked.Known, "todo week known: a Saturday that brought something makes it known");
    }

    private static void TodoWeekNobodyThen()
    {
        var w = new FirmWeek();
        w.Saw(1, new Crew(), 0, 0);
        Check(w.On(8, 1, 0, 0, 0).Engineering == (int)TeamNeedRules.DefaultPoints, "todo week: with nobody then and one builder now, a Monday brings the default points");
        Check(w.On(8, 2, 0, 0, 0).Engineering == 2 * (int)TeamNeedRules.DefaultPoints && w.On(8, 0, 0, 1, 0).Engineering == (int)TeamNeedRules.DefaultPoints,
            "todo week: the default points are each person's, and a person still to start counts");
        Check(w.On(8, 0, 1, 0, 0).Design == (int)TeamNeedRules.DefaultPoints && w.On(8, 0, 1, 0, 0).Engineering == 0, "todo week: a designer is counted for the design points");
        Check(w.On(8, 0, 0, 0, 0).Engineering == 0 && w.On(8, 0, 0, 0, 0).Design == 0, "todo week: with nobody then and nobody now, nothing");
        var sunday = new FirmWeek();
        sunday.Saw(0, new Crew(), 0, 0);
        Check(sunday.On(7, 1, 1, 0, 0).Engineering == 0 && sunday.On(7, 1, 1, 0, 0).Design == 0, "todo week: with nobody then, a Sunday brings nothing");
        var sat = new FirmWeek();
        sat.Saw(6, new Crew(), 0, 0);
        Check(sat.On(13, 2, 2, 0, 0).Engineering == 0, "todo week: nor does a Saturday");
        var big = new FirmWeek();
        big.Saw(3, new Crew { Engineering = int.MaxValue }, 1, 1);
        Check(big.On(3, 1000, 1, 0, 0).Engineering > 0, "todo week: a large figure does not overflow into a negative one");
    }

    // The owner's own hours at a desk are in the crew's points, but the owner is in no count of the people.
    private static void TodoWeekOwner()
    {
        int each = (int)TeamNeedRules.DefaultPoints;
        var w = new FirmWeek();
        w.Saw(1, new Crew { Engineering = 7 }, 0, 0, new Crew { Engineering = 7 });
        w.Saw(2, new Crew { Design = 6, Web = 5 }, 0, 0, new Crew { Design = 6, Web = 5 });
        w.Saw(6, new Crew { Engineering = 4, Design = 3, Web = 2 }, 0, 0, new Crew { Engineering = 4, Design = 3, Web = 2 });
        Check(w.On(8, 0, 0, 0, 0).Engineering == 7 && w.On(9, 0, 0, 0, 0).Design == 6 && w.On(9, 0, 0, 0, 0).Web == 5, "todo week owner: the points of a day with nobody but the owner come again");
        Check(w.On(8, 1, 0, 1, 0).Engineering == 7 + 2 * each && w.On(9, 0, 1, 0, 1).Design == 6 + 2 * each && w.On(9, 0, 1, 0, 1).Web == 5,
            "todo week owner: each person there now or still to start adds the usual points to the owner's");
        Crew saturday = w.On(13, 2, 2, 1, 1);
        Check(saturday.Engineering == 4 && saturday.Design == 3 && saturday.Web == 2, "todo week owner: a Saturday the owner worked keeps the owner's points, and others add nothing to it");
        var big = new FirmWeek();
        var most = new Crew { Engineering = int.MaxValue, Design = int.MaxValue };
        big.Saw(3, most, 0, 0, most);
        Check(big.On(3, 5, 5, 0, 0).Engineering == int.MaxValue && big.On(3, 5, 5, 0, 0).Design == int.MaxValue, "todo week owner: a large figure does not overflow");
        // beside people of the firm: only theirs grow and shrink with their number
        var both = new FirmWeek();
        both.Saw(1, new Crew { Engineering = 16, Design = 20, Web = 14, Testing = 6 }, 1, 2, new Crew { Engineering = 8, Design = 4, Web = 4, Testing = 6 });
        Check(both.On(8, 1, 2, 0, 0).Engineering == 16 && both.On(8, 1, 2, 0, 0).Design == 20 && both.On(8, 1, 2, 0, 0).Web == 14,
            "todo week owner: with the same people the day comes again as it was");
        Check(both.On(8, 1, 2, 1, 1).Engineering == 24 && both.On(8, 1, 2, 1, 1).Design == 28 && both.On(8, 1, 2, 1, 1).Web == 19,
            "todo week owner: one more adds what one of the people brings, none of the owner's");
        Crew fewer = both.On(8, 0, 1, 0, 0);
        Check(fewer.Engineering == 8 && fewer.Design == 12 && fewer.Web == 9 && fewer.Testing == 6, "todo week owner: one fewer takes only theirs along, the owner's stay");
    }

    // The builders kept with a week are those whose points the day puts into engineering, the ML people included (TeamAt counts those apart).
    private static void TodoWeekBuilders()
    {
        bool same = true;
        for (int i = 0; i < TalentCatalogue.RoleCount; i++)
        {
            var c = new Crew();
            int seniors = 0;
            long faults = 0;
            FirmsRules.Join(ref c, TalentCatalogue.Role(i), 8, 8, false, 100, ref seniors, ref faults);
            same &= c.Engineering > 0 == FirmsRules.Builds(TalentCatalogue.Role(i));
        }
        Check(same && FirmsRules.Builds(TalentCatalogue.Role(TalentCatalogue.MlEngineer)) && FirmsRules.Builds(TalentCatalogue.Role(TalentCatalogue.ResearchScientist))
              && FirmsRules.Builds(TalentCatalogue.Role(TalentCatalogue.DataScientist)),
            "todo week builders: the roles that build are exactly those whose points are engineering, the ML people among them");
        string desk = ModSource(@"Tech\TechDirector.SectorDesk.cs");
        int ml = desk.IndexOf("t.Ml++;", StringComparison.Ordinal), testers = desk.IndexOf("t.Testers++;", StringComparison.Ordinal);
        int builds = desk.IndexOf("else if (FirmsRules.Builds(r))", StringComparison.Ordinal);
        Check(ml > 0 && testers > ml && builds > testers
              && ModSource(@"Tech\TechDirector.Firms.cs").Contains("Week.Saw(workedDay, _firms[i].Crew, team.Builders + team.Ml, team.Designers, _firms[i].Own)"),
            "todo week builders: the team lines count the ML people apart from the other builders, so the week adds them");
    }

    private static void TodoWeekSaved()
    {
        var f = new FirmsFile { Seed = 5, FirstDay = 1, LastDay = 20 };
        var m = new Firm { Place = "Dock%20St~4", Kind = (int)FirmKind.Software, Founded = 3 };
        m.Week.Saw(2, new Crew { Engineering = 90, Design = 40, Web = 10, Testing = 12 }, 3, 2, new Crew { Engineering = 7, Design = 5, Web = 3 });
        m.Week.Saw(6, new Crew { Engineering = 16 }, 2, 0);
        m.Week.Saw(0, default(Crew), 0, 0);
        f.Firms.Add(m);
        f.Firms.Add(new Firm { Place = "Mill Rd~9", Kind = (int)FirmKind.Software });
        string text = FirmsStore.Write(f);
        FirmsFile back = FirmsStore.Read(text, out _);
        Firm b = back.Firms.Count == 2 ? back.Firms[0] : null;
        bool same = b != null && b.Week.Known;
        for (int i = 0; same && i < 7; i++)
        {
            WeekDay x = m.Week.Days[i], y = b.Week.Days[i];
            same = x.Seen == y.Seen && x.Engineering == y.Engineering && x.Design == y.Design && x.Web == y.Web && x.Testing == y.Testing && x.Builders == y.Builders && x.Designers == y.Designers
                && x.OwnEngineering == y.OwnEngineering && x.OwnDesign == y.OwnDesign && x.OwnWeb == y.OwnWeb;
        }
        Check(same && b.Week.Days[2].OwnEngineering == 7 && b.Week.Days[2].OwnDesign == 5 && b.Week.Days[2].OwnWeb == 3 && b.Place == m.Place && b.Founded == 3,
            "todo week saved: every weekday comes back with the firm, seen or not");
        Check(back.Firms[1].Week.Known == false && back.Firms[1].Place == "Mill Rd~9", "todo week saved: the next firm's record is not shifted and its week is empty");
        string line = m.Week.Write();
        Check(line.IndexOf('|') < 0 && line.IndexOf(';') < 0 && line.IndexOf('~') < 0 && line.IndexOf('\n') < 0, "todo week saved: the text holds none of the record's separators");
        Check(new FirmWeek().Write().Length == 0 && FirmsStore.Write(back) == text, "todo week saved: a firm with none writes no text, and a second round trip is the same line");
        var hostile = new FirmWeek();
        FirmWeek.Read("1,5,x,-4,9,9,9,-9,x,9,9:garbage::1,2|3;4~5:1,1,1,1,1,1,1:1,1,1,1,1,1,1:1,1,1,1,1,1,1:1,1,1,1,1,1,1:1,1,1,1,1,1,1:1,1,1", hostile);
        Check(hostile.Days[0].Seen && hostile.Days[0].Design == 0 && hostile.Days[0].Web == 0 && hostile.Days[0].Engineering == 5 && hostile.Days[0].OwnEngineering == 0 && !hostile.Days[1].Seen,
            "todo week saved: a damaged text reads what it can and never fails");
        FirmWeek.Read(null, hostile);
        FirmWeek.Read("", hostile);
        Check(!hostile.Known, "todo week saved: reading no text clears the week");
    }

    private static void TodoWeekOldSave()
    {
        var w = new TechWriter(FirmsStore.Version);
        w.Part('h').Record().Add(5).Add(1).Add(20).Add(1).Add(0);
        w.Part('f');
        w.Record().Place("Dock%20St~4").Add(0).Add(3).Add(0).Add(0).Add(500).Add(0).Add(0).Add(0).Add(0).Add(0).Add(0).Add("1,2,3");
        FirmsFile old = FirmsStore.Read(w.ToString(), out _);
        Firm o = old.Firms.Count == 1 ? old.Firms[0] : null;
        Check(o != null && !o.Week.Known && o.Days[2] == 3 && o.Founded == 3 && o.Reputation == 500 && o.OwnDay == -1 && !o.Assign && o.Prev60Days == 0,
            "todo week old save: a record without the week loads, its week unknown, the rest as before");
        // a record written up to the third month, the last field before the week
        var f = new FirmsFile { Seed = 5, FirstDay = 1, LastDay = 20 };
        f.Firms.Add(new Firm { Place = "Dock%20St~4", Founded = 3, Assign = true, Prev60 = 77 });
        string text = FirmsStore.Write(f);
        string cut = text.EndsWith("|", StringComparison.Ordinal) ? text.Substring(0, text.Length - 1) : text;
        FirmsFile older = FirmsStore.Read(cut, out _);
        Firm p = older.Firms.Count == 1 ? older.Firms[0] : null;
        Check(p != null && !p.Week.Known && p.Assign && p.Prev60 == 77 && p.Founded == 3, "todo week old save: a record cut just before the week reads every field before it");
    }

    private static void TodoWeekHook()
    {
        string day = ModSource(@"Tech\TechDirector.Firms.cs");
        int crews = day.IndexOf("Crews();", day.IndexOf("private void FirmsDay(int day)", StringComparison.Ordinal), StringComparison.Ordinal);
        int keep = day.IndexOf("KeepWeeks(day - 1);", StringComparison.Ordinal);
        int self = crews > 0 ? day.IndexOf("OwnShareChecked(day);", crews, StringComparison.Ordinal) : -1;
        Check(crews > 0 && self > crews && keep > self && keep < day.IndexOf("_taken.Clear();", self, StringComparison.Ordinal),
            "todo week hook: the day's crews are kept for the day before, right after the morning's crews and their self-check");
        int body = day.IndexOf("private void KeepWeeks(int workedDay)", StringComparison.Ordinal);
        string method = body < 0 ? string.Empty : day.Substring(body, Math.Min(700, day.Length - body));
        Check(method.Contains("TeamAt(") && method.Contains("Week.Saw(workedDay") && method.Contains("catch"),
            "todo week hook: it counts builders and designers as the team lines do, and a fault in it is caught");
        int counted = day.IndexOf("private void Crews()", StringComparison.Ordinal), added = day.IndexOf("OwnDeskRules.Add(ref c, in own);", StringComparison.Ordinal);
        int net = day.IndexOf("FirmsRules.Connected(ref c, firm.Net);", StringComparison.Ordinal), share = day.IndexOf("FirmsRules.Connected(ref own, firm.Net);", StringComparison.Ordinal);
        int own = day.IndexOf("firm.Own = own;", StringComparison.Ordinal);
        Check(counted > 0 && added > counted && net > added && share > net && own > share && keep > 0,
            "todo week hook: the owner's share kept apart has gone through the connection as the crew's points have");
        Check(ModSource(@"Tech\Firms\FirmsStore.cs").Contains("FirmWeek.Read(x.Text(), m.Week)") && ModSource(@"Tech\Firms\FirmsStore.cs").Contains(".Add(m.Week.Write())"),
            "todo week hook: the store writes and reads the week");
    }
}
