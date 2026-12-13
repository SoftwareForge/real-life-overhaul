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
        TalkThreadSources();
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
        Check(frame.Contains("Guard.Fail(FrameGuard, e, this)") && frame.Contains("FrameGuard.SwitchOff()") && frame.Contains("Remove()") && watch.Contains("GameContract.ContactsThread.Off"),
            "talk thread, the watch: any fault takes the copies out and stops it, and without the game's pieces it is never put on");
        Check(!Regex.IsMatch(watch, "GetField\\(|GetMethod\\(|BindingFlags|\"_?(textTemplate|playerMessageTemplate|timestampTemplate|timeStampsByMessage|conversationPanel|clearChatButton)\"")
              && contract.Contains("ContractBook.Part(\"contacts_thread\", \"phone\",") && contract.Contains("\"playerMessageTemplate\"") && contract.Contains("\"timestampTemplate\"")
              && contract.Contains("\"_timeStampsByMessage\"") && contract.Contains("\"textTemplate\"") && contract.Contains("\"conversationPanel\""),
            "talk thread, the watch: the game's members come from the game contract alone");
        Check(shown.Contains("TalkThreadWatch.On(menu.contactsApp);"), "talk thread: the watch is put on the game's Contacts app once per city");
        string page = MemberText(log, "public static void Page("), said = MemberText(log, "public static void Said(");
        Check(page.IndexOf("Began(", StringComparison.Ordinal) >= 0 && page.IndexOf("Began(", StringComparison.Ordinal) < page.IndexOf("DialogEntry.TemplateType.Text", StringComparison.Ordinal)
              && said.IndexOf("Began(", StringComparison.Ordinal) >= 0 && said.IndexOf("Began(", StringComparison.Ordinal) < said.IndexOf("Keep(", StringComparison.Ordinal),
            "talk thread: the minute a call began is noted at its first page of any kind, before a line of it is kept");
        Check(LocaleText("en", "reallife_contacts_call_head") == "Call, {when}" && LocaleText("pt", "reallife_contacts_call_head") == "Chamada, {when}"
              && LocaleText("zh-cn", "reallife_contacts_call_head") == "通话，{when}",
            "talk thread: the block's header in English, Portuguese and Chinese");
    }
}
