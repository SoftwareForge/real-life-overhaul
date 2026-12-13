using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Texts;

// A call's card filled (Texts/TextCallCard, Wiring/Wiring.TextsCalls and TextsCallContext): Your own AI's card carries the whole call
// and the earlier ones within the budget, each under its note; the pack's keeps its last lines; Mom's typed words are the service's
// alone, and without it her call keeps its two answers. The hub fakes are those of TextsServiceChecks.cs.
internal static partial class Program
{
    private const int FillDay = 1440;                  // minutes of a day
    private const int FillStart = 10 * FillDay + 600;  // the running call began on day 10 at 10:00

    private static void TextCallCardChecks()
    {
        CallFillCurrent();
        CallFillEarlier();
        CallFillBudget();
        CallFillHub();
        CallFillWho();
        CallFillMom();
        CallFillSources();
    }

    // A call of so many lines, "line 0" theirs, "line 1" the player's.
    private static List<TextSaid> FillCall(int lines, string speaker = "Dana")
    {
        var call = new List<TextSaid>();
        for (int i = 0; i < lines; i++)
        {
            call.Add(new TextSaid(i % 2 == 1 ? "Alex" : speaker, "line " + i));
        }
        return call;
    }

    private static TalkLine FillLine(int day, int minute, bool mine, string text) => new TalkLine { Minute = day * FillDay + minute, Mine = mine, Text = text };

    // The lines the service's card gets, one a row: "Who: said".
    private static List<string> Filled(List<TextSaid> call, int cardFrom, List<TalkLine> log, int tokens, string speaker = "Dana")
    {
        var r = new TextRequest();
        TextCallCard.Fill(r, call, cardFrom, log, FillStart, 10, "Alex", speaker, tokens);
        var rows = new List<string>();
        for (int i = 0; r.ServiceHistory != null && i < r.ServiceHistory.Count; i++)
        {
            rows.Add(r.ServiceHistory[i].Who + ": " + r.ServiceHistory[i].Said);
        }
        return r.ServiceHistory == null ? null : rows;
    }

    private static string FillRows(List<string> rows) => rows == null ? "(none)" : string.Join("|", rows);

    // What rows take on the card as it writes them, in tokens of four characters, rounded up.
    private static int FillTokens(params string[] rows)
    {
        int chars = 0;
        foreach (string row in rows)
        {
            chars += "\n  ".Length + row.Length;
        }
        return (chars + 3) / 4;
    }

    private static void CallFillCurrent()
    {
        var log = new List<TalkLine> { FillLine(7, 600, false, "Hello you."), FillLine(7, 601, true, "Hi.") };
        Check(Filled(FillCall(10), 7, log, 0) == null && Filled(FillCall(10), 7, log, -12) == null,
            "call filled: with no tokens (Ollama) nothing is added, and the card keeps its last lines");
        string ten = FillRows(Filled(FillCall(10), 7, null, 1000));
        Check(ten == "Dana: line 0|Alex: line 1|Dana: line 2|Alex: line 3|Dana: line 4|Alex: line 5|Dana: line 6",
            "call filled: the call's lines ahead of the last three, in order, with whose they are, and no note without an earlier call (" + ten + ")");
        Check(Filled(FillCall(3), 0, null, 1000) == null && Filled(FillCall(1), 0, new List<TalkLine>(), 1000) == null,
            "call filled: a short call with no earlier one adds nothing (and makes no list)");
    }

    private static void CallFillEarlier()
    {
        var log = new List<TalkLine>
        {
            FillLine(7, 600, false, "How is the shop?"), FillLine(7, 601, true, "Busy."), FillLine(10, 540, false, "Me again."),
            FillLine(10, 541, true, "And again."), FillLine(10, 600, false, "Now then."), FillLine(10, 601, true, "Hi now.")
        };
        string both = FillRows(Filled(FillCall(4), 1, log, 1000));
        Check(both == "note: an earlier call, 3 days ago|Dana: How is the shop?|Alex: Busy.|note: an earlier call today|Dana: Me again.|Alex: And again.|note: this call, now|Dana: line 0",
            "call filled: earlier calls oldest first, each under its note, then this call's under its own; a line at or after the call's start is never an earlier one (" + both + ")");
        string whole = FillRows(Filled(FillCall(2), 0, log, 1000));
        Check(whole.EndsWith("|Dana: Me again.|Alex: And again.|note: this call, now", StringComparison.Ordinal),
            "call filled: with the whole call among the last lines its note still comes, as the last line ahead of them (" + whole + ")");
        string mom = FillRows(Filled(FillCall(4, "Mom"), 1, log, 1000, "Mom"));
        Check(mom == both.Replace("Dana:", "Mom:"), "call filled: Mom's lines are named Mom, in this call and the earlier ones (" + mom + ")");
    }

