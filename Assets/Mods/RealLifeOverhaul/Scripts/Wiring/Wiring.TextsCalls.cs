using System;
using System.Collections.Generic;
using System.Globalization;
using RealLifeOverhaul.Street;
using RealLifeOverhaul.Texts;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// RLO Texts answering what the player types on a call (PersonDialog.Composer), in the person's own voice. Your own AI
        /// has a call's card with the whole call and earlier ones (TextsCallContext), and alone answers for Mom; the pack
        /// answers for a friend or the partner, from data v3's answer card with the call's last lines. Without either the call
        /// keeps its two answers; words that speak of chat (the pack's card is a Flare message's) are not shown. Shown once on
        /// this machine; nothing kept or shared. Nothing per frame: a request per typed message.
        /// </summary>
        public static class TextsCalls
        {
            private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

            internal static void Connect()
            {
                SocialLinks.ComposerWhyNot = WhyNot;
                SocialLinks.CleanTyped = Clean;
                SocialLinks.AnswerTyped = Answer;
                SocialLinks.TextsForget = Forget;
            }

            internal static void Disconnect()
            {
                SocialLinks.ComposerWhyNot = null;
                SocialLinks.CleanTyped = null;
                SocialLinks.AnswerTyped = null;
                SocialLinks.TextsForget = null;
            }

            // Lost touch: what they remembered of the player is not handed to whoever takes their slot (the key is "s:" and the slot).
            private static void Forget(int index)
            {
                try
                {
                    TextsDirector.ForgetPerson("s:" + index.ToString(Inv));
                }
                catch (Exception e)
                {
                    Fault("RLO Texts, a person forgotten", e);
                }
            }

            // Null when the model can answer this person on a call now; otherwise why not.
            private static string WhyNot(SocialPerson person)
            {
                try
                {
                    string intent = Intent(person, out string service);
                    return intent == null ? "nobody the player has met" : TextCallCard.WhyNot(TextsDirector.Words, intent, service, SocialComposerRules.HoldSeconds);
                }
                catch (Exception e)
                {
                    Fault("RLO Texts, a call's composer", e);
                    return "RLO Texts failed (see the log)";
                }
            }

            // The card that answers them: the pack's, with Your own AI's own in service; Mom's is Your own AI's alone, service null.
            private static string Intent(SocialPerson person, out string service)
            {
                service = null;
                if (person == null || !person.Met)
                {
                    return null;
                }
                TextsMapRules.From from = person.IsFamily ? TextsMapRules.From.Mom : person.Together ? TextsMapRules.From.Partner : TextsMapRules.From.Friend;
                string pack = TextsMapRules.Answering(from), call = TextsMapRules.Calling(from);
                service = pack != null ? call : null;
                return pack ?? call;
            }

            private static string Clean(string text) => TextCheck.Typed(text, SocialComposerRules.TypedMost);

            private static bool Answer(SocialPerson person, IReadOnlyList<SocialCallLine> lines, int callStart, Func<bool> wanted, Action<string, string> done, out string why)
            {
                why = null;
                try
                {
                    string intent = Intent(person, out string service);
                    if (intent == null || lines == null || lines.Count == 0 || done == null)
                    {
                        why = "not asked: no card answers them, or nothing was said";
                        return false;
                    }
                    var r = new TextRequest
                    {
                        Use = TextUse.People, Intent = intent, ServiceIntent = service, Key = "call:" + person.Index, Speaker = "s:" + person.Index, Priority = TextPriority.Now,
                        Seconds = SocialComposerRules.HoldSeconds, Day = TextsGame.Day, Wanted = wanted,
                        Spoken = true   // the player waits on the call: with their AI service late, the end of the hold is the pack's
                    };
                    if (person.IsFamily)
                    {
                        TextsPhone.MomWho(person, r.Who);
                    }
                    else
                    {
                        TextsPhone.FriendWho(person, r.Who, person.Together, false);
                    }
                    string player = r.Who.Player, speaker = TextCallAnswer.LabelOf(person.IsFamily ? TextFace.Mom : TextFace.Friend, r.Who), said = null, asked = null;
                    for (int i = SocialComposerRules.CardFrom(lines.Count); i < lines.Count; i++)
                    {
                        r.History.Add(new TextSaid(lines[i].Player ? player : speaker, lines[i].Words));
                        asked = lines[i].Player ? asked : lines[i].Words;
                        said = lines[i].Player ? lines[i].Words : said;
                    }
                    r.Slots.Set(TextIntents.CallSaid, TextIntents.SaidOnCall(said, asked));   // (quoted in the news of the service's card; no card of the pack's has it)
                    TextsCallContext.Add(r, lines, callStart, player, speaker);   // (the service's card only)
                    TextsCallContext.Facts(r, person, lines, asked, said, player, speaker);   // (the service's card only)
                    r.Done = words => Came(r, words, done);
                    TextsMemory.Fill(r, person);
                    TextsMemory.Spoke(r, "call");
                    if (TextsDirector.Words.Ask(r, TextClock.Now))
                    {
                        return true;
                    }
                    why = r.Why;
                    return false;
                }
                catch (Exception e)
                {
                    Fault("RLO Texts, a call's composer", e);
                    why = "RLO Texts failed (see the log)";
                    return false;
                }
            }

            // The card that worded it, for the log: Your own AI's own, else the pack's.
            private static string Card(TextRequest r) => r.Source == TextSource.Service ? TextsHub.ServiceCardOf(r) : r.Intent;

            // The words back, or why none, with whose they are (the AI service's or the pack's).
            private static void Came(TextRequest r, string words, Action<string, string> done)
            {
                if (words != null && StreetCards.Chatty(words))
                {
                    done(null, TextsDirector.Words.From(r.Source) + ": the words speak of chat: \"" + words + "\"");
                    return;
                }
                done(words, words != null ? TextsDirector.Words.From(r.Source) + ", " + Card(r) + ", " + r.Took.ToString("0.00", Inv) + " s"
                                            + (r.ServiceMiss != null ? "; your own AI's words were not used: " + r.ServiceMiss : string.Empty)
                    : r.Why ?? "no words came");
            }
        }
    }
}
