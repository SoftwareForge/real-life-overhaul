namespace RealLifeOverhaul.GameUi.History
{
    /// <summary>
    /// One page of the full menu as a history step. The four keys say which page it is; person, contact and scroll are
    /// payload that follows the page and never makes a new step. Ids and names only, no game objects. Game-free.
    /// </summary>
    public struct NavStep
    {
        public string App, Address, Tab, StaffTab;   // keys: the app, the BizMan address (null = list), its tab, the My Employees tab
        public string Person, Contact;               // payload: the selected person's id, the open contact's name
        public float Scroll;                         // payload: the scroll position

        /// <summary>True when both steps are the same page (the four keys, compared ordinally).</summary>
        public bool SameKeys(NavStep o)
        {
            return string.Equals(App, o.App, System.StringComparison.Ordinal)
                && string.Equals(Address, o.Address, System.StringComparison.Ordinal)
                && string.Equals(Tab, o.Tab, System.StringComparison.Ordinal)
                && string.Equals(StaffTab, o.StaffTab, System.StringComparison.Ordinal);
        }
    }
}
