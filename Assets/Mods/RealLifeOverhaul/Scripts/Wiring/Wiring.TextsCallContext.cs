using System;
using System.Collections.Generic;
using Dialogs;
using Entities;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Texts;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The game's side of a call's context for Your own AI (TextCallCard): the budget of the service in use and the talk history of
        /// the contact on the line. Without a service up nothing is built. COST: once a typed message, one pass over at most 100 lines.
        /// </summary>
        internal static class TextsCallContext
        {
            private static readonly List<BuildingRegistration> Owned = new List<BuildingRegistration>(16);
            private static readonly List<SocialThreadLine> Thread = new List<SocialThreadLine>(Contact.MaxMessages);

            /// <summary>
            /// Adds what is true of what the talk is about (TextCallFacts): the birthday spoken of (the friend's they just reminded the player of, else the
            /// speaker's) and the player's businesses the last lines name. A fault here leaves the card without them.
            /// </summary>
            internal static void Facts(TextRequest r, SocialPerson person, IReadOnlyList<SocialCallLine> lines, string asked, string said, string player, string speaker)
            {
                try
                {
                    if (!TextsDirector.Words.ServiceUp)
                    {
                        return;
                    }
                    SocialPhone.Thread(person, Thread);
                    string friend = SocialFollowRules.Reminded(Thread, SocialLife.Day, out int inDays);
                    string birthday = friend != null ? TextCallFacts.Birthday(friend, asked, said, inDays, SocialPlaces.DaysPerYear)
                        : TextCallFacts.Birthday(speaker, asked, said, SocialTalk.BirthdayIn(person), SocialPlaces.DaysPerYear);
                    if (birthday != null)
                    {
                        r.AddServiceFact(birthday);
                    }
                    var newest = new List<string>(lines.Count);
                    for (int i = lines.Count - 1; i >= 0; i--)
                    {
                        newest.Add(lines[i].Words);
                    }
                    Books.Businesses(Owned);
                    var names = new List<string>(Owned.Count);
                    for (int i = 0; i < Owned.Count; i++)
                    {
                        names.Add(Owned[i].BusinessName);
                    }
                    var facts = new List<string>(TextCallFacts.Businesses);
                    TextCallFacts.Owned(names, player, speaker, newest, facts);
                    for (int i = 0; i < facts.Count; i++)
                    {
                        r.AddServiceFact(facts[i]);
                    }
                }
                catch (Exception e)
                {
                    r.ServiceFacts = null;
                    Fault("RLO Texts, a call's facts", e);
                }
                finally
                {
                    Owned.Clear();
                    Thread.Clear();
                }
            }

            /// <summary>Adds what the service's card carries beyond the last lines; a fault here leaves the card those lines.</summary>
            internal static void Add(TextRequest r, IReadOnlyList<SocialCallLine> lines, int callStart, string player, string speaker)
            {
                try
                {
                    TextsHub hub = TextsDirector.Words;
                    if (!hub.ServiceUp)
                    {
                        return;
                    }
                    int tokens = TextCallBudget.Tokens(hub.ServiceProvider, hub.ServiceContext);
                    if (tokens <= 0)
                    {
                        return;
                    }
                    var call = new List<TextSaid>(lines.Count);
                    for (int i = 0; i < lines.Count; i++)
                    {
                        call.Add(new TextSaid(lines[i].Player ? player : speaker, lines[i].Words));
                    }
                    // The contact the call runs with, which the history is kept under (TalkLogGame.Page, Said); none: this call alone.
                    DialogController dialog = DialogController.current;
                    List<TalkLine> log = TalkLogGame.Lines(dialog != null ? dialog.contact : null);
                    TextCallCard.Fill(r, call, SocialComposerRules.CardFrom(call.Count), log, callStart, r.Day, player, speaker, tokens);
                }
                catch (Exception e)
                {
                    r.ServiceHistory = null;
                    Fault("RLO Texts, a call's earlier lines", e);
                }
            }
        }
    }
}
