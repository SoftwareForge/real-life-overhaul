using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// The to do list as the Tech app shows it: the tab's place in the row, the table's cells, the box with nothing picked, a list built of its sources with one of them
// broken, and by their source the presses, the opening, the badge and the box's entries that can be pressed. Run with --tech-todo.
internal static partial class Program
{
    private static void TodoTab()
    {
        TodoTabOrder();
        TodoTabRows();
        TodoTabChips();
        TodoTabBrief();
        TodoTabSources();
        TodoTabRate();
        TodoTabPresses();
        TodoTabOpening();
        TodoTabKept();
        TodoTabRead();
        TodoTabEntries();
        TodoTabTexts();
    }

    private static void TodoTabOrder()
    {
        var seen = new SortedSet<int>();
        bool back = true;
        for (int i = 0; i < TodoTabs.Count; i++)
        {
            seen.Add(TodoTabs.TabAt(i));
            back &= TodoTabs.PlaceOf(TodoTabs.TabAt(i)) == i;
        }
        Check(TodoTabs.Count == 7 && seen.Count == 7 && seen.Min == 0 && seen.Max == 6 && back, "todo tab: every tab stands once in the row, and its place leads back to it");
        Check(TodoTabs.TabAt(0) == TodoRules.TabTodo && TodoRules.TabTodo == 6, "todo tab: To do is number 6 and stands first");
        for (int i = 1; i < TodoTabs.Count; i++)
        {
            Check(TodoTabs.TabAt(i) == i - 1, "todo tab: tab " + (i - 1) + " follows in its old order");
        }
        Check(ModSource(@"Tech\TechDirector.Todo.cs").Contains("public const int TabTodo = 6;"), "todo tab: the app's number for it, after the six it had");
        string app = ModSource(@"Tech\Firms\TechApp.cs");
        Check(app.Contains("_shell.ShowTab(TodoTabs.PlaceOf(_tab));") && InOrder(app, "int tab = TodoTabs.TabAt(i);", "UiClone.Key(_shell.TabLabels[i], TabKeys[tab]);",
            "UiClone.Rewire(_shell.Tabs[i], () => ShowTab(tab));"), "todo tab: labels, presses and the mark of the tab showing all go through the order");
        Match keys = Regex.Match(app, @"TabKeys =\s*\{([^}]*)\}");
        string[] names = { "firms", "products", "contracts", "startups", "funding", "infra", "todo" };
        MatchCollection held = Regex.Matches(keys.Groups[1].Value, "\"reallife_tech_tab_(\\w+)\"");
        bool same = held.Count == names.Length;
        for (int i = 0; same && i < names.Length; i++)
        {
            same = held[i].Groups[1].Value == names[i];
        }
        Check(same, "todo tab: the names are kept by the tabs' numbers, none of the six moved");
    }

    private static TechTask TodoRowOf(TodoUrgency urgency, int day = -1, bool ongoing = false, bool late = false, TodoKind kind = TodoKind.Offer) => new TechTask
    {
        Id = urgency + "|" + day, Kind = kind, Urgency = urgency, Day = day, Ongoing = ongoing, Late = late, Firm = "Ledger Lane", Place = "a", What = new ViewLine { Key = "what" },
        How = new ViewLine { Key = "how" }, Who = new ViewLine { Key = "who" }
    };

    private static TableRow TodoCells(TechTask t)
    {
        TableRow row = new TableRow().Reset(t.Id);
        TodoColumns.Write(row, t, TodoToday, l => l.Key);
        return row;
    }

