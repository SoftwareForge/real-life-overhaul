using System;
using RealLifeOverhaul.GameUi;
using TMPro;
using UI.Smartphone.Apps.BizMan.LogisticsManagers;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Economy
{
    // The labels: copies of the game's own words on a card's head and rows.
    internal static partial class StopSalesPage
    {
        // A card taken on: its head and its rows' list; its labels are made once it is on screen (a copy made out of sight never wakes).
        private static Card MakeCard(LogisticsManagerDestinationUI ui)
        {
            Transform header = ui.transform.Find("ProductsHeader");   // the game's own path to it (LoadProducts)
            Transform runs = header != null ? header.Find("RunsOutIn") : null;
            var headRuns = runs != null ? runs.GetComponent<TMP_Text>() : null;
            Transform rows = ui.productsElementTemplate != null ? ui.productsElementTemplate.parent : null;
            if (headRuns == null || rows == null)
            {
                Off("the game's Logistics Managers page has a stop card that is not built as expected");
                return null;
            }
            if (_head == null)
            {
                _head = Template(headRuns, Mark + "Head");
            }
            Transform arrow = runs.Find(GameArrow);   // the game's sort arrow (LogisticsManagerListSortable.SortBy); without it ours sort with no arrow
            if (_arrow == null && arrow != null)
            {
                _arrow = UiClone.Asleep(arrow.gameObject, _holder, NameArrow);
                UiClone.StripGameScripts(_arrow, null);
                var look = _arrow.GetComponent<Graphic>();
                if (look != null)
                {
                    look.raycastTarget = false;   // the label under it takes the click
                }
                _arrow.SetActive(true);   // the holder keeps it asleep
            }
            return new Card { Ui = ui, Rows = rows, Header = header, HeadRuns = headRuns, Dirty = true };
        }

        // The head's labels, made (or found, where the game reused the card) while the head is on screen: each sorts by its column.
        private static void MakeHead(Card card)
        {
            if (card.HeadA == null && card.Header.gameObject.activeInHierarchy)
            {
                card.HeadA = Label(_head, card.Header, NameA);
                card.HeadB = Label(_head, card.Header, NameB);
                card.ArrowA = Arrow(card.HeadA);
                card.ArrowB = Arrow(card.HeadB);
                Press(card, card.HeadA, StopSales.ByStock);
                Press(card, card.HeadB, StopSales.BySold);
                Hook(card);
                card.Dirty = true;
            }
        }

        // A product row of the game's taken on: false where it is not one (no target amount) or the labels cannot be made.
        private static bool MakeRow(Card card, Transform row)
        {
            if (_failed)
            {
                return false;   // one line, no labels on a card no longer kept
            }
            if (row.Find("BusinessTarget/Amount") == null || !(row is RectTransform rect))
            {
                return false;
            }
            Transform runs = row.Find("RunsOutIn"), stock = row.Find("WarehouseStock");
            var stockWords = stock != null ? stock.GetComponent<TMP_Text>() : null;
            if (stockWords == null)
            {
                Off("the game's Logistics Managers page has a product row that is not built as expected");
                return false;
            }
            if (_value == null)
            {
                _value = Template(stockWords, Mark + "Value");
            }
            card.Lines.Add(new Row
            {
                Rect = rect, Runs = runs != null ? runs.GetComponent<TMP_Text>() : null, Stock = stockWords, Item = ItemOf(row),
                A = Label(_value, row, NameA), B = Label(_value, row, NameB)
            });
            return true;
        }

        // A copy of one of the game's words, asleep in the holder: its words alone, no script of the game's, no child, no part in a layout.
        private static GameObject Template(TMP_Text original, string name)
        {
            GameObject copy = UiClone.Asleep(original.gameObject, _holder, name);
            for (int i = copy.transform.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(copy.transform.GetChild(i).gameObject);
            }
            UiClone.StripGameScripts(copy, null);
            StripAllBut(copy);
            copy.AddComponent<LayoutElement>().ignoreLayout = true;   // a row's layout group never makes room for it
            var words = copy.GetComponent<TMP_Text>();
            words.text = string.Empty;
            words.textWrappingMode = TextWrappingModes.NoWrap;
            words.overflowMode = TextOverflowModes.Overflow;
            words.horizontalAlignment = HorizontalAlignmentOptions.Center;
            words.margin = Vector4.zero;   // the game's head may carry its sort arrow's room
            words.raycastTarget = false;
            var r = (RectTransform)copy.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            copy.SetActive(true);   // the holder keeps it asleep
            return copy;
        }

        // Every component but the words and their renderer (a header's sort button, a fitter, a layout element), one another needs taken off after it.
        private static void StripAllBut(GameObject copy)
        {
            for (int pass = 0; pass < 4; pass++)
            {
                bool held = false;
                Component[] all = copy.GetComponents<Component>();
                for (int i = 0; i < all.Length; i++)
                {
                    Component c = all[i];
                    if (c == null || c is Transform || c is TMP_Text || c is CanvasRenderer)
                    {
                        continue;
                    }
                    if (NeededBy(c, all))
                    {
                        held = true;
                        continue;
                    }
                    UnityEngine.Object.DestroyImmediate(c);
                }
                if (!held)
                {
                    return;
                }
            }
        }

        // Another component still there requires this one.
        private static bool NeededBy(Component c, Component[] all)
        {
            Type type = c.GetType();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null || all[i] == c)
                {
                    continue;
                }
                object[] needs = all[i].GetType().GetCustomAttributes(typeof(RequireComponent), true);
                for (int n = 0; n < needs.Length; n++)
                {
                    var need = (RequireComponent)needs[n];
                    if (Is(need.m_Type0, type) || Is(need.m_Type1, type) || Is(need.m_Type2, type))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool Is(Type wanted, Type actual) => wanted != null && wanted.IsAssignableFrom(actual);

        private static TMP_Text Label(GameObject template, Transform parent, string name)
        {
            Transform had = parent.Find(name);
            GameObject label = had != null ? had.gameObject : UnityEngine.Object.Instantiate(template, parent, false);
            label.name = name;
            label.SetActive(false);   // until it has a place
            return label.GetComponent<TMP_Text>();
        }
    }
}
