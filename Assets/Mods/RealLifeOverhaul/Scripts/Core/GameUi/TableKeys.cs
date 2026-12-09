using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The arrow keys in an app's table (every DataTable of the game-look apps): Up and Down pick the row above or below the
    /// selected one as a click picks it, scrolled into view; held, they step again after a moment (TableKeysRules). Quiet while
    /// a text field has the keys (TypingNow), while the mod's keys are suspended, while the game's help or options are up, and
    /// while the table is not on screen. Each press clears the event system's selection, so the game's own arrow navigation
    /// between buttons never lights or presses another button. A table whose click opens a page is left to the mouse.
    /// Ctrl+A ticks every row shown that may be ticked, or unticks them when all were (DataTable.Marks).
    /// COST: two key reads a frame while the table is on screen, two more on a table with ticks.
    /// </summary>
    public sealed class TableKeys : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For(null, "TableKeys", typeof(TableKeys));

        private static readonly int HotUpdate = HotSpots.Slot("GameUi: TableKeys.Update");

        internal DataTable Table;

        private int _held;          // the direction held: -1 up, +1 down, 0 none
        private float _since;       // real time the key went down
        private float _last;        // real time of the last step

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
            if (Table == null || !Table.isActiveAndEnabled || Keys.Suspended || TypingNow.Now || HelpSystem.IsVisible || Scenes.MainMenu.Options.IsVisible)
            {
                _held = 0;
                return;
            }
            if (Table.Markable != null && Input.GetKeyDown(KeyCode.A) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)))
            {
                Table.FlipMarks();   // Ctrl+A: every row shown that may be ticked (DataTable.Marks)
            }
            bool up = Input.GetKey(KeyCode.UpArrow), down = Input.GetKey(KeyCode.DownArrow);
            int by = up == down ? 0 : up ? -1 : 1;
            float now = Time.unscaledTime;
            if (by == 0)
            {
                _held = 0;
                return;
            }
            if (by != _held)
            {
                _held = by;
                _since = _last = now;
                Step(by);
                return;
            }
            if (TableKeysRules.Repeats(now - _since, now - _last))
            {
                _last = now;
                Step(by);
            }
        }

        private void Step(int by)
        {
            Table.Step(by);
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);   // no button stays lit for the game's own arrow navigation
            }
        }
    }
}
