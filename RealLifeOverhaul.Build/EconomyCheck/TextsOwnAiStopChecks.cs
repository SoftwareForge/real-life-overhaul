using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using RealLifeOverhaul.Texts;

// Your own AI stops after one line and leaves the examples' words alone (TextServiceLocal.StopField, the example turns of
// TextServicePrompt in every service's body, TextServiceNormal.FirstLine): the owner's LM Studio answers of 8 December 2026
// as fixtures. No real service is called.
internal static partial class Program
{
    // The owner's Player.log (LM Studio, a small local model): a usable first line, then the card written on.
    private const string LoggedCut = "Squinting at my feed, wondering if everyone else is already in their apartments by now \U0001F605\n"
                                     + "Thursday 13:01, cityneon28 comments on a post about tech \nfacts: topic: tech \nhistory:\n"
                                     + " @blockpixels11: Tried the new phone. Long review coming.\n @rae_dunn14: Good on you for trying it. Wait for the review.\n"
                                     + "So here goes my take on that buzz around this fresh gadget \n"
                                     + "The hype feels more like a test than reality, but I get why people are curious if they're";   // finish "length": refused Cut

    private const string LoggedHistory = "Squinting at my screen, tech has gotten so fast and yet it still feels like one of those things you have to try just because the buzz is loud.\n"
                                         + "history:\n  @blockpixels11: Tried the new phone. Long review coming.\n  @paul_xu70: Long reviews are a nuisance. I\u2019d rather see a quick verdict.\n"
                                         + "Message: A long tech review isn't worth waiting for, give me straight and simple instead.";   // refused Lines

    private const string LoggedName = "Partying at the right time and not too early, Mina \U0001F60A\nThis is fun news for Murray Hill. I hope it stays that way until midnight";   // refused Lines

    private static readonly string[] Logged = { LoggedCut, LoggedHistory, LoggedName };

    private static void OwnAiStop()
    {
        OwnAiStopBodies();
        OwnAiStopTurns();
        OwnAiFirstLine();
        OwnAiLoggedThroughHub();
        OwnAiLoggedComment();
        OwnAiFieldThroughHub();
        OwnAiEmptyAtStop();
        OwnAiCapitals();   // TextsOwnAiCapitalChecks.cs
    }

    // LM Studio and Ollama stop at the first line break, in the chat API's own form; a model thinking anyway, a refused switch and the web do not.
    private static void OwnAiStopBodies()
    {
        const string card = "who: Dana\nlang: en";
        TextProviderInfo lm = TextProviders.Of(TextProvider.LmStudio), ollama = TextProviders.Of(TextProvider.Ollama);
        JsonElement l = Body(TextServiceRules.Build(lm, lm.Base, "google/gemma-3-12b", "SYS", card, null, false, false));
        JsonElement q = Body(TextServiceRules.Build(ollama, ollama.Base, "qwen3:8b", "SYS", card, null, false, false));
        JsonElement thinks = Body(TextServiceRules.Build(lm, lm.Base, "m", "SYS", card, null, false, false, true));
        JsonElement refused = Body(TextServiceRules.Build(lm, lm.Base, "m", "SYS", card, null, true, false));
        Check(l.GetProperty("stop").GetArrayLength() == 1 && l.GetProperty("stop")[0].GetString() == "\n" && q.GetProperty("stop").GetArrayLength() == 1
              && q.GetProperty("stop")[0].GetString() == "\n" && !Has(thinks, "stop") && !Has(refused, "stop"),
            "your own AI on this PC: LM Studio and Ollama are asked to stop at the first line break (\"stop\":[\"\\n\"]); not once the model thinks anyway or the program refused the switch");
        bool cloud = true;
        for (int i = 1; i < TextProviders.Count; i++)
        {
            TextProviderInfo p = TextProviders.Of(i);
            if (p.Access == TextAccess.Local)
            {
                continue;
            }
            TextWebRequest r = TextServiceRules.Build(p, p.Base, p.Model ?? "m", "SYS", card, "k", false, false, false, TextServicePrompt.Examples(TextServicePrompt.Kind.Reply));
            cloud &= !r.Body.Contains("\"stop\"") && !r.Body.Contains("stop_sequences");
        }
        Check(cloud, "your own AI, the services on the web: no stop is sent, only the mending keeps the first line");
    }

