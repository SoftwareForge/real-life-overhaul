using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using RealLifeOverhaul.Texts;

// Your own AI on this PC gets through and writes better (TextServiceLocal, TextServiceNormal, TextServicePrompt, the hub's
// account in TextsHub.Served and TextShown.Hour): LM Studio and Ollama asked not to think, a short reply and a longer wait
// for a line asked ahead; the answer mended before the check without ever making a figure; the service's own system turn
// with the card explained and examples of the kind asked; the hour's line always in the log and a line a request with
// "Developer diagnostics" only; the pack's card and prompt as before. No real service is called.
internal static partial class Program
{
    private static void TextsOwnAi()
    {
        OwnAiRequests();
        OwnAiRunner();
        OwnAiNormal();
        OwnAiNoFigures();
        OwnAiPrompt();
        OwnAiPromptStage3();   // (the new rules, the examples and the longest card's size: TextsOwnAiPromptChecks.cs)
        OwnAiHub();
        OwnAiHourly();
        OwnAiPackUnchanged();
        OwnAiExtras();   // (the persona and facts only the service's card carries: TextsOwnAiExtrasChecks.cs)
        OwnAiSources();
        OwnAiStop();   // (one line and the examples as turns: TextsOwnAiStopChecks.cs)
    }

    private static void OwnAiRequests()
    {
        const string card = "who: Dana\nlang: en";
        TextProviderInfo lm = TextProviders.Of(TextProvider.LmStudio), ollama = TextProviders.Of(TextProvider.Ollama);
        JsonElement l = Body(TextServiceRules.Build(lm, lm.Base, "google/gemma-3-12b", "SYS", card, null, false, false));
        JsonElement q = Body(TextServiceRules.Build(ollama, ollama.Base, "qwen3:8b", "SYS", card, null, false, false));
        Check(lm.ThinkOff && ollama.ThinkOff && l.GetProperty("max_tokens").GetInt32() == 120 && TextServiceLocal.Tokens == 120 && l.GetProperty("reasoning_effort").GetString() == "none"
              && !l.GetProperty("chat_template_kwargs").GetProperty("enable_thinking").GetBoolean() && l.GetProperty("messages")[0].GetProperty("content").GetString() == "SYS"
              && q.GetProperty("max_tokens").GetInt32() == 120 && q.GetProperty("reasoning_effort").GetString() == "none"
              && q.GetProperty("messages")[0].GetProperty("content").GetString() == "SYS /no_think" && Math.Abs(l.GetProperty("temperature").GetDouble() - TextServiceRules.Temperature) < 1e-9
              && !l.GetProperty("stream").GetBoolean(),
            "your own AI on this PC: LM Studio and Ollama are asked not to think (reasoning_effort none, the chat template's enable_thinking false, Qwen3's /no_think in the system turn of a qwen3 model) and for 120 tokens at most");
        JsonElement left = Body(TextServiceRules.Build(lm, lm.Base, "qwen3:8b", "SYS", card, null, true, false));
        Check(!Has(left, "reasoning_effort") && !Has(left, "chat_template_kwargs") && left.GetProperty("max_tokens").GetInt32() == TextServiceRules.ReplyTokens
              && left.GetProperty("messages")[0].GetProperty("content").GetString() == "SYS",
            "your own AI on this PC: once the program refused the switch it is left out whole, and the reply may take " + TextServiceRules.ReplyTokens + " tokens again (thinking included)");
        bool cloud = true;
        for (int i = 1; i < TextProviders.Count; i++)
        {
            TextProviderInfo p = TextProviders.Of(i);
            if (p.Access == TextAccess.Local)
            {
                continue;
            }
            TextWebRequest r = TextServiceRules.Build(p, p.Base, p.Model ?? "m", "SYS", card, "k", false, false);
            cloud &= !p.ThinkOff && !r.Body.Contains("chat_template_kwargs") && !r.Body.Contains("\"none\"") && !r.Body.Contains("/no_think") && !r.Body.Contains("\":120");
        }
        Check(cloud, "your own AI, the services on the web: none is sent the switch, their requests as before");
        Check(TextServiceLocal.Reasoning("chat_template_kwargs") && TextServiceLocal.Reasoning("enable_thinking") && TextServiceLocal.Reasoning("reasoning_effort") && !TextServiceLocal.Reasoning("temperature")
              && !TextServiceLocal.Reasoning(null)
              && TextServiceRules.Read(TextApi.Chat, Ans(400, "{\"error\":{\"message\":\"Unrecognized argument: chat_template_kwargs\"}}")).Param == "reasoning",
            "your own AI on this PC: a refusal that names the chat template's or the thinking switch is read as the reasoning field, which the runner then leaves out");
        TextServiceResult cut = TextServiceRules.Read(TextApi.Chat, Ans(200, "{\"choices\":[{\"message\":{\"content\":\"I loved it. And then we\"},\"finish_reason\":\"length\"}]}"));
        TextServiceResult whole = TextServiceRules.Read(TextApi.Chat, Ans(200, "{\"choices\":[{\"message\":{\"content\":\"I loved it.\"},\"finish_reason\":\"stop\"}]}"));
        TextServiceResult thought = TextServiceRules.Read(TextApi.Chat, Ans(200, "{\"choices\":[{\"message\":{\"content\":\"<think>the switch was ignored</think>\\n Great!\"}}]}"));
        Check(cut.Fault == TextFault.None && cut.Cut && cut.Words == "I loved it. And then we" && whole.Fault == TextFault.None && !whole.Cut && thought.Words == "Great!" && Mended(thought.Words) == "Great.",
            "your own AI: a reply that stopped at its most tokens is marked cut (cut back to a whole sentence or refused, never shown half); a model that thinks despite the switch has its thinking taken off as before");
        Check(TextServiceLocal.Limit(100, 0, true, TextPriority.Background) == 20 && TextServiceLocal.Limit(100, 0, true, TextPriority.Soon) == TextServiceRules.TimeOut
              && TextServiceLocal.Limit(100, 0, true, TextPriority.Now) == TextServiceRules.TimeOut && TextServiceLocal.Limit(100, 0, false, TextPriority.Background) == TextServiceRules.TimeOut
              && TextServiceLocal.Limit(100, 95, true, TextPriority.Background) == 5,
            "your own AI on this PC: a line asked ahead may take 20 s, a line wanted soon still " + TextServiceRules.TimeOut + " s, a service on the web " + TextServiceRules.TimeOut + " s; never past the deadline");
    }

