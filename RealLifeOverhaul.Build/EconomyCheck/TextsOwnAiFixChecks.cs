using System;
using System.Collections.Generic;
using System.Threading;
using RealLifeOverhaul.Meta;
using RealLifeOverhaul.Texts;

// The final fixes to Your own AI on this PC: one line asked ahead at a time and the expected time learnt from lines wanted soon,
// the full tokens again for a model that thinks despite the switch, a refusal naming no field, short words and an ellipsis
// that end no sentence, a minus kept, the figures judged by the checker itself, and the Guide's line for this PC.
internal static partial class Program
{
    private static void TextsOwnAiFixes()
    {
        OwnAiOneAhead();
        OwnAiThinksAnyway();
        OwnAiUnnamedRefusal();
        OwnAiShortWords();
        OwnAiCheckerFigures();
        OwnAiGuideLine();
    }

    private static TextJob OwnAiJob(TextQueue q, string key, TextPriority p, double seconds)
    {
        var job = new TextJob { Key = key, Card = "who: Dana\nlang: en\n" + key, System = "SYS", Priority = p, Deadline = TextClock.Now + seconds };
        q.Add(job, TextClock.Now);
        return job;
    }

    // Two lines asked ahead and a slow program: the second waits, a worker stays free, and a line wanted soon is written in its time.
    private static void OwnAiOneAhead()
    {
        int backNow = 0, backMost = 0;
        var web = new PretendWeb
        {
            Answer = (r, ms) =>
            {
                if (r.Method == "GET")
                {
                    return Ans(200, "{\"data\":[{\"id\":\"gemma-3-12b\"}]}");
                }
                if (r.Body.Contains("ahead"))
                {
                    int now = Interlocked.Increment(ref backNow);
                    lock (web0)
                    {
                        backMost = Math.Max(backMost, now);
                    }
                    Thread.Sleep(1200);
                    Interlocked.Decrement(ref backNow);
                }
                return Ans(200, "{\"choices\":[{\"message\":{\"content\":\"Hello.\"},\"finish_reason\":\"stop\"}]}");
            }
        };
        TextProviderInfo lm = TextProviders.Of(TextProvider.LmStudio);
        var q = new TextQueue();
        q.Expected(0.2);
        var run = new TextService(q, new TextServiceStart { Provider = lm, Base = lm.Base }, web, s => { });
        run.Start();
        Until(() => run.State == TextServerState.Ready, 2000);
        TextJob a1 = OwnAiJob(q, "ahead1", TextPriority.Background, 60), a2 = OwnAiJob(q, "ahead2", TextPriority.Background, 60);
        run.Nudge();
        Until(() => a1.State == TextJobState.Running || a2.State == TextJobState.Running, 1000);
        Thread.Sleep(100);
        double expect = q.Expect;
        TextJob soon = OwnAiJob(q, "soon", TextPriority.Soon, 1.0);
        run.Nudge();
        bool soonWritten = Until(() => soon.State == TextJobState.Written, 900);
        bool aheadWaits = a1.State == TextJobState.Waiting || a2.State == TextJobState.Waiting;
        Until(() => a1.State == TextJobState.Written && a2.State == TextJobState.Written, 4000);
        double afterAhead = q.Expect;
        run.Dispose();
        Check(q.ExpectForeground && soonWritten && aheadWaits && backMost == 1 && a1.State == TextJobState.Written && a2.State == TextJobState.Written,
            "your own AI on this PC: one line asked ahead at a time (" + backMost + " at most), so the other worker writes a line wanted soon in its time while the second waits");
        Check(Math.Abs(afterAhead - expect) < 0.3 && afterAhead < 1.0,
            "your own AI on this PC: lines asked ahead that take long never raise the expected reply time that lines wanted soon are judged by (" + expect.ToString("0.00") + " s, then " + afterAhead.ToString("0.00") + " s)");
        var cloud = new TextQueue();
        new TextService(cloud, new TextServiceStart { Provider = TextProviders.Of(TextProvider.Groq), Base = "https://api.groq.com/openai/v1", Key = ServiceKey }, web, s => { }).Dispose();
        Check(!cloud.ExpectForeground && !new TextQueue().ExpectForeground, "your own AI on the web and the pack: the expected time learnt from every reply as before");
    }

    private static readonly object web0 = new object();