    // Every service gets the examples as user and assistant turns before the card, in its API's form, and a system turn of rules only.
    private static void OwnAiStopTurns()
    {
        const string card = "who: Dana\nhistory:\n  @kai: Nice day.\nlang: en";
        string system = TextServicePrompt.Of("en");
        string[] examples = TextServicePrompt.Examples(TextServicePrompt.Kind.Reply);
        var odd = new List<string>();
        for (int i = 1; i < TextProviders.Count; i++)
        {
            TextProviderInfo p = TextProviders.Of(i);
            JsonElement b = Body(TextServiceRules.Build(p, p.Base, p.Model ?? "m", system, card, p.Access == TextAccess.Local ? null : "k", false, false, false, examples));
            JsonElement turns;
            string sys;
            int from = 0;
            switch (p.Api)
            {
                case TextApi.Messages:
                    turns = b.GetProperty("messages");
                    sys = b.GetProperty("system").GetString();
                    break;
                case TextApi.Responses:
                    turns = b.GetProperty("input");
                    sys = b.GetProperty("instructions").GetString();
                    break;
                default:
                    turns = b.GetProperty("messages");
                    sys = turns[0].GetProperty("role").GetString() == "system" ? turns[0].GetProperty("content").GetString() : null;
                    from = 1;
                    break;
            }
            bool ok = sys != null && sys.StartsWith(TextServicePrompt.Rules, StringComparison.Ordinal) && !sys.Contains("Card:") && !sys.Contains(examples[1])
                      && turns.GetArrayLength() == from + 5;
            for (int t = 0; ok && t < 5; t++)
            {
                JsonElement turn = turns[from + t];
                JsonElement content = turn.GetProperty("content");
                bool parts = p.Api == TextApi.Responses && t % 2 == 1;   // the Responses API: the assistant's words as an output_text part
                string said = parts ? (content.ValueKind == JsonValueKind.Array && content.GetArrayLength() == 1 && content[0].GetProperty("type").GetString() == "output_text"
                        ? content[0].GetProperty("text").GetString() : null)
                    : content.ValueKind == JsonValueKind.String ? content.GetString() : null;
                ok = turn.GetProperty("role").GetString() == (t % 2 == 0 ? "user" : "assistant") && said == (t < 4 ? examples[t] : card);
            }
            if (!ok)
            {
                odd.Add(p.Name);
            }
        }
        JsonElement none = Body(TextServiceRules.Build(TextProviders.Of(TextProvider.OpenAi), "https://x/v1", "m", "SYS", card, "k", false, false));
        Check(odd.Count == 0 && none.GetProperty("messages").GetArrayLength() == 2,
            "your own AI: every service is sent the two examples as user and assistant turns before the card, in its API's own form, and a system turn of rules only; "
            + "without examples the body is as before (" + (odd.Count == 0 ? (TextProviders.Count - 1) + " services" : string.Join(", ", odd)) + ")");
    }

    private static string FirstOf(string raw) => TextCheck.Tidy(raw.Substring(0, raw.IndexOf('\n')), "en");

    private static string TidyMended(string words, ref bool cut, int most = 200) => TextServiceNormal.Normal(TextCheck.Tidy(words, "en"), most, "en", ref cut);

