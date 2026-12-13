using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Texts;

// What made Your own AI's calls read wrong on the owner's save (day 205 and 206), each held here: a short answer taken as one to an older question, an old
// call's days and sentences taken up as today's, the game's menu and the answering machine read as talk, and a question the player can never answer.
internal static partial class Program
{
    private static void TextCallQualityChecks()
    {
        CallQualityNews();
        CallQualityEarlier();
        CallQualityFacts();
        CallQualityReminded();
        CallQualityFresh();
        CallQualityHub();
    }

    private static void CallQualityNews()
    {
        Check(TextIntents.SaidOnCall("Kind of", "So, GM Electronics CH. Is it making you rich yet?")
              == "you said \"So, GM Electronics CH. Is it making you rich yet?\" and they answered \"Kind of\"",
            "call quality: the news tells the question a short answer is to");
        Check(TextIntents.SaidOnCall("Yes", "She said \"no\".") == "you said \"She said 'no'.\" and they answered \"Yes\"" && TextIntents.SaidOnCall("Yes", " ") == "they just said \"Yes\""
              && TextIntents.SaidOnCall(" ", "Well?") == null,
            "call quality: double quotes in either line are single, no line before the words leaves the words alone, and no words no card");
    }

    private static void CallQualityEarlier()
    {
        var log = new List<TalkLine>
        {
            FillLine(4, 600, false, "How is work?"), FillLine(4, 600, true, "The oldest."),
            FillLine(5, 600, false, "Days until I'm a year older: 5."), FillLine(5, 600, true, "Why?"),
            FillLine(6, 600, false, "It rings out. Dana must be asleep."),
            FillLine(7, 600, false, "\"Hi, it's Dana. Leave a message.\""), FillLine(7, 700, false, "How is the shop?"), FillLine(7, 700, true, "\"Busy\" is the word."),
            FillLine(7, 700, false, "\"Sure. What is it?\""), FillLine(8, 600, false, "Coffee at five."), FillLine(9, 600, true, "Hello."), FillLine(9, 600, false, "\u201EKlar. Worum geht es?\u201C")
        };
        string rows = FillRows(Filled(FillCall(2), 0, log, 4000));
        Check(TextCallCard.EarlierCalls == 3 && rows == "note: an earlier call, 5 days ago|Dana: Days until I'm a year older: 5.|Alex: Why?|note: an earlier call, 3 days ago|Dana: How is the shop?|Alex: \"Busy\" is the word.|"
              + "note: an earlier call, 1 day ago|Alex: Hello.|note: this call, now",
            "call quality: the last three calls the player spoke on; one that rang out, the answering machine and the menu's quoted lines are left out (" + rows + ")");
    }

    private static void CallQualityFacts()
    {
        string On(int days) => TextCallFacts.Birthday("Priya", "How are you?", "When is your birthday?", days, 60);
        Check(On(0) == "Priya's birthday is today" && On(1) == "Priya's birthday is tomorrow" && On(5) == "Priya's birthday is in five days" && On(14) == "Priya's birthday is in fourteen days"
              && On(30) == "Priya's birthday is weeks away" && On(59) == "Priya's birthday was yesterday" && On(55) == "Priya's birthday was five days ago" && On(45) == "Priya's birthday is weeks away",
            "call quality: the birthday is told as it is, before and after the day, in words");
        Check(TextCallFacts.Birthday("Priya", "How are you?", "Fine.", 1, 60) == null && TextCallFacts.Birthday("Priya", "Days until I'm a year older: 5.", "Why?", 5, 60) != null
              && TextCallFacts.Birthday("Priya", null, "Wann ist dein Geburtstag?", 5, 60) != null && TextCallFacts.Birthday("Priya", null, null, 1, 60) == null,
            "call quality: only when the talk is of a birthday, so it is never brought up by the card");
        bool words = true;
        for (int d = 0; d < 60; d++)
        {
            string fact = On(d);
            words &= fact.Length <= TextServiceExtras.ItemMost && !TextServiceExtras.HasDigit(fact);
        }
        Check(words, "call quality: the fact carries no figure, so the card keeps it whole");

        var names = new[] { "Threads II", "Threads III", "Petal and Thorn", "GM Gym", "The Very Long Name of a Flower Shop on the Corner" };
        string Facts(params string[] lines)
        {
            var into = new List<string>();
            TextCallFacts.Owned(names, "Michael", "Priya", lines, into);
            return string.Join("|", into);
        }
        Check(Facts("Fine.", "How's Threads III doing?") == "Threads III is Michael's own business, Priya has no part in it" && Facts("Fine.", "Hello.") == string.Empty
              && Facts("The Very Long Name of a Flower Shop on the Corner?") == "The Very Long Name of a Flower Shop on the Corner is Michael's own business"
              && Facts("petal and thorn is full", "How's GM Gym? And Threads II?") == "Petal and Thorn is Michael's own business, Priya has no part in it|Threads II is Michael's own business, Priya has no part in it",
            "call quality: a business the call names is told to be the player's alone, whole names only, the newest line first, two at most");
    }

