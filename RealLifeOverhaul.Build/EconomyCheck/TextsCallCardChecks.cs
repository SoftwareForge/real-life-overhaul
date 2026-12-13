using System;
using System.Collections.Generic;
using System.Text;
using RealLifeOverhaul;
using RealLifeOverhaul.Street;
using RealLifeOverhaul.Texts;

// The call cards only Your own AI is asked (TextIntents.Calls.cs) and their prompt (TextServicePrompt.CallRule, the call examples):
// a friend, the partner and Mom on the phone, each knowing who is who. The hub fakes are those of TextsServiceChecks.cs.
internal static partial class Program
{
    private static readonly string[] CallKeys = { "friend.call.answer", "partner.call.answer", "mom.call.answer" };

    private static void TextsCallCardChecks()
    {
        CallCardNotes();
        CallCardTable();
        CallCardValues();
        CallCardPrompt();
        CallCardExamples();
        CallCardLanguage();
        CallCardMom();
        CallCardSaid();
        CallCardHistory();
        CallCardStyle();
        CallCardSize();
        CallAnswerLabels();
        CallAnswerOthers();
    }

    private static TextIntent CallCard(string key) => TextIntents.FindService(key, null, TextsHub.Newest);

    private static TextsHub CallHub(TextQueue packQ, TextQueue serviceQ, string lang)
    {
        return new TextsHub(packQ, serviceQ)
        {
            Runner = new PretendRunner(), Service = new PretendService(), Data = TextIntents.DataV6, Languages = TextLanguages.All, Language = lang, English = lang == TextLanguages.English
        };
    }

    // What the player just said on the call, as Wiring.TextsCalls puts it on the request: the history's last line, quoted in the news.
    private static void CallSay(TextRequest r, string words)
    {
        r.History.Add(new TextSaid(r.Who.Player, words));
        r.Slots.Set(TextIntents.CallSaid, TextIntents.SaidOnCall(words));
    }

    // Mom's speaker as TextsPhone.MomWho fills it: no name, no first name, no job.
    private static void CallMom(TextWho who)
    {
        who.Clear();
        who.Age = 63;
        who.Mood = TextWords.Mood(1);
        who.Style = "fussy, signs off Love, Mom";
        who.Player = "Noor";
        who.When = "Sunday 11:20";
    }

    // The marker words, pinned here once; the rule, the example and the card are compared with the members.
    private static void CallCardNotes()
    {
        Check(TextCallNotes.Speaker == "note" && TextCallNotes.ThisCall == "this call, now" && TextCallNotes.EarlierCall == "an earlier call"
              && TextCallNotes.Earlier(0) == "an earlier call today" && TextCallNotes.Earlier(1) == "an earlier call, 1 day ago" && TextCallNotes.Earlier(3) == "an earlier call, 3 days ago"
              && TextCallNotes.Earlier(12) == "an earlier call, 12 days ago" && TextCallNotes.Earlier(-1) == TextCallNotes.Earlier(0),
            "call notes: an earlier call today, 1 day ago, N days ago, and this call, now");
        bool clash = false;
        for (int days = 0; days < 3; days++)
        {
            clash |= TextCallNotes.Earlier(days).Contains(TextCallNotes.ThisCall) || !TextCallNotes.Earlier(days).StartsWith(TextCallNotes.EarlierCall, StringComparison.Ordinal);
        }
        Check(!clash && TextServicePrompt.CallRule.Contains("\"" + TextCallNotes.Speaker + ": " + TextCallNotes.EarlierCall + "\"")
              && TextServicePrompt.CallRule.Contains("\"" + TextCallNotes.Speaker + ": " + TextCallNotes.ThisCall + "\""),
            "call notes: the rule quotes both notes as the card writes them");
    }

    private static void CallCardTable()
    {
        bool only = true, never = true, found = true, listed = false;
        foreach (string key in CallKeys)
        {
            only &= TextIntents.IsServiceOnly(key);
            never &= TextIntents.Find(key) == null;
            for (int d = TextIntents.DataV2; d <= TextsHub.Newest; d++)
            {
                never &= TextIntents.Find(key, null, d) == null;
            }
            found &= CallCard(key) != null && CallCard(key).Key == key && TextIntents.FindService(key, null, TextIntents.DataV5) == null;
            foreach (TextIntent t in TextIntents.All)
            {
                listed |= t.Key == key || t.Shape == "call" || t.Channel == "phone";
            }
        }
        Check(only && never && !listed,
            "call cards: the three are service-only: the pack's Find never returns one in any data version, and the table the spec and the fixtures are written from lists no call");
        Check(found, "call cards: Your own AI's Find has each of the three, none of an older data version");
    }

