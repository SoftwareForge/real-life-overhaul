using System;
using System.Collections.Generic;
using Dialogs;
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