    // Mom's word about a friend's birthday: the call is about the friend, never about Mom's own day.
    private static void CallQualityReminded()
    {
        const string mom = "reallife_social_text_birthday_mom_2", other = "reallife_social_text_news_1";
        var ben = new Dictionary<string, string> { { "name", "Ben Shah" } };
        SocialThreadLine On(int day, string key, Dictionary<string, string> data, bool player = false) => new SocialThreadLine(key, data, day * 1440 + 600, player);
        string Who(int today, params SocialThreadLine[] thread)
        {
            string name = SocialFollowRules.Reminded(thread, today, out int inDays);
            return name == null ? "none" : TextCallFacts.Birthday(name, "Don't forget that birthday.", "Thank you.", inDays, 60);
        }
        Check(Who(9, On(9, mom, ben)) == "Ben Shah's birthday is tomorrow" && Who(10, On(9, mom, ben), On(10, other, null)) == "Ben Shah's birthday is today",
            "call quality: a call after Mom's reminder tells the friend's birthday, tomorrow the day it came and today the day after");
        Check(Who(11, On(9, mom, ben)) == "none" && Who(8, On(9, mom, ben)) == "none" && Who(9) == "none" && SocialFollowRules.Reminded(null, 9, out _) == null
              && Who(9, On(9, other, ben), On(9, mom, ben, true)) == "none" && Who(9, On(9, mom, null)) == "none" && Who(9, On(9, mom, new Dictionary<string, string>())) == "none"
              && Who(9, On(9, mom, ben), On(9, mom, new Dictionary<string, string> { { "name", "Ana Ruiz" } })) == "Ana Ruiz's birthday is tomorrow",
            "call quality: an old reminder, another text, the player's own and one without a name tell nobody's, and the newest reminder counts");
        Check(ModSource(@"Social\SocialFollowCatalogue.cs").Contains("S(SocialFollowRules.ReminderId, ") && SocialFollowCatalogue.Of(mom)?.Id == SocialFollowRules.ReminderId
              && ModSource(@"Wiring\Wiring.TextsCallContext.cs").Contains("friend != null ? TextCallFacts.Birthday(friend, asked, said, inDays, "),
            "call quality: the reminder's subject is the one the call's facts look for");
    }

    private static void CallQualityFresh()
    {
        var history = new List<TextSaid>
        {
            new TextSaid("Priya", "How's Threads II doing? I walked past and it looked busy."), new TextSaid("Michael", "I think I will sell the van."),
            new TextSaid("Priya", "Yesterday was so good. When are we doing it again?"), new TextSaid("Priya", "How are you?")
        };
        string Of(string words) => TextCallFresh.Of(words, history, "Priya");
        Check(Of("Chewing with an open mouth is the worst. By the way, how's Threads II doing? I walked past and it looked busy.") == "Chewing with an open mouth is the worst.",
            "call quality: a sentence of an old call written again is left out, also with words put in front");
        Check(Of("That is a start. When are we doing it again?") == "That is a start." && Of("When are we doing it again?") == string.Empty,
            "call quality: the speaker's own question from this call is not asked twice, and an answer that is only that is none");
        Check(Of("You will sell the van, then. I think I will sell the van.") == "You will sell the van, then. I think I will sell the van.",
            "call quality: words of the player's are not a repeat of the speaker's");
        Check(Of("Good for you. What will you do with the money?") == "Good for you." && Of("What will you do with the money?") == "What will you do with the money?"
              && Of("What money? That is news to me.") == "What money? That is news to me.",
            "call quality: a question at the end is left out, one that is the whole answer or is answered by the speaker stays");
        string same = "Lovely, 4.5 stars is a lot. How are you, by the way, I mean it.";
        Check(ReferenceEquals(Of(same), same) && Of(null) == null && Of(string.Empty) == string.Empty && TextCallFresh.Of(same, null, "Priya") == same,
            "call quality: an answer with nothing to leave out is the same string; short phrases and a point in a number are no repeat and no end");
    }

    // Through the hub: the repeat is taken off before the check, and an answer that is only a repeat is refused.
    private static void CallQualityHub()
    {
        string Got(string raw)
        {
            var serviceQ = new TextQueue();
            TextsHub hub = CallHub(new TextQueue(), serviceQ, "en");
            string got = "(waiting)";
            TextRequest r = TextsAskOf("call:q", CallKeys[2], null, w => got = w, TextPriority.Now, SocialComposerRules.HoldSeconds);
            r.Spoken = true;
            CallMom(r.Who);
            r.AddServiceLine("Mom", "Is the new oven still making that noise?");
            CallSay(r, "I am tired.");
            hub.Ask(r, 0);
            serviceQ.Done(serviceQ.Take(0.1, true), raw, 0.5, null);
            hub.Look(0.7);
            return got;
        }
        string cut = Got("Then go to bed early tonight, love. Is the new oven still making that noise?"), none = Got("Is the new oven still making that noise?");
        Check(cut == "Then go to bed early tonight, love." && none == null, "call quality, the hub: the repeat is off before the words are checked, and nothing but a repeat is refused (" + cut + " / " + none + ")");
    }
}
