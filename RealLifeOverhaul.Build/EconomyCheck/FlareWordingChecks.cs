using System;
using System.IO;
using RealLifeOverhaul.Flare;
using RealLifeOverhaul.Texts;

// The source tag in Flare (own AI stop, task 2): with Developer diagnostics on, a text a model could have worded shows
// "AI", "Pack" or "Written" after its time; none when its source is not known (a save from before) or diagnostics are off.
internal static partial class Program
{
    private static void FlareSourceTag()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        int before = _run, failedBefore = _failed;
        WordingRules();
        WordingWritten();
        WordingStore();
        WordingHub();
        WordingTexts();
        WordingSources();
        Console.WriteLine("  flare source tag: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed, " + watch.ElapsedMilliseconds + " ms");
    }

    // ---------------------------------------------------------------- the tag by source

    private static void WordingRules()
    {
        Check(FlareWordingRules.Of(true, TextSource.Service, false) == FlareWording.Ai && FlareWordingRules.Of(true, TextSource.Pack, false) == FlareWording.Pack
              && FlareWordingRules.Of(true, TextSource.Service, true) == FlareWording.Ai,
            "Flare source tag: kept words show where they came from, your own AI or the pack, whatever was marked before");
        Check(FlareWordingRules.Of(true, null, false) == FlareWording.None && FlareWordingRules.Of(true, null, true) == FlareWording.None
              && FlareWordingRules.Of(true, TextSource.Written, false) == FlareWording.None,
            "Flare source tag: kept words whose source is not known (a save from before, the host's) show no tag, never Written");
        Check(FlareWordingRules.Of(false, null, true) == FlareWording.Written && FlareWordingRules.Of(false, null, false) == FlareWording.None,
            "Flare source tag: the written line shows Written only after a model was asked for its words; else no tag");
        Check(FlareWordingRules.Key(FlareWording.Ai) == "reallife_flare_source_ai" && FlareWordingRules.Key(FlareWording.Pack) == "reallife_flare_source_pack"
              && FlareWordingRules.Key(FlareWording.Written) == "reallife_flare_source_written" && FlareWordingRules.Key(FlareWording.None) == null,
            "Flare source tag: each source has its locale key, none has no key");
        const string time = "5m";
        Check(ReferenceEquals(FlareWordingRules.Tagged(time, null), time) && ReferenceEquals(FlareWordingRules.Tagged(time, string.Empty), time),
            "Flare source tag: without a tag the time is handed back as it is (nothing made)");
        Check(FlareWordingRules.Tagged(time, "AI") == "5m · AI" && FlareWordingRules.Tagged(null, "Pack") == "Pack" && FlareWordingRules.Tagged(string.Empty, "Written") == "Written",
            "Flare source tag: the tag follows the time in its own line, after a dot");
    }

    // ---------------------------------------------------------------- the written lines of this session

    private static void WordingWritten()
    {
        var w = new FlareWrittenShown();
        w.Mark("fp:1");
        w.Mark(null);
        Check(w.Has("fp:1") && !w.Has("fp:2") && !w.Has(null) && w.Count == 1, "Flare source tag: a written line is marked by its key; no key, no mark");
        for (int i = 0; i < FlareWrittenShown.Most - 1; i++)
        {
            w.Mark("fd:c" + i);
        }
        bool full = w.Count == FlareWrittenShown.Most;
        w.Mark("fp:1");
        bool again = w.Count == FlareWrittenShown.Most;
        w.Mark("fp:new");
        Check(full && again && w.Count == 1 && w.Has("fp:new") && !w.Has("fp:1"),
            "Flare source tag: the session's written marks are bounded (" + FlareWrittenShown.Most + "): past it they start again, losing only tags");
        w.Clear();
        Check(w.Count == 0 && !w.Has("fp:new"), "Flare source tag: a load lets the written marks go");
    }

    // ---------------------------------------------------------------- the source in the save

    private static void WordingStore()
    {
        var s = new TextsStore();
        s.Keep("fp:1", 4, "citizen.post.weather", "Rain again.", false);
        Check(s.Write() == "v=1^w=fp:1|4|citizen.post.weather|0|Rain again.", "Flare source tag: words with no source are written exactly as before");
        s.Get("fp:1").From = TextSource.Pack;
        s.Keep("fr:2:3", 4, "citizen.reply.selfie", "Love it.", false);
        s.Get("fr:2:3").From = TextSource.Service;
        s.Keep("fc:1:0:c4", 4, "citizen.comment.words", "Same here.", false, false, "de");
        s.Tag("fc:1:0:c4", "1a2b3c4d");
        s.Get("fc:1:0:c4").From = TextSource.Service;
        string line = s.Write();
        Check(line == "v=1^w=fp:1|4|citizen.post.weather|0|Rain again.|||1^w=fr:2:3|4|citizen.reply.selfie|0|Love it.|||2^w=fc:1:0:c4|4|citizen.comment.words|0|Same here.|de|1a2b3c4d|2",
            "Flare source tag: the source goes last, after the language and the mark (empty when there are none), where an older RLO reads none of them");
        var back = new TextsStore();
        bool read = back.Read(line);
        Check(read && back.Get("fp:1").From == TextSource.Pack && back.Get("fr:2:3").From == TextSource.Service && back.Get("fc:1:0:c4").From == TextSource.Service
              && back.Get("fc:1:0:c4").About == "1a2b3c4d" && back.Get("fc:1:0:c4").Lang == "de" && back.Get("fp:1").Lang == null && back.Get("fp:1").About == null && back.Write() == line,
            "Flare source tag: the source comes back from the save with the language and the mark, and is written again the same");
        var older = new TextsStore();
        bool readOld = older.Read("v=1^w=fp:9|3|citizen.post.weather|0|Old words.^w=fc:2:0:c4|3|citizen.comment.words|0|Alte Worte.|de|99aa88bb^w=fd:c1:900|3|friend.dm.answer|0|Hi.|||7");
        Check(readOld && older.Words("fp:9") == "Old words." && older.Get("fp:9").From == null && older.Get("fc:2:0:c4").From == null && older.Get("fc:2:0:c4").About == "99aa88bb"
              && older.Get("fd:c1:900").From == null,
            "Flare source tag: a save from before loads, its words with no source (no tag); a source this version does not know reads as not known");
        Check(FlareWordingRules.Of(older.Words("fp:9") != null, older.Get("fp:9").From, false) == FlareWording.None,
            "Flare source tag: a save from before shows its kept words with no tag");
        Check(back.Move("fr:2:3", "fr:2:4") && back.Get("fr:2:4").From == TextSource.Service && back.Get("fr:2:3") == null,
            "Flare source tag: words moved to another key (a held message's new minute) keep their source");
        back.Keep("fp:1", 4, "citizen.post.weather", "New words.", false);
        Check(back.Get("fp:1").From == null, "Flare source tag: words kept anew start with no source (the hub sets it)");
    }

    // ---------------------------------------------------------------- the hub marks what it keeps

    private static void WordingHub()
    {
        var q = new TextQueue();
        var pack = new TextsHub(q) { Runner = new PretendRunner() };
        var r = TextsAskOf("fp:7", "friend.crash", null, w => { });
        r.Keep = true;
        pack.Ask(r, 60);
        TextJob job = q.Take(60.1, true);
        q.Done(job, "Saw you met a bollard on 5th Ave.", 1.0, null);
        pack.Look(61);
        TextKept k = pack.Store.Get("fp:7");
        Check(k != null && k.From == TextSource.Pack && r.Source == TextSource.Pack, "Flare source tag: words the pack wrote are kept as the pack's");

        var service = new TextsHub(new TextQueue(), new TextQueue()) { Service = new PretendService() };
        var s = TextsAskOf("fp:70", "friend.crash", null, w => { });
        s.Keep = true;
        service.Ask(s, 0);
        TextJob sj = service.ServiceQueue.Take(0.1, true);
        service.ServiceQueue.Done(sj, "Saw you met a bollard on 5th Ave.", 1.0, null);
        service.Look(1.0);
        TextKept sk = service.Store.Get("fp:70");
        Check(sk != null && sk.From == TextSource.Service && s.Source == TextSource.Service, "Flare source tag: words your own AI wrote are kept as your own AI's");
        string sline = service.Store.Write();
        Check(sline.EndsWith("|2", StringComparison.Ordinal) && sline.Contains("|Saw you met a bollard on 5th Ave.|"), "Flare source tag: the save line carries your own AI as the words' source");
    }

    // ---------------------------------------------------------------- the tag's texts

    private static void WordingTexts()
    {
        string folder = LocalesFolder();
        foreach (string lang in new[] { "en", "pt", "zh-cn" })
        {
            string json = File.ReadAllText(System.IO.Path.Combine(folder, lang + ".json"));
            int ai = json.IndexOf("\"reallife_flare_source_ai\"", StringComparison.Ordinal), pack = json.IndexOf("\"reallife_flare_source_pack\"", StringComparison.Ordinal),
                written = json.IndexOf("\"reallife_flare_source_written\"", StringComparison.Ordinal);
            Check(ai > 0 && pack > ai && written > pack, "Flare source tag: " + lang + " has the three tags' texts, in order");
        }
        string en = File.ReadAllText(System.IO.Path.Combine(folder, "en.json"));
        Check(en.Contains("\"reallife_flare_source_ai\": \"AI\"") && en.Contains("\"reallife_flare_source_pack\": \"Pack\"") && en.Contains("\"reallife_flare_source_written\": \"Written\""),
            "Flare source tag: in English the tags read AI, Pack and Written");
        foreach (string lang in new[] { "en", "pt", "zh-cn" })
        {
            string line = LocaleText(lang, "reallife_guide_flare_source");
            Check(!string.IsNullOrEmpty(line) && line.StartsWith("- ", StringComparison.Ordinal), "Flare source tag: " + lang + " has the Guide's line about the tag");
        }
        string features = TextsSource("Meta/FeatureList.cs"), guide = TextsSource("Texts/TextsGuide.cs");
        Check(features.Contains(".HelpLine(\"key_character_report\", \"reallife_guide_flare_source\")") && guide.Contains(".HelpLine(\"textsai_spoken\", \"reallife_guide_flare_source\")"),
            "Flare source tag: the Guide's Developer diagnostics and Your own AI pages say what the tag means");
    }

    // ---------------------------------------------------------------- the sources (the director and the views are the game's)

    private static void WordingSources()
    {
        string wording = TextsSource("Social/Flare/FlareDirector.Wording.cs"), texts = TextsSource("Social/Flare/FlareDirector.Texts.cs"), hold = TextsSource("Social/Flare/FlareDirector.Hold.cs"),
            director = TextsSource("Social/Flare/FlareDirector.cs"), answers = TextsSource("Social/Flare/FlareDirector.Answers.cs"), links = TextsSource("Wiring/TextsLinks.cs"),
            look = TextsSource("Texts/TextsHub.Look.cs"), store = TextsSource("Social/Flare/FlareStore.cs") + TextsSource("Social/Flare/FlareLiveStore.cs"),
            rows = TextsSource("Ui/Flare/FlareScreen.Rows.cs"), fill = TextsSource("Ui/Flare/FlareScreen.Fill.cs"), desk = TextsSource("Ui/Flare/FlareScreen.Desk.cs"),
            cells = TextsSource("Social/Flare/FlareApp.Cells.cs"), screens = TextsSource("Social/Flare/FlareApp.Screens.cs");
        Check(wording.Contains("if (!Meta.Dev.Verbose || key == null)") && wording.Contains("if (!Meta.Dev.Verbose || p == null)")
              && wording.Contains("return Meta.Dev.Verbose && m != null && !m.Mine && m.Text == null ? WordedTag(") && wording.Contains("=> Meta.Dev.Verbose && p != null ? WordedTag(")
              && wording.Contains("=> Meta.Dev.Verbose ? WordedTag(FriendKey(post, person)) : null;"),
            "Flare source tag sources: with diagnostics off every tag is null before any key is made or looked up (no tag, no cost)");
        Check(wording.Contains("bool kept = FlareBridges.TextKept != null && FlareBridges.TextKept(key) != null;") && wording.Contains("FlareWordingRules.Of(kept, from, _writtenShown.Has(key))")
              && wording.Contains("FlareText.T(tag)"),
            "Flare source tag sources: the tag is the rule checked above over the kept words (as shown, in the game's language), their source and the session's written marks, in the locale's words");
        Check(Count(texts, "WrittenShown(key, words != null);") == 3 && Count(texts, "WrittenShown(key, asked);") == 3,
            "Flare source tag sources: a post, a friend's reply and an answer to a message are marked Written when their ask ends without words or is not taken");
        Check(hold.Contains("_writtenShown.Mark(h.Item is FlareDm m ? FlareTextsMap.DmKey(m) : h.AskKey ?? h.Key);") && director.Contains("_writtenShown.Clear();"),
            "Flare source tag sources: a held item that shows its written line after all is marked under the key it shows by (a message's new minute); a load lets the marks go");
        Check(answers.Contains("Worded = WordedTag(key)") && fill.Contains("Worded = _flare.CommentTag(p, c)") && fill.Contains("Worded = _flare.FriendTag(p.Id, index)")
              && screens.Contains("Worded = _director.CommentTag(p, c)") && screens.Contains("Worded = _director.FriendTag(p.Id, index)"),
            "Flare source tag sources: the comments, the friends' replies and the author's answers carry their tag, in the kit and in the old panel");
        Check(rows.Contains("private string PostTime(FlarePost p, long now) => FlareWordingRules.Tagged(Ago(p.At, now), _flare.PostTag(p));") && rows.Contains("r.Time = PostTime(p, now);")
              && !rows.Contains("r.Time = Ago(p.At, now);") && !fill.Contains("r.Time = Ago(p.At, now);") && !desk.Contains("r.Time = Ago(p.At, now);")
              && fill.Contains("r.Time = FlareWordingRules.Tagged(Ago(d.At, now), _flare.DmTag(d));"),
            "Flare source tag sources: the kit puts the tag in the time it already draws (small, muted) on every post, comment, reply and message: no new row, no layout jump");
        Check(cells.Contains("FlareWordingRules.Tagged(FlareText.Ago(p.At, now), App._director.PostTag(p))")
              && cells.Contains("FlareWordingRules.Tagged(FlareText.Ago(m.At, App._director.Now), App._director.DmTag(m))"),
            "Flare source tag sources: the old panel puts the tag in a post's meta line and a message's time");
        Check(look.Contains("k.From = r.Source;") && links.Contains("FlareBridges.TextFrom = key => TextsDirector.Words.Store.Get(key)?.From;") && links.Contains("FlareBridges.TextFrom = null;"),
            "Flare source tag sources: the hub keeps each worded text's source, and Flare reads it through a bridge wired and let go with the rest");
        Check(!store.Contains("Worded"), "Flare source tag sources: a post's tag is display only, never in Flare's save, so old saves load as they did");
        Check(!wording.Contains("void Update") && !wording.Contains("LateUpdate"), "Flare source tag sources: nothing per frame");
    }
}