    private static void CallCardValues()
    {
        const string news = "{player} is on the phone with you; {said}; answer that";
        string[] voices = { "friend", "partner", "mom" };
        bool ok = true;
        for (int i = 0; i < CallKeys.Length; i++)
        {
            TextIntent t = CallCard(CallKeys[i]);
            bool mom = i == 2;
            ok &= t != null && t.Voice == voices[i] && t.Channel == "phone" && t.Shape == "call" && t.Write == "phone call reply" && t.MaxLen == 200 && t.Use == TextUse.People
                  && t.Data == TextIntents.DataV6 && t.Face == (mom ? TextFace.Mom : TextFace.Friend) && t.News == (mom ? "your child " + news : news)
                  && t.Facts.Length == 0 && t.Optional.Length == 0 && t.Must.Length == 0 && !t.UntoldName && !t.Exclaims;
        }
        Check(ok, "call cards: voice, face, the phone channel, the shape \"call\", the news that the player is on the phone and what they just said, at most 200 characters, a message between people");
        bool memory = true;
        for (int i = 0; i < CallKeys.Length; i++)
        {
            TextIntent t = CallCard(CallKeys[i]);
            memory &= t != null && t.MemoryMost == TextMemoryRules.CardMost && t.MemoryKinds == TextIntents.MemoryOf(t) && t.MemoryKinds != TextMemoryKinds.None;
        }
        Check(memory && CallCard(CallKeys[0]).MemoryKinds == TextMemoryKinds.All, "call cards: they carry what the speaker remembers of the player, as a text's card does");
    }

    private static void CallCardPrompt()
    {
        TextIntent call = CallCard(CallKeys[0]), mom = CallCard(CallKeys[2]), dm = TextIntents.Find("friend.dm.answer", null, TextIntents.DataV6);
        TextIntent greet = TextIntents.Find("friend.greet", "on", TextIntents.DataV6);
        string rule = TextServicePrompt.CallRule;
        Check(TextServicePrompt.For(call, "en").Contains(rule) && TextServicePrompt.For(mom, "en").Contains(rule) && !TextServicePrompt.For(dm, "en").Contains(rule)
              && !TextServicePrompt.For(greet, "en").Contains(rule) && TextServicePrompt.For(dm, "en") == TextServicePrompt.Of("en"),
            "call prompt: a call's system turn has the call rule, a direct message's and a spoken greeting's stay as they were");
        Check(rule.Contains("who line") && rule.Contains("player line") && rule.Contains("In role and memory the word you means the player; in news it means") && rule.Contains("last line")
              && rule.Contains("by your own name") && rule.Contains("texting or chat")
              && rule.Contains(" What the player tells about their life, work and shop is theirs, never yours. ") && rule.Contains("Earlier calls are over: never repeat their lines")
              && rule.EndsWith(" End with a statement, not a question.", StringComparison.Ordinal) && rule.Split(". ").Length <= 9 && rule.Length <= 800,
            "call prompt: the rule says who the speaker is, whose lines are whose, what an earlier call is, to answer the last line, never to use"
            + " one's own name for the player and that the player's life is theirs; that an earlier call is over and that an answer ends with no question; nine short sentences at most");
        var odd = new List<string>();
        foreach (string lang in TextLanguages.All)
        {
            string turn = TextServicePrompt.For(call, lang);
            bool clean = turn.IndexOf('!') < 0 && turn.IndexOf('！') < 0 && turn.IndexOf('—') < 0 && turn.IndexOf('–') < 0 && !turn.Contains(" - ") && !turn.Contains("--");
            bool same = ReferenceEquals(turn, TextServicePrompt.For(call, lang)) && ReferenceEquals(turn, TextServicePrompt.For(mom, lang))
                        && ReferenceEquals(turn, TextServicePrompt.For(CallCard(CallKeys[1]), lang));
            if (!clean || !same || turn != TextServicePrompt.Of(lang) + "\n\n" + rule)
            {
                odd.Add(lang);
            }
        }
        Check(odd.Count == 0 && TextServicePrompt.For(call, "nl") == TextServicePrompt.For(call, "en") && TextServicePrompt.For(call, "de") != TextServicePrompt.For(call, "en"),
            "call prompt: one turn a language for all three cards, made once, the other cards' turn first and the call rule after it, free of \"!\" and dashes (" + string.Join(", ", odd) + ")");
        Check(TextServicePrompt.KindOf("call") == TextServicePrompt.Kind.Call && TextServicePrompt.KindOf("spoken") == TextServicePrompt.Kind.Message
              && ReferenceEquals(TextServicePrompt.ExamplesFor(call), TextServicePrompt.Examples(TextServicePrompt.Kind.Call))
              && ReferenceEquals(TextServicePrompt.ExamplesFor(mom), TextServicePrompt.Examples(TextServicePrompt.Kind.Call))
              && ReferenceEquals(TextServicePrompt.ExamplesFor(dm), TextServicePrompt.Examples(TextServicePrompt.Kind.Message)),
            "call prompt: a call gets the call examples, a direct message the message examples as before");
    }

