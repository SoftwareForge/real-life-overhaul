using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RealLifeOverhaul;

// Past calls as blocks in the game's own Contacts thread (Phone/Contacts/TalkThreadRules, drawn by TalkThreadWatch): where each
// block stands among the texts, a call cut by a text, the running call left out, and in the source what keeps the game's thread
// the game's: built once a thread, the copies' buttons gone, the words plain, the history cleared only with the chat.
internal static partial class Program
{
    private static string ThreadPlan(int[] texts, List<TalkLine> lines, int runningSince)
    {
        var said = new List<string>();
        foreach (TalkBlock b in TalkThreadRules.Plan(texts, lines, runningSince))
        {
            said.Add(b.Before + ":" + b.From + "+" + b.Count + "@" + b.Minute);
        }
        return string.Join(" ", said);
    }

    private static void ThreadIs(string expected, int[] texts, List<TalkLine> lines, int runningSince, string what)
    {
        string got = ThreadPlan(texts, lines, runningSince);
        Check(got == expected, "talk thread: " + what + " (" + got + ")");
    }

    private static void TalkThreadChecks()
    {
        const int none = int.MaxValue;
        int[] texts = { 500, 1000 };
        ThreadIs("1:0+2@600 2:2+1@1200", texts, CallLines(600, 610, 1200), none, "a call at 600 stands before the text of 1000, one at 1200 at the end");
        ThreadIs("0:0+1@100", texts, CallLines(100), none, "a call before every text stands first");
        ThreadIs("0:0+2@600 0:2+1@900", new int[0], CallLines(600, 610, 900), none, "with no texts every call is a block at the end");
        ThreadIs("0:0+1@600", null, CallLines(600), none, "no list of texts is no texts");
        ThreadIs("1:0+1@600 2:1+2@606", new[] { 500, 605 }, CallLines(600, 606, 610), none, "a text inside a call cuts it in two blocks, the rest after the text");
        ThreadIs("1:0+3@600", new[] { 600, 1000 }, CallLines(600, 605, 610), none, "a line in the minute of a text stands after it, as the mod's own thread has it");
        ThreadIs("1:0+1@600 3:1+1@608", new[] { 500, 602, 605 }, CallLines(600, 608), none, "two texts inside a call cut it once");
        ThreadIs("1:0+1@600 1:1+1@640", texts, CallLines(600, 640), none, "two calls before the same text stay two blocks, the older first");
        ThreadIs("", texts, new List<TalkLine>(), none, "no lines, no blocks");
        ThreadIs("", texts, null, none, "no history, no blocks");

        // The running call: its own lines only, whatever call came just before it.
        ThreadIs("1:0+2@600", texts, CallLines(600, 610, 1200, 1201), 1200, "the running call is left out");
        ThreadIs("2:0+2@1190", texts, CallLines(1190, 1191, 1201, 1203), 1201, "a running call since 1201 hides its own lines, the call ten minutes before stays");
        ThreadIs("", texts, CallLines(1200, 1201), 1200, "the first call ever, still running, is no block");

        List<TalkLine> again = CallLines(100, 600, 610, 1004, 1200);
        Check(ThreadPlan(texts, again, none) == ThreadPlan(texts, again, none) && ThreadPlan(texts, again, none).Length > 0 && again.Count == 5,
            "talk thread: the same thread planned twice gives the same blocks");
        var full = new List<TalkLine>();
        for (int i = 0; i < TalkLog.LinesKept; i++)
        {
            full.Add(new TalkLine { Minute = 1000 + i * 17, Mine = i % 2 == 0, Text = "x" });
        }
        int count = 0, next = 0;
        bool order = true;
        foreach (TalkBlock b in TalkThreadRules.Plan(new[] { 900, 1100, 1500, 1501, 9000 }, full, none))
        {
            order &= b.From == next && b.Count > 0;
            next = b.From + b.Count;
            count += b.Count;
        }
        Check(order && count == TalkLog.LinesKept, "talk thread: every line of a full history is in one block, once, in order (" + count + ")");
        TalkRunningChecks();
        TalkThreadSources();
    }

