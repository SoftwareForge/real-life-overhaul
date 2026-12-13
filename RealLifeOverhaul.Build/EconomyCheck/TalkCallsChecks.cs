using System.Collections.Generic;
using RealLifeOverhaul;

// A contact's lines split into calls (Phone/Contacts/TalkCalls): a new call where the gap to the line before is over half an
// hour, and the whole earlier calls that fit a token budget as the AI's context. Game-free.
internal static partial class Program
{
    private static List<TalkLine> CallLines(params int[] minutes)
    {
        var lines = new List<TalkLine>();
        for (int i = 0; i < minutes.Length; i++)
        {
            lines.Add(new TalkLine { Minute = minutes[i], Mine = i % 2 == 1, Text = "line " + i });
        }
        return lines;
    }

    private static bool CallIs(TalkCall c, int from, int count, int minute) => c.From == from && c.Count == count && c.Minute == minute;

    private static void TalkCallsChecks()
    {
        Check(TalkLog.LinesKept == 100 && TalkCalls.GapMinutes == 30 && TalkCalls.EarlierMost == 80,
            "talk calls: a contact keeps 100 lines, a call ends after a gap of 30 minutes, earlier calls count 80 lines at most");

        List<TalkLine> lines = CallLines(600, 605, 640, 900);
        List<TalkCall> calls = TalkCalls.Split(lines, int.MaxValue);
        Check(calls.Count == 3 && CallIs(calls[0], 0, 2, 600) && CallIs(calls[1], 2, 1, 640) && CallIs(calls[2], 3, 1, 900),
            "talk calls: lines at 600, 605, 640 and 900 are three calls (605 to 640 is more than 30 minutes)");

        List<TalkCall> upTo = TalkCalls.Split(lines, 900);
        Check(upTo.Count == 2 && CallIs(upTo[1], 2, 1, 640), "talk calls: Split before 900 leaves the line at 900 out");
        List<TalkLine> exact = CallLines(600, 630, 661);
        List<TalkCall> two = TalkCalls.Split(exact, int.MaxValue);
        Check(two.Count == 2 && CallIs(two[0], 0, 2, 600) && CallIs(two[1], 2, 1, 661), "talk calls: a gap of exactly 30 minutes stays one call, 31 starts the next");
        Check(TalkCalls.Split(null, int.MaxValue).Count == 0 && TalkCalls.Split(new List<TalkLine>(), int.MaxValue).Count == 0 && TalkCalls.Split(lines, 600).Count == 0,
            "talk calls: no lines, or none before the limit, are no calls");

        // 640 call: "line 2" = 6 chars -> 2 tokens; 600 call: "line 0" + "line 1" = 12 chars -> 3 tokens
        Check(TalkCalls.Tokens(null) == 0 && TalkCalls.Tokens("") == 0 && TalkCalls.Tokens("abcd") == 1 && TalkCalls.Tokens("abcde") == 2 && TalkCalls.Tokens("line 2") == 2,
            "talk calls: a token is estimated as four characters, rounded up, none for no text");

        List<TalkCall> newest = TalkCalls.Earlier(lines, 900, 2);
        Check(newest.Count == 1 && CallIs(newest[0], 2, 1, 640), "talk calls: tokens that fit only the newest call give only that call");
        List<TalkCall> both = TalkCalls.Earlier(lines, 900, 1000);
        Check(both.Count == 2 && CallIs(both[0], 0, 2, 600) && CallIs(both[1], 2, 1, 640), "talk calls: earlier calls come oldest first");
        Check(TalkCalls.Earlier(lines, 900, 0).Count == 0 && TalkCalls.Earlier(lines, 900, -5).Count == 0 && TalkCalls.Earlier(lines, 600, 1000).Count == 0
              && TalkCalls.Earlier(null, 900, 1000).Count == 0, "talk calls: no tokens, no earlier lines or no list give no earlier calls");

        // both calls are 18 characters: exactly 5 tokens
        Check(TalkCalls.Earlier(lines, 900, 5).Count == 2 && TalkCalls.Earlier(lines, 900, 4).Count == 1, "talk calls: calls of exactly the token budget fit, one token less leaves the older out");

        // a newer call that does not fit stops the picking, so an older small call is never remembered across a gap
        List<TalkLine> gap = CallLines(100, 110, 300, 310, 320, 330, 340, 350, 900);
        List<TalkCall> stopped = TalkCalls.Earlier(gap, 900, 3);
        Check(stopped.Count == 0, "talk calls: picking stops at the first call (newest first) that does not fit, so there is no gap in what is remembered");

        var big = new List<TalkLine>();
        for (int i = 0; i < 81; i++)
        {
            big.Add(new TalkLine { Minute = 1000 + i, Mine = i % 2 == 0, Text = "x" });
        }
        big.Add(new TalkLine { Minute = 5000, Mine = true, Text = "now" });
        List<TalkCall> whole = TalkCalls.Split(big, 5000);
        Check(whole.Count == 1 && whole[0].Count == 81 && TalkCalls.Earlier(big, 5000, 100000).Count == 0,
            "talk calls: an earlier call of 81 lines is never returned, a call is whole or not at all");
        big.RemoveAt(0);
        List<TalkCall> most = TalkCalls.Earlier(big, 5000, 100000);
        Check(most.Count == 1 && most[0].Count == 80, "talk calls: a call of exactly 80 lines fits the 80 line cap");

        var pair = new List<TalkLine>();
        for (int i = 0; i < 81; i++)
        {
            pair.Add(new TalkLine { Minute = i < 41 ? 1000 : 2000, Mine = i % 2 == 0, Text = "x" });
        }
        List<TalkCall> over = TalkCalls.Earlier(pair, 5000, 100000);
        pair.RemoveAt(0);
        List<TalkCall> full = TalkCalls.Earlier(pair, 5000, 100000);
        Check(over.Count == 1 && CallIs(over[0], 41, 40, 2000) && full.Count == 2 && full[0].Count + full[1].Count == 80,
            "talk calls: the 80 lines are counted over all the calls picked: 41 and 40 give the newer alone, 40 and 40 both");

        var log = new TalkLog();
        for (int i = 0; i < 101; i++)
        {
            log.Add("tow", 100 + i, i % 2 == 0, "line " + i);
        }
        List<TalkLine> kept = log.Of("tow");
        Check(kept.Count == 100 && kept[0].Text == "line 1" && kept[99].Text == "line 100" && log.Full("tow"), "talk calls: the 101st line drops the oldest of a contact's 100");
    }
}
