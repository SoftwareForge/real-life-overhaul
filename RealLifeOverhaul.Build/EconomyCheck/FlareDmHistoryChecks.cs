using System.Collections.Generic;
using RealLifeOverhaul.Flare;
using RealLifeOverhaul.Texts;

// The earlier messages of a thread on Your own AI's card (FlareTextsMap.History): up to three of the same account, before the
// message asked, oldest first, each cut to 80 characters; never after it; never on the pack's card; never in the kept words' key.
internal static partial class Program
{
    private static void FlareDmHistory()
    {
        DmHistoryPick();
        DmHistoryLines();
        DmHistoryCards();
        DmHistorySources();
    }

    private static FlareDm DmOf(int id, string with, bool mine, string text) =>
        new FlareDm { Id = id, With = with, At = 100 + id, Mine = mine, Text = mine ? text : null, Key = mine ? null : "reallife_flare_dm_answer_chat", Read = true };

    private static string DmEarlierIds(List<FlareDm> dms, FlareDm asked, long now = 1000)
    {
        var buffer = new FlareDm[FlareTextsMap.DmHistoryMost];
        int n = FlareTextsMap.DmEarlier(dms, asked, buffer, now);
        var ids = new List<string>();
        for (int i = 0; i < n; i++)
        {
            ids.Add(buffer[i].Id.ToString());
        }
        return string.Join(",", ids);
    }

    private static void DmHistoryPick()
    {
        var thread = new List<FlareDm>();
        for (int i = 0; i < 5; i++)
        {
            thread.Add(DmOf(i, "c6", i % 2 == 0, "line " + i));
        }
        FlareDm asked = DmOf(5, "c6", true, "you up for a coffee?");
        thread.Add(asked);
        thread.Add(DmOf(6, "c6", false, null));
        Check(FlareTextsMap.DmHistoryMost == 3 && DmEarlierIds(thread, asked) == "2,3,4", "flare dm history: five earlier messages give the three latest, oldest first");
        var lone = new List<FlareDm> { asked, DmOf(6, "c6", false, null) };
        Check(DmEarlierIds(lone, asked) == "", "flare dm history: a thread of one message has no history");
        var two = new List<FlareDm> { DmOf(0, "c6", false, null), asked, DmOf(6, "c6", false, null) };
        Check(DmEarlierIds(two, asked) == "0", "flare dm history: a thread with one earlier message gives that one");
        // an earlier answer that came after the asked message in the list stays out, and what follows it too
        var later = new List<FlareDm> { DmOf(0, "c6", true, "a"), DmOf(1, "c6", false, null), asked, DmOf(2, "c6", false, null), DmOf(3, "c6", true, "later"), DmOf(7, "c6", false, null) };
        Check(DmEarlierIds(later, asked) == "0,1", "flare dm history: an earlier answer that comes after the asked message, and what follows it, is left out");
        var mixed = new List<FlareDm> { DmOf(0, "c6", true, "a"), DmOf(1, "c27", true, "b"), DmOf(2, "o:0", false, null), DmOf(3, "c6", false, null), DmOf(4, "c27", false, null), asked };
        Check(DmEarlierIds(mixed, asked) == "0,3", "flare dm history: another account's messages are not in the thread");
        Check(DmEarlierIds(thread, DmOf(9, "c6", true, "gone")) == "" && DmEarlierIds(null, asked) == "" && DmEarlierIds(thread, null) == "",
            "flare dm history: an asked message that has gone, no list or no message gives no history");
        Check(FlareTextsMap.DmEarlier(thread, asked, new FlareDm[2], 1000) == 2, "flare dm history: a smaller buffer holds the latest that fit");
        // an answer still to be shown (its minute ahead of now) is no part of the thread yet; the player's own messages always are
        var future = new List<FlareDm> { DmOf(0, "c6", true, "a"), DmOf(1, "c6", false, null), DmOf(2, "c6", true, "b"), DmOf(3, "c6", false, null), DmOf(4, "c6", false, null), asked };
        Check(DmEarlierIds(future, asked, 1000) == "2,3,4" && DmEarlierIds(future, asked, 103) == "1,2,3" && DmEarlierIds(future, asked, 101) == "0,1,2" && DmEarlierIds(future, asked, 99) == "0,2",
            "flare dm history: an answer whose time has not come is left out, the player's own messages stay, and the earlier ones fill the places");
    }