    // A model that thinks despite the switch: two replies used up by thinking, then the full tokens (the switch kept), said once.
    private static void OwnAiThinksAnyway()
    {
        var logs = new List<string>();
        var bodies = new List<string>();
        var web = new PretendWeb
        {
            Answer = (r, ms) =>
            {
                if (r.Method == "GET")
                {
                    return Ans(200, "{\"data\":[{\"id\":\"deepseek-r1-0528-qwen3-8b\"}]}");
                }
                lock (bodies)
                {
                    bodies.Add(r.Body);
                    return bodies.Count == 1 ? Ans(200, "{\"choices\":[{\"message\":{\"content\":\"<think>Let me think about the card\"},\"finish_reason\":\"length\"}]}")
                        : bodies.Count == 2 ? Ans(200, "{\"choices\":[{\"message\":{\"content\":\"\",\"reasoning_content\":\"hmm\"},\"finish_reason\":\"length\"}]}")
                        : Ans(200, "{\"choices\":[{\"message\":{\"content\":\"<think>ok</think>Fine.\"},\"finish_reason\":\"stop\"}]}");
                }
            }
        };
        TextServiceResult open = TextServiceRules.Read(TextApi.Chat, Ans(200, "{\"choices\":[{\"message\":{\"content\":\"<think>still going\"}}]}"));
        TextServiceResult spent = TextServiceRules.Read(TextApi.Chat, Ans(200, "{\"choices\":[{\"message\":{\"content\":\"\"},\"finish_reason\":\"length\"}]}"));
        TextServiceResult empty = TextServiceRules.Read(TextApi.Chat, Ans(200, "{\"choices\":[{\"message\":{\"content\":\"\"},\"finish_reason\":\"stop\"}]}"));
        Check(open.ThoughtOut && spent.ThoughtOut && !empty.ThoughtOut && open.Fault == TextFault.NoWords,
            "your own AI: a reply whose <think> never closed, or whose tokens ran out before a word, is marked as used up by thinking; an empty reply is not");
        TextProviderInfo lm = TextProviders.Of(TextProvider.LmStudio);
        var q = new TextQueue();
        var run = new TextService(q, new TextServiceStart { Provider = lm, Base = lm.Base, Workers = 1 }, web, s => { lock (logs) { logs.Add(s); } });
        run.Start();
        Until(() => run.State == TextServerState.Ready, 2000);
        var jobs = new List<TextJob>();
        for (int i = 0; i < 4; i++)
        {
            TextJob j = OwnAiJob(q, "t" + i, TextPriority.Soon, 20);
            jobs.Add(j);
            run.Nudge();
            Until(() => j.State != TextJobState.Waiting && j.State != TextJobState.Running, 2000);
        }
        run.Dispose();
        bool four;
        lock (bodies)
        {
            four = bodies.Count == 4;
        }
        int said = logs.FindAll(s => s.Contains("thinks despite the switch")).Count;
        Check(four && bodies[0].Contains("\"max_tokens\":120") && bodies[1].Contains("\"max_tokens\":120") && bodies[2].Contains("\"max_tokens\":" + TextServiceRules.ReplyTokens)
              && bodies[3].Contains("\"max_tokens\":" + TextServiceRules.ReplyTokens) && bodies[2].Contains("\"enable_thinking\":false") && said == 1
              && jobs[2].Raw == "Fine." && jobs[0].State == TextJobState.Missed && !run.Resting,
            "your own AI on this PC: a model that thinks despite the switch (two replies used up in a row) gets " + TextServiceRules.ReplyTokens + " tokens from then on, the switch still sent; the log says so once");
    }

    // A 400 naming no field while the switch is sent: the switch is left out once, then refusals go the old way.
    private static void OwnAiUnnamedRefusal()
    {
        var logs = new List<string>();
        var bodies = new List<string>();
        var web = new PretendWeb
        {
            Answer = (r, ms) =>
            {
                if (r.Method == "GET")
                {
                    return Ans(200, "{\"data\":[{\"id\":\"gemma-3-12b\"}]}");
                }
                lock (bodies)
                {
                    bodies.Add(r.Body);
                }
                return r.Body.Contains("chat_template_kwargs") ? Ans(400, "{\"error\":{\"message\":\"Invalid request\"}}")
                    : Ans(200, "{\"choices\":[{\"message\":{\"content\":\"Hello.\"},\"finish_reason\":\"stop\"}]}");
            }
        };
        TextProviderInfo lm = TextProviders.Of(TextProvider.LmStudio);
        var q = new TextQueue();
        var run = new TextService(q, new TextServiceStart { Provider = lm, Base = lm.Base, Workers = 1 }, web, s => { lock (logs) { logs.Add(s); } });
        run.Start();
        Until(() => run.State == TextServerState.Ready, 2000);
        TextJob first = OwnAiJob(q, "u1", TextPriority.Soon, 20);
        run.Nudge();
        Until(() => first.State == TextJobState.Missed, 2000);
        TextJob second = OwnAiJob(q, "u2", TextPriority.Soon, 20);
        run.Nudge();
        Until(() => second.State == TextJobState.Written, 2000);
        run.Dispose();
        Check(first.State == TextJobState.Missed && second.State == TextJobState.Written && second.Raw == "Hello." && bodies.Count == 2 && !bodies[1].Contains("chat_template_kwargs")
              && !run.Resting && logs.Exists(s => s.Contains("thinking switch")),
            "your own AI on this PC: a refusal that names no field while the thinking switch is sent leaves the switch out once, logged, so the service does not stay dead");
    }

