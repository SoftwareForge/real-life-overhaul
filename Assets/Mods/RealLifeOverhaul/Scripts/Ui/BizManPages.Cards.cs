using System;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// What BizMan's pages share of the kit's card: a block as a card as tall as what it holds, and the page's own actions in a
    /// card at its foot. Every section of every page is a card of its own, its label in the card's head. Game-free.
    /// </summary>
    public static partial class BizManPages
    {
        // The page's two columns of cards: each half of its width with the one card gap between.
        private static float CardHalf(float w) => UiDraw.SnapDown((w - UiTokens.CardGap) / 2f);

        // A card with room for its head and padding only: laid first so what it holds stands inside it, then cut to that by EndBlock.
        private static UiCardBox Block(UiScene s, UiAt at, float x, float y, float w, string title) =>
            UiDraw.Card(s, at, x, y, w, UiDraw.CardChrome(!string.IsNullOrEmpty(title)), title, 0f, false);

        // The block cut to where its content ends (padding added). Returns the y under it, a card gap further.
        private static float EndBlock(UiScene s, UiCardBox c, float end)
        {
            float h = Math.Max(s.Items[c.Item].H, UiDraw.Snap(end + UiTokens.CardPad - c.HeadY));
            s.Items[c.Item].H = h;
            return c.HeadY + h + UiTokens.CardGap;
        }

        // A card laid in all the room it may take, cut to what it holds: as tall as its content (padding added) and no longer chrome, unless a list
        // in it scrolls (it keeps the room) or its content fills it (an empty state). Call right after its content is laid. Returns the y under it.
        private static float Settle(UiScene s, UiCardBox c)
        {
            ref UiItem card = ref s.Items[c.Item];
            float end = c.Y;
            for (int i = c.Item + 1; i < s.ItemCount; i++)
            {
                ref UiItem it = ref s.Items[i];
                if (it.Layer != card.Layer || (it.Kind == UiKind.Text && string.IsNullOrEmpty(it.Text)))
                {
                    continue;
                }
                float foot = it.Y + it.H;
                if (it.Clip >= 0)
                {
                    ref UiClip clip = ref s.Clips[it.Clip];
                    if (clip.ContentHeight > clip.H + 0.5f)
                    {
                        return c.HeadY + card.H + UiTokens.CardGap;
                    }
                    foot = clip.Y + it.Y - clip.Offset + it.H;
                }
                end = Math.Max(end, foot);
            }
            float h = UiDraw.Snap(end + UiTokens.CardPad - c.HeadY);
            card.H = Math.Min(card.H, h);
            card.Flags &= ~UiFlags.Chrome;   // nothing scrolls: the card is as tall as its content, whatever the room was
            return c.HeadY + card.H + UiTokens.CardGap;
        }

        // What a block of this body's height takes, with its gap under it.
        private static float BlockHeight(string title, float body) => UiDraw.CardChrome(!string.IsNullOrEmpty(title)) + body + UiTokens.CardGap;

        // A sentence under what a block holds so far (the y that ends at, the block's top): a gap between, none where it is the first. Returns where it ends.
        private static float Paragraph(UiScene s, UiAt at, string words, float x, float y, float top, float w) =>
            string.IsNullOrEmpty(words) ? y : Lead(s, at, words, x, y > top ? y + UiTokens.S2 : y, w, 0f);

        // Two blocks side by side, each cut to its own content: they differ in height where their content does. Returns the y under the taller.
        private static float EndBlocks(UiScene s, UiCardBox? a, float endA, UiCardBox? b, float endB) =>
            Math.Max(a != null ? EndBlock(s, a.Value, endA) : 0f, b != null ? EndBlock(s, b.Value, endB) : 0f);

        // The bottom of the page's room above the card its buttons stand in at the foot.
        private static float FootRoom(UiActionModel[] actions, float bottom) =>
            actions == null || actions.Length == 0 ? bottom : bottom - UiDraw.CardChrome(false) - UiTokens.Control - UiTokens.CardGap;

        // The width the buttons take side by side, and the height of their rows in a width: one row, or one to a row where they do not fit beside each other.
        private static float ButtonsWidth(UiActionModel[] actions, IUiKeys keys)
        {
            float sum = 0f;
            for (int i = 0; i < actions.Length; i++)
            {
                sum += UiDraw.ButtonWidth(actions[i].Kind, actions[i].Label, actions[i].Icon, actions[i].Key, keys) + (i > 0 ? UiTokens.S3 : 0f);
            }
            return sum;
        }

        private static float ButtonsHeight(UiActionModel[] actions, float w, IUiKeys keys) =>
            actions.Length == 0 ? 0f : ButtonsWidth(actions, keys) <= w ? UiTokens.Control : actions.Length * UiTokens.Control + (actions.Length - 1) * UiTokens.S2;

        // The buttons ending at a right edge in a width, the main one last: in one row, or one to a row (the main one lowest) where they do not fit. Returns their height.
        private static float ButtonRows(UiScene s, UiAt at, UiActionModel[] actions, float right, float w, float y, IUiKeys keys, int command)
        {
            if (ButtonsWidth(actions, keys) <= w)
            {
                Buttons(s, at, actions, right, y, keys, command);
                return UiTokens.Control;
            }
            float top = y;
            for (int i = 0; i < actions.Length; i++)
            {
                ref UiActionModel a = ref actions[i];
                float bw = UiDraw.ButtonWidth(a.Kind, a.Label, a.Icon, a.Key, keys);
                UiDraw.Button(s, at, right - bw, y, bw, UiTokens.Control, a.Kind, a.Label, a.Icon, a.Key, keys, command, a.Arg, a.Disabled);
                y += UiTokens.Control + UiTokens.S2;
            }
            return y - UiTokens.S2 - top;
        }

        // The page's own buttons in a card with no title at its foot, the main one last at the right.
        private static void FootBar(UiScene s, UiAt at, UiActionModel[] actions, float x, float w, float bottom, IUiKeys keys, int command)
        {
            if (actions == null || actions.Length == 0)
            {
                return;
            }
            float h = UiDraw.CardChrome(false) + UiTokens.Control;
            UiCardBox c = UiDraw.Card(s, at, x, bottom - h, w, h, null, 0f, false);
            Buttons(s, at.In(c.Item), actions, c.X + c.W, c.Y, keys, command);
        }

        // A block of facts in a card under its label; no card where there are no facts (a label alone is no block). Returns the y under it.
        private static float FactsCard(UiScene s, UiAt at, string title, BizManFact[] facts, float x, float y, float w)
        {
            if (Count(facts) == 0)
            {
                return y;
            }
            UiCardBox c = Block(s, at, x, y, w, title);
            return EndBlock(s, c, Facts(s, at.In(c.Item), facts, c.X, c.Y, c.W));
        }

        // A sentence in a card under its label; no card where there is no sentence. Returns the y under it.
        private static float LeadCard(UiScene s, UiAt at, string title, string words, float x, float y, float w)
        {
            if (string.IsNullOrEmpty(words))
            {
                return y;
            }
            UiCardBox c = Block(s, at, x, y, w, title);
            return EndBlock(s, c, Lead(s, at.In(c.Item), words, c.X, c.Y, c.W, 0f));
        }

        // An amount to offer in a card, its title in the head (the page's own where the amount has none and no sentence stands over it). Returns the y under it.
        private static float AmountCard(UiScene s, UiAt at, BizManAmount a, string partTitle, string lead, float x, float y, float w, IUiKeys keys)
        {
            if (a == null)
            {
                return y;
            }
            UiCardBox c = Block(s, at, x, y, w, AmountTitle(a, partTitle, lead));
            return EndBlock(s, c, Amount(s, at.In(c.Item), a, c.X, c.Y, c.W, keys));
        }

        private static string AmountTitle(BizManAmount a, string partTitle, string lead) =>
            string.IsNullOrEmpty(a.Title) && string.IsNullOrEmpty(lead) ? partTitle : a.Title;

        // A building's photo in a card with no title, as tall as its shape and the card's most allow, centred in it. Returns the y under it.
        private static float PhotoCard(UiScene s, UiAt at, string picture, float aspect, UiIcon glyph, float x, float y, float w, float most)
        {
            float inner = w - UiTokens.CardPad * 2f;
            float ph = UiDraw.SnapDown(Math.Max(0f, Math.Min(inner / PhotoAspect, most - UiDraw.CardChrome(false))));
            float pw = !string.IsNullOrEmpty(picture) && aspect > 0f && inner > ph * aspect ? UiDraw.SnapDown(ph * aspect) : inner;
            UiCardBox c = Block(s, at, x, y, w, null);
            Picture(s, at.In(c.Item), picture, aspect, glyph, c.X + UiDraw.SnapDown((inner - pw) / 2f), c.Y, pw, ph);
            return EndBlock(s, c, c.Y + ph);
        }
    }
}
