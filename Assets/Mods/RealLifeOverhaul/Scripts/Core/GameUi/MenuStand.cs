using System;
using Helpers;
using UI;
using UnityEngine;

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
        private Action<Transform> _move;   // how its owner moves it there and back (a scene's window, whose kit follows), or null

        /// <summary>The list stands on the full menu's canvas now.</summary>
        public bool OnMenu => _stood != null;

        /// <summary>Before <see cref="TravelList.Open"/>: on the menu's canvas while the menu is open, else on the HUD's.</summary>
        public void Stand(TravelList list)
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            bool menu = uis != null && uis.fullMenu != null && uis.fullMenu.canvasGroup != null && global::UI.Smartphone.FullMenu.IsOpen;
            list.MoveTo(menu ? uis.fullMenu.canvasGroup.transform : null);
            _stood = menu ? list : null;
        }

        /// <summary>As <see cref="Stand(TravelList)"/>, for a list its owner moves (a scene's window, whose kit follows it); <see cref="PutBack"/> moves it back the same way.</summary>
        public void Stand(TravelList list, Action<Transform> move)
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            bool menu = uis != null && uis.fullMenu != null && uis.fullMenu.canvasGroup != null && global::UI.Smartphone.FullMenu.IsOpen;
            move(menu ? uis.fullMenu.canvasGroup.transform : null);
            _stood = menu ? list : null;
            _move = menu ? move : null;
        }

        /// <summary>From the list's closing: back on the HUD's canvas for the next opening.</summary>
        public void PutBack()
        {
            if (_stood != null)
            {
                if (_move != null)
                {
                    _move(null);
                }
                else
                {
                    _stood.MoveTo(null);
                }
                _stood = null;
                _move = null;
            }
        }

        /// <summary>A city loaded or unloading: the list it stood is gone with the interface.</summary>
        public void Forget()
        {
            _stood = null;
            _move = null;
        }
    }
}
