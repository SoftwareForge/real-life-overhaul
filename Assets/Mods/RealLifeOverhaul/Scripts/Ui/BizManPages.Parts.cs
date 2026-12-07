using System;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The sections of a place's page, each in the shape its job needs and all on one two-column split, so every page of
    /// BizMan lines up with the next: a building as its photo beside its facts with the lease and the offers under them;
    /// starting a business as a catalogue of the kinds; insight as customers over time beside the capacity, then promotion
    /// and satisfaction as graded bars; prices as the week and the best sellers over the goods' table with each price to
    /// step; deliveries as the contracts and the chosen one's terms beside its goods; marketing as campaigns with their
    /// switches beside the agencies to call; settings and real estate as two columns of rows and controls; and a section only
    /// the game's own view shows as a clear handover. Game-free.
    /// </summary>
    public static partial class BizManPages
    {
        public const int ScrollContracts = 0, ScrollCampaigns = 1, ScrollAgencies = 2, ScrollPlans = 3, ScrollCapacity = 4;   // the slots of the model's scrolling lists
        private const float PhotoAspect = 1.6f; // the building's photo tile, as the game frames it
        private const float ItemRow = 56f;      // px: a contract's or an agency's row, a logo and two lines
        private const float LeastChart = 200f;  // px: the customers' chart at its shortest
        private const float MostChart = 400f;   // px: and tallest

        // A form's two columns: each half of its width with the one section gap between.
        private static float Half(float w) => UiDraw.SnapDown((w - UiTokens.S8) / 2f);

        // ------------------------------------------------------------------------------------------------- a building

        // The building's photo in a card at the left, its facts in the right with what is said about it, its lease and its
        // offers under them where the column holds them all; a page with more (a rival's hours and two offers) puts what is
        // said and the first offer under the photo, the facts, the hours and the second offer down the right. Each of them is
        // a card with its label in the head; the actions in a card at the foot.
        private static void BuildingPage(UiScene s, UiAt at, BizManModel m, float x, float y, float w, float bottom, IUiKeys keys)
        {
            float half = CardHalf(w), rx = x + half + UiTokens.CardGap, room = FootRoom(m.Actions, bottom), inner = half - UiTokens.CardPad * 2f;
            UiMark mark = UiMark.Of(s);
            float end = BuildingRight(s, at, m, rx, y, half, keys, true);
            if (end - UiTokens.CardGap <= room + 0.01f)
            {
                PhotoCard(s, at, m.Picture, m.PictureAspect, UiIcon.Image, x, y, half, room - y);
                FootBar(s, at, m.Actions, x, w, bottom, keys, Action);
                return;
            }
            // The photo gives way to what is said under it, so the first offer always fits above the foot.
            mark.Back(s);
            float left = LeadCardHeight(m.PartTitle, m.Lead, inner) + AmountCardHeight(m.Amount, m.PartTitle, m.Lead);
            float ph = UiDraw.SnapDown(Math.Max(UiTokens.S16 * 3f, Math.Min(inner / PhotoAspect, room - y - left - UiDraw.CardChrome(false))));
            float pw = string.IsNullOrEmpty(m.Picture) || m.PictureAspect <= 0f ? half : Math.Min(half, UiDraw.SnapDown(ph * m.PictureAspect) + UiTokens.CardPad * 2f);
            float ly = PhotoCard(s, at, m.Picture, m.PictureAspect, UiIcon.Image, x, y, pw, UiDraw.CardChrome(false) + ph);
            ly = LeadCard(s, at, m.PartTitle, m.Lead, x, ly, pw);
            AmountCard(s, at, m.Amount, m.PartTitle, m.Lead, x, ly, pw, keys);
            float fx = x + pw + UiTokens.CardGap, fw = x + w - fx;
            _split = fx - UiTokens.CardGap / 2f;   // the pad's columns part where the photo's column ends
            BuildingRight(s, at, m, fx, y, fw, keys, false);
            FootBar(s, at, m.Actions, x, w, bottom, keys, Action);
        }

        // The right column's cards: the facts, and where it holds them all what is said, the first offer, then the more and the second offer. Returns the y under them.
        private static float BuildingRight(UiScene s, UiAt at, BizManModel m, float x, float y, float w, IUiKeys keys, bool all)
        {
            y = FactsCard(s, at, m.FactsTitle, m.Facts, x, y, w);
            if (all)
            {
                y = LeadCard(s, at, m.PartTitle, m.Lead, x, y, w);
                y = AmountCard(s, at, m.Amount, m.PartTitle, m.Lead, x, y, w, keys);
            }
            y = FactsCard(s, at, m.MoreTitle, m.More, x, y, w);
            return AmountCard(s, at, m.Second, null, null, x, y, w, keys);
        }

        private static int Count(BizManFact[] facts)
        {
            int n = 0;
            for (int i = 0; i < facts.Length; i++)
            {
                n += string.IsNullOrEmpty(facts[i].Value) ? 0 : 1;
            }
            return n;
        }

        // What a sentence of a block takes at a width (three lines at most), and an amount's lines and its row.
        private static float LeadBody(string words, float w) => string.IsNullOrEmpty(words) ? 0f : UiDraw.Snap(UiTextRules.WrappedHeight(words, UiStyle.Body, w, 3));

        private static float AmountBody(BizManAmount a) => a == null ? 0f
            : (string.IsNullOrEmpty(AmountLine(a)) ? 0f : BizFactsRules.LineCount(AmountLine(a)) * UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Body)) + UiTokens.S2) + UiTokens.Control;

        private static float LeadCardHeight(string title, string words, float inner) => string.IsNullOrEmpty(words) ? 0f : BlockHeight(title, LeadBody(words, inner));

        private static float AmountCardHeight(BizManAmount a, string partTitle, string lead) => a == null ? 0f : BlockHeight(AmountTitle(a, partTitle, lead), AmountBody(a));

        // ------------------------------------------------------------------------------------------------- insight

        // Customers over time in a card at the left with the period's tabs in its head, the capacity beside it, and under them
        // promotion and satisfaction as graded bars, one card a column, each as tall as what it holds.
        private static void InsightPage(UiScene s, UiAt at, BizManModel m, float x, float y, float w, float bottom)
        {
            float half = CardHalf(w), rx = x + half + UiTokens.CardGap, chrome = UiDraw.CardChrome(true);
            float gradesH = chrome + m.Grades.Length * UiTokens.PairRow;
            float heroH = 0f;
            if (m.Figures.Length > 0)
            {
                // The chart's own room over its plot makes the rest of the gap under the figure.
                heroH = UiDraw.Snap(UiTextRules.LineHeight(UiStyle.SectionHeader)) + UiTokens.S2 + UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Display)) + UiTokens.S2;
            }
            bool tabs = m.Periods.Length > 1, titled = !string.IsNullOrEmpty(m.PartTitle);
            float tabsW = tabs ? PeriodWidth(m.Periods) : 0f, tabRow = tabs && !titled ? UiTokens.Control + UiTokens.S2 : 0f;   // tabs of a card with no head stand in its body
            float ch = UiDraw.SnapDown(Math.Max(LeastChart, Math.Min(MostChart, bottom - y - UiTokens.CardGap - gradesH - chrome - tabRow - heroH)));
            float topH = chrome + tabRow + heroH + ch;
            UiCardBox a = UiDraw.Card(s, at, x, y, half, topH, m.PartTitle, titled ? tabsW : 0f, false);
            UiAt on = at.In(a.Item);
            if (tabs)
            {
                UiDraw.Tabs(s, on, titled ? a.HeadRight - tabsW : a.X, titled ? a.ToolY : a.Y, tabsW, m.Periods, m.Period, null, Period,
                    titled ? UiTokens.ControlSmall : UiTokens.Control);
            }
            float chartY = a.Y + tabRow;
            if (m.Figures.Length > 0)
            {
                UiDraw.Figure(s, on, a.X, chartY, a.W, ref m.Figures[0], true);
                chartY += heroH;
            }
            if (m.Chart != null)
            {
                // On the card itself: the chart's own room (its band's padding) reaches into the card's.
                UiChart.Lay(s, on, m.Chart, a.X - UiTokens.S4, chartY - UiTokens.S3, a.W + UiTokens.S4 * 2f, ch + UiTokens.S3 * 2f, UiChart.First, false);
            }
            // The second grades card keeps its room under the capacity; the shelves that do not fit above it scroll.
            float second = BlockHeight(m.SecondTitle, m.SecondGrades.Length > 0 ? m.SecondGrades.Length * UiTokens.PairRow : LeadBody(m.SecondEmpty, half - UiTokens.CardPad * 2f));
            UiCardBox b = Block(s, at, rx, y, half, m.CapacityTitle);
            float under = EndBlock(s, b, Capacity(s, at.In(b.Item), m, b.X, b.Y, b.W, bottom - second - UiTokens.CardPad));
            if (m.ListClip[ScrollCapacity] >= 0)
            {
                s.Items[b.Item].Flags |= UiFlags.Chrome;   // it fills the room it was given: the shelves scroll in it
            }
            UiCardBox g = Block(s, at, x, y + topH + UiTokens.CardGap, half, m.GradesTitle);
            EndBlock(s, g, Grades(s, at.In(g.Item), m.Grades, null, g.X, g.Y, g.W));
            UiCardBox g2 = Block(s, at, rx, under, half, m.SecondTitle);
            EndBlock(s, g2, Grades(s, at.In(g2.Item), m.SecondGrades, m.SecondEmpty, g2.X, g2.Y, g2.W));
        }

        // The period's tabs' width, as UiDraw.Tabs lays them.
        private static float PeriodWidth(string[] periods)
        {
            float sum = 0f;
            for (int i = 0; i < periods.Length; i++)
            {
                sum += UiDraw.Snap(UiTextRules.Width(periods[i], UiStyle.Nav) + UiTokens.S4 * 2f) + (i > 0 ? UiTokens.S1 : 0f);
            }
            return sum;
        }

        // The capacity: how many customers an hour the shelves allow against the building's limit, then each shelf that caps
        // it with a bar of its share in its tone. The shelves stand whole down to a limit, or scroll in the room to it. Returns the y under them.
        private static float Capacity(UiScene s, UiAt at, BizManModel m, float x, float y, float w, float limit)
        {
            float cy = Lead(s, at, m.CapacityLine, x, y, w), rowH = UiTokens.PairRow * 2f, total = m.Capacity.Length * rowH;
            if (cy + total <= limit + 0.5f)
            {
                m.ListClip[ScrollCapacity] = m.ListList[ScrollCapacity] = -1;
                m.ListOffset[ScrollCapacity] = 0f;
                for (int i = 0; i < m.Capacity.Length; i++)
                {
                    CapacityRow(s, at, ref m.Capacity[i], x, cy + i * rowH, w);
                }
                return cy + total;
            }
            float vh = UiDraw.SnapDown(Math.Max(rowH, limit - cy)), lane = w - UiTokens.S4;
            UiAt inside = ScrollIn(s, at, m, ScrollCapacity, x, cy, lane, vh, total, 0, StopTops(1), rowH, out short _);
            for (int i = 0; i < m.Capacity.Length; i++)
            {
                CapacityRow(s, inside, ref m.Capacity[i], 0f, i * rowH, lane);
            }
            UiDraw.ScrollThumb(s, at, x + w - UiTokens.S1, cy, vh, m.ListOffset[ScrollCapacity], total);
            return cy + vh;
        }

        private static void CapacityRow(UiScene s, UiAt at, ref BizManCapacity c, float x, float y, float w)
        {
            float fw = UiDraw.Snap(UiTextRules.Width(c.Figure ?? string.Empty, UiStyle.BodyStrong) + UiTokens.S1);
            UiDraw.TextMiddle(s, at, x, y, UiTokens.PairRow, w - fw - UiTokens.S3, UiStyle.Body, UiRole.Text, c.Name, UiFlags.Truncate);
            UiDraw.TextMiddle(s, at, x + w - fw, y, UiTokens.PairRow, fw, UiStyle.BodyStrong, UiRole.Text, c.Figure, UiFlags.Right);
            UiDraw.Meter(s, at, x, y + UiTokens.PairRow + UiTokens.S1, w, UiTokens.S1, c.Share, c.Tone);
        }

        // A block of graded bars, their tracks from one edge; or why there is nothing to grade yet. Returns the y under it.
        private static float Grades(UiScene s, UiAt at, BizManGrade[] grades, string empty, float x, float y, float w)
        {
            if (grades.Length == 0)
            {
                return Lead(s, at, empty, x, y, w, 0f);
            }
            var labels = new string[grades.Length];
            for (int i = 0; i < grades.Length; i++)
            {
                labels[i] = grades[i].Label;
            }
            float lw = UiDraw.LabelColumn(w, labels);
            for (int i = 0; i < grades.Length; i++)
            {
                y += UiDraw.GradeBar(s, at, x, y, w, grades[i].Label, grades[i].Value, lw);
            }
            return y;
        }

        // ------------------------------------------------------------------------------------------------- prices

        // What the week sold in a card at the left and the best sellers as a donut with its legend in a card at the right, then the goods
        // as the big table in a card across the page, each price to step.
        private static void PricingPage(UiScene s, UiAt at, BizManModel m, float x, float y, float w, float bottom, IUiKeys keys)
        {
            float half = CardHalf(w), rx = x + half + UiTokens.CardGap;
            float top = y;
            bool said = !string.IsNullOrEmpty(m.MoreTitle) || Count(m.More) > 0 || !string.IsNullOrEmpty(m.Lead) || !string.IsNullOrEmpty(m.MarkLine);
            if (said || m.Shares.Length > 0)
            {
                UiCardBox left = default, right = default;
                float leftEnd = y, rightEnd = y;
                if (said)
                {
                    left = Block(s, at, x, y, half, m.MoreTitle);
                    UiAt on = at.In(left.Item);
                    leftEnd = Facts(s, on, m.More, left.X, left.Y, left.W);
                    leftEnd = Paragraph(s, on, m.Lead, left.X, leftEnd, left.Y, left.W);   // who holds the prices, where a pricing manager does
                    leftEnd = Paragraph(s, on, m.MarkLine, left.X, leftEnd, left.Y, left.W);   // what the mark beside a price says
                }
                if (m.Shares.Length > 0)
                {
                    right = Block(s, at, rx, y, half, m.SharesTitle);
                    UiAt on = at.In(right.Item);
                    float d = UiDraw.SnapDown(Math.Max(UiTokens.S16, Math.Min(UiTokens.S16 + UiTokens.S8, m.ShareLabels.Length * UiTokens.PairRow)));
                    UiDraw.Donut(s, on, right.X, right.Y, d, m.Shares, m.Shares.Length, m.ShareRest);
                    float legend = UiDraw.Legend(s, on, right.X + d + UiTokens.S6, right.Y, right.W - d - UiTokens.S6, m.ShareLabels, m.ShareValues, m.ShareLabels.Length);
                    rightEnd = right.Y + Math.Max(d, legend);
                }
                top = EndBlocks(s, said ? left : (UiCardBox?)null, leftEnd, m.Shares.Length > 0 ? right : (UiCardBox?)null, rightEnd);
            }
            if (m.Goods != null)
            {
                UiCardBox g = UiDraw.Card(s, at, x, top, w, bottom - top, null);
                UiDataTable.Lay(s, at.In(g.Item), m.Goods, g.X, g.Y, g.W, g.Bottom - g.Y, keys, Goods);
                Settle(s, g);
            }
        }

        // ------------------------------------------------------------------------------------------------- deliveries

        // The wholesale contracts in a card at the left, the chosen one's terms, its switch and its actions in a card under them; its goods
        // as the big table in a card at the right, each amount to step.
        private static void DeliveriesPage(UiScene s, UiAt at, BizManModel m, float x, float y, float w, float bottom, IUiKeys keys)
        {
            if (m.Items.Length == 0)
            {
                UiCardBox none = UiDraw.Card(s, at, x, y, w, bottom - y, null);
                UiDraw.EmptyState(s, at.In(none.Item), none.X, none.Y, none.W, none.Bottom - none.Y, UiIcon.Truck, m.ItemsEmpty, m.ItemsEmptyBody, m.ItemsEmptyAction, Suppliers, keys);
                return;
            }
            float half = CardHalf(w), rx = x + half + UiTokens.CardGap, inner = half - UiTokens.CardPad * 2f;
            // The chosen contract's terms, its switch and its buttons keep their room under the list, which scrolls inside what is left.
            float body = Count(m.Facts) * UiTokens.PairRow, lead = string.IsNullOrEmpty(m.Lead) ? 0f : LeadBody(m.Lead, inner);
            body += lead > 0f ? UiTokens.S2 + lead : 0f;
            body += m.HasRepeat ? (body > 0f ? UiTokens.S4 : 0f) + UiTokens.Control : 0f;
            body += m.Actions.Length > 0 ? (body > 0f ? UiTokens.S4 : 0f) + ButtonsHeight(m.Actions, inner, keys) : 0f;
            float terms = BlockHeight(m.PartTitle, body);
            float ly = ListCard(s, at, m, ScrollContracts, m.ItemsTitle, m.Items, x, y, half, bottom - y - terms, Item, -1, keys);
            UiCardBox c = Block(s, at, x, ly, half, m.PartTitle);
            UiAt on = at.In(c.Item);
            float ty = Facts(s, on, m.Facts, c.X, c.Y, c.W);
            if (lead > 0f)
            {
                ty = Lead(s, on, m.Lead, c.X, ty + UiTokens.S2, c.W, 0f);
            }
            if (m.HasRepeat)
            {
                ty += ty > c.Y ? UiTokens.S4 : 0f;
                Label(s, on, c.X, ty, c.W - UiTokens.S16, m.RepeatWords);
                UiDraw.Switch(s, on, c.X + c.W - UiTokens.S16, ty, UiTokens.S16, m.Repeat, null, Repeat, 0, false);
                ty += UiTokens.Control;
            }
            if (m.Actions.Length > 0)
            {
                ty += ty > c.Y ? UiTokens.S4 : 0f;
                ty += ButtonRows(s, on, m.Actions, c.X + c.W, c.W, ty, keys, Action);
            }
            EndBlock(s, c, ty);
            if (m.Goods != null)
            {
                UiCardBox g = UiDraw.Card(s, at, rx, y, half, bottom - y, m.GoodsTitle);
                UiDataTable.Lay(s, at.In(g.Item), m.Goods, g.X, g.Y, g.W, g.Bottom - g.Y, keys, Goods);
                Settle(s, g);
            }
        }

        // A list of rows in a card under its label, as tall as its rows or as the room allows (the rows then scroll inside it). Returns the y under it.
        private static float ListCard(UiScene s, UiAt at, BizManModel m, int slot, string title, BizManItem[] items, float x, float y, float w, float most, int command, int linkCommand,
            IUiKeys keys)
        {
            float chrome = UiDraw.CardChrome(!string.IsNullOrEmpty(title)), need = chrome + items.Length * (ItemRow + UiTokens.S1);
            float h = need <= most ? need : UiDraw.SnapDown(Math.Max(chrome + ItemRow * 2f, most));   // as tall as its rows, or the room (at least two rows) where they scroll
            UiCardBox c = UiDraw.Card(s, at, x, y, w, h, title, 0f, need > h);
            Items(s, at.In(c.Item), m, slot, items, c.X, c.Y, c.W, c.Bottom, command, linkCommand, keys);
            return y + h + UiTokens.CardGap;
        }

        // Rows each with its logo on a tile (or, where the game has none, its kind's glyph on the slate tile, as a contact's
        // firm wears it), its name over its line, its value at the right, a chip where the game marks it, and a button for
        // what the row offers (a call); the chosen one in the cyan fifth. Returns the y under them.
        private static float Items(UiScene s, UiAt at, BizManModel m, int slot, BizManItem[] items, float x, float y, float w, float bottom, int command, int linkCommand, IUiKeys keys)
        {
            float step = ItemRow + UiTokens.S1, total = items.Length * step, room = bottom - y;
            if (total <= room + UiTokens.S1)
            {
                for (int i = 0; i < items.Length; i++)
                {
                    ItemRowAt(s, at, ref items[i], x, y + i * step, w, command, linkCommand, i, keys, -1);
                }
                m.ListClip[slot] = m.ListList[slot] = -1;
                m.ListOffset[slot] = 0f;
                return y + total;
            }
            // Longer than its room: the rows scroll in a region of their own, each a stop for the pad, so none is dropped and none out of reach.
            float vh = UiDraw.SnapDown(Math.Max(room, ItemRow));
            var tops = StopTops(items.Length);
            for (int i = 0; i < items.Length; i++)
            {
                tops[i] = i * step;
            }
            UiAt inside = ScrollIn(s, at, m, slot, x - UiTokens.S2, y, w + UiTokens.S4, vh, total, items.Length, tops, ItemRow, out short list);
            for (int i = 0; i < items.Length; i++)
            {
                ItemRowAt(s, inside, ref items[i], UiTokens.S2, i * step, w, command, linkCommand, i, keys, list);
            }
            UiDraw.ScrollThumb(s, at, x + w + UiTokens.S1, y, vh, m.ListOffset[slot], total);
            return y + vh;
        }

        [ThreadStatic] private static float[] _stopTops;

        // A buffer for the tops of a scrolling list's stops, kept between layouts.
        private static float[] StopTops(int count)
        {
            if (_stopTops == null || _stopTops.Length < count)
            {
                _stopTops = new float[Math.Max(count, 32)];
            }
            return _stopTops;
        }

        /// <summary>
        /// The scroll region of one of the page's lists (a slot of the model): the offset it keeps, brought to the stop the pad asked for, and the list of stops
        /// its rows join. Returns where the rows are laid (relative to its corner).
        /// </summary>
        private static UiAt ScrollIn(UiScene s, UiAt at, BizManModel m, int slot, float x, float y, float w, float h, float total, int stops, float[] tops, float stopH, out short list)
        {
            float offset = m.ListOffset[slot];
            int want = m.ListReveal[slot];
            if (want >= 0 && want < stops)
            {
                offset = Math.Min(offset, tops[want]);
                offset = Math.Max(offset, tops[want] + stopH - h);
            }
            m.ListReveal[slot] = -1;
            offset = Math.Max(0f, Math.Min(offset, Math.Max(0f, total - h)));
            m.ListOffset[slot] = offset;
            short clip = s.AddClip(x, y, w, h, offset);
            s.Clips[clip].ContentHeight = total;
            list = s.AddList(stops, 0, stops, clip, -1);
            m.ListClip[slot] = clip;
            m.ListList[slot] = list;
            return new UiAt { Parent = -1, Clip = clip, Layer = at.Layer, Order = -1, Region = at.Region };
        }

        // The node just laid becomes a stop of a scrolling list: its place there, so the pad that steps past the view asks for the next.
        private static void Joins(UiScene s, short list, int index)
        {
            if (list >= 0)
            {
                int node = s.NodeCount - 1;
                s.Nodes[node].List = list;
                s.Nodes[node].Index = index;
            }
        }

        // One row of the list.
        private static void ItemRowAt(UiScene s, UiAt at, ref BizManItem it, float x, float y, float w, int command, int linkCommand, int i, IUiKeys keys, short list)
        {
            const bool tiles = true;
            float tile = UiTokens.IconTile;
            {
                int face = UiDraw.Box(s, at, x - UiTokens.S2, y, w + UiTokens.S4, ItemRow, it.Chosen ? UiRole.RowSel : UiRole.None, UiRole.None,
                    UiTokens.RadiusLarge, it.Chosen ? UiFlags.Selected : UiFlags.None);
                UiAt inside = at.In(face);
                Picture(s, inside, it.Picture, 1f, it.Glyph, x, y + (ItemRow - tile) / 2f, tile, tile, UiTokens.Icon + UiTokens.S1);
                float linkW = string.IsNullOrEmpty(it.Link) || linkCommand < 0 ? 0f : UiDraw.ButtonWidth(UiButtonKind.Secondary, it.Link, UiIcon.Phone, UiAction.Count, keys);
                float valueW = string.IsNullOrEmpty(it.Value) ? 0f : UiDraw.Snap(UiTextRules.Width(it.Value, UiStyle.BodyStrong) + UiTokens.S1);
                float chipW = string.IsNullOrEmpty(it.WarnWords) ? 0f : UiDraw.Snap(UiTokens.S2 * 3f + UiTokens.StatusDot + UiTextRules.Width(it.WarnWords, UiStyle.SmallStrong) + UiTokens.S1);
                float tx = x + (tiles ? tile + UiTokens.S3 : 0f), right = x + w - (linkW > 0f ? linkW + UiTokens.S3 : 0f);
                float tw = right - tx - valueW - (chipW > 0f ? chipW + UiTokens.S3 : 0f) - UiTokens.S3;
                float lh = UiTextRules.LineHeight(UiStyle.Title), sh = UiTextRules.LineHeight(UiStyle.Small);
                float top = y + (ItemRow - lh - sh) / 2f;
                UiDraw.Text(s, inside, tx, top, tw, UiStyle.Title, UiRole.Text, it.Name, UiFlags.Truncate | UiFlags.Middle);
                UiDraw.Text(s, inside, tx, top + lh, tw, UiStyle.Small, it.Chosen ? UiRole.Text : UiRole.Text2, it.Line, UiFlags.Truncate | UiFlags.Middle);
                if (chipW > 0f)
                {
                    UiDraw.Chip(s, inside, right - valueW - chipW, y + (ItemRow - UiTokens.Badge - UiTokens.S1) / 2f, it.WarnWords, UiRole.Warn, chipW);
                }
                if (valueW > 0f)
                {
                    UiDraw.TextMiddle(s, inside, right - valueW, y, ItemRow, valueW, UiStyle.BodyStrong, UiRole.Text, it.Value, UiFlags.Right);
                }
                if (command >= 0)
                {
                    UiDraw.Node(s, at, x - UiTokens.S2, y, w + UiTokens.S4, ItemRow, command, i, face);
                    Joins(s, list, i);
                }
                if (linkW > 0f)
                {
                    UiDraw.Button(s, inside, x + w - linkW, y + (ItemRow - UiTokens.Control) / 2f, linkW, UiTokens.Control, UiButtonKind.Secondary, it.Link, UiIcon.Phone,
                        UiAction.Count, keys, linkCommand, i);
                    if (command < 0)
                    {
                        Joins(s, list, i);
                    }
                }
            }
        }

        // ------------------------------------------------------------------------------------------------- marketing

        // How well the marketing works and what it costs a day in a card, then the campaigns in one card under their label in the left column (each agency a section: its
        // name, its price a day and its Cancel, then its kinds as switches), and the agencies to call in the right.
        private static void MarketingPage(UiScene s, UiAt at, BizManModel m, float x, float y, float w, float bottom, IUiKeys keys)
        {
            float half = CardHalf(w), rx = x + half + UiTokens.CardGap;
            float bandH = UiDraw.CardChrome(false) + UiTokens.PairRow;
            UiCardBox band = UiDraw.Card(s, at, x, y, w, bandH, null, 0f, false);
            UiAt on = at.In(band.Item);
            float colW = UiDraw.SnapDown((band.W - UiTokens.S8) / 2f);
            if (m.Grades.Length > 0)
            {
                UiDraw.GradeBar(s, on, band.X, band.Y, colW, m.Grades[0].Label, m.Grades[0].Value);
            }
            if (m.Facts.Length > 0)
            {
                UiDraw.InfoRow(s, on, band.X + colW + UiTokens.S8, band.Y, colW, m.Facts[0].Label, m.Facts[0].Value);
            }
            float top = y + bandH + UiTokens.CardGap;
            if (m.Items.Length == 0)
            {
                UiCardBox none = UiDraw.Card(s, at, x, top, half, bottom - top, m.ItemsTitle);
                UiDraw.EmptyState(s, at.In(none.Item), none.X, none.Y, none.W, none.Bottom - none.Y, UiIcon.Megaphone, m.ItemsEmpty, m.ItemsEmptyBody, null, -1, keys);
            }
            else
            {
                Campaigns(s, at, m, x, top, half, bottom, keys);
            }
            if (m.Others.Length == 0)
            {
                UiCardBox none = Block(s, at, rx, top, half, m.OthersTitle);
                EndBlock(s, none, Lead(s, at.In(none.Item), m.SecondEmpty, none.X, none.Y, none.W, 0f));
            }
            else
            {
                ListCard(s, at, m, ScrollAgencies, m.OthersTitle, m.Others, rx, top, half, bottom - top, -1, ItemLink, keys);
            }
        }

        // The campaigns in one card under their label, as tall as its sections or as the room allows (the sections then scroll inside it).
        // Each agency is a section; a hairline lies between them.
        private static void Campaigns(UiScene s, UiAt at, BizManModel m, float x, float y, float w, float bottom, IUiKeys keys)
        {
            // What the sections take in all, each cancel and each switch a stop: where it is more than the room, it scrolls and none is dropped.
            float total = 0f;
            int stops = 0;
            float[] tops = StopTops(m.Items.Length + m.Toggles.Length + 1);
            for (int g = 0; g < m.Items.Length; g++)
            {
                if (!string.IsNullOrEmpty(m.Items[g].Link))
                {
                    tops[stops++] = total;
                }
                int kinds = ToggleCount(m, g);
                for (int i = 0, k = 0; i < m.Toggles.Length; i++)
                {
                    if (m.Toggles[i].Group == g)
                    {
                        tops[stops++] = total + UiTokens.Control + k++ * UiTokens.Control;
                    }
                }
                total += CampaignHeight(kinds) + (g < m.Items.Length - 1 ? CampaignGap : 0f);
            }
            float chrome = UiDraw.CardChrome(true), room = bottom - y;
            bool fits = chrome + total <= room;
            UiCardBox c = UiDraw.Card(s, at, x, y, w, fits ? chrome + total : UiDraw.SnapDown(Math.Max(room, chrome + UiTokens.Control * 3f)), m.ItemsTitle, 0f, !fits);
            UiAt on = at.In(c.Item);
            if (fits)
            {
                m.ListClip[ScrollCampaigns] = m.ListList[ScrollCampaigns] = -1;
                m.ListOffset[ScrollCampaigns] = 0f;
                CampaignsAt(s, on, m, c.X, c.Y, c.W, keys, -1);
                return;
            }
            float vh = UiDraw.SnapDown(c.Bottom - c.Y), lane = c.W - UiTokens.S4;
            UiAt inside = ScrollIn(s, on, m, ScrollCampaigns, c.X, c.Y, lane, vh, total, stops, tops, UiTokens.Control, out short list);
            CampaignsAt(s, inside, m, 0f, 0f, lane, keys, list);
            UiDraw.ScrollThumb(s, on, c.X + c.W - UiTokens.S1, c.Y, vh, m.ListOffset[ScrollCampaigns], total);
        }

        private const float CampaignGap = UiTokens.S4;   // px between two sections: a hairline in the middle of it

        // A section's height: its row of name, price and Cancel, then a row for each of its kinds.
        private static float CampaignHeight(int kinds) => UiTokens.Control + kinds * UiTokens.Control;

        private static int ToggleCount(BizManModel m, int group)
        {
            int n = 0;
            for (int i = 0; i < m.Toggles.Length; i++)
            {
                n += m.Toggles[i].Group == group ? 1 : 0;
            }
            return n;
        }

        // The sections laid from a corner, in a width: each agency's row (its name, what it costs a day and its small Cancel at the right), then its
        // kinds of marketing, each its words and its switch.
        private static void CampaignsAt(UiScene s, UiAt at, BizManModel m, float x, float y, float w, IUiKeys keys, short list)
        {
            int stop = 0;
            for (int g = 0; g < m.Items.Length; g++)
            {
                ref BizManItem it = ref m.Items[g];
                string cancel = it.Link;
                float bw = string.IsNullOrEmpty(cancel) ? 0f : UiDraw.ButtonWidth(UiButtonKind.Destructive, cancel, UiIcon.Minus, UiAction.Count, keys);
                float vw = string.IsNullOrEmpty(it.Value) ? 0f : UiDraw.Snap(UiTextRules.Width(it.Value, UiStyle.BodyStrong) + UiTokens.S1);
                float tools = bw + (bw > 0f && vw > 0f ? UiTokens.S3 : 0f) + vw;
                float right = x + w;
                UiDraw.TextMiddle(s, at, x, y, UiTokens.Control, Math.Max(0f, w - tools - (tools > 0f ? UiTokens.S3 : 0f)), UiStyle.Title, UiRole.Text, it.Name, UiFlags.Truncate);
                if (bw > 0f)
                {
                    UiDraw.Button(s, at, right - bw, y + (UiTokens.Control - UiTokens.ControlSmall) / 2f, bw, UiTokens.ControlSmall, UiButtonKind.Destructive, cancel, UiIcon.Minus,
                        UiAction.Count, keys, Cancel, g);
                    Joins(s, list, stop++);
                }
                if (vw > 0f)
                {
                    UiDraw.TextMiddle(s, at, right - bw - (bw > 0f ? UiTokens.S3 : 0f) - vw, y, UiTokens.Control, vw, UiStyle.BodyStrong, UiRole.Text, it.Value, UiFlags.Right);
                }
                float ty = y + UiTokens.Control;
                for (int i = 0; i < m.Toggles.Length; i++)
                {
                    ref BizManToggle t = ref m.Toggles[i];
                    if (t.Group != g)
                    {
                        continue;
                    }
                    UiDraw.TextMiddle(s, at, x, ty, UiTokens.Control, w - UiTokens.S16 - UiTokens.S2, UiStyle.Body, UiRole.Text, t.Words, UiFlags.Label | UiFlags.Truncate);
                    UiDraw.Switch(s, at, x + w - UiTokens.S16, ty, UiTokens.S16, t.On, null, Toggle, i, t.Disabled);
                    Joins(s, list, stop++);
                    ty += UiTokens.Control;
                }
                if (g < m.Items.Length - 1)
                {
                    UiDraw.Box(s, at, x, ty + (CampaignGap - UiTokens.Hairline) / 2f, w, UiTokens.Hairline, UiRole.Rule, UiRole.None, 0f, UiFlags.Decor);
                }
                y = ty + CampaignGap;
            }
        }

        // ------------------------------------------------------------------------------------------------- settings

        // Two columns of cards, each of rows with their labels at the left and their controls at the right: the business's name with
        // Randomise, its kind as a choice, the uniforms and Save with what is not saved under it; the logo with its font, Save
        // logo and its shape and colours; the danger at each column's foot in a card of its own. A choice's list opens last, over the page.
        private static void SettingsPage(UiScene s, UiAt at, BizManModel m, float x, float y, float w, float bottom, IUiKeys keys)
        {
            float half = CardHalf(w), rx = x + half + UiTokens.CardGap, inner = half - UiTokens.CardPad * 2f;
            float labelW = UiDraw.SnapDown(Math.Min(UiDraw.LabelColumn(inner * 0.6f, m.NameLabel, m.KindLabel, m.FontLabel, m.UniformRoleLabel, m.UniformSetLabel), inner * 0.4f));
            float leftBottom = Danger(s, at, m, 0, x, half, bottom, keys, false), rightBottom = Danger(s, at, m, 1, rx, half, bottom, keys, false);
            UiCardBox lc = UiDraw.Card(s, at, x, y, half, leftBottom - y, m.PartTitle);
            UiAt on = at.In(lc.Item);
            float lx = lc.X, ly = lc.Y, fx = lx + labelW + UiTokens.S4, fw = lc.W - labelW - UiTokens.S4;
            int random = Find(m.Actions, DoRandom);
            float rbw = random >= 0 ? UiDraw.ButtonWidth(m.Actions[random].Kind, m.Actions[random].Label, m.Actions[random].Icon, m.Actions[random].Key, keys) : 0f;
            Label(s, on, lx, ly, labelW, m.NameLabel);
            UiDraw.TextField(s, on, fx, ly, fw - (rbw > 0f ? rbw + UiTokens.S3 : 0f), m.NameText, m.NamePlaceholder, Type, FieldName, false, m.Typing);
            if (random >= 0)
            {
                ref UiActionModel a = ref m.Actions[random];
                UiDraw.Button(s, on, fx + fw - rbw, ly, rbw, UiTokens.Control, a.Kind, a.Label, a.Icon, a.Key, keys, Action, a.Arg, a.Disabled);
            }
            ly += UiTokens.Control + UiTokens.S3;
            float kindY = ly;
            if (m.Kinds.Length > 0)
            {
                Label(s, on, lx, ly, labelW, m.KindLabel);
                UiDraw.Choice(s, on, fx, ly, fw, m.KindChosen >= 0 && m.KindChosen < m.Kinds.Length ? m.Kinds[m.KindChosen] : null, Kind, 0, m.Kinds.Length < 2);
                ly += UiTokens.Control + UiTokens.S3;
            }
            // Which preset each role wears: the game's own two lists under Settings, a preset chosen for a role the game's own way.
            float roleY = -1f, setY = -1f;
            if (m.UniformRoles.Length > 0)
            {
                roleY = ly;
                Label(s, on, lx, ly, labelW, m.UniformRoleLabel);
                UiDraw.Choice(s, on, fx, ly, fw, m.UniformRoleChosen >= 0 && m.UniformRoleChosen < m.UniformRoles.Length ? m.UniformRoles[m.UniformRoleChosen] : null,
                    UniformRole, 0, m.UniformRoles.Length < 2);
                ly += UiTokens.Control + UiTokens.S3;
                setY = ly;
                Label(s, on, lx, ly, labelW, m.UniformSetLabel);
                UiDraw.Choice(s, on, fx, ly, fw, m.UniformSetChosen >= 0 && m.UniformSetChosen < m.UniformSets.Length ? m.UniformSets[m.UniformSetChosen] : null,
                    UniformSet, 0, m.UniformSets.Length < 2);
                ly += UiTokens.Control + UiTokens.S3;
            }
            if (!string.IsNullOrEmpty(m.UniformsNote))
            {
                float th = UiDraw.Snap(UiTextRules.WrappedHeight(m.UniformsNote, UiStyle.Small, fw, 3));
                UiDraw.Text(s, on, fx, ly, fw, UiStyle.Small, UiRole.Text2, m.UniformsNote, UiFlags.Label | UiFlags.Wrap, 3);
                ly += th + UiTokens.S3;
            }
            if (!string.IsNullOrEmpty(m.Uniforms))
            {
                ly += UiDraw.LinkRow(s, on, fx, ly, fw, UiTokens.Control, m.Uniforms, Uniforms, 0) + UiTokens.S3;
            }
            int save = Find(m.Actions, DoSave);
            if (save >= 0)
            {
                ref UiActionModel a = ref m.Actions[save];
                UiButtonKind kind = a.Disabled ? UiButtonKind.Secondary : a.Kind;   // nothing to save: it waits as the logo's Save does
                float bw = UiDraw.ButtonWidth(kind, a.Label, a.Icon, a.Key, keys);
                UiDraw.Button(s, on, fx, ly, bw, UiTokens.Control, kind, a.Label, a.Icon, a.Key, keys, Action, a.Arg, a.Disabled);
                if (!string.IsNullOrEmpty(m.Lead))
                {
                    // What is not saved stands beside Save, the one it is about, or under it where a language's words want more room.
                    float nx = fx + bw + UiTokens.S4, ny = ly, right = lc.X + lc.W;
                    if (UiTextRules.Lines(m.Lead, UiStyle.Small, right - nx - UiTokens.Icon - UiTokens.S2, 3, out float _) > 2)
                    {
                        nx = fx;
                        ny = ly + UiTokens.Control + UiTokens.S2;
                    }
                    UiDraw.Icon(s, on, nx, ny + (UiTokens.Control - UiTokens.Icon) / 2f, UiTokens.Icon, UiIcon.Warning, UiRole.Warn, UiFlags.Middle, true);
                    float tx = nx + UiTokens.Icon + UiTokens.S2;
                    UiDraw.Text(s, on, tx, ny, right - tx, UiStyle.Small, UiRole.Text2, m.Lead, UiFlags.Label | UiFlags.Wrap, 2);
                }
            }
            Settle(s, lc);
            float fontY = -1f, ofx = rx + UiTokens.CardPad + labelW + UiTokens.S4, ofw = inner - labelW - UiTokens.S4;
            if (!string.IsNullOrEmpty(m.LogoTitle))
            {
                UiCardBox rc = UiDraw.Card(s, at, rx, y, half, rightBottom - y, m.LogoTitle);
                UiAt onLogo = at.In(rc.Item);
                float ry = rc.Y, tile = UiTokens.S16 + UiTokens.S8 + UiTokens.S4;
                Label(s, onLogo, rc.X, ry, labelW, m.LogoLabel);
                Picture(s, onLogo, m.Picture, m.PictureAspect, m.Head != null ? m.Head.Glyph : UiIcon.Store, ofx, ry, tile, tile, UiTokens.S8, true);
                ry += tile + UiTokens.S3;
                if (m.Fonts.Length > 0)
                {
                    fontY = ry;
                    Label(s, onLogo, rc.X, ry, labelW, m.FontLabel);
                    UiDraw.Choice(s, onLogo, ofx, ry, ofw, m.FontChosen >= 0 && m.FontChosen < m.Fonts.Length ? m.Fonts[m.FontChosen] : null, Font, 0, false);
                    ry += UiTokens.Control + UiTokens.S3;
                }
                int more = Find(m.Actions, DoLogoEdit);
                if (more >= 0)
                {
                    ry += UiDraw.LinkRow(s, onLogo, ofx, ry, ofw, UiTokens.Control, m.Actions[more].Label, Action, m.Actions[more].Arg) + UiTokens.S3;
                }
                int logo = Find(m.Actions, DoSaveLogo);
                if (logo >= 0)
                {
                    ref UiActionModel a = ref m.Actions[logo];
                    float bw = UiDraw.ButtonWidth(a.Kind, a.Label, a.Icon, a.Key, keys);
                    UiDraw.Button(s, onLogo, ofx, ry, bw, UiTokens.Control, a.Kind, a.Label, a.Icon, a.Key, keys, Action, a.Arg, a.Disabled);
                }
                Settle(s, rc);
            }
            Danger(s, at, m, 0, x, half, bottom, keys, true);
            Danger(s, at, m, 1, rx, half, bottom, keys, true);
            if (m.KindOpen && m.Kinds.Length > 0)
            {
                Behind(s, x, y, w, bottom);
                UiDraw.ChoiceList(s, at, fx, kindY + UiTokens.Control + UiTokens.S1, fw, m.Kinds, m.Kinds.Length, m.KindChosen, 0f, KindOption);
            }
            else if (m.UniformRoleOpen && m.UniformRoles.Length > 0 && roleY >= 0f)
            {
                Behind(s, x, y, w, bottom);
                UiDraw.ChoiceList(s, at, fx, roleY + UiTokens.Control + UiTokens.S1, fw, m.UniformRoles, m.UniformRoles.Length, m.UniformRoleChosen, 0f, UniformRoleOption);
            }
            else if (m.UniformSetOpen && m.UniformSets.Length > 0 && setY >= 0f)
            {
                Behind(s, x, y, w, bottom);
                UiDraw.ChoiceList(s, at, fx, setY + UiTokens.Control + UiTokens.S1, fw, m.UniformSets, m.UniformSets.Length, m.UniformSetChosen, 0f, UniformSetOption);
            }
            else if (m.FontOpen && m.Fonts.Length > 0 && fontY >= 0f)
            {
                Behind(s, x, y, w, bottom);
                UiDraw.ChoiceList(s, at, ofx, fontY + UiTokens.Control + UiTokens.S1, ofw, m.Fonts, m.Fonts.Length, m.FontChosen, 0f, FontOption);
            }
        }

        // The danger at a column's foot, the nth of the page's destructive actions in a card of its own under the sentence the game words for it (what the
        // lease's end gives back, that a shutdown is for good), each the game's own question first. Without lay it only says where the room above it ends.
        private static float Danger(UiScene s, UiAt at, BizManModel m, int nth, float x, float w, float bottom, IUiKeys keys, bool lay)
        {
            int seen = 0;
            for (int i = 0; i < m.Actions.Length; i++)
            {
                ref UiActionModel a = ref m.Actions[i];
                if (a.Kind != UiButtonKind.Destructive || seen++ != nth)
                {
                    continue;
                }
                float inner = w - UiTokens.CardPad * 2f;
                string note = a.Arg == DoTerminate ? m.TerminateNote : a.Arg == DoShutdown ? m.ShutdownNote : null;
                float th = string.IsNullOrEmpty(note) ? 0f : UiDraw.Snap(UiTextRules.WrappedHeight(note, UiStyle.Small, inner, 3)) + UiTokens.S2;
                float h = UiDraw.CardChrome(false) + th + UiTokens.Control, top = bottom - h;
                if (!lay)
                {
                    return top - UiTokens.CardGap;
                }
                UiCardBox c = UiDraw.Card(s, at, x, top, w, h, null, 0f, false);
                UiAt on = at.In(c.Item);
                if (th > 0f)
                {
                    UiDraw.Text(s, on, c.X, c.Y, c.W, UiStyle.Small, UiRole.Text2, note, UiFlags.Label | UiFlags.Wrap, 3);
                }
                float bw = UiDraw.ButtonWidth(a.Kind, a.Label, a.Icon, a.Key, keys);
                UiDraw.Button(s, on, c.X, c.Y + th, bw, UiTokens.Control, a.Kind, a.Label, a.Icon, a.Key, keys, Action, a.Arg, a.Disabled);
                return top - UiTokens.CardGap;
            }
            return bottom;
        }

        // A field's label at the left of its row, in the quiet colour, on the control's middle.
        private static void Label(UiScene s, UiAt at, float x, float y, float w, string words)
        {
            UiDraw.TextMiddle(s, at, x, y, UiTokens.Control, w, UiStyle.Body, UiRole.Text2, words, UiFlags.Label | UiFlags.Truncate);
        }

        // ------------------------------------------------------------------------------------------------- real estate

        // Two columns of cards: the rent, its new price as a slider with Apply, and the unit of its own at the left; selling it and
        // the building's facts at the right.
        private static void EstatePage(UiScene s, UiAt at, BizManModel m, float x, float y, float w, float bottom, IUiKeys keys)
        {
            float cw = CardHalf(w), rx = x + cw + UiTokens.CardGap, ly = y;
            if (m.More.Length > 0)
            {
                UiCardBox c = Block(s, at, x, ly, cw, m.MoreTitle);
                UiAt on = at.In(c.Item);
                float cy = Facts(s, on, m.More, c.X, c.Y, c.W);
                if (!string.IsNullOrEmpty(m.SliderFigure))
                {
                    int apply = Find(m.Actions, DoApplyRent);
                    float bw = apply >= 0 ? UiDraw.ButtonWidth(m.Actions[apply].Kind, m.Actions[apply].Label, m.Actions[apply].Icon, m.Actions[apply].Key, keys) : 0f;
                    cy += UiTokens.S3;
                    Label(s, on, c.X, cy, UiDraw.SnapDown(c.W * 0.3f), m.SliderLabel);
                    float sx = c.X + UiDraw.SnapDown(c.W * 0.3f) + UiTokens.S3, sw = c.W - (sx - c.X) - (bw > 0f ? bw + UiTokens.S3 : 0f);
                    UiDraw.Slider(s, on, sx, cy, sw, m.SliderFigure, m.SliderShare, Slider, 0, false, m.SliderHeld);
                    m.SliderX = sx;
                    m.SliderW = sw;
                    if (apply >= 0)
                    {
                        ref UiActionModel a = ref m.Actions[apply];
                        UiDraw.Button(s, on, c.X + c.W - bw, cy, bw, UiTokens.Control, a.Kind, a.Label, a.Icon, a.Key, keys, Action, a.Arg, a.Disabled);
                    }
                    cy += UiTokens.Control;
                }
                ly = EndBlock(s, c, Paragraph(s, on, m.Lead, c.X, cy, c.Y, c.W));
            }
            if (!string.IsNullOrEmpty(m.SecondTitle))
            {
                UiCardBox c = Block(s, at, x, ly, cw, m.SecondTitle);
                UiAt on = at.In(c.Item);
                float cy = Paragraph(s, on, m.SecondEmpty, c.X, c.Y, c.Y, c.W);
                int unit = Find(m.Actions, DoTakeoverUnit);
                if (unit >= 0)
                {
                    ref UiActionModel a = ref m.Actions[unit];
                    float bw = UiDraw.ButtonWidth(a.Kind, a.Label, a.Icon, a.Key, keys);
                    cy += cy > c.Y ? UiTokens.S3 : 0f;
                    UiDraw.Button(s, on, c.X, cy, bw, UiTokens.Control, a.Kind, a.Label, a.Icon, a.Key, keys, Action, a.Arg, a.Disabled);
                    cy += UiTokens.Control;
                }
                EndBlock(s, c, cy);
            }
            float ry = FactsCard(s, at, m.PartTitle, m.Facts, rx, y, cw);
            ry = AmountCard(s, at, m.Amount, null, null, rx, ry, cw, keys);
            int cancel = Find(m.Actions, DoCancelSale);
            if (cancel >= 0)
            {
                UiCardBox c = Block(s, at, rx, ry, cw, null);
                UiAt on = at.In(c.Item);
                float cy = Paragraph(s, on, m.ItemsEmpty, c.X, c.Y, c.Y, c.W);
                ref UiActionModel a = ref m.Actions[cancel];
                float bw = UiDraw.ButtonWidth(a.Kind, a.Label, a.Icon, a.Key, keys);
                cy += cy > c.Y ? UiTokens.S3 : 0f;
                UiDraw.Button(s, on, c.X, cy, bw, UiTokens.Control, a.Kind, a.Label, a.Icon, a.Key, keys, Action, a.Arg, a.Disabled);
                ry = EndBlock(s, c, cy + UiTokens.Control);
            }
            ry = FactsCard(s, at, m.FactsTitle, m.BuildingFacts, rx, ry, cw);
            // The building's photo, the game's own tab shows it with the address: as tall as the room under the facts leaves it, never past its own shape.
            float room = bottom - ry;
            if (!string.IsNullOrEmpty(m.Picture) && room >= UiDraw.CardChrome(false) + UiTokens.S16)
            {
                PhotoCard(s, at, m.Picture, m.PictureAspect, UiIcon.Image, rx, ry, cw, room);
            }
        }

        // ------------------------------------------------------------------------------------------------- the game's own view

        // A section only the game's own view shows yet: its glyph on a tile, what it is, why it opens there and the button
        // that opens it, held in the middle of a card that fills the page so it reads as meant.
        private static void ClassicPage(UiScene s, UiAt at, BizManModel m, float x, float y, float w, float bottom, IUiKeys keys)
        {
            UiCardBox c = UiDraw.Card(s, at, x, y, w, bottom - y, null);
            at = at.In(c.Item);
            x = c.X;
            y = c.Y;
            w = c.W;
            bottom = c.Bottom;
            int open = Find(m.Actions, DoClassic);
            float bw = UiDraw.SnapDown(Math.Min(w - UiTokens.S8 * 2f, UiTokens.S16 * 8f));
            float block = UiTokens.S12 + UiTokens.S4 + (string.IsNullOrEmpty(m.ClassicTitle) ? 0f : UiTextRules.WrappedHeight(m.ClassicTitle, UiStyle.Title, bw, 2))
                + (string.IsNullOrEmpty(m.ClassicBody) ? 0f : UiTokens.S2 + UiTextRules.WrappedHeight(m.ClassicBody, UiStyle.Body, bw, 3));
            float ah = open >= 0 ? UiTokens.S5 + UiTokens.Control : 0f;
            block = (float)Math.Ceiling((block + UiTokens.S1) / UiTokens.S1) * UiTokens.S1;   // the state's room on the grid, its lines whole inside it
            float top = UiDraw.Snap(y + Math.Max(0f, (bottom - y - block - ah) / 2f));
            UiDraw.EmptyState(s, at, x, top, w, block, m.ClassicIcon, m.ClassicTitle, m.ClassicBody, null, -1, keys);
            if (open >= 0)
            {
                ref UiActionModel a = ref m.Actions[open];
                float btn = Math.Min(w - UiTokens.S4, UiDraw.ButtonWidth(UiButtonKind.Primary, a.Label, a.Icon, a.Key, keys));
                UiDraw.Button(s, at, x + UiDraw.SnapDown((w - btn) / 2f), UiDraw.Snap(top + block + UiTokens.S5), btn, UiTokens.Control, UiButtonKind.Primary, a.Label, a.Icon,
                    a.Key, keys, Classic, 0, a.Disabled);
            }
        }

        /// <summary>The index of the action that does a thing, or -1.</summary>
        private static int Find(UiActionModel[] actions, int what)
        {
            for (int i = 0; actions != null && i < actions.Length; i++)
            {
                if (actions[i].Arg == what)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