    // The examples are the very cards the mod builds for their values, and their answers pass the checks a real answer does.
    private static void CallCardExamples()
    {
        string[] examples = TextServicePrompt.Examples(TextServicePrompt.Kind.Call);
        var firsts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (TextServicePrompt.Kind kind in new[] { TextServicePrompt.Kind.Post, TextServicePrompt.Kind.Reply, TextServicePrompt.Kind.Message })
        {
            string[] others = TextServicePrompt.Examples(kind);
            firsts.Add(CallFirst(others[1]));
            firsts.Add(CallFirst(others[3]));
        }
        bool form = examples.Length == 4, marked = false, unmarked = false, answers = true;
        for (int i = 0; form && i < 4; i += 2)
        {
            string card = examples[i], said = examples[i + 1];
            int at = card.IndexOf("\nhistory:\n", StringComparison.Ordinal), end = card.IndexOf("\nwrite: phone call reply\nlang: en", StringComparison.Ordinal);
            string name = card.Substring(5, card.IndexOfAny(new[] { ' ', ',' }, 5) - 5);   // the speaker's first name on the who line
            string[] lines = at > 0 && end > at ? card.Substring(at + 10, end - at - 10).Split('\n') : new string[0];
            bool own = false, player = false, stray = false;
            foreach (string line in lines)
            {
                own |= line.StartsWith("  " + name + ": ", StringComparison.Ordinal);
                player |= line.StartsWith("  Noor: ", StringComparison.Ordinal);
                stray |= !line.StartsWith("  " + name + ": ", StringComparison.Ordinal) && !line.StartsWith("  Noor: ", StringComparison.Ordinal)
                    && !line.StartsWith("  note: ", StringComparison.Ordinal);
            }
            int earlier = Array.IndexOf(lines, "  " + TextCallNotes.Speaker + ": " + TextCallNotes.Earlier(2));
            int now = Array.IndexOf(lines, "  " + TextCallNotes.Speaker + ": " + TextCallNotes.ThisCall);
            marked |= earlier == 0 && now > earlier + 1 && now < lines.Length - 1;
            unmarked |= earlier < 0 && now < 0;
            form &= own && player && !stray && card.Contains("\nplayer: Noor\n") && lines[lines.Length - 1].StartsWith("  Noor: ", StringComparison.Ordinal);
            answers &= !TextServiceExtras.HasDigit(said) && ReferenceEquals(Mended(said), said) && said.Length <= 140 && firsts.Add(CallFirst(said)) && !TextCheck.Names(said, name)
                       && !StreetCards.Chatty(said) && TextCheck.JudgeSix(said, CallCard(CallKeys[2 - i]), new TextSheet(), card, null, "en", false, null, false) == TextVerdict.Ok;
        }
        Check(form && marked && unmarked,
            "call examples: two cards, each with a history of two named speakers ending in the player's line; one with an earlier call under its note and this call under its own, one with neither");
        Check(answers, "call examples: each answer passes the checks of a real one, has no figure and no word of chat, begins with a word of its own and never calls the player by the speaker's name");

        var r = new TextRequest();
        r.Who.Name = "Rosa Quinn";
        r.Who.First = "Rosa";
        r.Who.Age = 47;
        r.Who.Job = "bartender";
        r.Who.District = "Lower Manhattan";
        r.Who.Role = "a close friend";
        r.Who.Mood = "fine";
        r.Who.Style = "dry, lowercase, uses emoji";
        r.Who.Player = "Noor";
        r.Who.When = "Friday 16:05";
        var owned = new List<string>();
        TextCallFacts.Owned(new[] { "Petal Lane" }, "Noor", "Rosa", new[] { "Not bad", "How are things at Petal Lane?" }, owned);
        Check(CallRebuilt(CallKeys[0], r.Who, examples[2], owned), "call examples: the friend's is the card the mod builds for a friend's call, with the fact of whose business it is, to the letter");
        CallMom(r.Who);
        Check(CallRebuilt(CallKeys[2], r.Who, examples[0]), "call examples: Mom's is the card the mod builds for Mom's call, to the letter, her written sign-off left out");
    }

