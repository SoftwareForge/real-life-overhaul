using System;
using System.Collections.Generic;
using BAModAPI;
using Localizor;
using Localizor.LanguageChangeEvent;
using TMPro;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// Pinning and moving an app on the phone, as a long press does on a real phone: a right click on any app's HUD button
    /// (the game's, the mod's, another mod's) opens the game's own list window. An app not pinned can be pinned; a pinned
    /// one moved left or right among the pins (the list stays open) or unpinned; the game's and the mod's apps also go into a
    /// folder or onto the home screen, which takes a pin off. A pick changes the layout at once and both phones follow.
    /// Also the options page's reset and two tests (PhoneMove.Tests.cs). Costs nothing a frame.
    /// </summary>
    public static partial class PhoneMove
    {
        public static IModLogger Logger;

        private const float Width = 900f;        // the HUD's units (3,840 across); the game's list is 775: room for a folder's name and a note
        private const float EntryHeight = 104f;  // the game's own entry
        private const float NoticeSeconds = 5f;
        private const int PinIt = 10, Unpin = 11, Left = 12, Right = 13;   // the list's entries besides the places (a folder, the home screen)

        private static readonly DeskList List = new DeskList("RealLife PhoneMove", Width, EntryHeight);
        private static readonly object Owner = new object();
        private static readonly int[] Places =
        {
            PhoneLayoutRules.Money, PhoneLayoutRules.Work, PhoneLayoutRules.Life, PhoneLayoutRules.Business, PhoneLayoutRules.Setup, PhoneLayoutRules.Home
        };
        private static readonly int[] Entries = new int[4 + 6];   // each entry's deed, by its place in the list
        private static readonly Action<int> OnPick = Picked;
        private static readonly Action OnClosed = Closed;
        private static readonly Predicate<string> OnPhone = Shown;
        private static string _app, _name;
        private static int _kind;
        private static int _count;

        /// <summary>The list for the app of this button, on the HUD phone.</summary>
        public static void Open(Transform button, PhoneGridPager pager)
        {
            if (button == null || pager == null || !pager.Foldered || pager.SteppedAside)
            {
                return;
            }
            TravelList list = List.Take(Owner);
            if (list == null)
            {
                Notifications.ShowError("reallife_phone_move_cannot", null, false);
                return;
            }
            _app = button.name;
            _name = TitleOf(button);
            _kind = pager.KindOf(button);
            Fill(list);
            list.Open(OnPick, OnClosed);
            if (Meta.Dev.Verbose)
            {
                PhoneLayout layout = PhoneLayoutPrefs.Layout;
                Logger?.Info("Game UI: the list for '" + _app + "' is open: " + (layout.IsPinned(_app) ? "pinned " + (layout.PinIndex(_app) + 1) + " of " + layout.Pins.Count : "not pinned")
                             + ", in " + PhoneLayoutRules.Token(layout.Place(_app)) + ", its usual place " + PhoneLayoutRules.Token(PhoneLayoutRules.UsualPlace(_app)) + ", "
                             + pager.InDock + " pinned on the phone.");
            }
        }

        // The entries for the app as the layout has it now: the pin's first, then the places.
        private static void Fill(TravelList list)
        {
            PhoneLayout layout = PhoneLayoutPrefs.Layout;
            bool pinned = layout.IsPinned(_app);
            int now = layout.Place(_app);
            int usual = PhoneLayoutRules.UsualPlace(_app);
            _count = 0;
            list.Begin(T("reallife_phone_move_title", "app", _name), T(pinned ? "reallife_phone_move_info_pinned" : "reallife_phone_move_info"));
            if (pinned)
            {
                bool left = layout.CanMovePin(_app, -1, OnPhone), right = layout.CanMovePin(_app, 1, OnPhone);
                Add(list, Left, T("reallife_phone_pin_left"), T(left ? "reallife_phone_pin_left_note" : "reallife_phone_pin_first_now"), "reallife_phone_pin_move_button", left);
                Add(list, Right, T("reallife_phone_pin_right"), T(right ? "reallife_phone_pin_right_note" : "reallife_phone_pin_last_now"), "reallife_phone_pin_move_button", right);
                Add(list, Unpin, T("reallife_phone_unpin"), Placed(_kind) ? T("reallife_phone_unpin_note", "place", PlaceName(now)) : string.Empty, "reallife_phone_unpin_button", true);
            }
            else
            {
                bool can = layout.CanPin(_app, OnPhone);
                bool full = layout.Pins.Count >= PhoneLayout.MostPins;   // else a name the line cannot hold
                string why = can ? "reallife_phone_pin_note" : full ? "reallife_phone_pin_full" : "reallife_phone_pin_cannot";
                Add(list, PinIt, T("reallife_phone_pin"), T(why), "reallife_phone_pin_button", can);
            }
            for (int k = 0; k < Places.Length && Placed(_kind); k++)   // another mod's app is pinned only
            {
                int place = Places[k];
                bool can = pinned || PhoneLayoutRules.CanMove(_kind, now, place);   // a pinned app may go back to its own place: that takes the pin off
                string note = pinned ? T("reallife_phone_move_unpins") : place == now ? T("reallife_phone_move_here") : place == usual ? T("reallife_phone_move_usual") : string.Empty;
                Add(list, place, PlaceName(place), note, "reallife_phone_move_button", can);
            }
        }

        // The game's and the mod's apps stand in a place; another mod's only where its mod puts it.
        private static bool Placed(int kind)
        {
            return kind == PhoneLayoutRules.GameItem || kind == PhoneLayoutRules.ModItem;
        }

        private static void Add(TravelList list, int deed, string name, string note, string button, bool enabled)
        {
            if (_count >= Entries.Length)
            {
                return;
            }
            Entries[_count] = deed;
            list.Add(_count++, name, note, button, enabled);
        }

        private static void Picked(int k)
        {
            string app = _app, name = _name;
            bool placed = Placed(_kind);
            if (app == null || k < 0 || k >= _count)
            {
                List.Close();
                return;
            }
            int deed = Entries[k];
            if (deed == Left || deed == Right)
            {
                if (PhoneLayoutPrefs.MovePin(app, deed == Left ? -1 : 1, OnPhone))
                {
                    Again();   // the list stays open for the next step
                    return;
                }
                List.Close();
                Notifications.ShowError("reallife_phone_move_cannot", null, false);
                return;
            }
            List.Close();
            if (deed == PinIt)
            {
                Tell(PhoneLayoutPrefs.Pin(app, OnPhone), "reallife_phone_pinned", "reallife_phone_pin_cannot", name, null);
            }
            else if (deed == Unpin)
            {
                // another mod's app stands where its mod puts it: no place named
                Tell(PhoneLayoutPrefs.Unpin(app), placed ? "reallife_phone_unpinned" : "reallife_phone_unpinned_other", "reallife_phone_move_cannot", name,
                     placed ? PlaceName(PhoneLayoutPrefs.Layout.Place(app)) : null);
            }
            else
            {
                Tell(PhoneLayoutPrefs.Move(app, deed), "reallife_phone_moved", "reallife_phone_move_cannot", name, PlaceName(deed));
            }
            if (Meta.Dev.Verbose)
            {
                PhoneGridPager hud = PhoneGridPager.Hud, strip = PhoneGridPager.Strip;
                Logger?.Info("Phone check (move): '" + app + "' " + (deed == PinIt ? "pinned" : deed == Unpin ? "unpinned" : "to " + PhoneLayoutRules.Token(deed)) + "; the HUD phone "
                             + (hud != null ? hud.Check() : "not there") + "; the full menu " + (strip != null ? strip.Check() : "not there") + ".");
            }
        }

        // The list filled again for the same app after a step among the pins.
        private static void Again()
        {
            TravelList list = List.Take(Owner);
            if (list == null || _app == null)
            {
                return;
            }
            Fill(list);
            list.Open(OnPick, OnClosed);
        }

        private static void Tell(bool done, string doneKey, string failKey, string name, string place)
        {
            if (!done)
            {
                Notifications.ShowError(failKey, null, false);
                return;
            }
            var words = new Dictionary<string, string> { { "app", name } };
            if (place != null)
            {
                words["place"] = place;
            }
            Notifications.Show(NotificationType.Info, doneKey, words, NoticeSeconds, null, null, true, false);
        }

        private static void Closed()
        {
            _app = null;
            _name = null;
        }

        /// <summary>The window went with the city's interface (the HUD pager going): a later move makes it again.</summary>
        public static void Forget()
        {
            List.Destroy(e => Logger?.Error(e));
            _app = null;
            _name = null;
        }

        // A button of this name is on either phone: a pin of an app gone is stepped over and may make room.
        private static bool Shown(string name)
        {
            PhoneGridPager hud = PhoneGridPager.Hud, strip = PhoneGridPager.Strip;
            return hud != null && hud.Holds(name) || strip != null && strip.Holds(name);
        }

        /// <summary>A place's name: a folder's or the home screen.</summary>
        public static string PlaceName(int place)
        {
            return place >= 0 && place < PhoneLayoutRules.FolderCount ? T(PhoneLayoutRules.FolderKeys[place]) : T("reallife_phone_place_home");
        }

        // As its button shows it, in the game's language: the text of its title's component, as PhoneApp dresses it.
        private static string TitleOf(Transform button)
        {
            var localised = button.GetComponentInChildren<TextLocalizationComponent>(true);
            var title = localised != null ? localised.GetComponent<TMP_Text>() : null;
            string words = title != null ? title.text : null;
            return string.IsNullOrEmpty(words) ? button.name : words;
        }

        private static string T(string key, params string[] pairs)
        {
            string text = key.GetLocalization();
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                text = text.Replace("{" + pairs[i] + "}", pairs[i + 1]);
            }
            return text;
        }
    }
}
