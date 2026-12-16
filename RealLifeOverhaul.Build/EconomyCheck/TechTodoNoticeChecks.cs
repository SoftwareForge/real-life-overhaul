using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Tech;

// Which task a notice of the Tech app's leads to: every TellTech call read from the source and held against the rows' own pages, and what the list is kept
// and counted by besides. Run with --tech-todo (TechTodoChecks.cs).
internal static partial class Program
{
    // The notices about a whole firm, or about nothing in particular, that announce one of the list's tasks. Any other of those opens its page.
    private static readonly Dictionary<string, TodoKind> NoticeTasks = new Dictionary<string, TodoKind>
    {
        { "reallife_rival_note_bake", TodoKind.BakeOff }, { "reallife_vc_note_raise_started", TodoKind.RoundOpen }, { "reallife_vc_note_meet", TodoKind.RoundOpen },
        { "reallife_vc_note_sheet", TodoKind.TermSheet }, { "reallife_exit_note_agreed_blocked", TodoKind.SaleNotDone }, { "reallife_exit_note_offer", TodoKind.OfferToBuy },
        { "reallife_exit_note_hire", TodoKind.OfferToBuy },   // the same call as an offer, for the team alone
        { "reallife_vc_note_ask", TodoKind.BoardQuestion }, { "reallife_vc_note_demand", TodoKind.RepayDemand }, { "reallife_endscale_note_owed", TodoKind.CostsUnpaid },
        { "reallife_tech_mkt_note_spike", TodoKind.SessionSpike }
    };

    private static void TodoNotices()
    {
        TodoNoticeRule();
        TodoNoticeCalls();
        TodoKeptMore();
    }

    private static TechTask TodoPageRow(TodoKind kind, TodoUrgency urgency, int tab, string pick, string subject = null) => new TechTask
    {
        Id = TodoRules.Id(kind, pick, subject), Kind = kind, Urgency = urgency, Place = "a", Firm = "Alpha", Tab = tab, Pick = pick, What = new ViewLine { Key = "what" }
    };

    private static void TodoNoticeRule()
    {
        TechTask register = TodoPageRow(TodoKind.Register, TodoUrgency.Later, TodoRules.TabFirms, "firm:a"), idle = TodoPageRow(TodoKind.NobodyCanWork, TodoUrgency.Now, TodoRules.TabFirms, "firm:b");
        TechTask ask = TodoPageRow(TodoKind.BoardQuestion, TodoUrgency.Decide, TodoRules.TabFunding, "cap:a"), sheet = TodoPageRow(TodoKind.TermSheet, TodoUrgency.Decide, TodoRules.TabFunding, "cap:a");
        TechTask late = TodoPageRow(TodoKind.ContractLate, TodoUrgency.Now, TodoRules.TabContracts, "work:7"), owed = TodoPageRow(TodoKind.CostsUnpaid, TodoUrgency.Now, TodoRules.TabInfra, "dc:hall");
        TechTask spike = TodoPageRow(TodoKind.SessionSpike, TodoUrgency.Now, TodoRules.TabFirms, "firm:a");
        TodoList list = TodoListOf(register, idle, ask, sheet, late, owed, spike);
        TodoRules.Finish(list, TodoToday);
        Check(TodoRules.Told(list, TodoRules.TabFirms, "firm:a", null) == null, "todo notice: the end of a stint at a desk is not about the register, though both open the firm's page");
        Check(TodoRules.Told(list, TodoRules.TabFunding, "cap:a", null) == null && TodoRules.Told(list, TodoRules.TabFunding, "exits:a", null) == null && TodoRules.Told(list, TodoRules.TabProducts, "newprod:a", null) == null,
            "todo notice: nor is any other that names only the firm about what stands there");
        Check(TodoRules.Told(list, TodoRules.TabFirms, "firm:a", TodoKind.Register) == register && TodoRules.Told(list, TodoRules.TabFunding, "cap:a", TodoKind.TermSheet) == sheet
            && TodoRules.Told(list, TodoRules.TabFunding, "cap:a", TodoKind.BoardQuestion) == ask, "todo notice: one that names its kind finds that task, whatever stands before it");
        Check(TodoRules.Told(list, TodoRules.TabFirms, "firm:b", TodoKind.Register) == null && TodoRules.Told(list, TodoRules.TabFunding, "cap:a", TodoKind.RepayDemand) == null,
            "todo notice: not another firm's, and none once it is done");
        Check(TodoRules.Told(list, TodoRules.TabContracts, "work:7", null) == late && TodoRules.Told(list, TodoRules.TabContracts, "work:8", null) == null && TodoRules.Told(list, TodoRules.TabInfra, "dc:hall", null) == owed,
            "todo notice: a contract, a product or a data centre is the thing itself, so its task is found as before");
        Check(TodoRules.Told(list, TodoRules.TabInfra, null, null) == null && TodoRules.Told(list, TodoRules.TabInfra, string.Empty, null) == null, "todo notice: one with no row of its own opens the page");
        Check(TodoRules.Told(list, TodoRules.TabInfra, null, TodoKind.CostsUnpaid) == owed && TodoRules.Told(list, TodoRules.TabInfra, null, TodoKind.SessionSpike) == spike,
            "todo notice: with its kind and no row it finds the one there is, on whatever page that stands");
        Check(list.At(TodoRules.TabFirms, "firm:a", TodoKind.SessionSpike) == spike && list.At(TodoRules.TabFirms, "firm:a", TodoKind.ReadyToLaunch) == null, "todo at: the kind narrows the page");
    }