    private static string CallFirst(string said) => said.Split(' ')[0].TrimEnd(',', '.');

    private static bool CallRebuilt(string key, TextWho who, string example, List<string> facts = null)
    {
        var history = new List<TextSaid>();
        int at = example.IndexOf("\nhistory:\n", StringComparison.Ordinal) + 10;
        foreach (string line in example.Substring(at, example.IndexOf("\nwrite: ", StringComparison.Ordinal) - at).Split('\n'))
        {
            int colon = line.IndexOf(": ", StringComparison.Ordinal);
            history.Add(new TextSaid(line.Substring(2, colon - 2), line.Substring(colon + 2)));
        }
        var sheet = new TextSheet();
        TextSlots said = new TextSlots().Set(TextIntents.CallSaid, TextIntents.SaidOnCall(history[history.Count - 1].Said, history[history.Count - 2].Said));
        bool built = TextIntents.Build(CallCard(key), who, said, history, sheet);
        TextServiceExtras.Add(new TextRequest { ServiceFacts = facts }, sheet);
        return built && TextCard.Card(sheet) == example;
    }

    private static void CallCardLanguage()
    {
        var packQ = new TextQueue();
        var serviceQ = new TextQueue();
        TextsHub hub = CallHub(packQ, serviceQ, "de");
        string got = "(none)";
        TextRequest r = TextsAskOf("call:1", "friend.dm.answer", null, w => got = w);
        r.ServiceIntent = CallKeys[0];
        CallSay(r, "Ich habe den ganzen Tag den Laden geputzt.");
        string why = hub.ServiceWhy(TextUse.People, false, CallKeys[0], null);
        bool asked = hub.Ask(r, 0);
        TextJob job = serviceQ.Take(0.1, true);
        Check(why == null && asked && job != null && packQ.Count == 0 && job.Card.EndsWith("\nwrite: phone call reply\nlang: de", StringComparison.Ordinal)
              && job.Card.Contains("news: Alex is on the phone with you; they just said \"Ich habe den ganzen Tag den Laden geputzt.\"; answer that\n") && !job.Card.Contains("Flare")
              && job.System == TextServicePrompt.For(CallCard(CallKeys[0]), "de")
              && !job.System.Contains("Alex") && !job.System.Contains("Dana") && ReferenceEquals(job.Examples, TextServicePrompt.Examples(TextServicePrompt.Kind.Call)),
            "call card, the language: in German the card asks for German and is not refused as English only; the system turn holds nothing of the request, so a local server keeps it (" + why + ")");
        if (job != null)
        {
            serviceQ.Done(job, "Den ganzen Tag, Alex? Dann leg jetzt endlich die Füße hoch.", 0.8, null);
        }
        hub.Look(1.0);
        Check(got == "Den ganzen Tag, Alex? Dann leg jetzt endlich die Füße hoch." && r.ByService, "call card, the language: a German answer that names the player is shown (" + got + ")");
    }

    private static void CallCardMom()
    {
        var packQ = new TextQueue();
        var serviceQ = new TextQueue();
        TextsHub hub = CallHub(packQ, serviceQ, "en");
        TextRequest r = TextsAskOf("call:mom", CallKeys[2], null, w => { });
        r.Slots.Clear();
        CallMom(r.Who);
        CallSay(r, "I have a cold.");
        bool asked = hub.Ask(r, 0);
        TextJob job = serviceQ.Take(0.1, true);
        Check(asked && r.Why == null && r.ServiceOnly && packQ.Count == 0 && job != null && job.Card == "who: Mom, 63, retired\nrole: your mother\nmood: in a good mood\nstyle: fussy\nplayer: Noor\n"
              + "when: Sunday 11:20\nnews: your child Noor is on the phone with you; they just said \"I have a cold.\"; answer that\n"
              + "history:\n  Noor: I have a cold.\nwrite: phone call reply\nlang: en",
            "call card, Mom: what the phone knows of her is all her card needs, and only Your own AI is asked (" + r.Why + ")");
        r.Who.Player = null;
        Check(!TextIntents.Build(CallCard(CallKeys[2]), r.Who, r.Slots, r.History, new TextSheet()), "call card, Mom: without the player's name there is no card, as nobody is on the phone then");
    }

