using System;
using TMPro;
using UI.Smartphone.Apps.BizMan.LogisticsManagers;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RealLifeOverhaul.Economy
{
    // The sort: In shop and Sold/day sort a card's rows as the game's heads sort theirs (LogisticsManagerListSortable.SortBy: largest
    // first, a second click turns round, the arrow left of the head's words); a click on one of the game's heads hands the sort back.
    internal static partial class StopSalesPage
    {
        private const string NameArrow = Mark + "Arrow", GameArrow = "Arrow";
        private static int[] _keys = new int[32], _order = new int[32], _places = new int[32];

        // A head label of ours takes its own click, so the game's "Runs out in" under it never gets it.
        private static void Press(Card card, TMP_Text label, int column)
        {
            label.raycastTarget = true;
            Button press = label.GetComponent<Button>();
            if (press == null)
            {
                press = label.gameObject.AddComponent<Button>();
            }
            press.transition = Selectable.Transition.None;
            press.navigation = new Navigation { mode = Navigation.Mode.None };
            press.targetGraphic = label;
            press.onClick = new Button.ButtonClickedEvent();   // a card the game reused: the old card's call gone
            press.onClick.AddListener(Guard.Listener(() => Pressed(card, column)));
        }

        // Our copy of the game's arrow on a head label of ours, hidden until that column sorts.
        private static RectTransform Arrow(TMP_Text label)
        {
            if (_arrow == null)
            {
                return null;
            }
            Transform had = label.transform.Find(NameArrow);
            GameObject arrow = had != null ? had.gameObject : UnityEngine.Object.Instantiate(_arrow, label.transform, false);
            arrow.name = NameArrow;
            arrow.SetActive(false);
            return (RectTransform)arrow.transform;
        }

        // The game's own heads: after the game sorted (its calls run before ours), the sort is the game's again.
        private static void Hook(Card card)
        {
            if (card.Hooked.Count > 0)
            {
                return;   // hooked already
            }
            for (int i = 0; i < card.Header.childCount; i++)
            {
                Transform head = card.Header.GetChild(i);
                Button press = head != card.HeadA.transform && head != card.HeadB.transform ? head.GetComponent<Button>() : null;
                if (press != null)
                {
                    UnityAction back = Guard.Listener(() => Back(card, head));
                    press.onClick.AddListener(back);
                    card.Hooked.Add(press);
                    card.Hooks.Add(back);
                }
            }
        }

        private static void Unhook(Card card)
        {
            for (int i = 0; i < card.Hooked.Count; i++)
            {
                if (card.Hooked[i] != null)
                {
                    card.Hooked[i].onClick.RemoveListener(card.Hooks[i]);
                }
            }
            card.Hooked.Clear();
            card.Hooks.Clear();
            if (card.By == StopSales.ByNone)
            {
                return;
            }
            try
            {
                Return(card);   // the page as the game left it
            }
            catch (Exception e)
            {
                if (!_failed)
                {
                    LogisticsDirector.Logger?.Error(e);   // best effort on a card going: the rest are still taken down
                }
            }
        }

        private static void Pressed(Card card, int column)
        {
            if (_failed || card.Form == StopSales.Hidden)
            {
                return;
            }
            try
            {
                card.Dirty = true;   // the game's arrow and its room go: the head laid out again
                card.By = StopSales.Key(card.Form, card.By);
                StopSales.Click(StopSales.Key(card.Form, column), ref card.By, ref card.Down);
                HideGameArrow(card);
                Order(card);
                Arrows(card);
            }
            catch (Exception e)
            {
                Off("sorting a stop card's rows by its stock or sales failed (" + FaultWords.Of(e) + ")");
            }
        }

        private static void Back(Card card, Transform head)
        {
            if (_failed)
            {
                return;
            }
            card.Dirty = true;   // any of the game's sorts moves a head's words by its arrow's room
            if (card.By == StopSales.ByNone)
            {
                return;   // the game's click alone, as it always was
            }
            try
            {
                bool resumed = head == card.GameHead;
                card.GameHead = null;
                Leave(card, head);   // the head the game sorts by now: its arrow shown again (it only turned it, hidden)
                Transform arrow = resumed ? head.Find(GameArrow) : null;
                if (arrow != null && StopSales.Ascending(arrow.eulerAngles.z))
                {
                    GameSort(card, head);   // the game turned its old sort round; to the player a fresh head, so largest first as on any other
                }
            }
            catch (Exception e)
            {
                Off("handing a stop card's sort back to the game failed (" + FaultWords.Of(e) + ")");
            }
        }

        // Our sort off: our arrows gone, the game's arrow on the head it sorts by shown with its room, as SortBy shows it.
        private static void Leave(Card card, Transform head)
        {
            card.By = StopSales.ByNone;
            Arrows(card);
            Transform arrow = head != null ? head.Find(GameArrow) : null;
            if (arrow == null)
            {
                return;
            }
            arrow.gameObject.SetActive(true);
            var words = head.GetComponent<TMP_Text>();
            if (words != null)
            {
                words.margin = new Vector4(StopSales.ArrowUnits, 0f, 0f, 0f);
            }
        }

        // Our sort ended with no click on the game's heads (a hidden form, a fault, the city going): the game's arrow back, and its order with it.
        private static void Return(Card card)
        {
            Transform head = card.GameHead;
            card.GameHead = null;
            Leave(card, head);
            if (head != null)
            {
                GameSort(card, head);   // twice: the game's own direction kept, its order put back
                GameSort(card, head);
            }
        }

        // The game's own SortBy, as its head's saved call makes it (the head's name is the option's).
        private static void GameSort(Card card, Transform head)
        {
            LogisticsManagerListSortable list = card.Ui != null ? card.Ui.productsList : null;
            if (list != null && !list.IsEmpty())
            {
                list.SortBy(head.name);
            }
        }

        // The game's arrow hidden while ours shows, its head's words back without the arrow's room (as SortBy leaves a head it sorts no more).
        private static void HideGameArrow(Card card)
        {
            for (int i = 0; i < card.Header.childCount; i++)
            {
                Transform head = card.Header.GetChild(i);
                Transform arrow = head != card.HeadA.transform && head != card.HeadB.transform ? head.Find(GameArrow) : null;
                if (arrow != null && arrow.gameObject.activeSelf)
                {
                    arrow.gameObject.SetActive(false);
                    var words = head.GetComponent<TMP_Text>();
                    if (words != null)
                    {
                        words.margin = Vector4.zero;
                    }
                    card.GameHead = head;
                }
            }
        }

        // After a full layout: the form decides the column (combined: In shop; hidden: none, the game's again) and where the arrow shows.
        private static void Fit(Card card)
        {
            if (card.By == StopSales.ByNone)
            {
                return;
            }
            int by = StopSales.Key(card.Form, card.By);
            if (by == StopSales.ByNone)
            {
                Return(card);
                return;
            }
            card.Sorted &= by == card.By;
            card.By = by;
            Arrows(card);
        }

        private static void Arrows(Card card)
        {
            ShowArrow(card.HeadA, card.ArrowA, card.By == StopSales.ByStock, card.Down);
            ShowArrow(card.HeadB, card.ArrowB, card.By == StopSales.BySold, card.Down);
        }

        // As the game's SortBy: the arrow left of the words, turned for the direction, the words moved right to make its room.
        private static void ShowArrow(TMP_Text label, RectTransform arrow, bool on, bool down)
        {
            if (label == null)
            {
                return;
            }
            float room = on && arrow != null ? StopSales.ArrowUnits : 0f;
            if (label.margin.x != room)
            {
                label.margin = new Vector4(room, 0f, 0f, 0f);
            }
            if (arrow == null)
            {
                return;
            }
            if (arrow.gameObject.activeSelf != on)
            {
                arrow.gameObject.SetActive(on);
            }
            if (on)
            {
                arrow.eulerAngles = new Vector3(0f, 0f, down ? StopSales.ArrowDown : StopSales.ArrowUp);
                Vector2 at = arrow.anchoredPosition;   // beside the centred words, as the game's sits beside its left-aligned ones
                at.x = StopSales.ArrowAt(label.rectTransform.rect.width, label.GetPreferredValues(label.text).x - room);
                arrow.anchoredPosition = at;
            }
        }

        // The card's rows in our order: ties and rows without a figure keep the order they stand in; a row is moved only where it is out of place.
        private static void Order(Card card)
        {
            card.Sorted = true;
            int by = card.By, n = card.Lines.Count;
            if (by == StopSales.ByNone || n < 2)
            {
                return;
            }
            if (_keys.Length < n)
            {
                _keys = new int[n * 2];
                _order = new int[n * 2];
                _places = new int[n * 2];
            }
            int first = int.MaxValue;
            for (int i = 0; i < n; i++)
            {
                Row r = card.Lines[i];
                _places[i] = r.Rect.GetSiblingIndex();
                _keys[i] = by == StopSales.ByStock ? r.Count : r.Tenths;
                _order[i] = i;
                first = Math.Min(first, _places[i]);
            }
            StopSales.Order(_places, _order, n, false);   // as they stand now
            StopSales.Order(_keys, _order, n, card.Down);
            for (int k = 0; k < n; k++)
            {
                Transform row = card.Lines[_order[k]].Rect;
                if (row.GetSiblingIndex() != first + k)
                {
                    row.SetSiblingIndex(first + k);
                }
            }
        }
    }
}
