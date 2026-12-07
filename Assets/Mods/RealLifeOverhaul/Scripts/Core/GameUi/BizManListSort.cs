using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BAModAPI;
using RealLifeOverhaul.BizPace;
using UI;
using UI.Load;
using UI.Smartphone;
using UI.Smartphone.Apps.BizMan;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// BizMan's business list sorted again by the head the game still shows (a base-game bug): an open, a filter and the
    /// search refill the rows without their sort (BaseFilteredScrollerController.SetData), while BaTable keeps the head's
    /// arrow. Each refill is heard on the game's own onDataChanged, and when the rows do not follow the arrow they are sorted
    /// there and then by the game's own sort with no flip (BaTable.ChangeSortOrder(head, false): the state a player's press
    /// leaves, minus the flip), so no frame shows them unsorted. A game without that call gets the head pressed as a click
    /// presses it instead, at most twice a refill, once the refill settled (the open's at the next frame, a filter's or the
    /// search's 0.3 s after the last). Either sorts in place (no SetData, no onDataChanged), and a refill heard during it is
    /// never counted (BizManListSortRules). Neither touches the search field's focus or caret (nothing is selected; only the
    /// rows reload), so it runs while the player types too. Works with the RLO interface on or off: the kit only mirrors the
    /// game's rows and arrows, and draws again after a sort (<see cref="Presses"/>).
    /// COST: no Update; a real-time timer (a tenth of a second until the city's list is heard, then a second; a reference
    /// comparison); a refill, one key a row and the game's sort when they are out of order; a time comparison a frame only
    /// while a refill settles for a press.
    /// </summary>
    public sealed class BizManListSort : MonoBehaviour
    {
        internal static readonly FeatureGuard Kept = Guard.For(null, "BizManListSort", typeof(BizManListSort));

        public static IModLogger Logger;

        /// <summary>The sorts and presses so far: the kit's portfolio folds it into what makes it draw again.</summary>
        public static int Presses;

        private static readonly List<object> Keys = new List<object>(64);
        private static bool _off;         // a piece of the game's missing: off until the next city
        private static bool _canResort = true;   // the game's own sort is there (false for good once found missing)
        private static bool _sorting;     // the keeper's own sort or press under way
        private static bool _opening;     // the list was switched on: its next refill is the open's
        private static float _last;       // when the last refill was heard (real time)
        private static BizManList _list;
        private static BusinessScrollerController _shops;
        private static BizManListSortMark _mark;
        private static Action _heard;     // Refilled, guarded, as handed to the game

        private static bool Unhooked => ReferenceEquals(_shops, null) && !_off && !Kept.Off;

        private void Awake()
        {
            StartCoroutine(Guard.Routine(Tick()));
        }

        private void OnDestroy()
        {
            Unhook();
            _list = null;
        }

        // A tenth of a second of real time until the city's list is heard (a quick first open is caught), then a second.
        private IEnumerator Tick()
        {
            var soon = new WaitForSecondsRealtime(0.1f);
            var wait = new WaitForSecondsRealtime(1f);
            while (true)
            {
                yield return Unhooked ? soon : wait;
                try
                {
                    Step();
                }
                catch (Exception e)
                {
                    Guard.Fail(Kept, e, this);   // the timer goes on: a run of faults switches it off
                }
            }
        }

        private void Step()
        {
            if (Kept.Off)
            {
                Unhook();
                return;
            }
            if (SaveGameManager.Current == null || LoadScene.isLoading)
            {
                return;
            }
            UIs uis = InstanceBehavior<UIs>.Instance;
            BizManList list = uis != null && uis.fullMenu != null && uis.fullMenu.bizMan != null ? uis.fullMenu.bizMan.list : null;
            if (list == null || ReferenceEquals(list, _list))
            {
                return;
            }
            Unhook();
            _list = list;
            _off = false;
            Hook(list);
        }

        private static void Hook(BizManList list)
        {
            var shops = GameContract.BizShops.Field?.GetValue(list) as BusinessScrollerController;
            if (shops == null || shops.transform.Find("Headers") == null)
            {
                _off = true;
                UiClone.Fallback("BizMan's business list is not built as expected, so its sort is not kept when its rows are filled again");
                return;
            }
            _shops = shops;
            _heard ??= Guard.Wrap(Refilled);
            shops.onDataChanged += _heard;
            _mark = list.GetComponent<BizManListSortMark>() ?? list.gameObject.AddComponent<BizManListSortMark>();
            if (list.isActiveAndEnabled && shops.data.Count > 0)
            {
                Refilled();   // heard while the list was already open: its rows as they are now
            }
        }

        private static void Unhook()
        {
            if (!ReferenceEquals(_shops, null) && _heard != null)
            {
                _shops.onDataChanged -= _heard;
            }
            _shops = null;
            _mark = null;
        }

        /// <summary>The list switched on: its next refill is the open's.</summary>
        internal static void Opened()
        {
            _opening = true;
        }

        // The game refilled the rows (an open, a filter, the search, a row taken out), or a mod reported it: sorted again at
        // once by the game's sort, or the press put off until the refills settle.
        private static void Refilled()
        {
            if (_off || !BizManListSortRules.Counts(_sorting))
            {
                return;
            }
            _last = Time.unscaledTime;
            if (BizManListSortRules.Waits(_canResort))
            {
                if (_mark != null)
                {
                    _mark.Wait();
                }
                return;
            }
            _opening = false;
            if (_list != null && _list.isActiveAndEnabled && !Kept.Off)
            {
                Keep();
            }
        }

        /// <summary>On the list's own object: once the last refill settled, its head pressed again if the rows do not follow it.</summary>
        internal static IEnumerator Settle(BizManListSortMark mark)
        {
            yield return null;   // the refill's own frame done
            while (!BizManListSortRules.Settled(Time.unscaledTime, _last, _opening))
            {
                yield return null;
            }
            mark.Done();
            _opening = false;
            if (!_off && !Kept.Off && _list != null && _list.isActiveAndEnabled && _shops != null)
            {
                Keep();
            }
        }

        private static readonly int BizKeep = HotSpots.Slot("Core: BizManListSort.Keep");

        private static void Keep()
        {
            using var timed = BizPaceWatch.Time(BizKeep);   // a step of BizMan's list being filled (BizPace)
            Transform heads = _shops.transform.Find("Headers");
            if (heads == null)
            {
                return;
            }
            string wanted = Arrow(heads, out bool wantedDown);
            if (wanted == null || !Read(_shops.data, wanted))
            {
                Keys.Clear();
                return;   // no arrow, or a head whose key is not known: left as the game has it
            }
            Button head = heads.Find(wanted).GetComponent<Button>();
            int tries = 0;
            while (true)
            {
                string shown = Arrow(heads, out bool shownDown);
                bool inOrder = Read(_shops.data, wanted) && BizManListSortRules.InOrder(Keys, wantedDown);
                BizManListSortRules.SortStep step = BizManListSortRules.Next(wanted, wantedDown, shown, shownDown, inOrder, _canResort, tries);
                if (step == BizManListSortRules.SortStep.None
                    || (step == BizManListSortRules.SortStep.Press && (head == null || !head.gameObject.activeInHierarchy || !head.interactable)))
                {
                    break;
                }
                _sorting = true;
                try
                {
                    if (step == BizManListSortRules.SortStep.Resort)
                    {
                        if (!Resort(wanted))
                        {
                            _canResort = false;   // a game without it: pressed from now on, this refill too
                            continue;
                        }
                    }
                    else
                    {
                        using (HotSpots.Game())
                        {
                            head.onClick.Invoke();   // the game's own head: BaTable.ChangeSortOrder, other mods' listeners too
                        }
                    }
                }
                finally
                {
                    _sorting = false;
                }
                tries++;
                Presses++;
            }
            Keys.Clear();
            if (tries > 0 && Meta.Dev.Verbose)
            {
                Logger?.Info("BizMan list: sorted again by " + wanted + (wantedDown ? " down" : " up") + (_canResort ? " by the game's sort." : " in " + tries + " press(es)."));
            }
        }

        // The game's own sort by the head, no flip: what a player's press does but for the flip. False in a game without it.
        private static bool Resort(string wanted)
        {
            try
            {
                SortAgain(_shops, wanted);
                return true;
            }
            catch (Exception e) when (Guard.Missing(e))
            {
                Guard.DoesWithout(e, "the game's own sort of BizMan's business list", "its head is pressed instead");
                return false;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void SortAgain(BusinessScrollerController shops, string wanted)
        {
            shops.ChangeSortOrder(wanted, false);
        }

        // The head showing an arrow, and whether it points down; null for none.
        private static string Arrow(Transform heads, out bool down)
        {
            down = false;
            for (int i = 0; i < heads.childCount; i++)
            {
                Transform head = heads.GetChild(i);
                bool up = Shown(head.Find("ArrowUp"));
                down = Shown(head.Find("ArrowDown"));
                if (up || down)
                {
                    return head.name;
                }
            }
            return null;
        }

        private static bool Shown(Transform t) => t != null && t.gameObject.activeSelf;

        // The rows' sort keys, the model's fields the game's sort reads by the head's name; false for a head not known.
        private static bool Read(List<BusinessCellView.BusinessModel> rows, string head)
        {
            Keys.Clear();
            for (int i = 0; rows != null && i < rows.Count; i++)
            {
                BusinessCellView.BusinessModel m = rows[i];
                object key;
                if (m == null)
                {
                    key = null;
                }
                else if (Is(head, "BusinessName"))
                {
                    key = m.BusinessName;
                }
                else if (Is(head, "AvgDailyIncome"))
                {
                    key = m.AvgDailyIncome;
                }
                else if (Is(head, "Satisfaction"))
                {
                    key = m.Satisfaction;
                }
                else if (Is(head, "Alerts"))
                {
                    key = m.Alerts;
                }
                else if (Is(head, "Status"))
                {
                    key = m.Status;
                }
                else if (Is(head, "BusinessType"))
                {
                    key = m.BusinessType;
                }
                else if (Is(head, "Name"))
                {
                    key = m.Name;
                }
                else if (Field(head) is { } field)
                {
                    key = field.GetValue(m);   // a head added by a later game: its field of the same name, as the game's sort reads it
                }
                else
                {
                    return false;
                }
                Keys.Add(key);
            }
            return true;
        }

        private static bool Is(string head, string field) => string.Equals(head, field, StringComparison.OrdinalIgnoreCase);

        private static string _fieldHead;
        private static FieldInfo _field;

        // The model's public field named like the head (looked up once a head); null for none.
        private static FieldInfo Field(string head)
        {
            if (!string.Equals(head, _fieldHead, StringComparison.Ordinal))
            {
                _fieldHead = head;
                _field = typeof(BusinessCellView.BusinessModel).GetField(head, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            }
            return _field;
        }
    }

    /// <summary>On the game's BizManList: its being switched on is an open, and a refill's wait for a press runs here. No cost a frame but while one settles.</summary>
    public sealed class BizManListSortMark : MonoBehaviour
    {
        private bool _waiting;

        private void OnEnable()
        {
            BizManListSort.Opened();
        }

        private void OnDisable()
        {
            _waiting = false;   // the list's coroutines stop with it
        }

        /// <summary>A refill heard: the wait started unless one is under way (it reads the time of the last).</summary>
        internal void Wait()
        {
            if (_waiting || !isActiveAndEnabled)
            {
                return;
            }
            _waiting = true;
            StartCoroutine(Guard.Routine(BizManListSort.Settle(this)));
        }

        internal void Done()
        {
            _waiting = false;
        }
    }
}
