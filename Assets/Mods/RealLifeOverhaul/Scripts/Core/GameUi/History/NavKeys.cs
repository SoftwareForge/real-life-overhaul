using System;
using System.Globalization;

namespace RealLifeOverhaul.GameUi.History
{
    /// <summary>
    /// The history's words for the game's pages: an address as text and back (street and number, as the mod keys addresses
    /// elsewhere), the names of the game's apps it reads deeper than the app, and when a move has landed. Game-free.
    /// </summary>
    internal static class NavKeys
    {
        // The game's app panels under the full menu's appsContainer are named as its AppName values.
        internal const string BizMan = "BizMan", MyEmployees = "MyEmployees", Contacts = "Contacts", Map = "VoogleMaps";
        internal const string Employees = "Employees", Candidates = "Candidates";   // My Employees' tabs (MyEmployees.CurrentTab)
        internal const char Mark = '#';

        /// <summary>An address as the history keeps it, "street#number"; null without a street.</summary>
        internal static string Address(string street, int number)
        {
            return string.IsNullOrEmpty(street) ? null : street + Mark + number.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>The street and number of a kept address; false for one that is not.</summary>
        internal static bool Split(string key, out string street, out int number)
        {
            street = null;
            number = 0;
            int at = key != null ? key.LastIndexOf(Mark) : -1;
            if (at <= 0 || !int.TryParse(key.Substring(at + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
            {
                return false;
            }
            street = key.Substring(0, at);
            return true;
        }

        /// <summary>
        /// True when the page now showing is where a move was heading: its keys, or, where the business no longer has the tab
        /// (<paramref name="anyTab"/>), its app, business and staff tab with the game's own tab.
        /// </summary>
        internal static bool Reached(NavStep target, NavStep now, bool anyTab)
        {
            if (now.SameKeys(target))
            {
                return true;
            }
            return anyTab && string.Equals(now.App, target.App, StringComparison.Ordinal) && string.Equals(now.Address, target.Address, StringComparison.Ordinal)
                   && string.Equals(now.StaffTab, target.StaffTab, StringComparison.Ordinal);
        }
    }
}
