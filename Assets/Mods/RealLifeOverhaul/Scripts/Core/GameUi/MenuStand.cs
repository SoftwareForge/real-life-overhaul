using Helpers;
using UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// A list window opened from a page of the full menu (BizMan's Departures, its pricing strategy): the list stands on the HUD's
    /// canvas, which the full menu hides, so while the menu is open it is put on the menu's own canvas (same scaler, order 3 over the
    /// HUD's 2, last so over the page) just before it opens, and back on the HUD's from its closing. One for each owner.
    /// </summary>
    public sealed class MenuStand
    {
        private TravelList _stood;   // the list while it stands on the full menu's canvas

        /// <summary>Before <see cref="TravelList.Open"/>: on the menu's canvas while the menu is open, else on the HUD's.</summary>
        public void Stand(TravelList list)
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            bool menu = uis != null && uis.fullMenu != null && uis.fullMenu.canvasGroup != null && global::UI.Smartphone.FullMenu.IsOpen;
            list.MoveTo(menu ? uis.fullMenu.canvasGroup.transform : null);
            _stood = menu ? list : null;
        }

        /// <summary>From the list's closing: back on the HUD's canvas for the next opening.</summary>
        public void PutBack()
        {
            if (_stood != null)
            {
                _stood.MoveTo(null);
                _stood = null;
            }
        }

        /// <summary>A city loaded or unloading: the list it stood is gone with the interface.</summary>
        public void Forget()
        {
            _stood = null;
        }
    }
}
