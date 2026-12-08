using System;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Flare;
using RealLifeOverhaul.Texts;

// Replies and comments written to the post the player sees (LLM texts stage 1): an account's answer carries the post's
// model words, a post's comments wait for its words and are asked again when they were written to another text of it, a
// comment's card has its own time, and the comment kinds whose trained card names only what the post is about carry the
// post on the AI service's card only (the pack's card stays as trained).
internal static partial class Program
{
    private static void FlareSeenPost()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        int before = _run, failedBefore = _failed;
        SeenPostServiceLines();
        SeenPostCards();
        SeenPostMarks();
        SeenPostReopen();
        SeenPostPending();
        SeenPostStore();
        SeenPostSources();
        Console.WriteLine("  flare seen post: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed, " + watch.ElapsedMilliseconds + " ms");
    }

    // ---------------------------------------------------------------- the service's lines on the comment cards

    private static void SeenPostServiceLines()
    {
        var r = new TextRequest();
        var patrols = new FlareCommentPost { First = "City Police", Handle = "@citypolice", Words = "Extra patrols in Midtown from tonight after a run of break-ins.", District = "Midtown", Home = "Midtown" };
        bool react = FlareTextsMap.CommentCard(r, "citizen.react.patrols", patrols);
        Check(react && r.History.Count == 0 && (r.ServiceHistory?.Count ?? 0) == 1 && r.ServiceHistory[0].Who == "@citypolice" && r.ServiceHistory[0].Said == patrols.Words,
            "Flare seen post: a reaction to the city's news keeps its trained card (no history) and carries the post as the player sees it for the AI service only");
        var review = new FlareCommentPost { First = "Theo", Handle = "@theo_city", Words = "Great bagels, slow queue at lunch.", Shop = "Fresh Corner", Stars = "4",
            EarlierFirst = "Mia", EarlierHandle = "@mia_k", EarlierWords = "The queue is the worst part." };
        bool news = FlareTextsMap.CommentCard(r, "citizen.comment.review_good", review);
        Check(news && r.History.Count == 1 && r.History[0].Who == "@mia_k" && (r.ServiceHistory?.Count ?? 0) == 1 && r.ServiceHistory[0].Said == review.Words && r.Slots.Get("shop") == "Fresh Corner",
            "Flare seen post: a news kind's comment (a review) keeps its slots and the earlier comment as trained, the post itself for the service only; the card before is cleared");
        bool words = FlareTextsMap.CommentCard(r, "citizen.comment.words", new FlareCommentPost { First = "Dana", Handle = "@dana_nyc", Words = "Tried the new noodle place." });
        Check(words && r.History.Count == 1 && (r.ServiceHistory?.Count ?? 0) == 0,
            "Flare seen post: a comment whose trained card has the post in history gets nothing more (and a request used again starts with no service lines)");
        bool none = FlareTextsMap.CommentCard(r, "citizen.react.patrols", new FlareCommentPost { District = "Midtown", Home = "Midtown" });
        Check(none && (r.ServiceHistory?.Count ?? 0) == 0, "Flare seen post: a post with no text gives the service no empty line");
        var mine = new TextRequest();
        bool tycoon = FlareTextsMap.CommentCard(mine, "citizen.comment.tycoon_boast", new FlareCommentPost { First = "Karen", Handle = "@karen", Words = "Another record quarter for us.", Tycoon = "Karen" });
        Check(tycoon && (mine.ServiceHistory?.Count ?? 0) == 1 && mine.ServiceHistory[0].Who == "@karen", "Flare seen post: a rival's boast is shown to the service as posted, under its poster's handle");
    }

    // ---------------------------------------------------------------- the cards: the pack's as trained, the service's with the post

    private static TextRequest SeenPostRequest(string key, Action<string> done)
    {
        var r = new TextRequest { Key = key, Speaker = "c:4", Priority = TextPriority.Soon, Seconds = 30, Day = 4, Done = done };
        var post = new FlareCommentPost { First = "City Police", Handle = "@citypolice", Words = "Extra patrols in Midtown from tonight after a run of break-ins.", District = "Midtown", Home = "Midtown",
            EarlierFirst = "Mia", EarlierHandle = "@mia_k", EarlierWords = "About time." };
        FlareTextsMap.CommentCard(r, "citizen.react.patrols", post);
        r.History.Add(new TextSaid("@mia_k", "About time."));   // (a react card with an earlier comment, as a news kind's has it)
        r.Who.Name = "Zoe Hart";
        r.Who.First = "Zoe";
        r.Who.Handle = "@zoe93";
        r.Who.Age = 21;
        r.Who.District = "Midtown";
        r.Who.Style = "cheerful";
        r.Who.When = "Thursday 12:20";
        return r;
    }

    private static void SeenPostCards()
    {
        // The pack alone: its prompt is the card it was trained on, byte for byte, with no line of the service's.
        var packQ = new TextQueue();
        var pack = new TextsHub(packQ) { Runner = new PretendRunner(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en" };
        TextRequest r = SeenPostRequest("fc:1:0:c4", w => { });
        bool asked = pack.Ask(r, 0);
        TextJob job = packQ.Take(0.1, true);
        TextIntent intent = TextIntents.Find("citizen.react.patrols", null, TextIntents.DataV6);
        var sheet = new TextSheet();
        TextIntents.Build(intent, r.Who, r.Slots, r.History, sheet);
        TextsHub.Finish(intent, sheet, "en", r.Memory, r.Day, false);
        string trained = TextCard.ChatMl(sheet, TextCard.SystemSix);
        Check(asked && job != null && job.Prompt == trained && !job.Prompt.Contains("Extra patrols") && job.Prompt.Contains("history:\n  @mia_k: About time."),
            "Flare seen post: the pack's prompt for a reaction is the trained card byte for byte; the post the service sees is not on it");

        // The service first: the post as the player sees it at the head of history, the line it answers last; the pack, when
        // the service fails, still the trained card.
        var pq = new TextQueue();
        var sq = new TextQueue();
        var both = new TextsHub(pq, sq) { Runner = new PretendRunner(), Service = new PretendService(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en" };
        TextRequest s = SeenPostRequest("fc:1:1:c4", w => { });
        bool sent = both.Ask(s, 0);
        TextJob service = sq.Take(0.1, true);
        Check(sent && service != null && service.Card.Contains("history:\n  @citypolice: Extra patrols in Midtown from tonight after a run of break-ins.\n  @mia_k: About time.")
              && s.History.Count == 1,
            "Flare seen post: the AI service's card carries the post first and the earlier comment last (the line to answer); the request's own history is untouched");
        if (service != null)
        {
            sq.Done(service, null, 0.1, "the check's");
        }
        both.Look(0.2);
        TextJob fallback = pq.Take(0.3, true);
        Check(fallback != null && fallback.Prompt == trained && !fallback.Prompt.Contains("Extra patrols"),
            "Flare seen post: the pack asked after the service failed gets the trained card, without the service's line");
    }

    // ---------------------------------------------------------------- the mark of the text a comment answers

    private static void SeenPostMarks()
    {
        string a = FlareCommentRules.About("Rain again in Lower Manhattan. My umbrella has given up.");
        string b = FlareCommentRules.About("sun's out in lower manhattan, perfect day for a walk");
        Check(a != null && a.Length == 8 && a == FlareCommentRules.About("Rain again in Lower Manhattan. My umbrella has given up.") && a != b,
            "Flare seen post: a post's text has a short mark of eight hex digits, the same on every run, another for another text");
        Check(FlareCommentRules.About(null) == null && FlareCommentRules.About(string.Empty) == null, "Flare seen post: no text, no mark");
        Check(!FlareCommentRules.Stale(a, "Rain again in Lower Manhattan. My umbrella has given up.") && FlareCommentRules.Stale(a, "sun's out in lower manhattan, perfect day for a walk"),
            "Flare seen post: a comment written to the text its post shows stays; one written to the written line before the model's words came is asked again");
        Check(!FlareCommentRules.Stale(null, "anything"), "Flare seen post: words kept with no mark (a save from before) stay as they are");
        const string sun = "sun's out in lower manhattan, perfect day for a walk";
        Check(FlareCommentRules.StaleStep(a, sun, 600, 500) == FlareStale.Drop && FlareCommentRules.StaleStep(a, sun, 500, 500) == FlareStale.Mark
              && FlareCommentRules.StaleStep(a, sun, 400, 500) == FlareStale.Mark && FlareCommentRules.StaleStep(b, sun, 600, 500) == FlareStale.Keep
              && FlareCommentRules.StaleStep(null, sun, 600, 500) == FlareStale.Keep,
            "Flare seen post: a comment written to another text is let go and asked again only while not shown yet; one whose time has come keeps its words (marked anew: words never change once seen)");
        var p = new FlarePost { Id = 12 };
        Check(FlareCommentRules.Key(p, new FlareComment { Slot = 3, Kind = 'c', Who = 17 }) == "fc:12:3:c17", "Flare seen post: a comment's key is as before, so a save's comments load");
        bool fnv = FlareCommentRules.About("a") == "e40c292c";   // FNV-1a 32 of "a"
        Check(fnv, "Flare seen post: the mark is FNV-1a, stable across machines and runtimes (not string.GetHashCode)");
    }

    // ---------------------------------------------------------------- a post's words came: its comments looked at again

    private static void SeenPostReopen()
    {
        var a = new FlareCommentAsks();
        long worded = FlareCommentRules.Asked(30, 0), waiting = FlareCommentRules.Asked(30, 1), other = FlareCommentRules.Asked(31, 0);
        a.Asked(worded, false);
        a.Ended(worded, true);
        a.Asked(waiting, false);
        a.Asked(other, false);
        a.Ended(other, true);
        a.Reopen(30);
        Check(!a.Worded(worded) && a.May(worded, false) && a.Worded(other) && a.Waiting(waiting) && a.Background == 1,
            "Flare seen post: a post's words came: its worded comments may be looked at again, another post's stay worded, a waiting one keeps waiting");
        a.Ended(waiting, true);
        Check(!a.Worded(waiting) && a.May(waiting, false) && a.Background == 0,
            "Flare seen post: a comment asked before its post's words came is looked at again when its own come back");
        a.Ended(waiting, false);
        a.Asked(waiting, false);
        a.Ended(waiting, true);
        Check(a.Worded(waiting), "Flare seen post: asked again after the post's words came, its words are final");
        a.Reopen(99);
        Check(a.Count == 3, "Flare seen post: a post with no comments asked adds nothing");
        long spent = FlareCommentRules.Asked(32, 2);
        for (int k = 0; k < FlareCommentAsks.Most; k++)
        {
            a.Asked(spent, false);
            a.Ended(spent, k == FlareCommentAsks.Most - 1);
        }
        bool before = !a.May(spent, false);
        a.Reopen(32);
        bool again = a.May(spent, false);
        a.Asked(spent, false);
        a.Ended(spent, false);
        Check(before && again && !a.May(spent, false),
            "Flare seen post: a comment whose asks were used up gets one ask back when its post's words come, to be written to the new text; one, never a loop");
    }

    // ---------------------------------------------------------------- a post's comments wait only while its words may still come

    private static void SeenPostPending()
    {
        var asked = new FlareTextsAsked<int>();
        const long at = 900, now = 700;
        bool Pending(bool worded, bool held = false, long when = at, bool typed = false) => FlareCommentRules.PostPending(typed, worded, asked.Waiting(7), held, when, now);
        Check(!Pending(false), "Flare seen post: a post not asked (no card, no model) does not hold its comments back");
        asked.Asked(7);
        Check(Pending(false), "Flare seen post: while a post's words are asked before it goes up, its comments wait");
        asked.Ended(7, true);
        Check(asked.Waiting(7) && !Pending(true),
            "Flare seen post: once the post's words came (kept), its comments are asked ahead again, though the post stays marked as asked");
        var failed = new FlareTextsAsked<int>();
        failed.Asked(8);
        failed.Ended(8, false);
        Check(!FlareCommentRules.PostPending(false, false, failed.Waiting(8), false, at, now), "Flare seen post: a post whose ask came back without words does not hold its comments (they get the written line)");
        asked.Asked(9);
        Check(!FlareCommentRules.PostPending(false, false, asked.Waiting(9), false, now, now) && !FlareCommentRules.PostPending(false, false, asked.Waiting(9), false, now - 5, now),
            "Flare seen post: a post that is up never holds its comments (words after it went up are not used)");
        Check(Pending(false, true, now - 5) && !Pending(true, true) && !Pending(false, true, at, true),
            "Flare seen post: a post held for its words holds its comments until they come; a typed post never does");
    }

    // ---------------------------------------------------------------- the mark in the save

    private static void SeenPostStore()
    {
        var s = new TextsStore();
        s.Keep("fp:1", 4, "citizen.post.weather", "Rain again.", false);
        s.Keep("fc:1:0:c4", 4, "citizen.comment.words", "Same here.", false);
        string old = s.Write();
        Check(old == "v=1^w=fp:1|4|citizen.post.weather|0|Rain again.^w=fc:1:0:c4|4|citizen.comment.words|0|Same here.",
            "Flare seen post: words with no mark are written exactly as before");
        Check(s.Tag("fc:1:0:c4", "1a2b3c4d") && !s.Tag("fc:9:0:c4", "x"), "Flare seen post: a comment's words take the mark of the text they answer");
        s.Keep("fc:1:1:c5", 4, "citizen.comment.words", "Lovely.", false, false, "de");
        s.Tag("fc:1:1:c5", "99aa88bb");
        string line = s.Write();
        Check(line.Contains("^w=fc:1:0:c4|4|citizen.comment.words|0|Same here.||1a2b3c4d") && line.Contains("^w=fc:1:1:c5|4|citizen.comment.words|0|Lovely.|de|99aa88bb"),
            "Flare seen post: the mark goes after the language (empty when there is none), where an older RLO reads neither");
        var back = new TextsStore();
        bool read = back.Read(line);
        Check(read && back.Get("fc:1:0:c4").About == "1a2b3c4d" && back.Get("fc:1:0:c4").Lang == null && back.Get("fc:1:1:c5").Lang == "de" && back.Get("fc:1:1:c5").About == "99aa88bb"
              && back.Get("fp:1").About == null && back.Write() == line,
            "Flare seen post: the mark comes back from the save, the language as before, and is written again the same");
        var older = new TextsStore();
        bool readOld = older.Read("v=1^w=fc:2:0:c4|3|citizen.comment.words|0|Old words.^w=fc:2:1:c4|3|citizen.comment.words|0|Alte Worte.|de");
        Check(readOld && older.Words("fc:2:0:c4") == "Old words." && older.Get("fc:2:0:c4").About == null && older.Get("fc:2:1:c4").Lang == "de" && older.Get("fc:2:1:c4").About == null,
            "Flare seen post: a save from before reads as it did, its comments unmarked (kept, never asked again for it)");
        Check(back.Move("fc:1:0:c4", "fc:1:0:c6") && back.Get("fc:1:0:c6").About == "1a2b3c4d", "Flare seen post: words moved to another key keep their mark");
        s.Keep("fc:1:0:c4", 4, "citizen.comment.words", "New words.", false);
        Check(s.Get("fc:1:0:c4").About == null, "Flare seen post: words kept anew start with no mark (the asker marks them)");
        int count = back.Count;
        Check(back.Forget("fc:1:1:c5") && back.Words("fc:1:1:c5") == null && back.Count == count - 1 && !back.Forget("fc:1:1:c5"),
            "Flare seen post: a stale comment's words are let go, so it is shown again only with new words");
    }

    // ---------------------------------------------------------------- the sources (the director is the game's)

    private static void SeenPostSources()
    {
        string texts = TextsSource("Social/Flare/FlareDirector.Texts.cs"), answers = TextsSource("Social/Flare/FlareDirector.Answers.cs"), comments = TextsSource("Social/Flare/FlareDirector.Comments.cs"),
            seen = TextsSource("Social/Flare/FlareDirector.CommentsSeen.cs"), links = TextsSource("Wiring/TextsLinks.cs"), game = TextsSource("Texts/TextsGame.cs"),
            hub = TextsSource("Texts/TextsHub.cs"), look = TextsSource("Texts/TextsHub.Look.cs");
        Check(answers.Contains("r.History.Add(new TextSaid(author, parent.Text ?? WordsFor(parent, author)));") && !(texts + answers).Contains("FlareText.Built(parent, author) ?? PostWords(parent)"),
            "Flare seen post sources: an account's answer (a business thanking a review, an official or a rival) carries the post's words as the feed shows them, the model's when it has them");
        Check(Regex.IsMatch(texts, @"FlareTextsMap\.MineSlots\([^;]+;\s*r\.AddServiceLine\(MyName, parent\.Text \?\? WordsFor\(parent, MyName\)\);"),
            "Flare seen post sources: a comment on a post of the player's with no reaction (citizen.comment.mine_*) shows the service the post");
        Check(comments.Contains("!FlareBridges.TextWants(TextUse.Replies, shared)) || PostPending(p, now))")
              && seen.Contains("FlareCommentRules.PostPending(false, ModelWords(p) != null, asking, held, p.At, now)"),
            "Flare seen post sources: a post's comments are asked through the rule checked above, with the post's kept words, its ask and its hold");
        Check(Regex.IsMatch(texts, @"_textAsked\.Ended\(id, words != null\);[^}]+if \(words != null\)\s*\{\s*_commentAsks\.Reopen\(id\);[^}]+\}\s*_commentsFreed = true;"),
            "Flare seen post sources: when a post's words come back its comments are asked on the next second, and any written to its line before are looked at again");
        Check(comments.Contains("FlareBridges.TextKept(key) != null && !CommentStale(p, c, key, now, ref shown)") && seen.Contains("FlareCommentRules.StaleStep(about, shown, c.At, now)")
              && seen.Contains("FlareBridges.TextForget(key);") && seen.Contains("FlareBridges.TextTag?.Invoke(key, FlareCommentRules.About(shown));")
              && comments.Contains("string about = FlareCommentRules.About(post.Words);") && comments.Contains("FlareBridges.TextTag?.Invoke(r.Key, about);"),
            "Flare seen post sources: a comment's words are marked with the post text they answer; kept words written to another text are let go and asked again while not shown, else marked anew");
        Check(comments.Contains("post.Words = p.Text ?? WordsFor(p, post.First);") && seen.Contains("return p.Text ?? WordsFor(p, PosterNames(p, out _));"),
            "Flare seen post sources: the text compared is the one the card carries, the post as the feed shows it");
        Check(comments.Contains("r.Who.When = WhenAt(c.At);") && links.Contains("FlareBridges.TextWhenAt = TextsGame.WhenAt;") && links.Contains("FlareBridges.TextWhenAt = null;")
              && game.Contains("public static string WhenAt(long minute)"),
            "Flare seen post sources: a comment's card says the time it comes in, not the time it was asked");
        Check(links.Contains("FlareBridges.TextAbout = ") && links.Contains("FlareBridges.TextTag = ") && links.Contains("FlareBridges.TextForget = ")
              && links.Contains("FlareBridges.TextAbout = null;") && links.Contains("FlareBridges.TextTag = null;") && links.Contains("FlareBridges.TextForget = null;"),
            "Flare seen post sources: the mark's bridges are wired and let go with the rest");
        int service = hub.IndexOf("private bool ToService(TextRequest r, double now)", StringComparison.Ordinal);
        int end = service >= 0 ? hub.IndexOf("private string PackLanguage", service, StringComparison.Ordinal) : -1;
        int lines = hub.IndexOf("r.ServiceHistory", StringComparison.Ordinal);
        var bare = new TextRequest();
        Check(bare.ServiceHistory == null, "Flare seen post: a request has no service lines (and no list) until one is added");
        Check(service >= 0 && end > service && lines > service && lines < end && hub.IndexOf("ServiceHistory", end, StringComparison.Ordinal) < 0
              && hub.LastIndexOf("ServiceHistory", service, StringComparison.Ordinal) < 0 && !look.Contains("ServiceHistory"),
            "Flare seen post sources: only the AI service's card reads the service's lines; the pack's card and its fallback never do");
        Check(service >= 0 && hub.IndexOf("TextServiceExtras.Add(r, sheet);", StringComparison.Ordinal) > service && hub.IndexOf("TextServiceExtras.Add(r, sheet);", StringComparison.Ordinal) < end
              && !hub.Contains("ServiceFacts") && !look.Contains("ServiceFacts") && !look.Contains("Persona") && !look.Contains("TextServiceExtras"),
            "Flare seen post sources: the service's persona and facts reach the card in ToService only; the pack's fallback never reads them");
        Check(!seen.Contains("void Update") && !comments.Contains("void Update"), "Flare seen post sources: nothing per frame");
    }
}