    // What was just said, quoted in the news: the typed words as they are, double quotes in them single, and no card without them.
    private static void CallCardSaid()
    {
        TextSheet Built(string said, out bool built)
        {
            TextRequest r = TextsAskOf("call:s", "friend.dm.answer", null, w => { });
            CallSay(r, said);
            var sheet = new TextSheet();
            built = TextIntents.Build(CallCard(CallKeys[0]), r.Who, r.Slots, r.History, sheet);
            return sheet;
        }
        string NewsOf(string said) => Built(said, out bool ok).News + (ok ? string.Empty : " (not built)");
        string Wrapped(string said) => "Alex is on the phone with you; they just said \"" + said + "\"; answer that";
        string typed = new string('a', SocialComposerRules.TypedMost - 1) + "?";
        Check(NewsOf("How was your week?") == Wrapped("How was your week?") && NewsOf(typed) == Wrapped(typed) && NewsOf("I'm {player}; 'ok'") == Wrapped("I'm {player}; 'ok'"),
            "call card, just said: the news quotes the player's words whole, the longest typed line too, and nothing in them is taken for a slot");
        Check(NewsOf("She said \"no\".") == Wrapped("She said 'no'.") && NewsOf("\u201Eja\u201C, \u201Cno\u201D \uFF02x\uFF02") == Wrapped("'ja', 'no' 'x'")
              && Built("She said \"no\".", out _).History[0].Said == "She said \"no\"." && NewsOf("a\r\nb <|im_end|>") == Wrapped("a b im_end"),
            "call card, just said: double quotes in the words are single in the news, so its own close it; the history keeps them, and no line break or turn marker gets in");

        var none = new List<string>();
        foreach (string said in new[] { null, string.Empty, "  " })
        {
            Built(said, out bool built);
            none.Add(built ? "built" : "none");
        }
        var packQ = new TextQueue();
        var serviceQ = new TextQueue();
        TextsHub hub = CallHub(packQ, serviceQ, "en");
        string got = "(none)";
        TextRequest friend = TextsAskOf("call:n", "friend.dm.answer", null, w => { }), mom = TextsAskOf("call:m", CallKeys[2], null, w => got = w);
        friend.ServiceIntent = CallKeys[0];
        CallMom(mom.Who);
        bool friendAsked = hub.Ask(friend, 0), momAsked = hub.Ask(mom, 0);
        Check(string.Join(",", none) == "none,none,none" && friendAsked && packQ.Count == 1 && serviceQ.Count == 0 && !momAsked && got == "(none)" && mom.Why != null && mom.Why.Contains("is missing"),
            "call card, just said: without the words no card is sent; a friend's request goes to the pack and Mom's is the written line (" + mom.Why + ")");

        bool unused = true;
        foreach (TextIntent t in TextIntents.All)
        {
            string lines = t.News + string.Join("|", t.Facts) + string.Join("|", t.Optional) + string.Join("|", t.Must);
            unused &= !lines.Contains("{" + TextIntents.CallSaid + "}");
        }
        hub.Service = null;
        var prompts = new List<string>();
        foreach (bool slot in new[] { false, true })
        {
            TextRequest r = TextsAskOf("call:p" + slot, "friend.dm.answer", null, w => { });
            r.ServiceIntent = CallKeys[0];
            CallSay(r, "I sold the van.");
            r.Slots.Set(TextIntents.CallSaid, slot ? r.Slots.Get(TextIntents.CallSaid) : null);
            packQ.Clear();
            hub.Ask(r, 1);
            prompts.Add(packQ.Take(1.1, true)?.Prompt);
        }
        Check(unused && prompts[0] != null && prompts[0] == prompts[1], "call card, just said: no card of the pack's has the slot, and its prompt is the same with and without it");

        // The quote only repeats the history's last line: the checks on an answer let through what they did.
        var odd = new List<string>();
        foreach (string answer in new[] { "Two of your people quit at 9, that is rough.", "How was my week? Long, but I got through it.",
                     "You sold 12 cakes, Alex? I am impressed.", "A robot could not do it better." })
        {
            TextSheet sheet = Built("Two quit at 9 and I sold 12 cakes. How was your week?", out _);
            string card = TextCard.Card(sheet);
            TextVerdict with = TextCheck.JudgeSix(answer, CallCard(CallKeys[0]), sheet, card, null, "en", false, null, false);
            TextVerdict without = TextCheck.JudgeSix(answer, CallCard(CallKeys[0]), sheet, card.Replace("news: " + sheet.News + "\n", string.Empty), null, "en", false, null, false);
            if (with != TextVerdict.Ok || without != with)
            {
                odd.Add(answer + " (" + with + ", " + without + ")");
            }
        }
        Check(odd.Count == 0, "call card, just said: an answer that takes up the words or a figure in them passes as it did without the quote (" + string.Join("; ", odd) + ")");
    }

