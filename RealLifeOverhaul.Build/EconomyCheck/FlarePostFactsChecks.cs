using System;
using RealLifeOverhaul.Flare;
using RealLifeOverhaul.Texts;
using Talk = RealLifeOverhaul.Flare.FlareTalk;

// What Your own AI's card is told about a city post and a reply (FlareTextsMap.Facts): the weather as it is, the event and its day,
// the candidate, the reaction the game chose; nothing for a topic with no fact; never on the pack's card; the post's own time.
internal static partial class Program
{
    private static void FlarePostFacts()
    {
        PostFactsTopics();
        PostFactsReaction();
        PostFactsCards();
        PostFactsSources();
    }

    private static FlarePost TalkPost(Talk topic, int variant, string tag, string name) =>
        new FlarePost { Source = FlareSource.CityTalk, Author = FlareAuthor.Citizen, Arg = (int)topic * 10 + variant, Topic = tag, Name = name };

    private static string PostFactOf(FlarePost p, string eventName = "Street Food Fair")
    {
        var r = new TextRequest();
        FlareTextsMap.PostFacts(p, r, eventName);
        return r.ServiceFacts == null ? null : string.Join("|", r.ServiceFacts);
    }

    private static void PostFactsTopics()
    {
        Check(PostFactOf(TalkPost(Talk.Weather, 0, "rain", null)) == "weather: rain today" && PostFactOf(TalkPost(Talk.Weather, 1, "sunshine", null)) == "weather: sunshine today",
            "flare post facts: the weather is the real one, rain or sunshine today");
        bool never = true;
        for (int v = 0; v < 3; v++)
        {
            never &= PostFactOf(TalkPost(Talk.Weather, v, "rain", null)) == "weather: rain today" && PostFactOf(TalkPost(Talk.Weather, v, "sunshine", null)) == "weather: sunshine today";
        }
        Check(never && PostFactOf(TalkPost(Talk.Weather, 0, null, null)) == null && PostFactOf(TalkPost(Talk.Weather, 0, "snow", null)) == null,
            "flare post facts: a lovely-day variant written in the rain still says rain; a weather the post does not know adds no fact");
        Check(PostFactOf(TalkPost(Talk.Event, 0, "events", "ev_fair")) == "event: Street Food Fair, today"
              && PostFactOf(TalkPost(Talk.EventTomorrow, 2, "events", "ev_fair")) == "event: Street Food Fair, tomorrow",
            "flare post facts: an event is told by its name and whether it is today or tomorrow");
        Check(PostFactOf(TalkPost(Talk.Event, 0, "events", null), null) == null && PostFactOf(TalkPost(Talk.Event, 0, "events", "ev_fair"), null) == null && PostFactOf(TalkPost(Talk.Event, 0, "events", "ev_fair"), "  ") == null,
            "flare post facts: an event with no name adds no fact");
        Check(PostFactOf(TalkPost(Talk.Election, 1, "election", "Maria Lopez")) == "candidate: Maria Lopez" && PostFactOf(TalkPost(Talk.Election, 1, "election", null)) == null,
            "flare post facts: an election post names its candidate, and none when it has none");
        bool none = true;
        foreach (Talk t in Enum.GetValues(typeof(Talk)))
        {
            if (t == Talk.Weather || t == Talk.Event || t == Talk.EventTomorrow || t == Talk.Election)
            {
                continue;
            }
            none &= PostFactOf(TalkPost(t, 0, "any", "Some Name")) == null;
        }
        Check(none, "flare post facts: crime, roadworks, prices and every other topic add no fact");
        var sheet = new TextSheet();
        var named = new TextRequest();
        FlareTextsMap.PostFacts(TalkPost(Talk.Event, 0, "events", "ev_fair"), named, "5th Avenue Fair");
        TextServiceExtras.Add(named, sheet);
        Check(sheet.Facts.Count == 0, "flare post facts: an event whose name has a digit never reaches the card (no figure of ours)");
        var same = new TextRequest();
        FlareTextsMap.PostFacts(TalkPost(Talk.Weather, 0, "rain", null), same, null);
        FlareTextsMap.PostFacts(TalkPost(Talk.Election, 0, "election", "Maria Lopez"), same, null);
        Check(same.ServiceFacts.Count == 2 && !TextServiceExtras.HasDigit(same.ServiceFacts[0]) && !TextServiceExtras.HasDigit(same.ServiceFacts[1]),
            "flare post facts: the words themselves have no digit");
    }

