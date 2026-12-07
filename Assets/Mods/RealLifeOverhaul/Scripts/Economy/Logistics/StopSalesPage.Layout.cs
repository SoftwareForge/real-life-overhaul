using System;
using RealLifeOverhaul.GameUi;
using TMPro;
using UI.Smartphone.Apps.BizMan.LogisticsManagers;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Economy
{
    // The labels: copies of the game's own words, and where they stand on a card's head and rows.
    internal static partial class StopSalesPage
    {
        private const string Mark = "RealLifeStopSales";            // every label of the feature's name begins so
        private const string NameA = Mark + "Stock", NameB = Mark + "Sold";
        private const float GapUnits = 12f;                          // the game's units between the columns and the words beside them
        private const string SampleCount = "00000", SampleDay = "000";   // the widest figures a column is kept for

        private static Transform _holder;
        private static GameObject _head, _value;   // the templates, asleep in the holder
        private static bool _toldNarrow, _said;
        private static readonly Vector3[] Corners = new Vector3[4];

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
            return new Card { Ui = ui, Rows = rows, Header = header, HeadRuns = headRuns, Dirty = true };
        }

        // The head's labels, made (or found, where the game reused the card) while the head is on screen.
        private static void MakeHead(Card card)
        {
            if (card.HeadA == null && card.Header.gameObject.activeInHierarchy)
            {
                card.HeadA = Label(_head, card.Header, NameA);
                card.HeadB = Label(_head, card.Header, NameB);
                card.Dirty = true;
            }
        }

        // A product row of the game's taken on: false where it is not one (no target amount) or the labels cannot be made.
        private static bool MakeRow(Card card, Transform row)
        {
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
            foreach (Component c in copy.GetComponents<Component>())
            {
                if (!(c is Transform) && !(c is TMP_Text) && !(c is CanvasRenderer))
                {
                    UnityEngine.Object.DestroyImmediate(c);   // a header's sort button, a fitter, the game's layout element
                }
            }
            copy.AddComponent<LayoutElement>().ignoreLayout = true;   // a row's layout group never makes room for it
            var words = copy.GetComponent<TMP_Text>();
            words.text = string.Empty;
            words.textWrappingMode = TextWrappingModes.NoWrap;
            words.overflowMode = TextOverflowModes.Overflow;
            words.horizontalAlignment = HorizontalAlignmentOptions.Center;
            words.raycastTarget = false;
            var r = (RectTransform)copy.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            copy.SetActive(true);   // the holder keeps it asleep
            return copy;
        }

        private static TMP_Text Label(GameObject template, Transform parent, string name)
        {
            Transform had = parent.Find(name);
            GameObject label = had != null ? had.gameObject : UnityEngine.Object.Instantiate(template, parent, false);
            label.name = name;
            label.SetActive(false);   // until it has a place
            return label.GetComponent<TMP_Text>();
        }

        // ------------------------------------------------------------------------------------------------- where they stand

        // The room right of "Runs out in" (of the warehouse stock where the game hides it) to the next column, worked out again only when it
        // or the head's words changed or rows came; the form and the places follow from it.
        private static void Lay(Card card)
        {
            if (card.Lines.Count == 0)
            {
                Show(card.HeadA, false);
                Show(card.HeadB, false);
                return;
            }
            MakeHead(card);
            TMP_Text anchor = Anchor(card.Lines[0]);
            anchor.rectTransform.GetWorldCorners(Corners);
            float pivot = (Corners[0].x + Corners[2].x) / 2f, left = float.MinValue, right = float.MaxValue;
            for (int i = 0; i < card.Lines.Count; i++)
            {
                Scan(card.Lines[i].Rect, pivot, ref left, ref right);
            }
            if (card.Header != null && card.Header.gameObject.activeInHierarchy)
            {
                Scan(card.Header, pivot, ref left, ref right);
            }
            left = left == float.MinValue ? pivot : left;
            if (right == float.MaxValue)
            {
                card.Lines[0].Rect.GetWorldCorners(Corners);
                right = Corners[2].x;   // nothing right of it: the row's own edge
            }
            string words = Ui.UiText.T(KeySold);
            if (!card.Dirty && card.Settle <= 0 && card.Form >= 0 && Same(left, card.Left) && Same(right, card.Right) && string.Equals(words, card.Words, StringComparison.Ordinal))
            {
                return;
            }
            card.Settle = card.Dirty ? 1 : Math.Max(0, card.Settle - 1);   // rows the game made this frame may not be laid out yet: placed again a second later
            card.Dirty = false;
            card.Left = left;
            card.Right = right;
            card.Words = words;
            Measure(card);
            card.Form = StopSales.Form(right - left, card.Column, card.Both, card.Gap);
            StopSales.Place(left, right, card.Form, card.Column, card.Both, card.Gap, out float first, out float second, out float width);
            Head(card, first, second, width);
            for (int i = 0; i < card.Lines.Count; i++)
            {
                Row r = card.Lines[i];
                RectTransform line = Anchor(r).rectTransform;
                Put(r.A, line, first, width, card.Form != StopSales.Hidden);
                Put(r.B, line, second, width, card.Form == StopSales.Columns);
                r.Form = -1;   // its words written again (the measure took the label's own words; a language may have changed)
            }
            if (card.Form == StopSales.Hidden && !_toldNarrow)
            {
                _toldNarrow = true;
                LogisticsDirector.Logger?.Info("Logistics: a stop card's rows have no room right of Runs out in (" + Units(card, right - left)
                    + " units), so its stock and sales are not shown.");
            }
            if (!_said && card.Settle == 0 && Meta.Dev.Verbose)   // the pass a second after rows came, once the game laid them
            {
                Say(card, first, second, width);
            }
        }

        private static bool Same(float a, float b) => !float.IsNaN(b) && Mathf.Abs(a - b) < 0.5f;

        // "Runs out in" where the row shows it, else the warehouse stock left of it.
        private static TMP_Text Anchor(Row r) => r.Runs != null && r.Runs.gameObject.activeSelf ? r.Runs : r.Stock;

        // A row's or the head's words left of the pivot end the room's left side where they end; anything right of it starts its right side.
        private static void Scan(Transform parent, float pivot, ref float left, ref float right)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (!child.gameObject.activeSelf || child.name.StartsWith(Mark, StringComparison.Ordinal) || !(child is RectTransform rect))
                {
                    continue;
                }
                rect.GetWorldCorners(Corners);
                float xMin = Corners[0].x, xMax = Corners[2].x;
                var words = child.GetComponent<TMP_Text>();
                float start = xMin, end = xMax;
                if (words != null)
                {
                    StopSales.Span(Align(words), xMin, xMax, words.preferredWidth * Mathf.Abs(rect.lossyScale.x), out start, out end);
                }
                if (xMin >= pivot)
                {
                    right = Mathf.Min(right, start);
                }
                else if (words != null)
                {
                    left = Mathf.Max(left, end);
                }
            }
        }

        private static int Align(TMP_Text words)
        {
            HorizontalAlignmentOptions h = words.horizontalAlignment;
            return h == HorizontalAlignmentOptions.Right ? 1 : h == HorizontalAlignmentOptions.Center || h == HorizontalAlignmentOptions.Geometry ? 0 : -1;
        }

        // The widths in world units: a column holds its head's words and the widest figure, the combined label both at once. Measured on the
        // feature's own copies only (a measure takes the label's words for the moment), whose words are written again after it.
        private static void Measure(Card card)
        {
            TMP_Text head = card.HeadA != null ? card.HeadA : card.Lines[0].A, value = card.Lines[0].A;
            float hs = Scale(head), vs = Scale(value);
            string stock = Ui.UiText.T(KeyStock), sold = Ui.UiText.T(KeySold), perDay = Ui.UiText.Fill(KeyPerDay, "count", SampleDay);
            card.Column = Mathf.Max(Mathf.Max(Width(head, stock) * hs, Width(head, sold) * hs), Width(value, SampleCount) * vs);
            card.Both = Mathf.Max(Width(head, Both(stock, sold)) * hs, Width(value, Both(SampleCount, perDay)) * vs);
            card.Gap = GapUnits * vs;
            head.text = string.Empty;
            value.text = string.Empty;
        }

        private static float Width(TMP_Text words, string text) => words.GetPreferredValues(text).x;

        private static float Scale(TMP_Text words) => Mathf.Max(0.0001f, Mathf.Abs(words.rectTransform.lossyScale.x));

        // The head's labels over the columns, at the height of its "Runs out in" (the head itself where the game hides that).
        private static void Head(Card card, float first, float second, float width)
        {
            if (card.HeadA == null || card.HeadB == null)
            {
                return;
            }
            RectTransform line = card.HeadRuns.gameObject.activeSelf ? card.HeadRuns.rectTransform : (RectTransform)card.Header;
            string stock = Ui.UiText.T(KeyStock), sold = Ui.UiText.T(KeySold);
            card.HeadA.text = card.Form == StopSales.Combined ? Both(stock, sold) : stock;
            card.HeadB.text = sold;
            Put(card.HeadA, line, first, width, card.Form != StopSales.Hidden);
            Put(card.HeadB, line, second, width, card.Form == StopSales.Columns);
        }

        // A label centred at a world x, as wide as given and as high as the words beside it, at their height.
        private static void Put(TMP_Text label, RectTransform line, float centre, float width, bool shown)
        {
            Show(label, shown);
            if (!shown)
            {
                return;
            }
            RectTransform r = label.rectTransform;
            line.GetWorldCorners(Corners);
            float y = (Corners[0].y + Corners[1].y) / 2f, high = (Corners[1].y - Corners[0].y) / Mathf.Max(0.0001f, Mathf.Abs(r.lossyScale.y));
            r.sizeDelta = new Vector2(width / Scale(label), high);
            r.position = new Vector3(centre, y, line.position.z);
        }

        private static void Show(TMP_Text label, bool shown)
        {
            if (label != null && label.gameObject.activeSelf != shown)
            {
                label.gameObject.SetActive(shown);
            }
        }

        private static string Units(Card card, float world) => Mathf.RoundToInt(world / Scale(card.Lines[0].A)).ToString(System.Globalization.CultureInfo.InvariantCulture);

        // With Developer diagnostics, once a session: the first row's width and where the columns stand in it, in the game's units from its left edge.
        private static void Say(Card card, float first, float second, float width)
        {
            _said = true;
            RectTransform row = card.Lines[0].Rect;
            row.GetWorldCorners(Corners);
            float edge = Corners[0].x;
            LogisticsDirector.Logger?.Info("Logistics: stop sales check: row width " + Units(card, Corners[2].x - edge) + ", runs out in ends at " + Units(card, card.Left - edge)
                + ", next column at " + Units(card, card.Right - edge) + ", columns at " + Units(card, first - edge) + " and " + Units(card, second - edge)
                + ", each " + Units(card, width) + " wide (needs " + Units(card, card.Column) + ", combined " + Units(card, card.Both) + "), mode "
                + (card.Form == StopSales.Columns ? "two columns" : card.Form == StopSales.Combined ? "combined" : "hidden") + ".");
        }
    }
}
