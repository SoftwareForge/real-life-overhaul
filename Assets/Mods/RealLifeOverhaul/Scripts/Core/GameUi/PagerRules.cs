namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// Which app stands on which page of the phone's apps, and where the More apps button stands: fifteen tiles a page on
    /// the HUD phone, on the full menu's row as many as fit from the title's widest name to the money's box (worked out
    /// again only when the bar's width or where that name ends changes), the button on every page's last tile so it never
    /// moves. Game-free; checked offline (ContractCheck PagerChecks).
    /// </summary>
    public static class PagerRules
    {
        public const int PhoneTiles = PhoneGridRules.Columns * PhoneGridRules.Rows;   // three wide and five high, the grid scaled to fit its box (PhoneGridRules)
        public const int PhoneTilesBuilt = 8;   // the game's two by four (cells of 250 by 225 in a box 868 high): where another mod sizes the phone by its buttons; the kit's app row
        public const int GameRowApps = 7;    // the full menu's row when the game's own apps cannot be counted: the game's seven (Build 3682)
        public const int LeastTiles = 2;     // one app and the button: the fewest a page can have

        /// <summary>The game's own row on the full menu (its width, and a page until measured): its own apps; seven when fewer than <see cref="LeastTiles"/> were counted.</summary>
        public static int StripTiles(int ownApps)
        {
            return ownApps >= LeastTiles ? ownApps : GameRowApps;
        }

        public const float WidthTolerance = 0.5f;   // canvas pixels: a smaller change of the bar's width is no change of screen
        public const float TitleGap = 20f;          // canvas pixels from the title's widest name to the row: the row's own spacing

        /// <summary>The tiles that fit this room, at least <see cref="LeastTiles"/>; no cap: the row uses the width there is.</summary>
        public static int StripTiles(float room, float pitch, float spacing)
        {
            return StripTiles(room, pitch, spacing, int.MaxValue);
        }

        /// <summary>As the tiles that fit, at most <paramref name="most"/> (the game's own row, the cap before 7 Dec 2026, when measuring the room failed).</summary>
        public static int StripTiles(float room, float pitch, float spacing, int most)
        {
            int fit = Fit(room, pitch, spacing);
            fit = fit > most ? most : fit;
            return fit < LeastTiles ? LeastTiles : fit;
        }

        /// <summary>
        /// Where the title's widest name ends: its left edge plus that name, no further than its box (the game's label
        /// wraps there); NaN while either is not known.
        /// </summary>
        public static float TitleEnd(float left, float widest, float box)
        {
            if (float.IsNaN(left) || float.IsInfinity(left) || !(widest >= 0f) || float.IsInfinity(widest))
            {
                return float.NaN;
            }
            return left + (box > 0f && widest > box ? box : widest);
        }

        /// <summary>Where the row's pages may begin: <see cref="TitleGap"/> after the title; where the game's own row begins without one.</summary>
        public static float RowStart(float titleEnd, float gameStart)
        {
            return float.IsNaN(titleEnd) ? gameStart : titleEnd + TitleGap;
        }

        /// <summary>Where every page begins: a full page centred in the room, or the room's start when it does not fit or is not known.</summary>
        public static float PageStart(float rowStart, float room, int tiles, float pitch, float spacing)
        {
            float spare = room - RowWidth(tiles, pitch, spacing);
            return spare > 0f ? rowStart + spare * 0.5f : rowStart;   // NaN is no spare
        }

        /// <summary>The row's tiles are to be worked out again: the first time (NaN measured) and when the bar's width changed.</summary>
        public static bool Remeasure(float barWidth, float measuredFor)
        {
            return !(System.Math.Abs(barWidth - measuredFor) <= WidthTolerance);
        }

        /// <summary>The game's items first, then the others, each as they stand, into <paramref name="order"/>; returns how many are the game's.</summary>
        public static int GameFirst(bool[] game, int count, int[] order)
        {
            if (game == null || order == null || count <= 0)
            {
                return 0;
            }
            if (count > game.Length || count > order.Length)
            {
                count = game.Length < order.Length ? game.Length : order.Length;
            }
            int at = 0;
            for (int i = 0; i < count; i++)
            {
                if (game[i])
                {
                    order[at++] = i;
                }
            }
            int games = at;
            for (int i = 0; i < count; i++)
            {
                if (!game[i])
                {
                    order[at++] = i;
                }
            }
            return games;
        }

        /// <summary>
        /// The page a view opens on when the phone goes into a folder or back out (its Back tile, the cancel key): always the
        /// first, where a folder's first apps and the home screen's pins stand (the owner, 8 Dec 2026).
        /// </summary>
        public const int GoPage = 0;

        /// <summary>The mod's apps in the one order of both phones: the day, work and study, money, business, then the Guide and the options.</summary>
        public static readonly string[] ModOrder =
        {
            "RealLifePlanner", "RealLifeFlare", "RealLifeCalendar", "RealLifeCamera", "RealLifeGallery", "RealLifeHealth", "RealLifeDynasty", "RealLifeNewsstand", "RealLifeLedger",
            "RealLifeCareer", "RealLifeCampus", "RealLifeOpenRoles", "RealLifeMarketplace",
            "RealLifeFinance", "RealLifeBanks", "RealLifeGiving", "RealLifeOwnBank", "RealLifeStocks", "RealLifeEconomy",
            "RealLifeCompany", "RealLifeBrands", "RealLifeServices", "RealLifeVentures", "RealLifeOnline", "RealLifeEstate", "RealLifeDealer",
            "RealLifeBuilders",
            "RealLifeTechSector", "RealLifeSuppliers", "RealLifeHolding", "RealLifeOverhaulUtilities", "RealLifeInsurance",
            "RealLifeGuide", "RealLifeSettings", "RealLifeStaff",
            "RealLifeParties"
        };

        private const int RankStep = 100;   // places kept under each name, room to put a name between two without moving the rest

        /// <summary>A button's place among the mod's apps (its <see cref="ModOrder"/> index times <see cref="RankStep"/>); -1 for another mod's.</summary>
        public static int ModRank(string name)
        {
            int at = IndexOf(name);
            return at >= 0 ? at * RankStep : -1;
        }

        /// <summary>The place of a name in <see cref="ModOrder"/>, from 0; -1 for none.</summary>
        public static int IndexOf(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return -1;
            }
            for (int i = 0; i < ModOrder.Length; i++)
            {
                if (string.Equals(name, ModOrder[i], System.StringComparison.Ordinal))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>The game's items first, then the mod's by rank, then the rest, each as they stand, into <paramref name="order"/>; returns the game's count.</summary>
        public static int Arrange(bool[] game, int[] rank, int count, int[] order)
        {
            if (rank == null)
            {
                return GameFirst(game, count, order);
            }
            if (game == null || order == null || count <= 0)
            {
                return 0;
            }
            if (count > game.Length || count > order.Length || count > rank.Length)
            {
                count = System.Math.Min(game.Length, System.Math.Min(order.Length, rank.Length));
            }
            int at = 0;
            for (int i = 0; i < count; i++)
            {
                if (game[i])
                {
                    order[at++] = i;
                }
            }
            int games = at;
            // The mod's: each next is the least rank not yet placed, the first standing of equal ones.
            int last = -1, lastAt = -1;
            while (true)
            {
                int best = -1;
                for (int i = 0; i < count; i++)
                {
                    if (game[i] || rank[i] < 0)
                    {
                        continue;
                    }
                    bool after = rank[i] > last || (rank[i] == last && i > lastAt);
                    if (after && (best < 0 || rank[i] < rank[best]))
                    {
                        best = i;
                    }
                }
                if (best < 0)
                {
                    break;
                }
                order[at++] = best;
                last = rank[best];
                lastAt = best;
            }
            for (int i = 0; i < count; i++)
            {
                if (!game[i] && rank[i] < 0)
                {
                    order[at++] = i;
                }
            }
            return games;
        }

        /// <summary>A row of this many tiles: each tile's pitch (its width and the gap after it), less the last gap.</summary>
        public static float RowWidth(int tiles, float pitch, float spacing)
        {
            return tiles > 0 ? tiles * pitch - spacing : 0f;
        }

        /// <summary>How many tiles of this pitch fit in this room (none in a room of no width).</summary>
        public static int Fit(float room, float pitch, float spacing)
        {
            if (!(pitch > 0f) || !(room > 0f))
            {
                return 0;
            }
            double fit = System.Math.Floor((room + spacing) / pitch + 1e-4);   // a hair over, so a row that fills the room exactly fits it
            return fit > 100000.0 ? 100000 : (int)fit;   // a room with no end holds a great many, not an overflow
        }

        /// <summary>Pages for this many apps on pages of this many tiles; 1 when they all fit.</summary>
        public static int Pages(int count, int tiles)
        {
            tiles = Tiles(tiles);
            if (count <= tiles)
            {
                return 1;
            }
            int each = tiles - 1;
            return (count + each - 1) / each;
        }

        /// <summary>Apps on a full page: every tile with one page, every tile but the button's with more.</summary>
        public static int PerPage(int count, int tiles)
        {
            tiles = Tiles(tiles);
            return count <= tiles ? tiles : tiles - 1;
        }

        /// <summary>The page the app at this place (from 0) is on.</summary>
        public static int PageOf(int index, int count, int tiles)
        {
            if (index <= 0)
            {
                return 0;
            }
            int page = index / PerPage(count, tiles);
            int last = Pages(count, tiles) - 1;
            return page < last ? page : last;
        }

        /// <summary>Apps on this page (from 0): a full page, the rest on the last, none past it.</summary>
        public static int PageSize(int page, int count, int tiles)
        {
            if (page < 0 || count <= 0)
            {
                return 0;
            }
            int each = PerPage(count, tiles);
            int left = count - page * each;
            return left <= 0 ? 0 : left < each ? left : each;
        }

        /// <summary>The tile (from 0) an app stands on in its page.</summary>
        public static int TileOf(int index, int count, int tiles)
        {
            return index < 0 ? 0 : index - PageOf(index, count, tiles) * PerPage(count, tiles);
        }

        /// <summary>The button's tile (from 0): the last of every page.</summary>
        public static int ButtonTile(int tiles)
        {
            return Tiles(tiles) - 1;
        }

        public static bool ButtonShown(int pages)
        {
            return pages > 1;
        }

        /// <summary>The button's page: the next, and from the last back to the first.</summary>
        public static int Next(int page, int pages)
        {
            if (pages <= 1)
            {
                return 0;
            }
            int next = page + 1;
            return next >= pages || next < 0 ? 0 : next;
        }

        /// <summary>The wheel's page: one on or back, stopping at either end.</summary>
        public static int Wheel(int page, int pages, bool down)
        {
            int to = page + (down ? 1 : -1);
            return to < 0 ? 0 : to > pages - 1 ? (pages > 0 ? pages - 1 : 0) : to;
        }

        /// <summary>The page counted from 1 ("2" of "3"), for the text's {page} and {pages}.</summary>
        public static void Shown(int page, int pages, out int shown, out int of)
        {
            of = pages > 1 ? pages : 1;
            shown = page < 0 ? 1 : page >= of ? of : page + 1;
        }

        private static int Tiles(int tiles)
        {
            return tiles < LeastTiles ? LeastTiles : tiles;
        }
    }
}
