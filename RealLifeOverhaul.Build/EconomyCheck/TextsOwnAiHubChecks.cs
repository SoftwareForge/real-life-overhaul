using System;
using System.Collections.Generic;
using RealLifeOverhaul.Texts;

// Your own AI's prompt, the hub's mending and account of it, the hour's line and the pack's prompt as before (TextsOwnAiChecks.cs).
internal static partial class Program
{
    private static void OwnAiPrompt()
    {
        var odd = new List<string>();
        foreach (string lang in TextLanguages.All)
        {
            string turn = TextServicePrompt.Of(lang);
            string native = TextCard.ServiceSystem(TextIntents.DataV6, lang).Substring(TextCard.SystemSix.Length);
            bool english = lang == TextLanguages.English;
            if (!turn.StartsWith(TextServicePrompt.Rules, StringComparison.Ordinal) || turn.Contains("Card:") || turn.Contains("Message:") || turn.IndexOf('!') >= 0 || turn.IndexOf('！') >= 0
                || turn.IndexOf('—') >= 0 || turn.IndexOf('–') >= 0 || turn.Contains(" - ") || turn.Contains("--") || english != (native.Length == 0)
                || (!english && (!turn.Contains(native) || !turn.Contains("The examples are in English"))) || (english && turn.Contains("The examples are in English")))
            {
                odd.Add(lang);
            }
        }
        Check(odd.Count == 0, "your own AI, the prompt: the system turn is the card's lines explained and the rules only, no example card in it; in each of the six other languages the sentence that names it "
                              + "and that the examples only show the form; never a \"!\" or a dash (" + (odd.Count == 0 ? "7 languages" : string.Join(", ", odd)) + ")");
        string rules = TextServicePrompt.Rules;
        Check(rules.Contains("reply to its last line and pick up one concrete detail from it") && rules.Contains("its last line is the message you answer")
              && rules.Contains("a feeling, an opinion, something they noticed") && rules.Contains("Never invent figures, prices, times, dates, appointments, promises, people's names, businesses, places or events")
              && rules.Contains("Write in the language the lang line names; English in plain British English") && rules.Contains("No dashes and no exclamation marks")
              && rules.Contains("never say you are an AI") && rules.Contains("history:") && rules.Contains("facts:") && rules.Contains("must:")
              && rules.Contains(TextServicePrompt.CopyRule) && TextServicePrompt.CopyRule.Contains("never reuse their phrases") && TextServicePrompt.CopyRule.Contains("never start with the same word"),
            "your own AI, the prompt: answer the history's last line and pick up one concrete detail; harmless everyday detail welcome; no new figures, times, names, places or events, not even in words; "
            + "the language rule as before; never the examples' phrases or their first word");
        var bad = new List<string>();
        var firsts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (TextServicePrompt.Kind kind in new[] { TextServicePrompt.Kind.Post, TextServicePrompt.Kind.Reply, TextServicePrompt.Kind.Message })
        {
            string[] examples = TextServicePrompt.Examples(kind);
            if (examples.Length != 4)
            {
                bad.Add("two examples of " + kind);
                continue;
            }
            for (int i = 0; i < examples.Length; i += 2)
            {
                string card = examples[i], m = examples[i + 1];
                bool digits = false;
                foreach (char c in m)
                {
                    digits |= char.IsDigit(c);
                }
                string first = m.Split(' ')[0].TrimEnd(',', '.');
                if (!card.StartsWith("who: ", StringComparison.Ordinal) || !card.EndsWith("\nlang: en", StringComparison.Ordinal) || card.Contains("Card:") || card.Contains("Message:")
                    || digits || !ReferenceEquals(Mended(m), m) || m.Length > 140 || m.IndexOf('\n') >= 0 || m.StartsWith("Squint", StringComparison.OrdinalIgnoreCase) || !firsts.Add(first))
                {
                    bad.Add(m);
                }
            }
        }
        Check(bad.Count == 0 && firsts.Count == 6, "your own AI, the prompt: two short examples a kind, each a card and its message; no message has a figure or anything mending would change, "
                                                  + "none begins with \"Squint\" and no two begin with the same word (" + string.Join(" | ", bad) + ")");
        TextIntent post = TextIntents.Find("citizen.post.food", null, TextIntents.DataV6), thread = TextIntents.Find("citizen.thread.weather", null, TextIntents.DataV6);
        TextIntent text = TextIntents.Find("friend.crash", null, TextIntents.DataV6), old = TextIntents.Find("friend.crash", null, TextIntents.DataV5);
        Check(post != null && thread != null && text != null && ReferenceEquals(TextServicePrompt.ExamplesFor(post), TextServicePrompt.Examples(TextServicePrompt.Kind.Post))
              && ReferenceEquals(TextServicePrompt.ExamplesFor(thread), TextServicePrompt.Examples(TextServicePrompt.Kind.Reply))
              && ReferenceEquals(TextServicePrompt.ExamplesFor(text), TextServicePrompt.Examples(TextServicePrompt.Kind.Message)) && TextServicePrompt.ExamplesFor(old) == null
              && TextServicePrompt.For(post, "en") == TextServicePrompt.Of("en") + "\n\n" + TextServicePrompt.PostRule && ReferenceEquals(TextServicePrompt.For(post, "de"), TextServicePrompt.For(post, "de"))
              && TextServicePrompt.For(thread, "en") == TextServicePrompt.Of("en") && TextServicePrompt.For(text, "en") == TextServicePrompt.Of("en")
              && ReferenceEquals(TextServicePrompt.For(text, "de"), TextServicePrompt.For(text, "de")) && TextServicePrompt.For(text, "nl") == TextServicePrompt.Of("en")
              && TextServicePrompt.KindOf("review") == TextServicePrompt.Kind.Post && TextServicePrompt.KindOf("paper") == TextServicePrompt.Kind.Post
              && TextServicePrompt.KindOf("comment") == TextServicePrompt.Kind.Reply && TextServicePrompt.KindOf("dm") == TextServicePrompt.Kind.Message
              && TextServicePrompt.KindOf("spoken") == TextServicePrompt.Kind.Message && TextServicePrompt.KindOf(null) == TextServicePrompt.Kind.Message
              && (old == null || TextServicePrompt.For(old, "de") == TextCard.ServiceSystem(old.Data, "de")),
            "your own AI, the prompt: a post, a review or the paper get the post examples, a comment or a reply the reply examples, a text, a direct message or a spoken line the message examples; a citizen's post has its own rule after the others; made once; an older card keeps the old turn and no examples");
    }