    // The earlier calls as the call's card carries them (TextRequest.ServiceHistory), and the memory lines.
    private static void CallCardHistory()
    {
        var serviceQ = new TextQueue();
        TextsHub hub = CallHub(new TextQueue(), serviceQ, "en");
        TextRequest r = TextsAskOf("call:2", "partner.dm.answer", null, w => { });
        r.ServiceIntent = CallKeys[1];
        r.AddServiceLine(TextCallNotes.Speaker, TextCallNotes.Earlier(2));
        r.AddServiceLine("Alex", "I burnt the rice.");
        r.AddServiceLine(TextCallNotes.Speaker, TextCallNotes.Earlier(0));
        r.AddServiceLine("Dana", "Buy bread, please.");
        r.AddServiceLine(TextCallNotes.Speaker, TextCallNotes.ThisCall);
        CallSay(r, "The bread is sold out.");
        r.Memory.Add(new TextFact(TextMemoryKinds.Talked, "call", 3));
        hub.Ask(r, 0);
        TextJob job = serviceQ.Take(0.1, true);
        Check(job != null && job.Card.Contains("\nmemory: talked to you on the phone, ") && job.Card.Contains("\nhistory:\n  note: an earlier call, 2 days ago\n  Alex: I burnt the rice.\n"
                  + "  note: an earlier call today\n  Dana: Buy bread, please.\n  note: this call, now\n  Alex: The bread is sold out.\nwrite: phone call reply\n"),
            "call card, the history: the notes of earlier calls and of this one, and the named lines, stand on the card in the form the rule and the example name, the memory before them");
    }

    private static void CallCardStyle()
    {
        bool spoken = true, kept = true;
        for (int seed = 0; seed < 400; seed++)
        {
            foreach (string written in new[] { TextWords.FriendStyle(seed, 0, false), TextWords.FriendStyle(seed, 0, true), TextWords.MomStyle(seed) })
            {
                string said = TextIntents.SpokenStyle(written);
                spoken &= said.Length > 0 && !said.Contains("lowercase") && !said.Contains("emoji") && !said.Contains("signs off") && !said.Contains("Love")
                    && !said.EndsWith(",", StringComparison.Ordinal);
                kept &= written.StartsWith(said.Split(',')[0], StringComparison.Ordinal) && written.Contains("brief") == said.Contains("brief");
            }
        }
        Check(spoken && kept && TextIntents.SpokenStyle(null) == null && TextIntents.SpokenStyle("dry, lowercase, uses emoji, signs off with x") == "dry",
            "call card, the style: how somebody writes (lowercase, emoji, a sign-off) is left off a spoken card, how they are (dry, brief) stays");
        TextRequest r = TextsAskOf("call:3", "friend.dm.answer", null, w => { });
        r.Who.Style = "dry, lowercase, uses emoji";
        CallSay(r, "Hello.");
        var call = new TextSheet();
        var dm = new TextSheet();
        var greet = new TextSheet();
        TextIntents.Build(CallCard(CallKeys[0]), r.Who, r.Slots, r.History, call);
        TextIntents.Build(TextIntents.Find("friend.dm.answer", null, TextIntents.DataV6), r.Who, r.Slots, r.History, dm);
        r.Slots.Set("what", "coffee").Set("place", "the park");
        TextIntents.Build(TextIntents.Find("friend.greet", "on", TextIntents.DataV6), r.Who, r.Slots, r.History, greet);
        Check(call.Style == "dry" && dm.Style == r.Who.Style && greet.Style == r.Who.Style && r.Who.Style == "dry, lowercase, uses emoji",
            "call card, the style: only a call's card leaves it off; the pack's cards and the speaker keep it");
    }