    private static void DmHistoryLines()
    {
        var r = new TextRequest();
        FlareTextsMap.DmHistoryLine(r, "Alex", "hello there");
        FlareTextsMap.DmHistoryLine(r, "Mia", "   ");
        FlareTextsMap.DmHistoryLine(r, "Mia", null);
        FlareTextsMap.DmHistoryLine(r, "Mia", "Coffee sounds good");
        Check(r.ServiceHistory != null && r.ServiceHistory.Count == 2 && r.ServiceHistory[0].Who == "Alex" && r.ServiceHistory[0].Said == "hello there"
              && r.ServiceHistory[1].Who == "Mia" && r.ServiceHistory[1].Said == "Coffee sounds good" && r.History.Count == 0,
            "flare dm history: a line is the speaker's name and words, an empty one skipped, the pack's history untouched");
        var cut = new TextRequest();
        FlareTextsMap.DmHistoryLine(cut, "Alex", new string('a', 200));
        string pair = new string('b', 79) + "\U0001F600" + "tail";
        FlareTextsMap.DmHistoryLine(cut, "Alex", pair);
        Check(cut.ServiceHistory[0].Said.Length == TextServiceExtras.ItemMost && cut.ServiceHistory[1].Said == new string('b', 79),
            "flare dm history: each line's words are cut to 80 characters, never in the middle of a surrogate pair");
        var digits = new TextRequest();
        FlareTextsMap.DmHistoryLine(digits, "Alex", "meet at 5?");
        Check(digits.ServiceHistory.Count == 1 && digits.ServiceHistory[0].Said == "meet at 5?", "flare dm history: the player's own typed figures stay (the checker allows what is on the card)");
    }