    private static void OwnAiShortWords()
    {
        Check(Mended("I met Mr. Smith on Baker St. near the old corner shop today", 30) == "I met Mr. Smith on Baker St. near the old corner shop today"
              && Mended("Saw Dr. Okafor. She looked well and said hello to everyone there", 30) == "Saw Dr. Okafor."
              && Mended("Well... we will see about that one day soon enough", 20) == "Well... we will see about that one day soon enough"
              && Mended("Fine… really not sure about any of it at all", 20) == "Fine… really not sure about any of it at all"
              && Mended("Rain again. Sigh…") == "Rain again. Sigh…" && Mended("It was -5 outside this morning") == "It was -5 outside this morning"
              && Mended("Cold, -5 — brr") == "Cold, -5, brr" && Mended("a — -3 night") == "a, -3 night",
            "your own AI, mended: \"Mr.\", \"Dr.\", \"St.\" and an ellipsis end no sentence to cut at (an ellipsis only at the very end); a minus before a figure is kept for the checker");
    }

    // The figure guarantee held by the checker itself: mended words never fail TextCheck's figure rule against the words given.
    private static void OwnAiCheckerFigures()
    {
        TextIntent intent = TextIntents.Find("friend.crash", null, TextIntents.DataV6);
        var sheet = new TextSheet();
        var rng = new Random(20261209);
        const string alphabet = "0123456789!!——--..,, :$¡?！。a‐…";
        var odd = new List<string>();
        int judged = 0;
        for (int n = 0; n < 4000; n++)
        {
            var c = new char[rng.Next(1, 16)];
            for (int i = 0; i < c.Length; i++)
            {
                c[i] = alphabet[rng.Next(alphabet.Length)];
            }
            string w = new string(c);
            string lang = rng.Next(3) == 0 ? "zh-cn" : "en";
            bool cut = rng.Next(2) == 0;
            string m = TextServiceNormal.Normal(w, rng.Next(2, 20), lang, ref cut);
            if (string.IsNullOrEmpty(m))
            {
                continue;
            }
            judged++;
            TextVerdict v = TextCheck.JudgeSix(m, intent, sheet, w, null, lang, false, null, true);
            if (v == TextVerdict.Number && odd.Count < 5)
            {
                odd.Add(w + " -> " + m);
            }
        }
        Check(intent != null && odd.Count == 0 && judged > 3000,
            "your own AI, mended: TextCheck's own figure rule never refuses the mended words against the words given (" + (odd.Count == 0 ? judged + " random lines judged" : string.Join(" | ", odd)) + ")");
    }

    private static void OwnAiGuideLine()
    {
        const string page = "# How it keeps up\n- A reply may take at most {textsai_timeout} s.\n- Every reply is checked.";
        string en = LocaleText("en", "reallife_guide_textsai_local"), pt = LocaleText("pt", "reallife_guide_textsai_local"), zh = LocaleText("zh-cn", "reallife_guide_textsai_local");
        string guide = TextsSource("Texts/TextsGuide.cs");
        Check(GuideLines.Insert(page, "textsai_timeout", "- LINE") == "# How it keeps up\n- A reply may take at most {textsai_timeout} s.\n- LINE\n- Every reply is checked."
              && GuideLines.Insert("- a {x}", "x", "- LINE") == "- a {x}\n- LINE" && GuideLines.Insert("- a", "x", "- LINE") == "- a\n- LINE" && GuideLines.Insert(page, "x", null) == page
              && en != null && en.StartsWith("- ", StringComparison.Ordinal) && en.Contains("{textsai_local_ahead}") && en.Contains("Ollama, LM Studio")
              && pt != null && pt.Contains("{textsai_local_ahead}") && zh != null && zh.Contains("{textsai_local_ahead}")
              && guide.Contains(".HelpLine(\"textsai_timeout\", \"reallife_guide_textsai_local\")") && guide.Contains(".Fact(\"textsai_local_ahead\", () => TextServiceLocal.BackgroundTimeOut"),
            "your own AI, the Guide: after the line with the reply's time, a line of its own says a message asked ahead on this PC may take " + TextServiceLocal.BackgroundTimeOut + " s, in English, Portuguese and Chinese");
    }
}