    // The arguments of the call that begins at open, the bracket; strings and inner calls whole.
    private static List<string> ArgumentsAt(string code, int open)
    {
        var args = new List<string>();
        int depth = 0, from = open + 1;
        bool quoted = false;
        for (int i = open; i < code.Length; i++)
        {
            char c = code[i];
            if (c == '"' && code[i - 1] != '\\')
            {
                quoted = !quoted;
            }
            if (quoted)
            {
                continue;
            }
            depth += c == '(' || c == '{' || c == '[' ? 1 : c == ')' || c == '}' || c == ']' ? -1 : 0;
            if (depth == 0 || depth == 1 && c == ',')
            {
                args.Add(code.Substring(from, i - from).Trim());
                from = i + 1;
            }
            if (depth == 0)
            {
                break;
            }
        }
        return args;
    }

    private static void TodoNoticeCalls()
    {
        string money = ModSource(@"Tech\Todo\TodoMoney.cs") + ModSource(@"Tech\Todo\TodoExits.cs");
        int calls = 0, plain = 0;
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (string path in Directory.GetFiles(ModSourcePath("Tech"), "TechDirector*.cs"))
        {
            string file = System.IO.Path.GetFileName(path), code = File.ReadAllText(path);
            foreach (Match m in Regex.Matches(code, @"(?<!void )\bTellTech\("))
            {
                List<string> a = ArgumentsAt(code, m.Index + m.Length - 1);
                string key = Regex.Match(a[1], "\"(reallife_\\w+)\"").Groups[1].Value, pick = a[4], tab = a[3], where = file + " " + key;
                if (pick == "row")
                {
                    int at = code.LastIndexOf("string row = ", m.Index, StringComparison.Ordinal);
                    pick = at >= 0 ? code.Substring(at + 13, code.IndexOf(';', at) - at - 13) : pick;
                    int also = at < 0 ? code.LastIndexOf(", row = ", m.Index, StringComparison.Ordinal) : -1;   // declared after another string
                    pick = also >= 0 ? code.Substring(also + 8, code.IndexOf(';', also) - also - 8) : pick;
                    // a deployment's failure is told with the row its caller gives: the deployment's own (TechDirector.Deploy.cs)
                    pick = pick == "row" && file == "TechDirector.Deploy.Failure.cs" && ModSource(@"Tech\TechDirector.Deploy.cs").Contains("row = TechApp.UseRow + d.Id") ? "TechApp.UseRow + d.Id" : pick;
                }
                string row = Regex.Match(pick, @"\b(\w+)Row\b").Groups[1].Value;
                bool firm = pick == "null" || row == "Firm" || row == "Cap" || row == "Exit", thing = row == "Contract" || row == "Product" || row == "Startup" || row == "Centre" || row == "Cloud"
                    || row == "Use" || row == "Lab";   // a product at a client, a firm's lab: no task of the list, so their page opens
                calls++;
                Check(firm || thing, "todo notice: " + where + " opens a page the rows know (" + pick + ")");
                bool named = NoticeTasks.TryGetValue(key, out TodoKind kind) && !thing;
                Check(named ? a.Count == 6 && a[5] == "TodoKind." + kind : a.Count == 5, "todo notice: " + where + (named ? " names its task" : " opens its page or its thing's task, and names no other"));
                plain += firm && !named ? 1 : 0;
                if (!named)
                {
                    continue;
                }
                given.Add(key);
                if (pick != "null")
                {
                    Match made = Regex.Match(money, @"Row\(p, TodoKind\." + kind + @",[^;]*;");
                    Check(made.Success && tab == "TabFunding" && made.Value.Contains("TodoRules.ExitPick") == (row == "Exit"), "todo notice: " + where + " opens the page its row stands on");
                }
            }
        }
        Check(calls > 90 && plain > 40, "todo notice: the calls are read from the source (" + calls + ", " + plain + " of them plain news of a firm)");
        Check(given.Count == NoticeTasks.Count, "todo notice: every one that announces a task is still sent (" + given.Count + " of " + NoticeTasks.Count + ")");
        string app = ModSource(@"Tech\Firms\TechApp.cs");
        Check(app.Contains("FirmRow = \"" + TodoRules.FirmPick + "\"") && app.Contains("CapRow = \"" + TodoRules.CapPick + "\"") && app.Contains("ContractRow = \"" + TodoRules.ContractPick + "\"")
            && app.Contains("CentreRow = \"" + TodoRules.CentrePick + "\"") && app.Contains("CloudRow = \"" + TodoRules.CloudPick + "\""), "todo notice: both write the rows' names the same way");
        Check(MethodText(ModSource(@"Tech\TechDirector.Todo.cs"), "private void OpenTold(").Contains("TodoRules.Told(Todo(), tab, pick, about)"), "todo notice: the press asks by the kind the notice gave");
    }

