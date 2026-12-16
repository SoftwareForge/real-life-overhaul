namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The phone's home screen as a real phone has it: the apps the player pins first, in their order (the Planner and Flare
    /// until changed), then the game's, the five folders of the mod's apps, the mod's put on the home screen and other mods';
    /// the game's apps may go into a folder too. Every button in exactly one place, one the layout puts nowhere this version
    /// has on the home screen. Game-free; checked offline (ContractCheck PhoneLayoutChecks, PhonePinChecks).
    /// </summary>
    public static class PhoneLayoutRules
    {
        public const int Money = 0, Work = 1, Life = 2, Business = 3, Setup = 4;   // the folders, in the order they stand
        public const int FolderCount = 5;
        public const int Home = -1;      // a place: on the home screen by itself
        public const int Dock = -2;      // a place: first on the home screen (saved as "dock" by version 1; now a pin)
        public const int DockMost = 2;   // apps kept first by the RLO interface's phone, which reads pins as "dock"
        public const int MiniMost = 9;   // small pictures on a folder's tile: three rows of three
        public const int MiniRow = 3;    // ...a row of them
        public const int LeastStrip = 3; // tiles a folder's page needs on the full menu's row: Back, an app and More apps

        public const int GameItem = 0, ModItem = 1, OtherItem = 2;   // what a button of the grid is: the game's, the mod's, another mod's

        /// <summary>Each folder's name in the saved layout: never translated or changed.</summary>
        public static readonly string[] FolderIds = { "money", "work", "life", "business", "setup" };

        /// <summary>Each folder's name on its tile and its Back tile.</summary>
        public static readonly string[] FolderKeys =
        {
            "reallife_phone_folder_money", "reallife_phone_folder_work", "reallife_phone_folder_life", "reallife_phone_folder_business", "reallife_phone_folder_setup"
        };

        /// <summary>Where each app of <see cref="PagerRules.ModOrder"/> stands until moved: the Planner and Flare first on the home screen, the rest in their group's folder.</summary>
        public static readonly int[] Defaults =
        {
            Dock, Dock, Life, Life, Life, Life, Life, Money, Money,
            Work, Work, Work, Work,
            Money, Money, Money, Money, Money, Money,
            Business, Business, Business, Business, Business, Business, Business,
            Business,
            Business, Business, Business, Money, Money,
            Setup, Setup, Setup,
            Life
        };

        /// <summary>The apps pinned until the player changes the pins: the table's two kept first, in the mod's order.</summary>
        public static readonly string[] DefaultPins = { "RealLifePlanner", "RealLifeFlare" };

        /// <summary>Where a mod app stands while the player has not moved it (Dock: pinned by default); the home screen for a name not in the table.</summary>
        public static int DefaultOf(string id)
        {
            int at = PagerRules.IndexOf(id);
            return at >= 0 && at < Defaults.Length ? Defaults[at] : Home;
        }

        /// <summary>Where an app stands while not pinned and not moved: its folder, else the home screen (the game's apps, and the two pinned by default).</summary>
        public static int UsualPlace(string id)
        {
            int place = DefaultOf(id);
            return place == Dock ? Home : place;
        }

        /// <summary>A place this version has: a folder, the home screen or first on it.</summary>
        public static bool Known(int place)
        {
            return place == Home || place == Dock || place >= 0 && place < FolderCount;
        }

        /// <summary>A place as the saved layout writes it: a folder's id, "home" or "dock".</summary>
        public static string Token(int place)
        {
            return place == Dock ? "dock" : place >= 0 && place < FolderCount ? FolderIds[place] : "home";
        }

        /// <summary>A place from the saved layout's word; false for a word this version does not know (a later one's folder).</summary>
        public static bool FromToken(string token, out int place)
        {
            place = Home;
            if (token == "home")
            {
                return true;
            }
            if (token == "dock")
            {
                place = Dock;
                return true;
            }
            for (int f = 0; f < FolderCount; f++)
            {
                if (string.Equals(token, FolderIds[f], System.StringComparison.Ordinal))
                {
                    place = f;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Folders fit a row of this many tiles: the HUD phone's always, the full menu's from three (a 4:3 screen has two).</summary>
        public static bool FoldersFit(bool strip, int tiles)
        {
            return !strip || tiles >= LeastStrip;
        }

        /// <summary>The tiles of a page for the view's items: all but the Back tile on a folder's page.</summary>
        public static int ItemTiles(bool strip, int tiles, bool folderOpen)
        {
            int all = strip ? tiles : PagerRules.PhoneTiles;
            int held = all - (folderOpen ? 1 : 0);
            return held < PagerRules.LeastTiles ? PagerRules.LeastTiles : held;
        }

        /// <summary>
        /// The tile of the whole page (from 0) the More apps button stands on: the page's last, on the home screen and in
        /// every folder alike, so it never moves (the owner, 1 Nov 2026: "The next button must be at the bottom").
        /// </summary>
        public static int MoreTile(bool strip, int tiles)
        {
            return (strip ? (tiles < PagerRules.LeastTiles ? PagerRules.LeastTiles : tiles) : PagerRules.PhoneTiles) - 1;
        }

        /// <summary>
        /// The empty tiles after a short page's items, so its More apps button still stands on the last tile; none on a
        /// view of one page, which has no button.
        /// </summary>
        public static int Gaps(int onPage, int itemTiles, int pages)
        {
            if (pages <= 1)
            {
                return 0;
            }
            int gaps = itemTiles - 1 - (onPage < 0 ? 0 : onPage);
            return gaps < 0 ? 0 : gaps;
        }

        /// <summary>
        /// A grid's view as version 1 had it, for the RLO interface's phone: no pins, the apps in the place Dock kept first
        /// (at most two), leading on the HUD phone (<paramref name="keptFirst"/>) and after the game's on the full menu's row.
        /// </summary>
        public static int View(int[] kind, int[] place, int count, int folder, bool keptFirst, int[] view, int[] members)
        {
            return Lay(kind, place, null, false, count, folder, keptFirst, view, members);
        }

        /// <summary>
        /// A grid's view (a button's index, or -1 - folder for a folder's tile) and each folder's count; returns the view's
        /// length. On the home screen the pinned buttons lead in their order (<paramref name="pin"/>: a button's place among
        /// the pins, -1 for none), then the game's apps not in a folder, the folders, the mod's put on the home screen, other
        /// mods'. A pinned button is in no folder, whatever its place. The same on the HUD phone and the full menu's row.
        /// </summary>
        public static int View(int[] kind, int[] place, int[] pin, int count, int folder, int[] view, int[] members)
        {
            return Lay(kind, place, pin, true, count, folder, false, view, members);
        }

        private static int Lay(int[] kind, int[] place, int[] pin, bool pins, int count, int folder, bool keptFirst, int[] view, int[] members)
        {
            if (members != null)
            {
                for (int f = 0; f < members.Length; f++)
                {
                    members[f] = 0;
                }
            }
            if (kind == null || place == null || view == null || count <= 0)
            {
                return 0;
            }
            if (count > kind.Length || count > place.Length)
            {
                count = kind.Length < place.Length ? kind.Length : place.Length;
            }
            if (pin != null && count > pin.Length)
            {
                count = pin.Length;
            }
            for (int i = 0; i < count; i++)
            {
                int f = Pinned(pin, i) ? -1 : FolderOf(kind[i], place[i]);
                if (f >= 0 && members != null && f < members.Length)
                {
                    members[f]++;
                }
            }
            int at = 0;
            if (folder >= 0 && folder < FolderCount)
            {
                for (int i = 0; i < count && at < view.Length; i++)
                {
                    if (!Pinned(pin, i) && FolderOf(kind[i], place[i]) == folder)
                    {
                        view[at++] = i;
                    }
                }
                return at;
            }
            if (pins)
            {
                at = Pins(pin, count, view, at);
            }
            else if (keptFirst)
            {
                at = First(kind, place, count, view, at);
            }
            for (int i = 0; i < count && at < view.Length; i++)
            {
                if (kind[i] == GameItem && !Pinned(pin, i) && FolderOf(kind[i], place[i]) < 0)
                {
                    view[at++] = i;
                }
            }
            if (!pins && !keptFirst)
            {
                at = First(kind, place, count, view, at);
            }
            for (int f = 0; f < FolderCount && at < view.Length; f++)
            {
                if (members != null && f < members.Length && members[f] > 0)
                {
                    view[at++] = -1 - f;
                }
            }
            // The home screen's own: those put there, and any the layout puts nowhere this version has (without pins, a third kept first).
            int kept = 0;
            for (int i = 0; i < count && at < view.Length; i++)
            {
                if (kind[i] != ModItem || Pinned(pin, i))
                {
                    continue;
                }
                int p = place[i];
                if (p == Dock)
                {
                    if (!pins && kept++ < DockMost)
                    {
                        continue;
                    }
                }
                else if (Known(p) && p != Home)
                {
                    continue;
                }
                view[at++] = i;
            }
            for (int i = 0; i < count && at < view.Length; i++)
            {
                if (kind[i] != GameItem && kind[i] != ModItem && !Pinned(pin, i))
                {
                    view[at++] = i;
                }
            }
            return at;
        }

        private static bool Pinned(int[] pin, int i)
        {
            return pin != null && pin[i] >= 0;
        }

        // The pinned buttons by their place among the pins; buttons of one name (a copy) in the grid's order.
        private static int Pins(int[] pin, int count, int[] view, int at)
        {
            if (pin == null)
            {
                return at;
            }
            int last = -1;
            while (at < view.Length)
            {
                int next = int.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    if (pin[i] > last && pin[i] < next)
                    {
                        next = pin[i];
                    }
                }
                if (next == int.MaxValue)
                {
                    break;
                }
                for (int i = 0; i < count && at < view.Length; i++)
                {
                    if (pin[i] == next)
                    {
                        view[at++] = i;
                    }
                }
                last = next;
            }
            return at;
        }

        // The apps kept first, at most two, in the mod's order.
        private static int First(int[] kind, int[] place, int count, int[] view, int at)
        {
            int kept = 0;
            for (int i = 0; i < count && at < view.Length && kept < DockMost; i++)
            {
                if (kind[i] == ModItem && place[i] == Dock)
                {
                    view[at++] = i;
                    kept++;
                }
            }
            return at;
        }

        /// <summary>The folder a button stands in: the game's or the mod's app in a folder this version has; -1 for the rest.</summary>
        public static int FolderOf(int kind, int place)
        {
            return (kind == ModItem || kind == GameItem) && place >= 0 && place < FolderCount ? place : -1;
        }

        /// <summary>An app may move: the game's or the mod's, to another place this version has (Dock: pinned, with no most); other mods' apps are only pinned.</summary>
        public static bool CanMove(int kind, int from, int to)
        {
            return (kind == GameItem || kind == ModItem) && Known(to) && to != from;
        }

        /// <summary>Each folder's number: the sum of its apps' numbers, as a real phone adds them.</summary>
        public static void FolderBadges(int[] kind, int[] place, int[] badge, int count, int[] sums)
        {
            FolderBadges(kind, place, null, badge, count, sums);
        }

        /// <summary>Each folder's number, a pinned app's (<paramref name="pin"/> 0 or more) counted on its own tile only.</summary>
        public static void FolderBadges(int[] kind, int[] place, int[] pin, int[] badge, int count, int[] sums)
        {
            if (sums == null)
            {
                return;
            }
            for (int f = 0; f < sums.Length; f++)
            {
                sums[f] = 0;
            }
            if (kind == null || place == null || badge == null)
            {
                return;
            }
            for (int i = 0; i < count && i < kind.Length && i < place.Length && i < badge.Length && (pin == null || i < pin.Length); i++)
            {
                int f = Pinned(pin, i) ? -1 : FolderOf(kind[i], place[i]);
                if (f >= 0 && f < sums.Length && badge[i] > 0)
                {
                    sums[f] = sums[f] > int.MaxValue - badge[i] ? int.MaxValue : sums[f] + badge[i];
                }
            }
        }
    }
}