    private static void TodoTabRows()
    {
        TableSpec s = TodoColumns.Todo;
        Check(s.Count == 5 && s.FilterCount == 1 && s.Filters[0].Kinds == 3 && s.FirstColumn < 0 && s.Sortable == 5, "todo table: five columns that sort, one filter of three kinds, opened in the list's own order");
        TableRow row = TodoCells(TodoRowOf(TodoUrgency.Now, TodoToday - 2, false, true, TodoKind.ContractLate));
        Check(row.TextAt(0) == "what" && row.TextAt(1) == "Ledger Lane" && row.TextAt(2) == "reallife_todo_when_late" && row.TextAt(3) == "how" && row.TextAt(4) == "who",
            "todo table: what, firm, when, what to do, who");
        Check(row.ToneAt(2) == (byte)CellTone.Red && row.ToneAt(0) == (byte)CellTone.Plain, "todo table: late is red, in its own cell");
        var order = new List<TechTask>
        {
            TodoRowOf(TodoUrgency.Now, TodoToday - 5, false, true), TodoRowOf(TodoUrgency.Now, TodoToday - 2, false, true), TodoRowOf(TodoUrgency.Now, -1, false, true), TodoRowOf(TodoUrgency.Now, TodoToday),
            TodoRowOf(TodoUrgency.Now, TodoToday + 1), TodoRowOf(TodoUrgency.Now, TodoToday + 9), TodoRowOf(TodoUrgency.Now, -1, true), TodoRowOf(TodoUrgency.Later)
        };
        double last = double.NegativeInfinity;
        for (int i = 0; i < order.Count; i++)
        {
            double key = TodoCells(order[i]).KeyAt(2);
            Check(key > last, "todo table: by When the latest comes first, then the days, then what goes on, then what can wait (" + i + ": " + key + ")");
            last = key;
        }
        Check(TodoCells(order[3]).ToneAt(2) == (byte)CellTone.Orange && TodoCells(order[4]).ToneAt(2) == (byte)CellTone.Orange && TodoCells(order[5]).ToneAt(2) == (byte)CellTone.Plain
            && TodoCells(order[6]).ToneAt(2) == (byte)CellTone.Orange && TodoCells(order[7]).ToneAt(2) == (byte)CellTone.Grey, "todo table: today, tomorrow and ongoing orange, when you like grey");
        row = TodoCells(TodoRowOf(TodoUrgency.UnderWay, TodoToday - 2, false, true));
        bool grey = true;
        for (int c = 0; c < s.Count; c++)
        {
            grey &= row.ToneAt(c) == (byte)CellTone.Grey;
        }
        Check(grey, "todo table: what is under way is grey throughout, its day too");
        Check(TodoCells(TodoRowOf(TodoUrgency.Now)).Kind == 0 && TodoCells(TodoRowOf(TodoUrgency.Decide)).Kind == 1 && TodoCells(TodoRowOf(TodoUrgency.Later)).Kind == 2 && row.Kind == 2,
            "todo table: the filter's kinds are the urgencies, what is under way with what can wait");
    }

    private static void TodoTabChips()
    {
        string now = TodoColumns.Chip(TodoRowOf(TodoUrgency.Now), out CellTone a), decide = TodoColumns.Chip(TodoRowOf(TodoUrgency.Decide), out CellTone b);
        string ready = TodoColumns.Chip(TodoRowOf(TodoUrgency.Later, -1, false, false, TodoKind.ReadyToLaunch), out CellTone c), later = TodoColumns.Chip(TodoRowOf(TodoUrgency.Later), out CellTone d);
        string under = TodoColumns.Chip(TodoRowOf(TodoUrgency.UnderWay), out CellTone e);
        Check(a == CellTone.Red && b == CellTone.Orange && c == CellTone.Green && d == CellTone.Plain && e == CellTone.Plain, "todo chip: now red, to decide orange, ready green, the rest plain");
        Check(new HashSet<string> { now, decide, ready, later, under }.Count == 5, "todo chip: a word of its own for each");
    }