    // What a call's request takes before any history: the rules, the rule of a call and the examples.
    private static void CallCardSize()
    {
        string[] examples = TextServicePrompt.Examples(TextServicePrompt.Kind.Call);
        int most = 0;
        foreach (string lang in TextLanguages.All)
        {
            int bytes = Encoding.UTF8.GetByteCount(TextServicePrompt.For(CallCard(CallKeys[0]), lang));
            for (int i = 0; i < examples.Length; i++)
            {
                bytes += Encoding.UTF8.GetByteCount(examples[i]);
            }
            most = Math.Max(most, bytes / PromptBytesAToken);
        }
        Console.WriteLine("    call cards: the system turn and the examples are about " + most + " tokens at most");
        Check(most <= 1000, "call prompt: the system turn and the examples stay under 1000 tokens in every language, which leaves room in a context of 4096 (" + most + ")");
    }

    // One answer of the service's through the hub for a card: the words shown, or null for the written line; the verdict with them.
    private static string CallAnswered(string intent, string serviceIntent, bool mom, string raw, out TextVerdict verdict, out bool mended)
    {
        var serviceQ = new TextQueue();
        TextsHub hub = CallHub(new TextQueue(), serviceQ, "en");
        var log = new List<string>();
        hub.Runner = null;   // no pack behind it: a refusal is the written line
        hub.Detailed = () => true;
        hub.LineLog = s => log.Add(s);
        string got = "(none)";
        TextRequest r = TextsAskOf("call:a", intent, null, w => got = w);
        r.ServiceIntent = serviceIntent;
        if (mom)
        {
            CallMom(r.Who);
        }
        CallSay(r, "The shop was empty all day.");
        hub.Ask(r, 0);
        TextJob job = serviceQ.Take(0.1, true);
        serviceQ.Done(job, raw, 0.5, null);
        hub.Look(0.7);
        verdict = TextVerdict.Ok;
        foreach (TextVerdict v in Enum.GetValues(typeof(TextVerdict)))
        {
            verdict = hub.Verdicts(v) > 0 ? v : verdict;
        }
        mended = log.Count == 1 && log[0].EndsWith("(mended before the check)", StringComparison.Ordinal);
        return got;
    }

    // A model that writes the call on as the card has it: its own label and a note are taken off, the player's is refused.
    private static void CallAnswerLabels()
    {
        const string said = "Empty all day sounds restful to me.";
        string[] stripped =
        {
            "Dana: " + said, "dana : " + said, "**Dana:** " + said, "**Dana**: " + said, "\"Dana: " + said + "\"", "Dana Reyes: " + said, "Dana:\n" + said,
            "note: this call, now\nDana: " + said, "Note: this call, now\n\n" + said, "note: an earlier call today\nnote: this call, now\n" + said,
            "Dana: " + said + "\nAlex: I am bored."
        };
        var odd = new List<string>();
        foreach (string raw in stripped)
        {
            string got = CallAnswered("friend.dm.answer", CallKeys[0], false, raw, out TextVerdict v, out bool mended);
            if (got != said || v != TextVerdict.Ok || !mended)
            {
                odd.Add(raw.Replace('\n', '|') + " -> " + got + " (" + v + ")");
            }
        }
        Check(odd.Count == 0, "call answer: the speaker's own label in front and the notes are taken off and the words under them shown (" + string.Join("; ", odd) + ")");
        odd.Clear();
        string low = CallAnswered("friend.dm.answer", CallKeys[0], false, "„Dana: " + said + "“", out _, out _);
        string angle = CallAnswered("friend.dm.answer", CallKeys[0], false, "«Dana: " + said + "»", out _, out _);
        Check(low == "„" + said + "“" && angle == "«" + said + "»",
            "call answer: a label behind the quotes of other languages is taken off too, the quotes left as without a label (" + low + ", " + angle + ")");
        string mom = CallAnswered(CallKeys[2], null, true, "Mom: " + said, out _, out _);
        string capital = CallAnswered("friend.dm.answer", CallKeys[0], false, "Dana: empty all day sounds restful.", out _, out _);
        Check(mom == said && capital == "Empty all day sounds restful.", "call answer: Mom's label is \"Mom:\", and what follows a label starts with a capital (" + mom + ", " + capital + ")");

        foreach (string raw in new[] { "note: this call, now", "note: this call, now\n", "Dana:", "note: this call, now\nDana:\n" })
        {
            string got = CallAnswered("friend.dm.answer", CallKeys[0], false, raw, out TextVerdict v, out _);
            if (got != null || v != TextVerdict.Empty)
            {
                odd.Add(raw.Replace('\n', '|') + " -> " + got + " (" + v + ")");
            }
        }
        Check(odd.Count == 0, "call answer: a note or a label with nothing under it is refused as an empty answer (" + string.Join("; ", odd) + ")");
        odd.Clear();

        foreach (string raw in new[] { "Alex: I am bored.", "alex : I am bored.", "\"Alex: I am bored.\"", "**Alex:** I am bored.", "„Alex: I am bored.“", "« Alex: I am bored. »",
                     "note: this call, now\nAlex: I am bored.\nDana: " + said, "Dana: Alex: I am bored." })
        {
            string got = CallAnswered("friend.dm.answer", CallKeys[0], false, raw, out TextVerdict v, out _);
            if (got != null || v != TextVerdict.Side)
            {
                odd.Add(raw.Replace('\n', '|') + " -> " + got + " (" + v + ")");
            }
        }
        string momPlayer = CallAnswered(CallKeys[2], null, true, "Noor: I am bored.", out TextVerdict momSide, out _);
        Check(odd.Count == 0 && momPlayer == null && momSide == TextVerdict.Side,
            "call answer: an answer that begins with the player's label speaks for the player and is refused, Mom's too (" + string.Join("; ", odd) + ")");
        odd.Clear();

        foreach (string raw in new[] { "Alex, that sounds restful.", "Dana here, and that sounds restful.", "Danas: an odd word.", "Here is a plan: close early.", said })
        {
            string got = CallAnswered("friend.dm.answer", CallKeys[0], false, raw, out TextVerdict v, out bool mended);
            if (got != raw || v != TextVerdict.Ok || mended)
            {
                odd.Add(raw + " -> " + got + " (" + v + ")");
            }
        }
        Check(odd.Count == 0, "call answer: a name with a comma, a longer word and a colon further on are left as they are (" + string.Join("; ", odd) + ")");
    }

