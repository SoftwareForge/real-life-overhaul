using System;
using System.Collections.Generic;
using Buildings.Office.Headquarters;
using Entities;
using Helpers;
using Localizor.LanguageChangeEvent;
using RealLifeOverhaul.GameUi;
using Streets;
using TMPro;
using UI;
using UI.Smartphone.Apps.BizMan;
using UI.Smartphone.Apps.BizMan.LogisticsManagers;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// "In shop" and "Sold/day" right of "Runs out in" on every stop card of the game's Logistics Managers page (maths: <see cref="StopSales"/>),
    /// their heads sorting the card's rows as the game's heads do. Labels put on again and figures read once a second from the interface
    /// director, nothing a frame; off while the kit draws BizMan.
    /// A missing member or a fault: one Player.log line, the labels gone, off for the session.
    /// </summary>
    internal static partial class StopSalesPage
    {
        private const string FactoryType = "ba:businesstype_factory";
        private const string KeyStock = "reallife_ui_bizops_col_in_shop", KeySold = "reallife_stopsales_sold_day";
        private const string KeyBoth = "reallife_stopsales_both", KeyPerDay = "reallife_stopsales_per_day";

        private sealed class Card
        {
            public LogisticsManagerDestinationUI Ui;
            public Transform Rows, Header;
            public TMP_Text HeadRuns, HeadA, HeadB;
            public readonly List<Row> Lines = new List<Row>(32);
            public float Left, Right, Column, Both, Gap, Edge = float.NaN, Far;   // Edge, Far: the first row's, at the last full layout
            public int Form = -1, Settle, Count = -1;
            public bool HeadShown;
            public string Words;   // the head's words the form was worked out with, a language change works it out again
            public bool Seen, Dirty;
            public float Margin = float.NaN;   // the game's "Runs out in" head's margin at the last full layout (its sort arrow moves its words)
            public int By;                     // the column our sort is on (StopSales.ByNone: the game's own heads rule)
            public bool Down, Sorted;          // Sorted: the rows stand in order for the figures as last written
            public RectTransform ArrowA, ArrowB;
            public Transform GameHead;         // the game's head whose arrow our sort hid
            public readonly List<Button> Hooked = new List<Button>(5);
            public readonly List<UnityAction> Hooks = new List<UnityAction>(5);
        }

        private sealed class Row
        {
            public RectTransform Rect;
            public TMP_Text Runs, Stock, A, B;
            public string Item;
            public int Count = -2, Tenths = -2, Form = -1;   // -2: never written (a figure is -1 for none, else 0 or more)
        }

        private static readonly int Hot = HotSpots.Slot("Economy: StopSalesPage.Keep");
        private static readonly List<Card> Cards = new List<Card>(8);
        private static readonly Dictionary<string, int> Sold = new Dictionary<string, int>(64, StringComparer.Ordinal);
        private static LogisticsManagerPlanUI _ui;
        private static bool _failed;   // off for the session

        /// <summary>Once a second from the interface director: the page found once BizMan is built, its cards tended while it is on screen.</summary>
        public static void Keep(bool wanted)
        {
            using var hotSpot = HotSpots.Time(Hot);
            if (_failed)
            {
                return;
            }
            try
            {
                if (_ui == null)
                {
                    if (!wanted)
                    {
                        return;
                    }
                    Find();
                    if (_ui == null)
                    {
                        return;
                    }
                }
                if (!wanted || !global::UI.Smartphone.FullMenu.IsOpen || !_ui.gameObject.activeInHierarchy)
                {
                    return;
                }
                Sync(GameContract.StopUiCards.Field.GetValue(_ui) as List<LogisticsManagerDestinationUI>);
                for (int i = 0; i < Cards.Count && !_failed; i++)
                {
                    Tend(Cards[i]);
                }
            }
            catch (Exception e)
            {
                Off("the stock and sales on the game's Logistics Managers page failed (" + FaultWords.Of(e) + ")");
            }
        }

        private static void Find()
        {
            UIs uis = InstanceBehavior<UIs>.IsInitialized ? InstanceBehavior<UIs>.Instance : null;
            BizManBusiness business = uis != null && uis.fullMenu != null && uis.fullMenu.bizMan != null ? uis.fullMenu.bizMan.business : null;
            LogisticsManagerPlanUI ui = business != null && business.logisticsLogisticsManagersPlanList != null ? business.logisticsLogisticsManagersPlanList.logisticsManagerPlanUI : null;
            if (ui == null)
            {
                return;   // BizMan is not built yet
            }
            if (GameContract.StopUiCards.Field == null || GameContract.StopUiPlan.Field == null || GameContract.StopUiIndex.Field == null)
            {
                Off("the game lacks a member of the Logistics Managers page's stop cards");
                return;
            }
            _ui = ui;
            _holder = UiClone.Dormant(ui.transform, "RealLifeOverhaul Stop Sales Holder");
            LogisticsDirector.Logger?.Info("Logistics: each stop's stock and sales are on the game's Logistics Managers page.");
        }

        // The cards as the page holds them now: new ones taken on, gone ones let go (a card's labels go with it).
        private static void Sync(List<LogisticsManagerDestinationUI> entries)
        {
            for (int i = 0; i < Cards.Count; i++)
            {
                Cards[i].Seen = false;
            }
            for (int i = 0; entries != null && i < entries.Count && !_failed; i++)
            {
                LogisticsManagerDestinationUI ui = entries[i];
                if (ui == null)
                {
                    continue;
                }
                Card card = null;
                for (int k = 0; k < Cards.Count && card == null; k++)
                {
                    card = Cards[k].Ui == ui ? Cards[k] : null;
                }
                if (card == null)
                {
                    card = MakeCard(ui);
                    if (card == null)
                    {
                        return;
                    }
                    Cards.Add(card);
                }
                card.Seen = true;
            }
            for (int i = Cards.Count - 1; i >= 0; i--)
            {
                if (!Cards[i].Seen || Cards[i].Ui == null)
                {
                    Unhook(Cards[i]);
                    Cards.RemoveAt(i);
                }
            }
        }

        // A card's own rows, taken on as the game builds them, laid out and filled.
        private static void Tend(Card card)
        {
            if (card.Ui == null || card.Rows == null || !card.Ui.gameObject.activeInHierarchy || !card.Rows.gameObject.activeInHierarchy)
            {
                return;   // off screen or folded
            }
            for (int i = card.Lines.Count - 1; i >= 0; i--)
            {
                if (card.Lines[i].Rect == null || card.Lines[i].A == null || card.Lines[i].B == null)
                {
                    card.Lines.RemoveAt(i);   // the game built the rows anew
                }
            }
            Transform template = card.Ui.productsElementTemplate;
            for (int i = 0; i < card.Rows.childCount; i++)
            {
                Transform child = card.Rows.GetChild(i);
                if (child != template && child.gameObject.activeSelf && !Known(card, child) && MakeRow(card, child))
                {
                    card.Dirty = true;
                    card.Sorted = false;
                }
                if (_failed)
                {
                    return;   // Off let the card go
                }
            }
            Lay(card);
            if (card.Form > StopSales.Hidden && card.Lines.Count > 0)
            {
                Values(card);
            }
            if (card.By != StopSales.ByNone && !card.Sorted)
            {
                Order(card);   // our sort again, only where rows came or figures changed
            }
        }

        private static bool Known(Card card, Transform row)
        {
            for (int i = 0; i < card.Lines.Count; i++)
            {
                if (card.Lines[i].Rect == row)
                {
                    return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------------------------------------- the figures

        // The stop's stock and its week's sales of each product on its card, read once and written where they changed.
        private static void Values(Card card)
        {
            var plan = GameContract.StopUiPlan.Field.GetValue(card.Ui) as LogisticsManagerPlan;
            int index = GameContract.StopUiIndex.Field.GetValue(card.Ui) is int n ? n : -1;
            LogisticsManagerPlanDestination stop = plan != null && plan.destinations != null && index >= 0 && index < plan.destinations.Count ? plan.destinations[index] : null;
            Address to = stop != null ? stop.deliveryTargetAddress : null;
            BuildingRegistration reg = to != null && !to.IsUndefined() ? BuildingHelper.GetBuildingRegistration(to) : null;
            bool exporter = stop != null && stop.IsTargetExporter;
            bool holds = StopSales.Holds(reg != null, GoingPublic.Mine(reg), exporter);
            bool sells = holds && StopSales.Sells(exporter, BusinessGame.IsBusiness(reg), reg.businessTypeName == FactoryType);
            int seen = sells ? Week(reg) : 0;
            for (int i = 0; i < card.Lines.Count; i++)
            {
                Row r = card.Lines[i];
                bool item = !string.IsNullOrEmpty(r.Item);
                int count = holds && item ? BuildingHelper.CountTotalResourcesInStock(reg.Address, r.Item) : -1;
                int tenths = sells && item ? StopSales.Tenths(StopSales.PerDay(Sold.TryGetValue(r.Item, out int s) ? s : 0, seen)) : -1;
                if (count != r.Count || tenths != r.Tenths || card.Form != r.Form)
                {
                    card.Sorted &= count == r.Count && tenths == r.Tenths;
                    Write(r, count, tenths, card.Form);
                }
            }
        }

        // The stop's order history over the week before today: each product's sales into Sold, and the days with a record.
        private static int Week(BuildingRegistration reg)
        {
            Sold.Clear();
            int today = LogisticsGame.Day, seen = 0;
            List<OrderHistoryEntry> history = reg.orderHistory;
            for (int i = 0; history != null && i < history.Count; i++)
            {
                OrderHistoryEntry day = history[i];
                if (day == null || !StopSales.InWeek(day.dayNumber, today))
                {
                    continue;
                }
                seen = StopSales.Seen(seen, day.dayNumber, today);
                for (int k = 0; day.itemSales != null && k < day.itemSales.Count; k++)
                {
                    OrderHistoryEntry.ItemReport sale = day.itemSales[k];
                    if (sale != null && sale.amountSold > 0 && !string.IsNullOrEmpty(sale.itemName))
                    {
                        Sold[sale.itemName] = (Sold.TryGetValue(sale.itemName, out int had) ? had : 0) + sale.amountSold;
                    }
                }
            }
            return seen;
        }

        private static void Write(Row r, int count, int tenths, int form)
        {
            r.Count = count;
            r.Tenths = tenths;
            r.Form = form;
            if (form == StopSales.Columns)
            {
                r.A.text = StopSales.Stock(count);
                r.B.text = StopSales.Figure(tenths);
            }
            else if (form == StopSales.Combined)
            {
                r.A.text = Both(StopSales.Stock(count), tenths < 0 ? StopSales.Nothing : Ui.UiText.Fill(KeyPerDay, "count", StopSales.Figure(tenths)));
            }
        }

        private static string Both(string stock, string sold) => Ui.UiText.Fill(KeyBoth, "stock", stock, "sold", sold);

        // The product a row is for: the game names its label by the item's own key (LoadProducts).
        private static string ItemOf(Transform row)
        {
            Transform name = row.Find("NameRow/ProductName");
            var words = name != null ? name.GetComponent<TextLocalizationComponent>() : null;
            return words != null ? words.Key : null;
        }

        // ------------------------------------------------------------------------------------------------- standing down

        /// <summary>The city is going: the labels and their templates gone, the page as the game built it.</summary>
        public static void Remove()
        {
            for (int i = 0; i < Cards.Count; i++)
            {
                Card c = Cards[i];
                Drop(c.HeadA);   // the labels first: a card the game half took down still loses them
                Drop(c.HeadB);
                for (int k = 0; k < c.Lines.Count; k++)
                {
                    Drop(c.Lines[k].A);
                    Drop(c.Lines[k].B);
                }
                Unhook(c);
            }
            Cards.Clear();
            Sold.Clear();
            if (_holder != null)
            {
                UnityEngine.Object.Destroy(_holder.gameObject);
            }
            _holder = null;
            _head = null;
            _value = null;
            _arrow = null;
            _ui = null;
        }

        private static void Drop(TMP_Text label)
        {
            if (label != null)
            {
                UnityEngine.Object.Destroy(label.gameObject);
            }
        }

        private static void Off(string why)
        {
            _failed = true;
            UiClone.Fallback(why + ", so the stops' stock and sales are not shown on it");
            try
            {
                Remove();
            }
            catch (Exception e)
            {
                LogisticsDirector.Logger?.Error(e);
            }
        }
    }
}