    private static void CallFillBudget()
    {
        var log = new List<TalkLine> { FillLine(5, 600, false, "The older one."), FillLine(5, 601, true, "Ah."), FillLine(9, 600, false, "The newer one."), FillLine(9, 601, true, "Yes.") };
        string[] newer = { "note: an earlier call, 1 day ago", "Dana: The newer one.", "Alex: Yes.", "note: this call, now", "Dana: line 0" };
        string[] older = { "note: an earlier call, 5 days ago", "Dana: The older one.", "Alex: Ah." };
        int one = FillTokens(newer);
        var all = new List<string>(older);
        all.AddRange(newer);
        int two = FillTokens(all.ToArray());
        string fits = FillRows(Filled(FillCall(4), 1, log, one)), less = FillRows(Filled(FillCall(4), 1, log, one - 1));
        string justNot = FillRows(Filled(FillCall(4), 1, log, two - 1)), allFit = FillRows(Filled(FillCall(4), 1, log, two));
        Check(fits == string.Join("|", newer) && justNot == fits && allFit == string.Join("|", all),
            "call filled: a budget for one earlier call keeps the newer, whole; the older comes only when it fits too (" + fits + " / " + justNot + ")");
        Check(less == "Dana: line 0", "call filled: the notes and the names count in the budget, a token less and the call with its notes is left off whole (" + less + ")");

        int last = FillTokens("Dana: line 4", "Alex: line 5", "Dana: line 6");
        string cut = FillRows(Filled(FillCall(10), 7, null, last));
        Check(cut == "Dana: line 4|Alex: line 5|Dana: line 6", "call filled: a call too long for the budget keeps its newest lines (" + cut + ")");
        var tiny = new List<TalkLine> { FillLine(9, 600, true, "Hm.") };
        var call = FillCall(6);
        call[0] = new TextSaid("Dana", new string('a', 4000));
        string gap = FillRows(Filled(call, 3, tiny, 200));
        Check(gap == "Alex: line 1|Dana: line 2", "call filled: with a line of this call left off no earlier call is put before it, so nothing is missing in between (" + gap + ")");

        Check(TextCallBudget.Tokens(TextProvider.LmStudio, 512) == 0 && TextCallBudget.Tokens(TextProvider.LmStudio, 999) == 0 && TextCallBudget.Tokens(TextProvider.LmStudio, 1) == 0
              && TextCallBudget.Tokens(TextProvider.LmStudio, 1002) == 1, "call budget: a model loaded with under 1000 tokens leaves none for the calls, never a negative figure");
    }

    // Through the hub: the service's card carries it all, the pack's its last lines alone.
    private static void CallFillHub()
    {
        TextRequest Ask(string key)
        {
            TextRequest r = TextsAskOf(key, "friend.dm.answer", null, w => { }, TextPriority.Now, SocialComposerRules.HoldSeconds);
            r.ServiceIntent = TextsMapRules.Calling(TextsMapRules.From.Friend);
            r.Spoken = true;
            List<TextSaid> call = FillCall(6);
            int from = SocialComposerRules.CardFrom(call.Count);
            for (int i = from; i < call.Count; i++)
            {
                r.History.Add(call[i]);
            }
            r.Slots.Set(TextIntents.CallSaid, TextIntents.SaidOnCall(call[call.Count - 1].Said));
            TextCallCard.Fill(r, call, from, new List<TalkLine> { FillLine(9, 600, true, "I sold the van.") }, FillStart, 10, "Alex", "Dana", 4000);
            return r;
        }
        var packQ = new TextQueue();
        var serviceQ = new TextQueue();
        TextsHub hub = CallHub(packQ, serviceQ, "en");
        hub.Ask(Ask("call:f"), 0);
        TextJob job = serviceQ.Take(0.1, true);
        Check(job != null && job.Card.Contains("\nhistory:\n  note: an earlier call, 1 day ago\n  Alex: I sold the van.\n  note: this call, now\n  Dana: line 0\n  Alex: line 1\n"
                  + "  Dana: line 2\n  Alex: line 3\n  Dana: line 4\n  Alex: line 5\nwrite: phone call reply"),
            "call filled, the hub: Your own AI reads the earlier call, then this one from its first line to what was just said (" + job?.Card + ")");
        serviceQ.Done(job, null, 0.5, "no answer");
        hub.Look(0.7);
        TextJob fell = packQ.Take(0.8, true);
        hub.Service = null;
        hub.Ask(Ask("call:p"), 1);
        TextJob alone = packQ.Take(1.1, true);
        bool same = fell != null && alone != null && fell.Prompt == alone.Prompt;
        Check(same && alone.Prompt.Contains("history:\n  Alex: line 3\n  Dana: line 4\n  Alex: line 5\n") && !alone.Prompt.Contains("note:") && !alone.Prompt.Contains("line 2"),
            "call filled, the hub: the pack's card, asked after the service or with none, keeps the last three lines as before");
    }

