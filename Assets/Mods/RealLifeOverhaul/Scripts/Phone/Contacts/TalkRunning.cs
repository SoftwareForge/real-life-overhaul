namespace RealLifeOverhaul
{
    /// <summary>
    /// Which call runs with a contact and since which minute, told by the dialog and the contact each of its pages is shown with.
    /// A dialog shows its first page while it is being made, before the game has it: a page with no dialog is a new call's first,
    /// and the dialog seen next with that contact is its own. Game-free (the game's objects are only compared), told by
    /// <see cref="TalkLogGame"/>. COST: two reference comparisons a page.
    /// </summary>
    public sealed class TalkRunning
    {
        private object _dialog;    // the call's, null until a second page shows it
        private object _contact;
        private int _since;

        /// <summary>A page is shown at this minute, with the dialog the game has (null while it is being made) and the contact on the line.</summary>
        public void Page(object dialog, object contact, int minute)
        {
            bool same = dialog != null && ReferenceEquals(_contact, contact) && (_dialog == null || ReferenceEquals(_dialog, dialog));
            _dialog = dialog;
            if (!same)
            {
                _contact = contact;
                _since = minute;
            }
        }

        /// <summary>
        /// The minute the call with <paramref name="contact"/> began, from the dialog and the contact on the line now;
        /// <c>int.MaxValue</c> when none of the pages seen is of a call that runs with them.
        /// </summary>
        public int Since(object dialog, object onLine, object contact)
        {
            bool runs = contact != null && ReferenceEquals(onLine, contact) && ReferenceEquals(_contact, contact) && (_dialog == null || ReferenceEquals(_dialog, dialog));
            return runs ? _since : int.MaxValue;
        }
    }
}