    private static void TodoKeptMore()
    {
        string code = ModSource(@"Tech\TechDirector.Todo.cs"), act = ModSource(@"Tech\TechDirector.TodoDo.cs"), read = ModSource(@"Tech\TechDirector.TodoRead.cs");
        string parts = MethodText(code, "private int TodoParts()"), keep = MethodText(code, "private void KeepTodoBadge()");
        Check(MethodText(code, "private bool TodoFresh()").Contains("_todoParts == TodoParts()"), "todo kept: a part switched on or off makes the list old");
        foreach (string part in new[] { "_sectorOn", "_studioOn", "_ventureOn", "_hiringOn" })
        {
            Check(parts.Contains(part), "todo kept: ...and " + part + " is one of them");
        }
        Check(InOrder(keep, "_badgeParts != TodoParts()", "TechBadge();", "if (!_badgeWaits)"), "todo badge: counted again once a part is switched");
        Check(MethodText(ModSource(@"Tech\Firms\TechApp.cs"), "public void Closed()").Contains("_director.TechClosed();") && MethodText(code, "internal void TechClosed()").Contains("_badgeWaits = !TechKit;"),
            "todo badge: back on the phone when the app closes, in the game's look alone");
        Check(InOrder(keep, "if (!_badgeWaits)", "_techApp != null && _techApp.Showing", "return;", "_badgeWaits = false;"),
            "todo badge: a second that comes while the app is still closing keeps the number waiting for the next one, so it is not left at 0");
        string nobody = MethodText(act, "private static bool NobodyToHand(FirmPlace firm)");
        Check(InOrder(nobody, "!SessionBridges.ManagerAt(firm.File.Place, out _, out _)", "reallife_session_note_no_manager"), "todo press: no manager at work is said only where there is none");
        Check(read.Contains("TodoPart(\"the firm \" + firm.File.Name"), "todo read: a firm that fails is named, so a second one is told too");
        Check(InOrder(MethodText(act, "internal bool DoTodo(TodoPress p)"), "_todoOld = true;", "return TodoActs(p);"), "todo press: the list is old before the act, so what the act writes again is built once");
    }
}