    // Since when a call runs: the same call or a new one, from what each page is shown with (Phone/Contacts/TalkRunning).
    private static void TalkRunningChecks()
    {
        const int none = int.MaxValue;
        object mom = "mom", alex = "alex", first = new object(), second = new object();
        var call = new TalkRunning();
        Check(call.Since(null, null, mom) == none && call.Since(first, mom, mom) == none, "talk running: no call seen yet, none runs");
        call.Page(null, mom, 600);
        Check(call.Since(null, mom, mom) == 600, "talk running: the first page is shown while its dialog is made, and the call runs since then");
        call.Page(first, mom, 604);
        Check(call.Since(first, mom, mom) == 600, "talk running: the second page is the same call, still since its first");
        call.Page(first, mom, 650);
        Check(call.Since(first, mom, mom) == 600, "talk running: a page fifty minutes on is the same call");
        Check(call.Since(first, mom, alex) == none && call.Since(first, mom, null) == none && call.Since(null, null, mom) == none && call.Since(second, alex, mom) == none,
            "talk running: a minute only for the contact on the line, none once the call is over");
        Check(call.Since(second, mom, mom) == none, "talk running: a call of the game's own with the same contact shows no page of the mod's and has no minute");
        call.Page(null, mom, 660);
        call.Page(second, mom, 661);
        Check(call.Since(second, mom, mom) == 660, "talk running: a redial of the same contact is a new call");
        call.Page(null, alex, 700);
        Check(call.Since(null, alex, alex) == 700 && call.Since(null, alex, mom) == none, "talk running: another contact is a new call, the one before has none");
        call.Page(first, mom, 710);
        Check(call.Since(first, mom, mom) == 710, "talk running: a call whose first page came after its dialog was made runs since that page");
        call.Page(second, mom, 720);
        Check(call.Since(second, mom, mom) == 720, "talk running: another dialog with the same contact is a new call");
    }