    // The runner against a pretend LM Studio: the time asked of the web by the line's kind, the switch, the cut mark, a refused switch left out.
    private static void OwnAiRunner()
    {
        var logs = new List<string>();
        Action<string> log = s => { lock (logs) { logs.Add(s); } };
        var bodies = new List<string>();
        var limits = new List<int>();
        int refuse = 1;
        var web = new PretendWeb
        {
            Answer = (r, ms) =>
            {
                if (r.Method == "GET")
                {
                    return Ans(200, "{\"data\":[{\"id\":\"qwen3-4b\"}]}");
                }
                lock (bodies)
                {
                    bodies.Add(r.Body);
                    limits.Add(ms);
                }
                if (r.Body.Contains("chat_template_kwargs") && Interlocked.CompareExchange(ref refuse, 0, 1) == 1)
                {
                    return Ans(200, "{\"choices\":[{\"message\":{\"content\":\"Lovely. And the\"},\"finish_reason\":\"length\"}]}");
                }
                return r.Body.Contains("chat_template_kwargs")
                    ? Ans(400, "{\"error\":{\"message\":\"unknown field\",\"param\":\"chat_template_kwargs\"}}")
                    : Ans(200, "{\"choices\":[{\"message\":{\"content\":\"Hello.\"},\"finish_reason\":\"stop\"}]}");
            }
        };
        TextProviderInfo lm = TextProviders.Of(TextProvider.LmStudio);
        var q = new TextQueue();
        var run = new TextService(q, new TextServiceStart { Provider = lm, Base = lm.Base, Workers = 1 }, web, log);
        run.Start();
        Until(() => run.State == TextServerState.Ready, 2000);
        var ahead = new TextJob { Key = "ahead", Card = "who: Dana\nlang: en", System = "SYS", Priority = TextPriority.Background, Deadline = TextClock.Now + 60 };
        q.Add(ahead, TextClock.Now);
        run.Nudge();
        Until(() => ahead.State == TextJobState.Written, 3000);
        var soon = new TextJob { Key = "soon", Card = "who: Dana\nlang: en", System = "SYS", Priority = TextPriority.Soon, Deadline = TextClock.Now + 60 };
        q.Add(soon, TextClock.Now);
        run.Nudge();
        Until(() => soon.State != TextJobState.Waiting && soon.State != TextJobState.Running, 3000);
        var after = new TextJob { Key = "after", Card = "who: Dana\nlang: en", System = "SYS", Priority = TextPriority.Soon, Deadline = TextClock.Now + 60 };
        q.Add(after, TextClock.Now);
        run.Nudge();
        Until(() => after.State == TextJobState.Written, 3000);
        run.Dispose();
        bool three;
        lock (bodies)
        {
            three = bodies.Count == 3;
        }
        Check(three && limits[0] > 6000 && limits[0] <= 20000 && limits[1] <= 6000 && ahead.State == TextJobState.Written && ahead.Cut && ahead.Raw == "Lovely. And the"
              && bodies[0].Contains("\"enable_thinking\":false") && bodies[0].Contains("SYS /no_think") && bodies[0].Contains("\"max_tokens\":120"),
            "your own AI on this PC, the runner: a line asked ahead is given up to 20 s (" + (limits.Count > 0 ? limits[0] : 0) + " ms asked), a line wanted soon "
            + TextServiceRules.TimeOut + " s; asked not to think, in 120 tokens; a reply stopped at its most tokens comes back marked cut");
        Check(three && soon.State == TextJobState.Missed && after.State == TextJobState.Written && after.Raw == "Hello." && !bodies[2].Contains("chat_template_kwargs")
              && !bodies[2].Contains("reasoning_effort") && bodies[2].Contains("\"max_tokens\":" + TextServiceRules.ReplyTokens) && !run.Resting && logs.Exists(s => s.Contains("thinking switch")),
            "your own AI on this PC, the runner: a program that refuses the switch has it left out from the next request on, without a rest, and the log says so");
    }