    private static TextsHub OwnAiHub(TextQueue packQ, TextQueue serviceQ, List<string> lines, Func<bool> verbose)
    {
        return new TextsHub(packQ, serviceQ)
        {
            Runner = new PretendRunner(), Service = new PretendService(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en",
            Detailed = verbose, LineLog = s => lines.Add(s)
        };
    }

    // The service's answer through the hub: mended and shown, cut back to a sentence, counted for the hour, a line a request with the switch only.
    private static void OwnAiHub()
    {
        var packQ = new TextQueue();
        var serviceQ = new TextQueue();
        var lines = new List<string>();
        bool verbose = false;
        TextsHub hub = OwnAiHub(packQ, serviceQ, lines, () => verbose);
        string got = "(none)";
        TextRequest r = TextsAskOf("own:1", "friend.crash", null, w => got = w);
        hub.Ask(r, 0);
        TextJob job = serviceQ.Take(0.1, true);
        TextIntent intent = TextIntents.Find("friend.crash", null, TextIntents.DataV6);
        Check(job != null && job.System == TextServicePrompt.For(intent, "en") && ReferenceEquals(job.Examples, TextServicePrompt.Examples(TextServicePrompt.Kind.Message))
              && !job.System.Contains("Card:") && !job.System.Contains(TextCard.SystemSix),
            "your own AI through the hub: the service is sent its own system turn, a text's examples as turns of their own, not the pack's");
        serviceQ.Done(job, "Heard about the crash on 5th Ave! Are you all right?", 0.8, null);
        hub.Look(1.0);
        Check(got == "Heard about the crash on 5th Ave. Are you all right?" && r.ByService && lines.Count == 0,
            "your own AI through the hub: an answer with \"!\" is mended and shown as the service's; without Developer diagnostics no line a request is written");

        verbose = true;
        got = "(none)";
        r = TextsAskOf("own:2", "friend.crash", null, w => got = w);
        hub.Ask(r, 2);
        job = serviceQ.Take(2.1, true);
        job.Cut = true;   // the reply stopped at its most tokens
        serviceQ.Done(job, "Heard about the crash on 5th Ave. Are you", 0.8, null);
        hub.Look(3.0);
        Check(got == "Heard about the crash on 5th Ave." && r.ByService && lines.Count == 1 && lines[0].StartsWith("RLO Texts line: friend.crash (own:2) from your own AI", StringComparison.Ordinal)
              && lines[0].Contains("\"Heard about the crash on 5th Ave.\" (mended before the check)"),
            "your own AI through the hub: a reply stopped at its most tokens is cut back to its whole sentence; with Developer diagnostics a line names the request, where its words came from and that they were mended");

        got = "(none)";
        r = TextsAskOf("own:3", "friend.crash", null, w => got = w);
        hub.Ask(r, 4);
        job = serviceQ.Take(4.1, true);
        serviceQ.Done(job, "Heard about the crash on 5th Ave, it cost them 300 quid!", 0.5, null);
        hub.Look(4.7);
        TextJob packJob = packQ.Take(4.8, true);
        if (packJob != null)
        {
            packQ.Done(packJob, "Saw what happened on 5th Ave. Are you hurt?", 0.5, null);
        }
        hub.Look(5.4);
        Check(packJob != null && got == "Saw what happened on 5th Ave. Are you hurt?" && !r.ByService && lines.Count == 2
              && lines[1].Contains("from the pack") && lines[1].Contains("your own AI first: the checker refused \"Heard about the crash on 5th Ave, it cost them 300 quid.\" (Number)"),
            "your own AI through the hub: a figure not on the card is still refused after mending, the pack words it, and the line says both");

        r = TextsAskOf("own:4", "friend.crash", null, w => got = w);
        hub.Ask(r, 6);
        serviceQ.MissAll("the service rests");
        hub.Look(6.1);
        packJob = packQ.Take(6.2, true);
        if (packJob != null)
        {
            packQ.Done(packJob, null, 0.1, "the check's");
        }
        hub.Look(6.3);
        string hour = hub.Tally.Hourly("day 4, 10:00", hub.From(TextSource.Service));
        Check(hour != null && hour.StartsWith("RLO Texts this hour (day 4, 10:00): 4 line(s) shown: your own AI 2 (50%), the pack 1 (25%), the written line 1 (25%: failed 1).", StringComparison.Ordinal)
              && hour.Contains("Your own AI answered 3 of 4 asked: 2 passed the check (2 mended first") && hour.Contains("1 refused (Number 1), missed 1 (slow 0, failed 1).")
              && hub.Tally.Hourly("day 4, 11:00", null) == null,
            "your own AI through the hub: the hour's line counts the lines by who worded them and your own AI's answers by the check, mended, refused and missed; then starts again (" + hour + ")");
    }

    private static void OwnAiHourly()
    {
        var t = new TextShown();
        t.Count(TextsHub.ServiceTally, "a", TextShownWhy.Model);
        t.Count(TextsHub.ServiceTally, "a", TextShownWhy.Model);
        t.Count("rlo-texts-2b", "a", TextShownWhy.Model);
        t.Count("rlo-texts-2b", "a", TextShownWhy.Slow);
        t.Count("rlo-texts-2b", "b", TextShownWhy.Refused, TextVerdict.Number);
        t.ServiceChecked(TextVerdict.Ok, true);
        t.ServiceChecked(TextVerdict.Ok, false);
        t.ServiceChecked(TextVerdict.Exclaim, false);
        t.ServiceMissed(true);
        t.ServiceMissed(false);
        string line = t.Hourly("day 3, 14:00", "your own AI (LM Studio)");
        const string want = "RLO Texts this hour (day 3, 14:00): 5 line(s) shown: your own AI (LM Studio) 2 (40%), the pack 1 (20%), the written line 2 (40%: slow 1; refused 1: Number 1). "
                            + "Your own AI answered 3 of 5 asked: 2 passed the check (1 mended first: only the first line kept, \"!\" or a dash, sentence starts made capitals, or cut to a whole sentence), 1 refused (Exclaim 1), missed 2 (slow 1, failed 1). "
                            + "What it did not word went to the pack, else the written line.";
        Check(line == want && t.Hourly("day 3, 15:00", "your own AI (LM Studio)") == null && t.Line(null) != null,
            "texts, the hour's line: the share of your own AI, the pack and the written line with the written line's reasons, and how your own AI's answers fared; once, the detailed line apart (" + line + ")");
        var pack = new TextShown();
        pack.Count("rlo-texts-2b", "a", TextShownWhy.Model);
        pack.Count("rlo-texts-2b", "a", TextShownWhy.Model);
        pack.Count("rlo-texts-2b", "a", TextShownWhy.Model);
        pack.Count("rlo-texts-2b", "b", TextShownWhy.Off);
        string packLine = pack.Hourly("day 3, 16:00", null);
        var off = new TextShown();
        off.Count(TextsHub.NoPack, "a", TextShownWhy.Off);
        off.Count(TextsHub.NoPack, "a", TextShownWhy.NoPack);
        Check(packLine == "RLO Texts this hour (day 3, 16:00): 4 line(s) shown: your own AI off, the pack 3 (75%), the written line 1 (25%: off 1)."
              && off.Hourly("day 3, 16:00", null) == null && new TextShown().Hourly(null, null) == null,
            "texts, the hour's line: with the pack alone it says your own AI is off; nothing in the hour, or RLO Texts off, writes no line (" + packLine + ")");
    }

    // The pack's route with your own AI off: the card and the prompt as the contract has them, the service's history never on it, its "!" never mended.
    private static void OwnAiPackUnchanged()
    {
        var packQ = new TextQueue();
        var lines = new List<string>();
        var hub = new TextsHub(packQ) { Runner = new PretendRunner(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => lines.Add(s) };
        string got = "(none)";
        TextRequest r = TextsAskOf("pack:1", "friend.crash", null, w => got = w);
        r.AddServiceLine("@someone", "a line only the service sees");
        hub.Ask(r, 0);
        TextJob job = packQ.Take(0.1, true);
        TextIntent intent = TextIntents.Find("friend.crash", null, TextIntents.DataV6);
        var sheet = new TextSheet();
        TextIntents.Build(intent, r.Who, r.Slots, r.History, sheet);
        TextsHub.Finish(intent, sheet, TextLanguages.English, r.Memory, r.Day, false);
        Check(job != null && job.Prompt == TextCard.ChatMl(sheet, TextCard.SystemSix) && job.System == null && job.Examples == null && !job.Prompt.Contains("only the service sees")
              && !job.Prompt.Contains(TextServicePrompt.Rules) && !job.Prompt.Contains(TextServicePrompt.Examples(TextServicePrompt.Kind.Message)[1]),
            "texts, the pack with your own AI off: the prompt is byte for byte the contract's (the card, the system turn of data v6), without the service's history or prompt");
        if (job != null)
        {
            packQ.Done(job, "Heard about the crash on 5th Ave! Are you all right?", 0.5, null);
        }
        hub.Look(1.0);
        Check(got == null && hub.Refused == 1 && lines.Count == 0, "texts, the pack: its words are never mended, a \"!\" still refused (its grammar keeps it from writing one)");
    }

    private static void OwnAiSources()
    {
        string city = TextsSource("Texts/TextsDirector.City.cs"), director = TextsSource("Texts/TextsDirector.cs"), look = TextsSource("Texts/TextsHub.Look.cs");
        string hub = TextsHubSource(), service = TextsSource("Texts/TextService.cs");
        int always = city.IndexOf("Meta.Dev.Always(Logger, hourly)", StringComparison.Ordinal), gate = city.IndexOf("if (Meta.Dev.Verbose)", StringComparison.Ordinal);
        Check(always > 0 && gate > always && city.Contains("Hub.Tally.Hourly(") && director.Contains("Hub.Detailed = () => Meta.Dev.Verbose;") && director.Contains("Hub.LineLog = ")
              && look.Replace("\r\n", "\n").Contains("if (w.ViaService)\n            {\n                words = Mend(w, words, ref cut);"),
            "texts, the sources: the hour's line goes to the log always, ahead of the detailed line Developer diagnostics keeps; the line a request only with the switch; only the service's words are mended");
        Check(hub.Contains("job.System = TextServicePrompt.For(intent, Language);") && service.Contains("TextServiceLocal.Limit(job.Deadline, begun, local, job.Priority)")
              && service.Contains("TextServiceLocal.Limit(job.Deadline, TextClock.Now, local, job.Priority)") && service.Contains("job.Cut = result.Cut;")
              && service.Contains("TextServiceLocal.Reasoning(param)"),
            "texts, the sources: the service's own prompt in the hub; the runner's time by the line's kind on this PC, the cut mark handed on, a refused thinking switch left out");
    }
}