    // Who is asked with which card, and when a call is typed at all.
    private static void CallFillWho()
    {
        Check(TextsMapRules.Calling(TextsMapRules.From.Friend) == "friend.call.answer" && TextsMapRules.Calling(TextsMapRules.From.Partner) == "partner.call.answer"
              && TextsMapRules.Calling(TextsMapRules.From.Mom) == "mom.call.answer" && TextsMapRules.Calling(TextsMapRules.From.Boss) == null
              && TextsMapRules.Calling(TextsMapRules.From.Roommate) == null,
            "call filled: Your own AI is asked with the call card of a friend, the partner or Mom, and nobody else's");

        const string pack = "friend.dm.answer", card = "friend.call.answer";
        double hold = SocialComposerRules.HoldSeconds;
        var serviceQ = new TextQueue();
        TextsHub hub = CallHub(new TextQueue(), serviceQ, "en");
        var runner = (PretendRunner)hub.Runner;
        string both = TextCallCard.WhyNot(hub, pack, card, hold);
        hub.Runner = null;
        string serviceAlone = TextCallCard.WhyNot(hub, pack, card, hold);
        hub.Runner = runner;
        hub.Service = null;
        string packAlone = TextCallCard.WhyNot(hub, pack, card, hold);
        runner.State = TextServerState.Loading;
        string neither = TextCallCard.WhyNot(hub, pack, card, hold), before = hub.WhyNot(TextUse.People, false, pack, null, TextPriority.Now, false, hold);
        Check(both == null && serviceAlone == null && packAlone == null && neither != null && neither == before,
            "call filled: a friend's call is typed with the pack or Your own AI able to answer; with neither the reason is the pack's, as before (" + neither + ")");
    }

    private static void CallFillMom()
    {
        const string card = "mom.call.answer";
        double hold = SocialComposerRules.HoldSeconds;
        var packQ = new TextQueue();
        var serviceQ = new TextQueue();
        TextsHub hub = CallHub(packQ, serviceQ, "en");
        var service = (PretendService)hub.Service;
        string up = TextCallCard.WhyNot(hub, card, null, hold);
        service.State = TextServerState.Loading;
        string down = TextCallCard.WhyNot(hub, card, null, hold);
        service.State = TextServerState.Ready;
        service.Resting = true;
        string resting = TextCallCard.WhyNot(hub, card, null, hold);
        service.Resting = false;
        hub.Language = "xx";
        string language = TextCallCard.WhyNot(hub, card, null, hold);
        hub.Language = "en";
        hub.Allowed = (use, shared) => use != TextUse.People;
        string off = TextCallCard.WhyNot(hub, card, null, hold);
        hub.Allowed = null;
        serviceQ.Expected(hold + 2.0);
        string slow = TextCallCard.WhyNot(hub, card, null, hold);
        serviceQ.Expected(hold - 2.0);
        string quick = TextCallCard.WhyNot(hub, card, null, hold);
        hub.Service = null;
        string none = TextCallCard.WhyNot(hub, card, null, hold);
        Check(up == null && down != null && down.Contains("your own AI service is not ready yet") && resting != null && resting.Contains("resting after a fault")
              && language != null && language.Contains("your own AI is not asked in xx") && off != null && none != null,
            "composer, Mom: typed only while Your own AI can answer; down, resting, in a language it is not asked in, people's texts off "
            + "or with only a pack she keeps her two answers, and the reason is the service's (" + down + ")");

        Check(slow != null && slow.Contains("your own AI service is expected to take longer than that") && quick == null,
            "composer, Mom: Your own AI up but expected to take longer than the hold of " + hold + " s: her two answers, and typed again once it is quick enough (" + slow + ")");

        // Late, refused: no words, and the pack is never asked; the call then shows her written reaction.
        var ends = new List<string>();
        foreach (string raw in new[] { null, "Noor: I am fine.", string.Empty })
        {
            packQ = new TextQueue();
            serviceQ = new TextQueue();
            hub = CallHub(packQ, serviceQ, "en");
            string got = "(waiting)";
            TextRequest r = TextsAskOf("call:0", card, null, w => got = w, TextPriority.Now, hold);
            r.Spoken = true;
            CallMom(r.Who);
            CallSay(r, "I am tired.");
            bool asked = hub.Ask(r, 0);
            TextJob job = serviceQ.Take(0.1, true);
            if (raw != null)
            {
                serviceQ.Done(job, raw, 0.5, null);
                hub.Look(0.7);
            }
            else
            {
                hub.Look(hold - 0.1);
                ends.Add(got == "(waiting)" ? "held" : "early");
                hub.Look(hold + 0.1);
            }
            ends.Add(asked && got == null && packQ.Count == 0 && r.Why != null ? "written" : "got " + got);
        }
        Check(string.Join(",", ends) == "held,written,written,written",
            "composer, Mom: an answer that misses the hold of " + hold + " s or is refused leaves no words, the pack is not asked, and her written reaction shows (" + string.Join(",", ends) + ")");
    }