    private static void PostFactsReaction()
    {
        string[] words = { "agrees", "is kind", "finds it funny", "doubts it", null, "loves it", "asks a question" };
        bool each = true;
        for (int k = 0; k < words.Length; k++)
        {
            string got = FlareTextsMap.ReactionFact((FlareReplyKind)k);
            each &= words[k] == null ? got == null : got == "reaction: " + words[k];
        }
        Check(each && FlareTextsMap.ReactionFact((FlareReplyKind)99) == null,
            "flare post facts: a reply's reaction is agrees, is kind, finds it funny, doubts it, loves it or asks a question; the pile-on and an unknown kind none");
    }

    // The pack's prompt stays the contract's with the facts set; the service's card carries them on its facts line.
    private static void PostFactsCards()
    {
        var packQ = new TextQueue();
        var hub = new TextsHub(packQ) { Runner = new PretendRunner(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { } };
        TextRequest r = TextsAskOf("postfacts:pack", "citizen.post.weather", null, w => { });
        r.Slots.Set("district", "Midtown");
        FlareTextsMap.PostFacts(TalkPost(Talk.Weather, 1, "rain", null), r, null);
        hub.Ask(r, 0);
        TextJob job = packQ.Take(0.1, true);
        TextIntent intent = TextIntents.Find("citizen.post.weather", null, TextIntents.DataV6);
        var sheet = new TextSheet();
        TextIntents.Build(intent, r.Who, r.Slots, r.History, sheet);
        TextsHub.Finish(intent, sheet, TextLanguages.English, r.Memory, r.Day, false);
        Check(job != null && job.Prompt == TextCard.ChatMl(sheet, TextCard.SystemSix) && !job.Prompt.Contains("rain today"),
            "flare post facts: the pack's prompt for a weather post is the contract's byte for byte, the fact not on it");
        var serviceQ = new TextQueue();
        var both = new TextsHub(new TextQueue(), serviceQ)
        {
            Runner = new PretendRunner(), Service = new PretendService(), Data = TextIntents.DataV6, Languages = new[] { "en" }, Language = "en", Detailed = () => false, LineLog = s => { }
        };
        TextRequest s = TextsAskOf("postfacts:service", "citizen.post.weather", null, w => { });
        s.Slots.Set("district", "Midtown");
        FlareTextsMap.PostFacts(TalkPost(Talk.Weather, 1, "rain", null), s, null);
        both.Ask(s, 0);
        TextJob service = serviceQ.Take(0.1, true);
        Check(service != null && service.Card.Contains("weather: rain today"), "flare post facts: the AI service's card carries the weather fact");
    }

    private static void PostFactsSources()
    {
        string facts = TextsSource("Social/Flare/FlareTextsMap.Facts.cs"), texts = TextsFlareSource(), live = TextsSource("Social/Flare/FlareText.Live.cs");
        Check(!facts.Contains("UnityEngine") && !facts.Contains("Localizor") && !facts.Contains("FlareText.") && !facts.Contains("FlareBridges") && !facts.Contains("using System.Linq") && facts.Contains("namespace RealLifeOverhaul.Flare"),
            "flare post facts sources: the fact words are game-free (the director hands in the event's name)");
        int post = texts.IndexOf("private TextRequest PostRequest(", StringComparison.Ordinal);
        int talk = post >= 0 ? texts.IndexOf("case FlareSource.CityTalk:", post, StringComparison.Ordinal) : -1;
        int review = talk >= 0 ? texts.IndexOf("case FlareSource.Review:", talk, StringComparison.Ordinal) : -1;
        int reply = post >= 0 ? texts.IndexOf("case FlareSource.Reply:", post, StringComparison.Ordinal) : -1;
        int words = reply >= 0 ? texts.IndexOf("citizen.reply.words\"", reply, StringComparison.Ordinal) : -1;
        int other = words >= 0 ? texts.IndexOf("else if (r.Intent.StartsWith(", words, StringComparison.Ordinal) : -1;
        Check(talk > 0 && review > talk && texts.IndexOf("FlareTextsMap.PostFacts(p, r, ", talk, StringComparison.Ordinal) > talk && texts.IndexOf("FlareTextsMap.PostFacts(p, r, ", talk, StringComparison.Ordinal) < review
              && texts.IndexOf("FlareText.Named(p.Name)", talk, StringComparison.Ordinal) > talk && texts.IndexOf("FlareText.Named(p.Name)", talk, StringComparison.Ordinal) < review
              && words > reply && other > words && texts.IndexOf("FlareTextsMap.ReactionFact((FlareReplyKind)p.Arg)", words, StringComparison.Ordinal) > words
              && texts.IndexOf("FlareTextsMap.ReactionFact((FlareReplyKind)p.Arg)", words, StringComparison.Ordinal) < other && texts.IndexOf("ReactionFact", other, StringComparison.Ordinal) < 0,
            "flare post facts sources: a city post gets its facts, a reply's words its reaction, and no other reply a reaction fact");
        int official = post >= 0 ? texts.IndexOf("case FlareSource.Official:", post, StringComparison.Ordinal) : -1;
        int answer = official >= 0 ? texts.IndexOf("case FlareSource.Answer:", official, StringComparison.Ordinal) : -1;
        int business = answer >= 0 ? texts.IndexOf("case FlareSource.BusinessPost:", answer, StringComparison.Ordinal) : -1;
        int end = business >= 0 ? texts.IndexOf("private TextRequest Use(", business, StringComparison.Ordinal) : -1;
        int tycoon = business >= 0 ? texts.IndexOf("if (p.Author != FlareAuthor.Business", business, StringComparison.Ordinal) : -1;
        Check(official > talk && answer > official && texts.IndexOf("r.Who.When = WhenAt(p.At);", official, StringComparison.Ordinal) is int o && o > official && o < answer
              && end > tycoon && tycoon > business && texts.IndexOf("r.Who.When = WhenAt(p.At);", tycoon, StringComparison.Ordinal) is int b && b > tycoon && b < end
              && texts.IndexOf("Citizen(p.Who, r, TextUse.Replies, p.At)", reply, StringComparison.Ordinal) > reply && texts.IndexOf("Citizen(p.Who, r, TextUse.Posts, p.At)", talk, StringComparison.Ordinal) > talk
              && texts.IndexOf("Citizen(p.Who, r, TextUse.Posts, p.At)", review, StringComparison.Ordinal) > review && texts.Contains("WhenAt(at)"),
            "flare post facts sources: a post's card has its own time (a citizen's, an official's, a business's), not the time it was asked");
        Check(live.Contains("internal static string Named(string name)") && !live.Contains("private static string Named("),
            "flare post facts sources: the director can name the event");
        // the guard fails on a breaking variant
        string brokenWhen = texts.Replace("r.Who.When = WhenAt(p.At);", "r.Who.When = When();");
        Check(!(brokenWhen.IndexOf("r.Who.When = WhenAt(p.At);", StringComparison.Ordinal) > 0), "flare post facts sources: the guard catches a post asked with the time of the ask");
        Check((facts + " FlareText.Named(x)").Contains("FlareText.") && (facts + " UnityEngine").Contains("UnityEngine"), "flare post facts sources: the guard catches a game call in the fact words");
    }
}
