using System;
using System.Collections;
using System.Collections.Generic;
using BAModAPI;
using RealLifeOverhaul.BizPace;
using TMPro;
using UI;
using UI.Load;
using UI.Smartphone;
using UI.Smartphone.Apps.BizMan;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// BizMan's business list sorted again by the head the game still shows (a base-game bug): each open the game fills the
    /// list afresh without its sort (BaseFilteredScrollerController.SetData), while BaTable keeps the head's arrow. A mark on the
    /// game's BizManList hears each open; a few frames later, once the game filled the rows, the head with an arrow is pressed
    /// as a click presses it, at most twice (BizManListSortRules), when the rows do not follow it. Works with the RLO interface
    /// on or off: the kit only mirrors the game's rows and arrows, and draws again after a press (<see cref="Presses"/>).
    /// COST: no Update; a one-second real-time timer (a reference comparison); once an open, one key a row.
    /// </summary>
    public sealed class BizManListSort : MonoBehaviour
    {
        internal static readonly FeatureGuard Kept = Guard.For(null, "BizManListSort", typeof(BizManListSort));

        public static IModLogger Logger;

        /// <summary>The heads pressed so far: the kit's portfolio folds it into what makes it draw again.</summary>
        public static int Presses;

        private const int Frames = 3;   // the game fills the rows one frame after the open
        private static readonly List<object> Keys = new List<object>(64);
        private static bool _off;       // a piece of the game's missing: off until the next city
        private BizManList _list;

        private void Awake()
        {
            StartCoroutine(Guard.Routine(Tick()));
        }

        // Once a second of real time: the mark put on a new city's business list.
        private IEnumerator Tick()
        {
            var wait = new WaitForSecondsRealtime(1f);
            while (true)
            {
                yield return wait;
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
            if (Kept.Off || SaveGameManager.Current == null || LoadScene.isLoading)
            {
                return;
            }
            UIs uis = InstanceBehavior<UIs>.Instance;
            BizManList list = uis != null && uis.fullMenu != null && uis.fullMenu.bizMan != null ? uis.fullMenu.bizMan.list : null;
            if (list == null || ReferenceEquals(list, _list))
            {
                return;
            }
            _list = list;
            _off = false;
            if (list.GetComponent<BizManListSortMark>() == null)
            {
                list.gameObject.AddComponent<BizManListSortMark>();
            }
        }

        /// <summary>A few frames after the list's open: its head pressed again if the rows do not follow its arrow.</summary>
        internal static IEnumerator AfterOpen(BizManList list)
        {
            for (int i = 0; i < Frames; i++)
            {
                yield return null;
            }
            if (!_off && !Kept.Off && list != null && list.isActiveAndEnabled)
            {
                Keep(list);
            }
        }

        private static readonly int BizKeep = HotSpots.Slot("Core: BizManListSort.Keep");

        private static void Keep(BizManList list)
        {
            using var timed = BizPaceWatch.Time(BizKeep);   // a step of BizMan's list opening (BizPace)
            var shops = GameContract.BizShops.Field?.GetValue(list) as BusinessScrollerController;
            Transform heads = shops != null ? shops.transform.Find("Headers") : null;
            if (heads == null)
            {
                _off = true;
                UiClone.Fallback("BizMan's business list is not built as expected, so its sort is not kept when it opens again");
                return;
            }
            string wanted = Arrow(heads, out bool wantedDown);
            if (wanted == null || !Read(shops.data, wanted))
            {
                Keys.Clear();
                return;   // no arrow, or a head whose key is not known: left as the game has it
            }
            Button head = heads.Find(wanted).GetComponent<Button>();
            int presses = 0;
            while (true)
            {
                string shown = Arrow(heads, out bool shownDown);
                bool inOrder = Read(shops.data, wanted) && BizManListSortRules.InOrder(Keys, wantedDown);
                if (!BizManListSortRules.Press(wanted, wantedDown, shown, shownDown, inOrder, presses, Typing())
                    || head == null || !head.gameObject.activeInHierarchy || !head.interactable)
                {
                    break;
                }
                using (HotSpots.Game())
                {
                    head.onClick.Invoke();   // the game's own head: BaTable.ChangeSortOrder, other mods' listeners too
                }
                presses++;
                Presses++;
            }
            Keys.Clear();
            if (presses > 0 && Meta.Dev.Verbose)
            {
                Logger?.Info("BizMan list: sorted again by " + wanted + (wantedDown ? " down" : " up") + " in " + presses + " press(es).");
            }
        }

        // A field taking the keyboard with words in it: the list's search, focused empty on each open, is not typing.
        private static bool Typing()
        {
            if (!TypingNow.Now)
            {
                return false;
            }
            GameObject on = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            TMP_InputField field = on != null ? on.GetComponent<TMP_InputField>() : null;
            return BizManListSortRules.Typing(true, field != null ? field.text : null);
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
                else if (Is(head, "Name"))
                {
                    key = m.Name;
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
    }

    /// <summary>On the game's BizManList: its being switched on is an open. No cost a frame.</summary>
    public sealed class BizManListSortMark : MonoBehaviour
    {
        private void OnEnable()
        {
            try
            {
                if (!BizManListSort.Kept.Off)
                {
                    StartCoroutine(Guard.Routine(BizManListSort.AfterOpen(GetComponent<BizManList>())));
                }
            }
            catch (Exception e)
            {
                Guard.Fail(BizManListSort.Kept, e, this);
            }
        }
    }
}
