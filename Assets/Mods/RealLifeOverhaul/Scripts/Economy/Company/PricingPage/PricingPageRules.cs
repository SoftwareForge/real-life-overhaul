using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>A box on screen by its edges, in one space (the world's, for the game's page).</summary>
    public struct PageBox
    {
        public float Left, Bottom, Right, Top;

        public PageBox(float left, float bottom, float right, float top)
        {
            Left = left;
            Bottom = bottom;
            Right = right;
            Top = top;
        }

        public float Width => Right - Left;

        public float Height => Top - Bottom;

        public PageBox Moved(float x, float y) => new PageBox(Left + x, Bottom + y, Right + x, Top + y);

        /// <summary>The two share some area, more than a hair's breadth.</summary>
        public bool Overlaps(PageBox o, float hair) =>
            Left < o.Right - hair && o.Left < Right - hair && Bottom < o.Top - hair && o.Bottom < Top - hair;

        public bool Inside(PageBox o, float hair) =>
            Left >= o.Left - hair && Right <= o.Right + hair && Bottom >= o.Bottom - hair && Top <= o.Top + hair;
    }

    /// <summary>
    /// Where the Strategy button stands on the game's Pricing Managers page (<see cref="PricingStrategyPage"/>): a copy of Apply
    /// suggested prices, as large, beside it on its left, else on its right, else under it, inside the box both share and clear of
    /// every other part of it (a part holding Apply whole is its backdrop). While the game hides Apply, Apply's own slot comes first.
    /// Game-free; checked offline (EconomyCheck).
    /// </summary>
    public static class PricingPageRules
    {
        public const int None = 0, Left = 1, Right = 2, Below = 3, Slot = 4;
        private const float Hair = 0.5f;

        /// <summary>
        /// The first place of Apply's own slot (only while Apply is hidden), left, right and below that lies in <paramref name="room"/>
        /// (unless it has no size: then anywhere) and overlaps none of <paramref name="others"/>; <see cref="None"/> if none does.
        /// <paramref name="gap"/> is in the boxes' space.
        /// </summary>
        public static int Spot(PageBox apply, bool applyShown, PageBox room, IList<PageBox> others, float gap, out PageBox at)
        {
            if (!applyShown && Clear(apply, apply, room, others))
            {
                at = apply;
                return Slot;
            }
            for (int spot = Left; spot <= Below; spot++)
            {
                at = spot == Left ? apply.Moved(-(apply.Width + gap), 0f) : spot == Right ? apply.Moved(apply.Width + gap, 0f) : apply.Moved(0f, -(apply.Height + gap));
                if (Clear(at, apply, room, others))
                {
                    return spot;
                }
            }
            at = apply;
            return None;
        }

        // A part that holds Apply whole is a backdrop (the bar's picture), not a part the button would lie across.
        private static bool Clear(PageBox at, PageBox apply, PageBox room, IList<PageBox> others)
        {
            if (room.Width > 1f && room.Height > 1f && !at.Inside(room, Hair))
            {
                return false;
            }
            for (int i = 0; others != null && i < others.Count; i++)
            {
                if (!apply.Inside(others[i], Hair) && at.Overlaps(others[i], Hair))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