    private static void TalkThreadSources()
    {
        string watch = TextsSource("Phone/Contacts/TalkThreadWatch.cs"), contract = TextsSource("Core/GameContract.Thread.cs");
        string log = TextsSource("Phone/Contacts/TalkLogGame.cs"), shown = TextsSource("Core/WageShown.cs");
        string update = MemberText(watch, "private void OnUpdate("), build = MemberText(watch, "private void Build("), line = MemberText(watch, "private void Line(");
        string cleared = MemberText(watch, "private void Cleared("), frame = MemberText(watch, "private void Update(");
        int gone = build.IndexOf("Remove();", StringComparison.Ordinal), plan = build.IndexOf("TalkThreadRules.Plan(", StringComparison.Ordinal);
        Check(gone >= 0 && plan > gone && build.Contains("TalkLogGame.RunningSince(open)") && MemberText(watch, "private void Remove(").Contains("TalkThreadMark"),
            "talk thread, the watch: its own copies are taken out before any is put in, and the running call is left out");
        Check(update.Contains("ContactsKit.Showing") && update.IndexOf("ContactsKit.Showing", StringComparison.Ordinal) < update.IndexOf("Build(", StringComparison.Ordinal)
              && update.Contains("_panel.activeSelf") && update.Contains("ReferenceEquals(open, _built)") && !update.Contains("childCount") && !update.Contains("new "),
            "talk thread, the watch: nothing under the kit's screen, one build for each thread the game builds, and its own copies never ask for another");
        Check(watch.Contains("Guard.Listener(") && cleared.Contains("TalkLogGame.Clear(") && cleared.Contains("activeSelf")
              && watch.Split("TalkLogGame.Clear(").Length == 2,
            "talk thread, the watch: the history goes only once the game has emptied the thread, not when its question is answered no");
        Check(line.Contains("SetValue(line.Text, true)") && line.Contains("richText = false") && line.Contains("parseCtrlCharacters = false") && line.Contains("Destroy(")
              && line.Contains("interactable = false"),
            "talk thread, the watch: a line's words are plain (no tags, no keys, no placeholders) and nothing on the copy can be pressed");
        string down = MemberText(watch, "private void StandDown("), fault = MemberText(watch, "private static void SwitchOff("), on = MemberText(watch, "internal static void On(");
        string put = MemberText(watch, "private static void Put(");
        Check(down.IndexOf("Remove();", StringComparison.Ordinal) >= 0 && down.IndexOf("Remove();", StringComparison.Ordinal) < down.IndexOf("enabled = false;", StringComparison.Ordinal)
              && down.Contains("catch (Exception") && frame.Split("StandDown();").Length == 3 && !frame.Contains("enabled = false"),
            "talk thread, the watch: switched off from outside or by a fault, it takes the copies out before it stops, and nothing is thrown from there");
        Check(frame.Contains("Guard.Fail(FrameGuard, e);") && frame.Contains(" SwitchOff();") && on.Contains("Guard.Fail(FrameGuard, e);") && on.Contains(" SwitchOff();")
              && fault.Contains("FrameGuard.SwitchOff();") && fault.Contains("until the game is restarted"),
            "talk thread, the watch: the first fault stops it for the session and says so in the log");
        Check(on.IndexOf("try", StringComparison.Ordinal) >= 0 && on.IndexOf("try", StringComparison.Ordinal) < on.IndexOf("Put(app);", StringComparison.Ordinal)
              && put.Contains("GameContract.ContactsThread.Off") && put.Contains("clear == null ||"),
            "talk thread, the watch: without one of the game's pieces, the clear button among them, it is never put on, and putting it on never throws");
        Check(!Regex.IsMatch(watch, "GetField\\(|GetMethod\\(|BindingFlags|\"_?(textTemplate|playerMessageTemplate|timestampTemplate|timeStampsByMessage|conversationPanel|clearChatButton)\"")
              && contract.Contains("ContractBook.Part(\"contacts_thread\", \"phone\",") && contract.Contains("\"playerMessageTemplate\"") && contract.Contains("\"timestampTemplate\"")
              && contract.Contains("\"_timeStampsByMessage\"") && contract.Contains("\"textTemplate\"") && contract.Contains("\"conversationPanel\""),
            "talk thread, the watch: the game's members come from the game contract alone");
        Check(Regex.IsMatch(MemberText(shown, "private void Find("), @"^private void Find\(FullMenu menu\)\s*\{\s*TalkThreadWatch\.On\(menu\.contactsApp\);"),
            "talk thread: the watch is put on the game's Contacts app once per city, before anything of the wages can fail");
        string page = MemberText(log, "public static void Page("), said = MemberText(log, "public static void Said(");
        Check(page.IndexOf("Began(", StringComparison.Ordinal) >= 0 && page.IndexOf("Began(", StringComparison.Ordinal) < page.IndexOf("DialogEntry.TemplateType.Text", StringComparison.Ordinal)
              && said.IndexOf("Began(", StringComparison.Ordinal) >= 0 && said.IndexOf("Began(", StringComparison.Ordinal) < said.IndexOf("Keep(", StringComparison.Ordinal),
            "talk thread: the minute a call began is noted at its first page of any kind, before a line of it is kept");
        Check(log.Contains("Running.Page(dialog.dialog, contact, (int)TimeHelper.NowInMinutes());") && log.Contains("Running.Since(dialog.dialog, dialog.contact, contact)"),
            "talk thread: the game's dialog and contact are what the running call is told by");
        Check(LocaleText("en", "reallife_contacts_call_head") == "Call, {when}" && LocaleText("pt", "reallife_contacts_call_head") == "Chamada, {when}"
              && LocaleText("zh-cn", "reallife_contacts_call_head") == "通话，{when}",
            "talk thread: the block's header in English, Portuguese and Chinese");
    }
}
