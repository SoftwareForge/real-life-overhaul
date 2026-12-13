using System.Globalization;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// The notes between the history lines of a call's card: where an earlier call starts, and where this one does when an earlier one
    /// stands before it. The card, the call rule and its example (TextServicePrompt) take the words from here. Game-free.
    /// </summary>
    public static class TextCallNotes
    {
        public const string Speaker = "note";                  // who "says" a note's line
        public const string EarlierCall = "an earlier call";   // how every note of an earlier call begins
        public const string ThisCall = "this call, now";       // only on a card that carries an earlier call

        /// <summary>The note of a call so many days ago; today for 0 or less.</summary>
        public static string Earlier(int days)
        {
            return days <= 0 ? EarlierCall + " today" : EarlierCall + ", " + days.ToString(CultureInfo.InvariantCulture) + (days == 1 ? " day ago" : " days ago");
        }
    }
}
