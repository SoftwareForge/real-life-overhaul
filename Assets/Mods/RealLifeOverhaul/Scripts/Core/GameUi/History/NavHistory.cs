using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.GameUi.History
{
    /// <summary>
    /// The full menu's page history, as a browser has it: pages seen are recorded, Back and Forward move a cursor, and a
    /// page opened from a past one cuts off what lay ahead. The cursor moves only when a page has landed. Game-free.
    /// </summary>
    public sealed class NavHistory
    {
        public const int Max = 50;

        private readonly List<NavStep> _steps = new List<NavStep>();
        private int _target;

        public int Count => _steps.Count;
        public int Cursor { get; private set; }
        public bool Pending { get; private set; }

        /// <summary>The step a Back or Forward is heading for; only meaningful while Pending.</summary>
        public NavStep Target => Pending ? _steps[_target] : default(NavStep);

        public NavStep Current => _steps.Count == 0 ? default(NavStep) : _steps[Cursor];

        public NavStep At(int i) => i >= 0 && i < _steps.Count ? _steps[i] : default(NavStep);

        public void Clear()
        {
            _steps.Clear();
            Cursor = 0;
            _target = 0;
            Pending = false;
        }

        /// <summary>The page now showing. Ignored while a move is under way; a new page cuts off the forward steps.</summary>
        public void Observe(NavStep now)
        {
            if (Pending)
            {
                return;
            }
            if (_steps.Count == 0)
            {
                _steps.Add(now);
                Cursor = 0;
                return;
            }
            if (_steps[Cursor].SameKeys(now))
            {
                _steps[Cursor] = now;
                return;
            }
            _steps.RemoveRange(Cursor + 1, _steps.Count - Cursor - 1);
            _steps.Add(now);
            if (_steps.Count > Max)
            {
                _steps.RemoveAt(0);
            }
            Cursor = _steps.Count - 1;
        }

        /// <summary>Starts a move one step back; false when there is none (the caller closes the menu).</summary>
        public bool BeginBack(out NavStep target)
        {
            return Begin(Cursor - 1, Cursor > 0, out target);
        }

        /// <summary>Starts a move one step forward; false at the end.</summary>
        public bool BeginForward(out NavStep target)
        {
            return Begin(Cursor + 1, Cursor + 1 < _steps.Count, out target);
        }

        private bool Begin(int index, bool ok, out NavStep target)
        {
            if (!ok)
            {
                target = default(NavStep);
                return false;
            }
            _target = index;
            Pending = true;
            target = _steps[index];
            return true;
        }

        /// <summary>The page that really showed: it takes the target's place, even when it is not the page asked for.</summary>
        public void Landed(NavStep landed)
        {
            if (!Pending)
            {
                return;
            }
            _steps[_target] = landed;
            Cursor = _target;
            Pending = false;
        }

        /// <summary>The move is given up; nothing moves.</summary>
        public void Cancel()
        {
            Pending = false;
        }

        /// <summary>The target cannot be reached any more: its entry goes, the move ends.</summary>
        public void Drop()
        {
            if (!Pending)
            {
                return;
            }
            _steps.RemoveAt(_target);
            if (_target < Cursor)
            {
                Cursor--;
            }
            Cursor = Math.Max(0, Math.Min(Cursor, _steps.Count - 1));
            Pending = false;
        }
    }
}
