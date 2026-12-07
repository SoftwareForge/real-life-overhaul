using System;
using UnityEngine;

namespace RealLifeOverhaul.GameUi.History
{
    /// <summary>
    /// Back and Forward over the full menu's pages, as a browser has them, on two keys of the mod's (the mouse's side buttons
    /// by default). While the menu is open the page showing is recorded each frame (<see cref="NavHistory"/>); a key opens the
    /// page before or after (<see cref="NavGame"/>), and the cursor moves once that page has landed. Back at the start closes
    /// the menu as Escape does. Kept while the menu is closed; cleared by a load and by the option off.
    /// COST: menu closed, a few static reads a frame; open, a few field reads and two key reads.
    /// </summary>
    public sealed class NavDirector : MonoBehaviour
    {
        // A guard of its own (no feature): faults here switch off Back and Forward only, never the rest of the phone.
        private static readonly FeatureGuard FrameGuard = Guard.For(null, "NavDirector", typeof(NavDirector));

        private const float LandAfter = 2f;   // s with no question up: the page then showing counts as landed (a move the game took elsewhere)

        private readonly NavHistory _history = new NavHistory();
        private Action _back, _forward;   // made once: the moves, run at once or on BizMan's yes
        private object _save;             // the save the pages are of
        private NavStep _from;            // the page a move started from: ending there after LandAfter is no landing
        private float _waited;            // s a move has waited for its page with no question up
        private bool _blockedBefore;      // the last frame was blocked: a press the help or a question took then is not taken again

        private void Awake()
        {
            _back = () => Go(true);
            _forward = () => Go(false);
        }

        private void OnDestroy()
        {
            Forget();
        }

        private static readonly int HotUpdate = HotSpots.Slot("GameUi: NavDirector.Update");
        private void Update()
        {
            using var hotSpot = HotSpots.Time(HotUpdate);
            if (FrameGuard.Off)
            {
                enabled = false;
                return;
            }
            try
            {
                OnUpdate();
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        private void OnUpdate()
        {
            if (!Settings.NavHistory || !NavGame.Ready)
            {
                Forget();
                return;
            }
            object save = NavGame.Save();
            if (!ReferenceEquals(save, _save))
            {
                _save = save;
                Forget();   // another save, or none: the pages were the last one's
            }
            if (save == null || !NavGame.MenuOpen())
            {
                Stop();
                return;
            }
            bool blocked = NavGame.Blocked();
            NavGame.Follow();   // the rest of a move first, then the page as it now is
            if (NavGame.Measure(out NavStep now))
            {
                Track(now, blocked);
            }
            else if (_history.Pending && Late(blocked))
            {
                GiveUp();   // no page to be read (an app's panel gone): the move ends where it is, the keys work again
            }
            bool back = Keys.Down(KeyAction.HistoryBack);
            if ((back || Keys.Down(KeyAction.HistoryForward)) && !blocked && !_blockedBefore && !_history.Pending)
            {
                Press(back);
            }
            _blockedBefore = blocked;
        }

        // The page showing is recorded while no move is under way; a move lands on its page, or after LandAfter where it is.
        private void Track(NavStep now, bool blocked)
        {
            if (!_history.Pending)
            {
                _history.Observe(now);
                return;
            }
            if (NavGame.Reached(_history.Target, now))
            {
                Land(now);
                return;
            }
            if (!Late(blocked))
            {
                return;
            }
            if (now.SameKeys(_from))
            {
                GiveUp();   // still the page it started from (the game's own question said No, an app refused to open): the target's entry stays
                return;
            }
            NavGame.Abandon();   // nothing of the move may change the page once it has counted as landed
            Land(now);
        }

        // True once a move has waited LandAfter, counted only while nothing blocks (a question up).
        private bool Late(bool blocked)
        {
            if (!blocked)
            {
                _waited += Time.unscaledDeltaTime;
            }
            return _waited >= LandAfter;
        }

        private void GiveUp()
        {
            NavGame.Abandon();
            _history.Cancel();
            _waited = 0f;
        }

        private void Land(NavStep now)
        {
            _history.Landed(now);
            _waited = 0f;
        }

        // Back at the start closes the menu (CloseFullMenu asks BizMan's question itself); a move asks it first.
        private void Press(bool back)
        {
            if (back ? _history.Cursor == 0 : _history.Cursor + 1 >= _history.Count)
            {
                if (back)
                {
                    NavGame.Close();
                }
                return;
            }
            Action go = back ? _back : _forward;
            if (!NavGame.AskUnsaved(go))
            {
                go();
            }
        }

        // Also a callback of the game's question box: guarded as one.
        private void Go(bool back)
        {
            try
            {
                Move(back);
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        // The only place a move begins, so a No to BizMan's question leaves the history as it was.
        private void Move(bool back)
        {
            if (this == null || !isActiveAndEnabled || _history.Pending || !NavGame.Ready)
            {
                return;   // the answer came after the city, the option or another move
            }
            for (int tries = 0; tries < 2; tries++)   // a page that cannot be opened any more is dropped, and the next one tried once
            {
                _from = _history.Current;
                bool begun = back ? _history.BeginBack(out NavStep target) : _history.BeginForward(out target);
                if (!begun)
                {
                    if (back)
                    {
                        NavGame.Close();   // nothing left behind
                    }
                    return;
                }
                switch (NavGame.Restore(target))
                {
                    case RestoreResult.Started:
                        _waited = 0f;
                        return;
                    case RestoreResult.Unreachable:
                        _history.Drop();
                        break;
                    default:
                        _history.Cancel();
                        return;
                }
            }
        }

        // The menu closed: a move under way ends there, the pages stay.
        private void Stop()
        {
            if (_history.Pending)
            {
                _history.Cancel();
                NavGame.Abandon();
            }
            _waited = 0f;
            _blockedBefore = false;
        }

        private void Forget()
        {
            if (_history.Count > 0 || _history.Pending)
            {
                _history.Clear();
                NavGame.Abandon();
            }
            _waited = 0f;
            _blockedBefore = false;
        }
    }
}