    private static string Mended(string words, int most = 200, string lang = "en")
    {
        bool cut = false;
        return TextServiceNormal.Normal(words, most, lang, ref cut);
    }

    private static void OwnAiNormal()
    {
        const string clean = "Heard about 5th Ave. You alright?";
        Check(Mended("Great!") == "Great." && Mended("a — b") == "a, b" && Mended("a–b") == "a, b" && Mended("Wow!!! That is great!") == "Wow. That is great."
              && Mended("Really?!") == "Really?" && Mended("Really!?") == "Really?" && Mended("Super !", 200, "fr") == "Super." && Mended("¡Qué bien!", 200, "es") == "Qué bien."
              && Mended("太好了！", 200, "zh-cn") == "太好了。" && Mended("好——走吧", 200, "zh-cn") == "好，走吧" && Mended("well -- maybe") == "well, maybe"
              && Mended("Nice - see you") == "Nice, see you" && Mended("— hi there") == "hi there" && Mended("see you —") == "see you" && Mended("Done. — Next") == "Done. Next"
              && Mended("a well‐known spot") == "a well-known spot" && Mended("a well-known spot") == "a well-known spot" && Mended("\"Lovely day.\"") == "Lovely day."
              && Mended("She said \"hi\" to me.") == "She said \"hi\" to me." && Mended("Wow!That") == "Wow. That" && Mended("Fine, — really") == "Fine, really"
              && ReferenceEquals(Mended(clean), clean),
            "your own AI, mended: \"!\" a full stop (\"!?\" a question), a dash a comma, the Spanish ¡ and quotes around the whole line dropped, a Unicode hyphen the plain one; clean words untouched");
        const string longer = "I tried the new noodle place. The broth was rich and the queue was long but friendly enough to bear";
        bool cut = false;
        string kept = TextServiceNormal.Normal(longer, 40, "en", ref cut);
        bool cutFlag = true;
        string whole = TextServiceNormal.Normal("I loved it. And then we", 200, "en", ref cutFlag);
        bool noEnd = true;
        string none = TextServiceNormal.Normal("and then we went to the", 200, "en", ref noEnd);
        bool fits = false;
        string short1 = TextServiceNormal.Normal("No sentence end here but far too long for the card", 20, "en", ref fits);
        Check(kept == "I tried the new noodle place." && !cut && whole == "I loved it." && !cutFlag && none == "and then we went to the" && noEnd
              && short1 == "No sentence end here but far too long for the card"
              && Mended("Costs 3.50 now. Then more words past the line", 20) == "Costs 3.50 now."
              && Mended("太好了。我们走吧。还有很多很多话要说呢真的", 18, "zh-cn") == "太好了。我们走吧。",
            "your own AI, mended: a line too long, or stopped at its most tokens, is cut back to its last whole sentence that fits; with none it is left for the checker to refuse");
    }