    // The service's card has the earlier lines before the typed one; the pack's prompt and the kept words' key do not change.
    private static void DmHistoryCards()
    {
        var packQ = new TextQueue();
        var serviceQ = new TextQueue();
        var hub = new TextsHub(packQ, serviceQ)
        {
            Runner = new PretendRunner(), Service = new PretendService(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { }
        };
        TextRequest Card(string key, bool history)
        {
            TextRequest r = TextsAskOf(key, "friend.dm.answer", null, w => { });
            r.Slots.Set("district", "Midtown");
            if (history)
            {
                FlareTextsMap.DmHistoryLine(r, "Mia", "Morning, Alex");
                FlareTextsMap.DmHistoryLine(r, "Alex", "hello there");
            }
            r.History.Add(new TextSaid("Alex", "you up for a coffee?"));
            return r;
        }
        TextRequest plain = Card("dmhist:plain", false), with = Card("dmhist:with", true);
        hub.Ask(plain, 0);
        TextJob a = serviceQ.Take(0.1, true);
        hub.Ask(with, 0);
        TextJob b = serviceQ.Take(0.1, true);
        int first = b != null ? b.Card.IndexOf("Mia: Morning, Alex", System.StringComparison.Ordinal) : -1;
        int second = b != null ? b.Card.IndexOf("Alex: hello there", System.StringComparison.Ordinal) : -1;
        int typed = b != null ? b.Card.IndexOf("Alex: you up for a coffee?", System.StringComparison.Ordinal) : -1;
        Check(a != null && b != null && !a.Card.Contains("Morning, Alex") && first > 0 && second > first && typed > second,
            "flare dm history: the AI service's card has the earlier lines oldest first, then the typed one last");
        Check(plain.Key == "dmhist:plain" && with.Key == "dmhist:with" && !(with.Key ?? "").Contains("Morning"), "flare dm history: the history is no part of the request's key");
        var packOnly = new TextQueue();
        var packHub = new TextsHub(packOnly) { Runner = new PretendRunner(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { } };
        packHub.Ask(Card("dmhist:p1", false), 0);
        TextJob p1 = packOnly.Take(0.1, true);
        var packOnly2 = new TextQueue();
        var packHub2 = new TextsHub(packOnly2) { Runner = new PretendRunner(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { } };
        packHub2.Ask(Card("dmhist:p1", true), 0);
        TextJob p2 = packOnly2.Take(0.1, true);
        Check(p1 != null && p2 != null && p1.Prompt == p2.Prompt && !p2.Prompt.Contains("Morning, Alex"), "flare dm history: the pack's prompt is byte for byte the same with the history set");
    }

    private static bool DmRequestGuard(string request)
    {
        int call = request.IndexOf("DmHistory(answer, asked, r);", System.StringComparison.Ordinal);
        int typed = request.IndexOf("r.History.Add(new TextSaid(MyName, asked.Text))", System.StringComparison.Ordinal);
        return request.Length > 0 && call > 0 && typed > call && !request.Contains("TextKept") && !request.Contains(".About");
    }

    private static void DmHistorySources()
    {
        string texts = TextsFlareSource(), hold = TextsSource("Social/Flare/FlareDirector.Hold.cs"), map = TextsSource("Social/Flare/FlareTextsMap.History.cs");
        string request = FlareMethod(texts, "private TextRequest DmRequest("), history = FlareMethod(texts, "private void DmHistory(");
        Check(DmRequestGuard(request), "flare dm history sources: the answer's card gets the earlier lines before the typed one, which stays last");
        int earlier = history.IndexOf("FlareTextsMap.DmEarlier(_file.Net.Dms, asked, _dmEarlier, Now)", System.StringComparison.Ordinal);
        int line = history.IndexOf("FlareTextsMap.DmHistoryLine(r, m.Mine ? MyName : speaker, DmLine(m))", System.StringComparison.Ordinal);
        Check(history.Length > 0 && earlier > 0 && line > earlier && history.IndexOf("DmEarlier(", earlier + 30, System.StringComparison.Ordinal) < 0 && !history.Contains(".About") && !history.Contains("TextKept") && !history.Contains("Linq"),
            "flare dm history sources: the thread is walked once, the earlier lines under the player's or the speaker's name by DmLine");
        string again = FlareMethod(texts, "private void TextsDm(");
        Check(again.Contains("FlareDm asked") && again.Contains("DmRequest(answer, asked)") && !again.Contains("typed"), "flare dm history sources: the asked answer hands the asked message on to its card");
        string walk = FlareMethod(texts, "private void TextsAhead(");
        string holdNew = FlareMethod(hold, "private void HoldNew("), holdAsk = FlareMethod(hold, "private void HoldAsk(");
        string send = FlareMethod(TextsSource("Social/Flare/FlareDirector.Posting.cs"), "public bool SendDm(");
        Check(walk.Contains("TextsDm(m, FlareTextsMap.DmAsked(_file.Net.Dms, m))") && !walk.Contains("asked.Text"), "flare dm history sources: the hour's walk hands the asked message on");
        Check(holdNew.Contains("DmRequest(m, asked)") && holdAsk.Contains("DmRequest(m, asked)") && !holdNew.Contains("asked.Text") && !holdAsk.Contains("asked.Text"),
            "flare dm history sources: the hold asks its answers with the asked message too");
        Check(send.Contains("FlareDm sent = FlareLiveRules.Dm(") && send.Contains("TextsDm(answer, sent)") && !send.Contains("TextsDm(answer, text)"),
            "flare dm history sources: the message the player just sent is the asked one for its answer");
        Check(!map.Contains("UnityEngine") && !map.Contains("Localizor") && !map.Contains("FlareBridges") && !map.Contains("using System.Linq") && !map.Contains("FlareText.") && map.Contains("namespace RealLifeOverhaul.Flare"),
            "flare dm history sources: the thread's pick is game-free, no LINQ");
        // the guards fail on a breaking variant of the real source
        string noCall = request.Replace("DmHistory(answer, asked, r);", string.Empty);
        string afterTyped = request.Replace("DmHistory(answer, asked, r);", string.Empty).Replace("r.History.Add(new TextSaid(MyName, asked.Text));", "r.History.Add(new TextSaid(MyName, asked.Text)); DmHistory(answer, asked, r);");
        string inKept = request.Replace("DmHistory(answer, asked, r);", "DmHistory(answer, asked, r); FlareBridges.TextKept(\"x\");");
        Check(!DmRequestGuard(noCall) && !DmRequestGuard(afterTyped) && !DmRequestGuard(inKept),
            "flare dm history sources: the guard fails on the real source with no history lines, with them after the typed one, or with the kept words read");
    }
}
