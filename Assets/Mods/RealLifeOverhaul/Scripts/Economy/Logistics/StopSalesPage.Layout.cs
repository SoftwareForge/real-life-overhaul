using System;
using TMPro;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    // Where the labels stand on a card's head and rows.
    internal static partial class StopSalesPage
    {
        private const string Mark = "RealLifeStopSales";            // every label of the feature's name begins so
        private const string NameA = Mark + "Stock", NameB = Mark + "Sold";
        private const float GapUnits = 12f;                          // the game's units between the columns and the words beside them
        private const string SampleCount = "00000", SampleDay = "000";   // the widest figures a column is kept for

        private static Transform _holder;
        private static GameObject _head, _value, _arrow;   // the templates, asleep in the holder
        private static bool _toldNarrow, _said;
        private static readonly Vector3[] Corners = new Vector3[4];

        // Rows and head laid out again only when the cheap look (first row's edges, row count, head, its sort arrow, language) changed or
        // rows came. The game writes a row's words only when it builds it, so the room cannot change in between.
        private static void Lay(Card card)
        {
            if (card.Lines.Count == 0)
            {
                Show(card.HeadA, false);
                Show(card.HeadB, false);
                return;
            }
            MakeHead(card);
            card.Lines[0].Rect.GetWorldCorners(Corners);
            float edge = Corners[0].x, far = Corners[2].x, scale = Scale(card.Lines[0].A);
            bool head = card.HeadA != null && card.Header.gameObject.activeInHierarchy;
            string words = Ui.UiText.T(KeySold);
            float margin = card.HeadRuns.margin.x;   // the game's sort arrow on "Runs out in" moves its words
            if (!card.Dirty && card.Settle <= 0 && card.Form >= 0 && card.Count == card.Lines.Count && card.HeadShown == head && margin == card.Margin
                && Same(edge, card.Edge, scale) && Same(far, card.Far, scale) && string.Equals(words, card.Words, StringComparison.Ordinal))
            {
                return;
            }
            card.Dirty |= margin != card.Margin && !float.IsNaN(card.Margin);   // its words are drawn anew by the next frame: looked at again a second later
            card.Settle = card.Dirty ? 1 : Math.Max(0, card.Settle - 1);   // rows made this frame may not be laid out yet: again a second later
            card.Dirty = false;
            card.Edge = edge;
            card.Far = far;
            card.Count = card.Lines.Count;
            card.HeadShown = head;
            card.Words = words;
            card.Margin = margin;
            if (Room(card, far))
            {
                card.Settle = Math.Max(card.Settle, 1);   // words not drawn yet: measured as drawn a second later
            }
            if (!Measure(card))
            {
                Unready(card);
                return;
            }
            card.Form = StopSales.Form(card.Right - card.Left, card.Column, card.Both, card.Gap);
            StopSales.Place(card.Left, card.Right, card.Form, card.Column, card.Both, card.Gap, out float first, out float second, out float width);
            Head(card, first, second, width);
            Fit(card);
            for (int i = 0; i < card.Lines.Count; i++)
            {
                Row r = card.Lines[i];
                RectTransform line = Anchor(r).rectTransform;
                Put(r.A, line, first, width, card.Form != StopSales.Hidden);
                Put(r.B, line, second, width, card.Form == StopSales.Columns);
                r.Form = -1;   // words written again: the measure took them, a language may have changed
            }
            if (card.Form == StopSales.Hidden && card.Settle == 0 && !_toldNarrow)
            {
                _toldNarrow = true;
                LogisticsDirector.Logger?.Info("Logistics: a stop card's rows have no room right of Runs out in (" + Units(card, card.Right - card.Left)
                    + " units), so its stock and sales are not shown.");
            }
            if (!_said && card.Settle == 0 && Meta.Dev.Verbose)   // the pass a second after rows came, once the game laid them
            {
                Say(card, first, second, width);
            }
        }

        // The room right of "Runs out in" (the warehouse stock where the game hides it) to the next column, else to the row's edge.
        // True where words were not drawn yet (measured from their preferred width for now).
        private static bool Room(Card card, float far)
        {
            Anchor(card.Lines[0]).rectTransform.GetWorldCorners(Corners);
            float pivot = (Corners[0].x + Corners[2].x) / 2f, left = float.MinValue, right = float.MaxValue;
            bool pending = false;
            for (int i = 0; i < card.Lines.Count; i++)
            {
                Row r = card.Lines[i];
                Scan(r.Rect, r.A.transform, r.B.transform, pivot, ref left, ref right, ref pending);
            }
            if (card.HeadShown)
            {
                Scan(card.Header, card.HeadA.transform, card.HeadB != null ? card.HeadB.transform : null, pivot, ref left, ref right, ref pending);
            }
            card.Left = left == float.MinValue ? pivot : left;
            card.Right = right == float.MaxValue ? far : right;
            return pending;
        }

        // A measure that read nothing (a font not loaded yet): nothing shown, tried again a second later.
        private static void Unready(Card card)
        {
            card.Dirty = true;
            card.Form = -1;
            Show(card.HeadA, false);
            Show(card.HeadB, false);
            for (int i = 0; i < card.Lines.Count; i++)
            {
                Show(card.Lines[i].A, false);
                Show(card.Lines[i].B, false);
                card.Lines[i].Form = -1;
            }
        }

        // In local units, so a canvas of any scale moves the layout on a real change.
        private static bool Same(float a, float b, float scale) => !float.IsNaN(b) && Mathf.Abs(a - b) < 0.5f * scale;

        // "Runs out in" where the row shows it, else the warehouse stock left of it.
        private static TMP_Text Anchor(Row r) => r.Runs != null && r.Runs.gameObject.activeSelf ? r.Runs : r.Stock;

        // Words left of the pivot end the room's left side; anything right of it starts its right side. The feature's own labels are skipped.
        private static void Scan(Transform parent, Transform ownA, Transform ownB, float pivot, ref float left, ref float right, ref bool pending)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child == ownA || child == ownB || !child.gameObject.activeSelf || !(child is RectTransform rect))
                {
                    continue;
                }
                rect.GetWorldCorners(Corners);
                float xMin = Corners[0].x, xMax = Corners[2].x;
                var words = child.GetComponent<TMP_Text>();
                float start = xMin, end = xMax;
                if (words != null)
                {
                    bool drawn = Drawn(words, rect, out float drawnStart, out float drawnEnd);
                    pending |= !drawn && words.havePropertiesChanged;
                    StopSales.Words(drawn, drawnStart, drawnEnd, Align(words), xMin, xMax, words.preferredWidth * Mathf.Abs(rect.lossyScale.x), out start, out end);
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

        // The words as last drawn, in world x: after margins (the game's sort arrow), alignment and overflow. False where the text has no
        // characters or changed since it was drawn (TMP draws it anew before the next frame; its preferred width is not kept up to a new margin).
        private static bool Drawn(TMP_Text words, RectTransform rect, out float start, out float end)
        {
            start = end = 0f;
            if (words.havePropertiesChanged || words.textInfo == null || words.textInfo.characterCount == 0)
            {
                return false;
            }
            Bounds drawn = words.textBounds;
            if (!(drawn.size.x > 0f))
            {
                return false;   // spaces only
            }
            start = rect.TransformPoint(new Vector3(drawn.min.x, 0f, 0f)).x;
            end = rect.TransformPoint(new Vector3(drawn.max.x, 0f, 0f)).x;
            return true;
        }

        private static int Align(TMP_Text words)
        {
            HorizontalAlignmentOptions h = words.horizontalAlignment;
            return h == HorizontalAlignmentOptions.Right ? 1 : h == HorizontalAlignmentOptions.Center || h == HorizontalAlignmentOptions.Geometry ? 0 : -1;
        }

        // Widths in world units, measured on the feature's own copies only (a measure takes the label's words for the moment). A head keeps
        // room for its sort arrow, as the game's heads do (a measure counts the label's margin: the arrow's room where it shows). False: nothing read.
        private static bool Measure(Card card)
        {
            TMP_Text head = card.HeadA != null ? card.HeadA : card.Lines[0].A, value = card.Lines[0].A;
            float hs = Scale(head), vs = Scale(value), arrow = Mathf.Max(0f, StopSales.ArrowUnits - Mathf.Max(0f, head.margin.x));
            string stock = Ui.UiText.T(KeyStock), sold = Ui.UiText.T(KeySold), perDay = Ui.UiText.Fill(KeyPerDay, "count", SampleDay);
            card.Column = Mathf.Max(Mathf.Max(Width(head, stock) + arrow, Width(head, sold) + arrow) * hs, Width(value, SampleCount) * vs);
            card.Both = Mathf.Max((Width(head, Both(stock, sold)) + arrow) * hs, Width(value, Both(SampleCount, perDay)) * vs);
            card.Gap = GapUnits * vs;
            head.text = string.Empty;
            value.text = string.Empty;
            return card.Column > 0f && card.Both > 0f;   // NaN reads false too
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