    // The game side, read in its source: who is asked, where the context comes from, and when nothing is built.
    private static void CallFillSources()
    {
        string calls = ModSource(@"Wiring\Wiring.TextsCalls.cs"), context = ModSource(@"Wiring\Wiring.TextsCallContext.cs");
        string dialog = ModSource(@"Social\PersonDialog.cs"), composer = ModSource(@"Social\PersonDialog.Composer.cs");
        string answer = MemberText(calls, "private static bool Answer("), came = MemberText(calls, "private static void Came(");
        string add = MemberText(context, "internal static void Add(");
        int history = answer.IndexOf("r.History.Add(", StringComparison.Ordinal);
        int filled = answer.IndexOf("TextsCallContext.Add(r, lines, callStart, player, speaker);", StringComparison.Ordinal);
        int facts = answer.IndexOf("TextsCallContext.Facts(r, person, lines, asked, said, player, speaker);", StringComparison.Ordinal);
        int ask = answer.IndexOf("TextsDirector.Words.Ask(", StringComparison.Ordinal);
        Check(history >= 0 && filled > history && facts > filled && ask > facts && answer.Contains("TextCallAnswer.LabelOf(") && answer.Contains("TextsPhone.MomWho(person, r.Who)")
              && answer.Contains("SocialComposerRules.CardFrom(lines.Count)"),
            "call filled, the wiring: the pack's last lines first, then the service's context, then the request is asked; the names are the labels the answer is checked by");
        Check(answer.Contains("r.Slots.Set(TextIntents.CallSaid, TextIntents.SaidOnCall(said, asked));") && answer.Contains("said = lines[i].Player ? lines[i].Words : said;")
              && answer.Contains("asked = lines[i].Player ? asked : lines[i].Words;"),
            "call filled, the wiring: the player's last line, and theirs it answers, are what the card says was just said");
        Check(came.Contains("+ Card(r) +") && calls.Contains("Card(TextRequest r) => r.Source == TextSource.Service ? TextsHub.ServiceCardOf(r) : r.Intent;"),
            "call filled, the log: the card named is the one that worded it");
        int up = add.IndexOf("if (!hub.ServiceUp)", StringComparison.Ordinal), budget = add.IndexOf("TextCallBudget.Tokens(hub.ServiceProvider, hub.ServiceContext)", StringComparison.Ordinal);
        int lines = add.IndexOf("TalkLogGame.Lines(", StringComparison.Ordinal);
        Check(up >= 0 && budget > up && lines > budget && add.Contains("r.ServiceHistory = null;"),
            "call filled, the wiring: without Your own AI up nothing is built; a fault in it leaves the card its last lines");
        int start = dialog.IndexOf("_callStart = (int)TimeHelper.NowInMinutes();", StringComparison.Ordinal);
        int shown = dialog.IndexOf("Show(", StringComparison.Ordinal);
        Check(start >= 0 && shown > start && MemberText(composer, "private void Typed(string text)").Contains("SocialLinks.AnswerTyped(_p, _lines, _callStart, "),
            "composer: the call's start is kept before its first page, and handed on with the typed words");
        string all = dialog + composer + ModSource(@"Social\PersonDialog.CallBack.cs"), chose = MemberText(dialog, "private void Chose(");
        int logged = chose.IndexOf("TalkLogGame.Said(words);", StringComparison.Ordinal), kept = chose.IndexOf("SocialComposerRules.Keep(_lines, true, words);", StringComparison.Ordinal);
        string reply = MemberText(dialog, "private DialogEntry Reply("), heard = MemberText(all, "private DialogEntry Heard(");
        Check(logged >= 0 && kept > logged && all.Split("TalkLogGame.Said(").Length == 3 && all.Split("SocialComposerRules.Keep(_lines, true, ").Length == 3
              && reply.IndexOf("Chose(", StringComparison.Ordinal) >= 0 && reply.IndexOf("Chose(", StringComparison.Ordinal) < reply.IndexOf("Line(", StringComparison.Ordinal)
              && heard.IndexOf("Chose(", StringComparison.Ordinal) >= 0 && heard.IndexOf("Chose(", StringComparison.Ordinal) < heard.IndexOf("Line(", StringComparison.Ordinal),
            "composer: a reply the player pressed is a line of the call, the same words the talk history keeps as theirs, once, before what is said to it");
        Check(SocialComposerRules.LinesKept == 20, "composer: the call keeps its last 20 lines");
    }
}