    // Only the first line with words is kept: a card field instead refused, a "Message:" in front taken off, and a first line
    // followed by more counts as whole. The rule: the model ended that line itself and went on to the next, so only what came
    // after it can have run out of tokens; a line with nothing after it that stopped at its most tokens is still cut.
    private static void OwnAiFirstLine()
    {
        var odd = new List<string>();
        foreach (string raw in Logged)
        {
            bool cut = true;
            string got = TidyMended(raw, ref cut);
            if (got != FirstOf(raw) || cut || got.IndexOf('\n') >= 0 || got.Contains("history"))
            {
                odd.Add(got + (cut ? " (cut)" : string.Empty));
            }
        }
        Check(odd.Count == 0 && FirstOf(LoggedCut) == "Squinting at my feed, wondering if everyone else is already in their apartments by now"
              && FirstOf(LoggedName) == "Partying at the right time and not too early, Mina",
            "your own AI, mended: the owner's three logged answers keep their first line, the card written after it dropped, and are no longer cut, "
            + "though two end on an emoji, not a full stop (" + string.Join(" | ", odd) + ")");
        bool more = true, alone = true, blank = true, longer = true;
        string movedOn = TextServiceNormal.Normal("and then we went\nhistory: more", 200, "en", ref more);
        string stopped = TextServiceNormal.Normal("and then we went to the", 200, "en", ref alone);
        string spaces = TextServiceNormal.Normal("and then we went to the\n   \n", 200, "en", ref blank);
        string fits = TextServiceNormal.Normal("I loved the noodles. The broth was rich and the queue was long\nfacts: food", 30, "en", ref longer);
        Check(movedOn == "and then we went" && !more && stopped == "and then we went to the" && alone && spaces == "and then we went to the" && blank
              && fits == "I loved the noodles." && !longer,
            "your own AI, mended: a first line with more after it is whole, even without a full stop; with nothing after it a reply stopped at its most tokens stays cut; "
            + "a first line too long is still cut back to a whole sentence");
        bool f = false;
        Check(TextServiceNormal.Normal("history:\n  @a: hi", 200, "en", ref f) == string.Empty && TextServiceNormal.Normal("who: Nora (@nora), 31", 200, "en", ref f) == string.Empty
              && TextServiceNormal.Normal("facts: topic: tech\nNice one.", 200, "en", ref f) == string.Empty && TextServiceNormal.Normal("History: hi", 200, "en", ref f) == string.Empty
              && TextServiceNormal.Normal("Message: Fair enough.\nhistory:", 200, "en", ref f) == "Fair enough." && TextServiceNormal.Normal("Message:\nFine by me.", 200, "en", ref f) == "Fine by me."
              && TextServiceNormal.Normal("message\uff1a\u597d\u7684\u3002", 200, "zh-cn", ref f) == "\u597d\u7684\u3002" && TextServiceNormal.Normal("\n\nHello there.", 200, "en", ref f) == "Hello there."
              && TextServiceNormal.Normal("Note: the bakery is open.", 200, "en", ref f) == "Note: the bakery is open." && TextServiceNormal.Normal("Whoa: that was quick.", 200, "en", ref f) == "Whoa: that was quick."
              && TextServiceNormal.Normal("Message:", 200, "en", ref f) == string.Empty && TextServiceNormal.Normal("Hey Noor,\nSaw the shop is busy.", 200, "en", ref f) == string.Empty
              && TextServiceNormal.Normal("So here is the thing:\nIt works.", 200, "en", ref f) == string.Empty && TextServiceNormal.Normal("Fine; \nmore", 200, "en", ref f) == string.Empty
              && TextServiceNormal.Normal("\u597d\u7684\uff0c\n\u8fd8\u6709", 200, "zh-cn", ref f) == string.Empty && TextServiceNormal.Normal("Hey Noor,", 200, "en", ref f) == "Hey Noor,",
            "your own AI, mended: a first line that is a field of the card (\"history:\", \"who: ...\") is refused; a \"Message:\" in front is taken off, the message below one alone kept; "
            + "an empty line first skipped; any other word before a colon kept; a first line ending on a comma, a semicolon or a colon with more below is only a start, refused");
    }

    // The logged answers through the hub: their first line shown as your own AI's, never refused as cut or as more than one line.
    // A message's answer (160 characters, no words it must contain): the second's first line is 142, over a comment's 140.
    private static void OwnAiLoggedThroughHub()
    {
        var odd = new List<string>();
        for (int i = 0; i < Logged.Length; i++)
        {
            var lines = new List<string>();
            var serviceQ = new TextQueue();
            TextsHub hub = OwnAiHub(new TextQueue(), serviceQ, lines, () => true);
            string got = "(none)";
            TextRequest r = TextsAskOf("log:" + i, "friend.dm.answer", null, w => got = w);
            hub.Ask(r, 0);
            TextJob job = serviceQ.Take(0.1, true);
            if (job == null)
            {
                odd.Add("no job " + i);
                continue;
            }
            job.Cut = i == 0;   // the first stopped at its most tokens
            serviceQ.Done(job, Logged[i], 0.5, null);
            hub.Look(1.0);
            if (got != FirstOf(Logged[i]) || !r.ByService || lines.Count != 1 || !lines[0].Contains("(mended before the check)"))
            {
                odd.Add(got + " / " + (lines.Count > 0 ? lines[0] : "no line") + " / refused " + hub.Refused);
            }
        }
        Check(odd.Count == 0, "your own AI through the hub: the owner's three logged answers are shown as their first line, mended, not refused as Cut or Lines (" + string.Join(" | ", odd) + ")");
    }

