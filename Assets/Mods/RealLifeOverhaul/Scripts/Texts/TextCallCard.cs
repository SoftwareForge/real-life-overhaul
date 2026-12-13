using System.Collections.Generic;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// What only Your own AI's card of a call carries ahead of the last lines the pack's has too: the rest of this call and the
    /// contact's earlier calls (<see cref="TalkCalls"/>), as far as the service's budget goes (<see cref="TextCallBudget"/>), each under
    /// its note (<see cref="TextCallNotes"/>). Game-free. COST: one pass over the contact's kept lines a typed message.
    /// </summary>
    public static class TextCallCard
    {
        private const int CharsAToken = 4;     // as TalkCalls.Tokens counts
        private const int LineExtra = 5;       // what the card writes around a line: the break, two spaces, and ": " after the name

        /// <summary>
        /// Puts into <see cref="TextRequest.ServiceHistory"/> the earlier calls, oldest first, then this call's lines before
        /// <paramref name="cardFrom"/> (the ones from there on are the request's History). This call goes first in the budget, its
        /// newest lines kept when they do not all fit, and the earlier calls get what is left; nothing for no tokens.
        /// </summary>
        public static void Fill(TextRequest r, IReadOnlyList<TextSaid> call, int cardFrom, IReadOnlyList<TalkLine> log, int callStart, int today, string player, string speaker, int tokens)
        {
            if (tokens <= 0)
            {
                return;
            }
            // The call comes with its last SocialComposerRules.LinesKept lines: older ones were dropped there and leave no trace here.
            int left = tokens * CharsAToken, from = cardFrom;
            while (from > 0 && Cost(call[from - 1].Who, call[from - 1].Said) <= left)
            {
                from--;
                left -= Cost(call[from].Who, call[from].Said);
            }
            if (from == 0)   // a line of this call left off: an earlier call before it would hide the gap
            {
                Earlier(r, log, callStart, today, player, speaker, left);
            }
            for (int i = from; i < cardFrom; i++)
            {
                r.AddServiceLine(call[i].Who, call[i].Said);
            }
        }

        // The newest earlier calls that fit the characters left with their notes and names, and the note that this call begins.
        private static void Earlier(TextRequest r, IReadOnlyList<TalkLine> log, int callStart, int today, string player, string speaker, int left)
        {
            List<TalkCall> calls = TalkCalls.Earlier(log, callStart, left / CharsAToken);   // by their words alone: the notes and names are taken off below
            int first = calls.Count;
            left -= Cost(TextCallNotes.Speaker, TextCallNotes.ThisCall);
            for (int k = calls.Count - 1; k >= 0; k--)
            {
                left -= Cost(TextCallNotes.Speaker, Note(calls[k], today));
                for (int i = calls[k].From; i < calls[k].From + calls[k].Count; i++)
                {
                    left -= Cost(log[i].Mine ? player : speaker, log[i].Text);
                }
                if (left < 0)
                {
                    break;
                }
                first = k;
            }
            if (first == calls.Count)
            {
                return;
            }
            for (int k = first; k < calls.Count; k++)
            {
                r.AddServiceLine(TextCallNotes.Speaker, Note(calls[k], today));
                for (int i = calls[k].From; i < calls[k].From + calls[k].Count; i++)
                {
                    r.AddServiceLine(log[i].Mine ? player : speaker, log[i].Text);
                }
            }
            r.AddServiceLine(TextCallNotes.Speaker, TextCallNotes.ThisCall);
        }

        private static string Note(TalkCall call, int today) => TextCallNotes.Earlier(today - TalkLogRules.DayOf(call.Minute));

        // A line's characters on the card.
        private static int Cost(string who, string said) => LineExtra + (who?.Length ?? 0) + (said?.Length ?? 0);

        /// <summary>
        /// Null when a call's typed words can be answered within the hold: by Your own AI with its call card, or with the request's own
        /// card; otherwise why not. <paramref name="serviceIntent"/> null where the two are one (Mom, whom the pack has no card for).
        /// </summary>
        public static string WhyNot(TextsHub hub, string intent, string serviceIntent, double hold)
        {
            if (serviceIntent != null && hub.WhyNot(TextUse.People, false, serviceIntent, null, TextPriority.Now, false, hold) == null)
            {
                return null;
            }
            return hub.WhyNot(TextUse.People, false, intent, null, TextPriority.Now, false, hold);
        }
    }
}