    // Mending only takes marks away or swaps them: every figure in the mended words is a whole figure of the words given.
    private static void OwnAiNoFigures()
    {
        var odd = new List<string>();
        foreach (string w in new[] { "3!5", "3 — .5", "10—20", "1--2", "1 -2", "3¡5", "$4!0", "Room 3!5 stars", "3!?5", "-5 and 2-3", "1.—5", "7 !.5", "2,—3" })
        {
            string m = Mended(w);
            if (!FiguresFrom(m, w))
            {
                odd.Add(w + " -> " + m);
            }
        }
        var rng = new Random(20261208);
        const string alphabet = "\n0123456789!!——--..,, :$¡?！。a‐";
        for (int n = 0; n < 4000; n++)
        {
            var c = new char[rng.Next(1, 16)];
            for (int i = 0; i < c.Length; i++)
            {
                c[i] = alphabet[rng.Next(alphabet.Length)];
            }
            string w = new string(c);
            bool cut = rng.Next(2) == 0;
            string m = TextServiceNormal.Normal(w, rng.Next(2, 20), rng.Next(3) == 0 ? "zh-cn" : "en", ref cut);
            if (!FiguresFrom(m, w) && odd.Count < 5)
            {
                odd.Add(w + " -> " + m);
            }
        }
        Check(odd.Count == 0, "your own AI, mended: never a figure the words did not have, as the checker reads figures (" + (odd.Count == 0 ? "4000 random lines and the hard ones" : string.Join(" | ", odd)) + ")");
    }

    // TextCheck's rule for figures, here as a check: every run of digits (with the marks inside it) is a whole one of the source.
    private static bool FiguresFrom(string words, string source)
    {
        int i = 0;
        while (i < words.Length)
        {
            if (!char.IsDigit(words[i]))
            {
                i++;
                continue;
            }
            int start = i > 0 && words[i - 1] == '$' ? i - 1 : i;
            while (i < words.Length && (char.IsDigit(words[i]) || ((words[i] == ',' || words[i] == '.' || words[i] == ':') && i + 1 < words.Length && char.IsDigit(words[i + 1]))))
            {
                i++;
            }
            string token = words.Substring(start, i - start);
            bool found = false;
            for (int at = source.IndexOf(token, StringComparison.Ordinal); at >= 0 && !found; at = source.IndexOf(token, at + 1, StringComparison.Ordinal))
            {
                int end = at + token.Length;
                bool before = at > 0 && token[0] != '$' && (char.IsDigit(source[at - 1]) || (Joined(source[at - 1]) && at > 1 && char.IsDigit(source[at - 2])));
                bool after = end < source.Length && (char.IsDigit(source[end]) || (Joined(source[end]) && end + 1 < source.Length && char.IsDigit(source[end + 1])));
                found = !before && !after;
            }
            if (!found)
            {
                return false;
            }
        }
        return true;
    }

    private static bool Joined(char c) => c == ',' || c == '.' || c == ':';
}
