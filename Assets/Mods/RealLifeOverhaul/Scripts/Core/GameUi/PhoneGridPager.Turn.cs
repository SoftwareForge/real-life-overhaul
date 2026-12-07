using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>The pager's turns: a button's page, a folder opened or closed, the wheel and the More apps button.</summary>
    public sealed partial class PhoneGridPager
    {
        /// <summary>Where a button is in the grid, counted from 1; 0 if it is not one of the apps.</summary>
        public int PlaceOf(Transform button)
        {
            return _apps.IndexOf(button) + 1;
        }

        /// <summary>Turns to the page a button is on, in its folder if it is in one.</summary>
        public void ShowPageOf(Transform button)
        {
            int app = _apps.IndexOf(button);
            if (app < 0 || _aside)
            {
                return;
            }
            int folder = _foldered ? PhoneLayoutRules.FolderOf(_kind[app], _place[app]) : -1;
            if (folder != _open)
            {
                Go(folder);
            }
            int index = _items.IndexOf(button);
            if (index >= 0)
            {
                Turn(PageOf(index));
            }
        }

        /// <summary>A folder's tile: its first page.</summary>
        internal void OpenFolder(int folder)
        {
            if (!_aside && _foldered && folder >= 0 && folder < PhoneLayoutRules.FolderCount && folder != _open)
            {
                Go(folder);
            }
        }

        /// <summary>The Back tile, or the game's cancel key: the home screen again, on the page it was left on.</summary>
        internal void CloseFolder()
        {
            if (_open >= 0)
            {
                Go(-1);
            }
        }

        // To a folder's first page or to the home screen on the page it was left on.
        private void Go(int folder)
        {
            if (_open < 0 && folder >= 0)
            {
                _homePage = _page;
            }
            _page = folder >= 0 ? 0 : _homePage;
            _open = folder;
            Refresh();
            Keys();
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Game UI: " + (_strip ? "the full menu's row" : "the HUD phone") + " shows " + (_open >= 0 ? "the folder " + PhoneLayoutRules.FolderIds[_open] : "the home screen")
                             + ": " + Check() + ".");
            }
        }

        // Only on the HUD phone, and only while a folder of it is open.
        private void Keys()
        {
            bool want = !_strip && _open >= 0 && !_aside;
            if (want && _keys == null)
            {
                _keys = gameObject.AddComponent<PhoneFolderKeys>();
                _keys.Pager = this;
            }
            if (_keys != null && _keys.enabled != want)
            {
                _keys.enabled = want;
            }
        }

        /// <summary>A badge of the mod's changed: the More apps button counts again.</summary>
        public void SetAttention()
        {
            Paint();
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (FrameGuard.Off)
            {
                return;
            }
            try
            {
                Wheel(eventData);
            }
            catch (Exception fault)
            {
                Guard.Fail(FrameGuard, fault);
            }
        }

        // The wheel over the row or its button: one page on or back, stopping at either end.
        internal void Wheel(PointerEventData eventData)
        {
            if (_aside || Pages < 2 || eventData == null || Time.unscaledTime - _lastTurn < 0.15f || Mathf.Abs(eventData.scrollDelta.y) < 0.01f)
            {
                return;
            }
            _lastTurn = Time.unscaledTime;
            Turn(PagerRules.Wheel(_page, Pages, eventData.scrollDelta.y < 0f));
        }

        // The next page, and from the last back to the first.
        private void NextPage()
        {
            if (!_aside)
            {
                Turn(PagerRules.Next(_page, Pages));
            }
        }

        private void Turn(int page)
        {
            page = Mathf.Clamp(page, 0, Pages - 1);
            if (page != _page)
            {
                _page = page;
                Refresh();
            }
        }
    }
}
