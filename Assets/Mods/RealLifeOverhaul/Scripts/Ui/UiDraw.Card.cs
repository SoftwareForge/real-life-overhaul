using System;

namespace RealLifeOverhaul.Ui
{
    /// <summary>Where a card's body and head tools go: its box item and the room inside it.</summary>
    public struct UiCardBox
    {
        public int Item;
        public float X, Y, W, Bottom;   // the body's left, top, width and foot
        public float HeadY;             // the head's top (the card's top)
        public float HeadRight;         // the right edge the head's tools may reach
        public float ToolY;             // the top of a head tool, a ControlSmall high, in the middle of the head
    }

    /// <summary>The kit's card: a framed block on a window's surface, a section's head and its body.</summary>
    public static partial class UiDraw
    {
        /// <summary>
        /// A card: a panel box with a clear edge. A title gives it a head (<see cref="UiTokens.CardHead"/> high: the label
        /// in capitals, a hairline under it); <paramref name="headTools"/> is the width kept at the head's right for
        /// controls (each <see cref="UiTokens.ControlSmall"/> high at <see cref="UiCardBox.ToolY"/>), the title ends before it.
        /// <paramref name="stretched"/> marks the card as filling its room like the window's body (chrome), so the lists inside are
        /// checked against it. Returns the body's room.
        /// </summary>
        public static UiCardBox Card(UiScene s, UiAt at, float x, float y, float w, float h, string title, float headTools = 0f, bool stretched = true)
        {
            int box = Box(s, at, x, y, w, h, UiRole.Panel, UiRole.CardEdge, UiTokens.RadiusPanel, stretched ? UiFlags.Chrome : UiFlags.None);
            bool head = !string.IsNullOrEmpty(title);
            float right = x + w - UiTokens.CardPad;
            if (head)
            {
                UiAt on = at.In(box);
                float room = w - UiTokens.CardPad * 2f - (headTools > 0f ? headTools + UiTokens.S2 : 0f);
                TextMiddle(s, on, x + UiTokens.CardPad, y, UiTokens.CardHead, Math.Max(0f, room), UiStyle.SectionHeader, UiRole.Text, title, UiFlags.Label | UiFlags.Truncate);
                Box(s, on, x, y + UiTokens.CardHead - UiTokens.Hairline, w, UiTokens.Hairline, UiRole.Rule, UiRole.None, 0f, UiFlags.Decor);
            }
            return new UiCardBox
            {
                Item = box, X = x + UiTokens.CardPad, Y = (head ? y + UiTokens.CardHead : y) + UiTokens.CardPad, W = w - UiTokens.CardPad * 2f,
                Bottom = y + h - UiTokens.CardPad, HeadY = y, HeadRight = right, ToolY = y + (UiTokens.CardHead - UiTokens.ControlSmall) / 2f
            };
        }

        /// <summary>The height a card adds round its body: its head when it has one, and its padding above and below.</summary>
        public static float CardChrome(bool head) => (head ? UiTokens.CardHead : 0f) + UiTokens.CardPad * 2f;
    }
}