    private static void TodoTabBrief()
    {
        var list = new TodoList { Handled = 3 };
        list.Firms.Add(new TodoFirm { Place = "a", Name = "Ledger Lane" });
        list.Firms.Add(new TodoFirm { Place = "b", Name = "Pier Nine" });
        list.Firms.Add(new TodoFirm { Place = "c", Name = "Quiet House" });
        TechTask At(TechTask t, string place, string what)
        {
            t.Id += place + what;
            t.Place = place;
            t.What = new ViewLine { Key = what };
            return t;
        }
        list.Tasks.Add(At(TodoRowOf(TodoUrgency.Decide, TodoToday + 2), "b", "offer"));
        list.Tasks.Add(At(TodoRowOf(TodoUrgency.Now, -1, true), "a", "idle"));
        list.Tasks.Add(At(TodoRowOf(TodoUrgency.Decide, TodoToday + 2), "a", "offer"));
        list.Tasks.Add(At(TodoRowOf(TodoUrgency.Later), "c", "ready"));
        list.Tasks.Add(At(TodoRowOf(TodoUrgency.UnderWay), "c", "ad"));
        list.Tasks.Add(At(TodoRowOf(TodoUrgency.Now, -1, true), "hall", "down"));   // a data centre: counted, and no firm
        TodoRules.Finish(list, TodoToday);
        TodoBrief brief = TodoBrief.Of(list, place => place != "hall");
        Check(brief.Now == 2 && brief.Decide == 2 && brief.Later == 1 && brief.Handled == 3 && !brief.Nothing, "todo brief: how many are late, to decide and can wait; what is under way is in none");
        Check(brief.Firms.Count == 3 && brief.Firms[0].Place == "a" && brief.Firms[1].Place == "b" && brief.Firms[2].Place == "c", "todo brief: the firms alone, in their own order");
        string red = TodoBrief.State(brief.Firms[0], out CellTone one), orange = TodoBrief.State(brief.Firms[1], out CellTone two), fine = TodoBrief.State(brief.Firms[2], out CellTone three);
        Check(one == CellTone.Red && two == CellTone.Orange && three == CellTone.Plain && red == orange && fine == "reallife_tech_tab_todo", "todo brief: needs you in red or orange, what can wait is to do (FirmPageState)");
        Check(brief.Firms[0].Why.Key == "idle" && brief.Firms[2].Why == null, "todo brief: the most urgent thing says why, nothing of what can wait");
        var under = new TodoList();
        under.Tasks.Add(TodoRowOf(TodoUrgency.UnderWay));
        Check(TodoBrief.Of(new TodoList(), place => true).Nothing && TodoBrief.Of(under, place => true).Nothing, "todo brief: nothing needs the player with no row, or only with what is under way");
    }