    // The second logged answer as the comment it was: its first line, 142 characters with no sentence end before, is over a
    // comment's 140 and refused as too long (the checker's rule, unchanged), never as more than one line or cut.
    private static void OwnAiLoggedComment()
    {
        var serviceQ = new TextQueue();
        var lines = new List<string>();
        TextsHub hub = OwnAiHub(new TextQueue(), serviceQ, lines, () => true);
        string got = "(none)";
        TextRequest r = TextsAskOf("log:comment", "citizen.comment.words", null, w => got = w);
        r.Slots.Set("other", "@blockpixels11");
        bool asked = hub.Ask(r, 0);
        TextJob job = serviceQ.Take(0.1, true);
        if (job != null)
        {
            serviceQ.Done(job, LoggedHistory, 0.5, null);
        }
        hub.Look(1.0);
        TextIntent comment = TextIntents.Find("citizen.comment.words", null, TextIntents.DataV6);
        Check(asked && job != null && comment != null && comment.MaxLen == 140 && FirstOf(LoggedHistory).Length == 142 && hub.Verdicts(TextVerdict.Long) == 1
              && hub.Verdicts(TextVerdict.Lines) == 0 && hub.Verdicts(TextVerdict.Cut) == 0 && got != FirstOf(LoggedHistory),
            "your own AI through the hub: the second logged answer as a comment (140) is refused as too long, not as more than one line or cut");
    }

    // A first line that is the card's history: refused (Empty), so the pack words it; never shown.
    private static void OwnAiFieldThroughHub()
    {
        var packQ = new TextQueue();
        var serviceQ = new TextQueue();
        var lines = new List<string>();
        TextsHub hub = OwnAiHub(packQ, serviceQ, lines, () => true);
        string got = "(none)";
        TextRequest r = TextsAskOf("field:1", "friend.crash", null, w => got = w);
        hub.Ask(r, 0);
        TextJob job = serviceQ.Take(0.1, true);
        serviceQ.Done(job, "history:\n  @dana: Heard about the crash on 5th Ave.\nMessage: Are you all right?", 0.5, null);
        hub.Look(0.7);
        TextJob packJob = packQ.Take(0.8, true);
        if (packJob != null)
        {
            packQ.Done(packJob, "Saw what happened on 5th Ave. Are you hurt?", 0.5, null);
        }
        hub.Look(1.4);
        Check(job != null && packJob != null && got == "Saw what happened on 5th Ave. Are you hurt?" && !r.ByService && lines.Count == 1 && lines[0].Contains("(Empty)"),
            "your own AI through the hub: an answer whose first line is the card's history is refused and the pack words it; never shown as it came (" + (lines.Count > 0 ? lines[0] : "no line") + ")");
    }

    // A model that begins with a line break gives nothing at the stop: two such replies in a row and the stop is left out, said once.
    private static void OwnAiEmptyAtStop()
    {
        var logs = new List<string>();
        var bodies = new List<string>();
        var web = new PretendWeb
        {
            Answer = (r, ms) =>
            {
                if (r.Method == "GET")
                {
                    return Ans(200, "{\"data\":[{\"id\":\"gemma-3-4b\"}]}");
                }
                lock (bodies)
                {
                    bodies.Add(r.Body);
                    return r.Body.Contains("\"stop\"") ? Ans(200, "{\"choices\":[{\"message\":{\"content\":\"\"},\"finish_reason\":\"stop\"}]}")
                        : Ans(200, "{\"choices\":[{\"message\":{\"content\":\"\\nFine.\"},\"finish_reason\":\"stop\"}]}");
                }
            }
        };
        TextProviderInfo lm = TextProviders.Of(TextProvider.LmStudio);
        var q = new TextQueue();
        var run = new TextService(q, new TextServiceStart { Provider = lm, Base = lm.Base, Workers = 1 }, web, s => { lock (logs) { logs.Add(s); } });
        run.Start();
        Until(() => run.State == TextServerState.Ready, 2000);
        var jobs = new List<TextJob>();
        for (int i = 0; i < 3; i++)
        {
            TextJob j = OwnAiJob(q, "s" + i, TextPriority.Soon, 20);
            jobs.Add(j);
            run.Nudge();
            Until(() => j.State != TextJobState.Waiting && j.State != TextJobState.Running, 2000);
        }
        run.Dispose();
        bool three;
        lock (bodies)
        {
            three = bodies.Count == 3;
        }
        int said;
        lock (logs)
        {
            said = logs.FindAll(s => s.Contains("stops before its first word")).Count;
        }
        Check(three && bodies[0].Contains("\"stop\"") && bodies[1].Contains("\"stop\"") && !bodies[2].Contains("\"stop\"") && jobs[2].State == TextJobState.Written && jobs[2].Raw == "Fine."
              && said == 1 && !run.Resting,
            "your own AI on this PC: a model that gives nothing at the line stop twice in a row is asked without the stop from then on, and the log says so once");
    }
}