    // Every other card's answer is judged as before, and the pack's words for a call too.
    private static void CallAnswerOthers()
    {
        bool same = true;
        foreach (string raw in new[] { "Dana: that sounds restful.", "Alex: that sounds restful.", "Note: the shop is open." })
        {
            same &= CallAnswered("friend.dm.answer", null, false, raw, out TextVerdict v, out bool mended) == raw && v == TextVerdict.Ok && !mended;
        }
        Check(same, "call answer: a direct message that starts with a name or a note and a colon is judged as before");
        var packQ = new TextQueue();
        var hub = new TextsHub(packQ, new TextQueue()) { Runner = new PretendRunner(), Data = TextIntents.DataV6, Languages = TextLanguages.All, Language = "en", English = true };
        string got = "(none)";
        TextRequest r = TextsAskOf("call:p", "friend.dm.answer", null, w => got = w);
        r.ServiceIntent = CallKeys[0];
        hub.Ask(r, 0);
        packQ.Done(packQ.Take(0.1, true), "Dana: that sounds restful.", 0.5, null);
        hub.Look(0.7);
        Check(got == "Dana: that sounds restful." && !r.ByService, "call answer: the pack's words are never mended (" + got + ")");

        // Your own AI's answer refused: the pack's, asked next, is left as the pack wrote it.
        var serviceQ = new TextQueue();
        packQ = new TextQueue();
        hub = CallHub(packQ, serviceQ, "en");
        got = "(none)";
        r = TextsAskOf("call:f", "friend.dm.answer", null, w => got = w);
        r.ServiceIntent = CallKeys[0];
        CallSay(r, "The shop was empty all day.");
        hub.Ask(r, 0);
        serviceQ.Done(serviceQ.Take(0.1, true), "Alex: I am bored.", 0.5, null);
        hub.Look(0.7);
        TextJob packJob = packQ.Take(0.8, true);
        bool refused = got == "(none)" && packJob != null && hub.Verdicts(TextVerdict.Side) == 1;
        if (packJob != null)
        {
            packQ.Done(packJob, "Dana: that sounds restful.", 0.5, null);
            hub.Look(1.4);
        }
        Check(refused && got == "Dana: that sounds restful." && !r.ByService && r.Source == TextSource.Pack,
            "call answer: a refused answer of your own AI falls back to the pack, whose words stay untouched (" + got + ")");
    }
}