    private static void TodoTabSources()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2);
        SessionWait first = TodoWaits(w, "one"), second = TodoWaits(w, "two");
        var order = new List<string>();
        var told = new List<string>();
        var sources = new[]
        {
            new TodoSource("a", (x, into) => { order.Add("a"); into.Tasks.Add(TodoRowOf(TodoUrgency.Later, TodoToday + 1)); into.Handled++; x.Take(first); }),
            new TodoSource("b", (x, into) => { order.Add("b"); into.Tasks.Add(TodoRowOf(TodoUrgency.Now, TodoToday + 2)); into.Handled += 4; x.Take(second); throw new InvalidOperationException("broken"); }),
            new TodoSource("c", (x, into) => { order.Add("c"); into.Tasks.Add(TodoRowOf(TodoUrgency.Decide, TodoToday + 3)); })
        };
        var list = new TodoList();
        TodoSources.Run(w, list, sources, (part, e) => told.Add(part + ":" + e.Message));
        Check(string.Join(",", order) == "a,b,c" && told.Count == 1 && told[0] == "b:broken", "todo sources: each runs whatever the one before did, and the fault is told by its name");
        Check(list.Tasks.Count == 2 && list.Tasks[0].Urgency == TodoUrgency.Decide && list.Handled == 1, "todo sources: a broken one leaves no row and no count, the others are ordered");
        Check(w.Taken(first) && !w.Taken(second), "todo sources: a meeting the broken one had taken in is free again");
        Check(list.Firms.Count == 2 && list.Firms[0].Place == "todo" && list.Firms[0].Name == "Todo Ltd" && list.Firms[0].Now + list.Firms[0].Decide + list.Firms[0].Other == 0,
            "todo sources: a firm with nothing to do is in the list, before any place only the rows know");
        string[] names = new string[TodoSources.All.Length];
        for (int i = 0; i < names.Length; i++)
        {
            names[i] = TodoSources.All[i].Add.Method.DeclaringType.Name;
        }
        Check(string.Join(",", names) == "TodoWork,TodoPeople,TodoMoney,TodoInfra,TodoMeetings", "todo sources: in their order, the meetings last (" + string.Join(",", names) + ")");
        // the whole of a real world comes out the same as the collectors one after the other
        TodoWorld real = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 210)), again = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 210));
        TodoList by = TodoBuild(real), all = new TodoList();
        TodoRead(again);
        TodoSources.Run(again, all, TodoSources.All, (part, e) => told.Add(part));
        Check(told.Count == 1 && all.Tasks.Count > 0 && TodoIds(all) == TodoIds(by), "todo sources: nothing is lost of a list built without a fault (" + TodoIds(all) + ")");
    }

    private static void TodoTabRate()
    {
        Check(new TodoWorld().Rate(3450) == "34.50", "todo world: a pay has words even before the director gives its own");
    }

    private static void TodoTabPresses()
    {
        string code = ModSource(@"Tech\TechDirector.TodoDo.cs"), act = MethodText(code, "private bool TodoActs(TodoPress p)");
        foreach (TodoAct a in (TodoAct[])Enum.GetValues(typeof(TodoAct)))
        {
            Check(act.Contains("case TodoAct." + a + ":"), "todo press: " + a + " is carried out");
        }
        foreach (string method in new[]
        {
            "OpenTech(p.Tab, p.Pick)", "TakeContract(", "DeclineContract(", "Launch(", "GiveRise(", "RefuseRise(", "AnswerRival(who, true)", "AnswerRival(who, false)", "TakeCounter(",
            "SectorDo(SectorAct.Desk, p.Place, 0)", "TechBridges.HandSessionNow(", "Register(p.Place)", "OpenInternet()", "OpenRota(firm) || OpenSchedule(firm)", "BriefCrew(p.Place)",
            "StudioDo(StudioAct.Bonus, p.Place, ", "RenewLicence()", "OpenRoles(TabJobs, RolesApp.NewAdRow)"
        })
        {
            Check(act.Contains(method), "todo press: goes through today's " + method);
        }
        string whole = MethodText(code, "internal bool DoTodo(TodoPress p)");
        Check(InOrder(whole, "_todoOld = true;", "return TodoActs(p);"), "todo press: whatever was pressed, the list is built again");
    }

    private static void TodoTabOpening()
    {
        string app = ModSource(@"Tech\Firms\TechApp.cs"), firms = ModSource(@"Tech\TechDirector.FirmsApp.cs"), list = ModSource(@"Tech\TechDirector.Todo.cs");
        string want = MethodText(app, "public void Want(int tab, string pick)"), opened = MethodText(app, "public void Opened()");
        Check(want.Contains("Mathf.Clamp(tab, 0, TabKeys.Length - 1)") && want.Contains("_page = 0;"), "todo opening: every tab can be asked for, on its first page");
        Check(InOrder(opened, "if (_wanted >= 0)", "else if (!TechDirector.TechKit)", "_tab = TechDirector.TabTodo;", "_picked = null;", "_ready = _director.TechOpened();"),
            "todo opening: with nothing asked for, the to do list with nothing picked");
        string open = MethodText(firms, "public void OpenTech(int tab, string pick)");
        Check(open.Contains("TechLive.Want(todo ? TabFirms : tab, todo ? null : pick);") && open.Contains("bool todo = tab == TabTodo;"), "todo opening: the RLO interface is never asked for a tab it lacks");
        string told = MethodText(list, "private void OpenTold(int tab, string pick, TodoKind? about)");
        Check(firms.Contains("Guard.Wrap(() => OpenTold(tab, pick, about))") && InOrder(told, "TechKit", "Todo()", "OpenTodo(", "OpenTech(tab, pick)"),
            "todo opening: a notice opens its task where there is one, else the page it opened before");
        Check(ModSource(@"Wiring\Wiring.SessionLinks.cs").Contains("TechDirector.Instance?.OpenTodo();"), "todo opening: the meetings' reminder opens the list");
        string taken = MethodText(list, "private static void TechWanted(string want)");
        Check(firms.Contains("PhoneApp.Wants[TechAppId] = TechWanted;") && taken.Contains("TechLive.WantFrom(want);") && taken.Contains("_techView"),
            "todo opening: a calendar entry's tab and row reach the app in the game's look too");
    }

    private static void TodoTabKept()
    {
        string code = ModSource(@"Tech\TechDirector.Todo.cs"), firms = ModSource(@"Tech\TechDirector.FirmsApp.cs"), main = ModSource(@"Tech\TechDirector.cs");
        string fresh = MethodText(code, "private bool TodoFresh()");
        foreach (string part in new[] { "!_todoOld", "ReferenceEquals(_todoOf, Save)", "_todoRevision == Revision", "_todoDay == Save.Day", "_todoHour == Save.Hour" })
        {
            Check(fresh.Contains(part), "todo kept: the list stands only while " + part);
        }
        Check(MethodText(firms, "internal bool TechOpened()").Contains("_todoOld = true;"), "todo kept: opening the app reads the game again, so the list too");
        string badge = MethodText(firms, "private void TechBadge()"), keep = MethodText(code, "private void KeepTodoBadge()");
        Check(badge.Contains("TechKit") && badge.Contains("TechWaiting()") && !badge.Contains("Todo()"), "todo badge: the RLO interface keeps its old number, and no change builds the list on the spot");
        Check(keep.Contains("Todo().Badge") && InOrder(MethodText(main, "private void Slow()"), "DeskSecond();", "KeepTodoBadge();"), "todo badge: counted on the next second, once, when the day's work is done");
        Check(MethodText(ModSource(@"Tech\TechDirector.Firms.cs"), "private void StopFirms(bool keep, bool unloading)").Contains("ForgetTodo();"), "todo kept: gone with the firms, so never another save's");
        string build = MethodText(code, "private void BuildTodo()");
        Check(InOrder(build, "TodoRead()", "TodoSources.Run(", "if (Verbose)", "\"PASS\" : \"SLOW\"") && code.Contains("TodoBudgetMs = 10.0"), "todo kept: one line a build with its time");
    }

    private static void TodoTabRead()
    {
        string code = ModSource(@"Tech\TechDirector.TodoRead.cs");
        foreach (string read in new[]
        {
            "TechBridges.DesksNow()", "GameCalendar.DaysPerYear", "InfraRules.Licence(BuyScale)", "TechText.Cents(_infra.Owed)", "TechText.Rate", "TechBridges.CentreMbps(", "TechBridges.SessionsWaitingNow(",
            "TalentStore.PayrollMost", "RivalMatchRules.Limit(Settings.EconomyCompanyAgreeUpTo", "SectorPlaceOf(firm) ?? PlainPlace(firm)", "FirmForecast.Run(", "TechShort.Of(", "ManagerOf(place)",
            "SessionBridges.ManagerAt(", "_studioPoints.TryGetValue(", "StudioTicketsAt(place)", "BakeFor(place)", "NextVc(", "ExitBridges.WhyNotHand(place)", "SaleTermRules.WhyBoss", "SeatFlags("
        })
        {
            Check(code.Contains(read), "todo read: " + read + " is the reader the rest of the app uses");
        }
        foreach (string field in new[] { "Studio =", "Sector =", "Hiring =", "Venture =", "Exits =", "Terms =", "Infra =", "Format =", "AgreeBp =", "PayrollFull =", "LicenceCents =", "OwedWords =", "Rate =", "Year =" })
        {
            Check(code.Contains(field), "todo read: the world's " + field.Substring(0, field.Length - 2) + " is filled");
        }
        Check(code.Contains("_studioPoints.TryGetValue(place, out long points) ? points : -1"), "todo read: a studio with no day yet has no points rather than 0");
        Check(code.Contains("s.Team.Builders + s.Team.Ml") && MethodText(code, "private Crew FullCrew(FirmPlace firm)").Contains("TalentCatalogue.DayHours") && !code.Contains("HoursYesterday"),
            "todo read: the forecast is asked with the people at a full working day, not with yesterday's hours");
        foreach (string game in new[] { "InstanceBehavior<", "SaveGameManager", "GetComponent", "FindObject", "Helper." })
        {
            Check(!code.Contains(game) && !ModSource(@"Tech\TechDirector.Todo.cs").Contains(game) && !ModSource(@"Tech\TechDirector.TodoDo.cs").Contains(game), "todo read: the game itself is read through the readers, no " + game);
        }
    }

    private static void TodoTabEntries()
    {
        string links = ModSource(@"Core\GameUi\InfoBox.Links.cs"), parts = ModSource(@"Core\GameUi\InfoBox.Parts.cs");
        Check(links.Contains("public TMP_Text EntryLink(string title, string figure, string detail, CellTone tone, Action click)"), "pressed entry: the box can write one");
        Check(InOrder(MethodText(parts, "public TMP_Text Entry("), "GameObject entry = Add(_entryT);", "Unlink(entry);"), "pressed entry: every entry is cleaned of an old press before it is written");
        string clean = MethodText(links, "private static void Unlink(GameObject entry)");
        Check(clean.Contains("onClick.RemoveAllListeners();") && clean.Contains("enabled = false;") && clean.Contains("raycastTarget = false;") && clean.Contains("~FontStyles.Underline"),
            "pressed entry: cleaned as the header's link is: no listener, off, not hit, not underlined");
        string write = ModSource(@"Tech\Todo\TechApp.Todo.cs");
        Check(write.Contains("box.EntryLink(") && write.Contains("WriteFirms(box, f, day);"), "todo box: the firms can be pressed, and with none the Firms tab's own words stand there");
    }

    private static void TodoTabTexts()
    {
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("todo tab texts", words, codes))
        {
            return;
        }
        var keys = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string file in new[] { @"Tech\Todo\TechApp.Todo.cs", @"Tech\Todo\TodoColumns.cs" })
        {
            foreach (Match m in Regex.Matches(ModSource(file), "\"(reallife_tech_\\w+)\""))
            {
                keys.Add(m.Groups[1].Value);
            }
        }
        Check(keys.Count > 15, "todo tab texts: the tab's own words are found in its source (" + keys.Count + ")");
        for (int l = 0; l < RealLifeOverhaul.ModLanguages.Required && l < codes.Length; l++)
        {
            foreach (string key in keys)
            {
                bool there = words[l].TryGetValue(key, out string text) && !string.IsNullOrWhiteSpace(text);
                Check(there && text.IndexOf('–') < 0 && text.IndexOf('—') < 0 && text.Length <= 40, "todo tab texts: " + key + " is written in " + codes[l] + ", and short (" + text + ")");
                Check(there && string.Join(",", TodoNamesIn(text)) == string.Join(",", TodoNamesIn(words[0][key])), "todo tab texts: " + key + " in " + codes[l] + " takes the same names");
            }
        }
    }
}
