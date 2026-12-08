using System;
using BAModAPI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The player's home screen kept on this computer with the game's settings (PlayerPrefs), never in the save or sent:
    /// each Going Public player's own. <see cref="Changed"/> tells the phones to lay themselves out again. Costs nothing a frame.
    /// </summary>
    public static class PhoneLayoutPrefs
    {
        private const string Pref = "reallife.phone.layout";   // not a locale key: a dot, not an underscore

        public static IModLogger Logger;

        private static PhoneLayout _layout;
        private static bool _heard;
        private static readonly Action Reread = Tell;

        /// <summary>A move, the option switched, or the options read again: the phones lay themselves out again.</summary>
        public static event Action Changed;

        /// <summary>The home screen has folders and pins (the option; off, the plain pages).</summary>
        public static bool On => Settings.PhoneFolders;

        /// <summary>The layout, read from this computer the first time it is asked for.</summary>
        public static PhoneLayout Layout
        {
            get
            {
                if (!_heard)
                {
                    _heard = true;
                    Settings.Changed += Reread;   // once a session: a preset or an import may switch the option
                }
                if (_layout == null)
                {
                    string line = string.Empty;
                    try
                    {
                        line = UnityEngine.PlayerPrefs.GetString(Pref, string.Empty);
                    }
                    catch (Exception e)
                    {
                        Logger?.Error(e);
                    }
                    _layout = PhoneLayout.Read(line);
                }
                return _layout;
            }
        }

        /// <summary>Moves an app and keeps the layout; false, nothing changed, if the layout refused the place.</summary>
        public static bool Move(string id, int place)
        {
            if (!Layout.Move(id, place))
            {
                return false;
            }
            Save();
            Tell();
            return true;
        }

        /// <summary>
        /// Pins an app last and keeps the layout, a pin of an app not on the phone (<paramref name="shown"/>) making room when
        /// all are taken; false, nothing changed, if the layout refused it.
        /// </summary>
        public static bool Pin(string name, Predicate<string> shown)
        {
            return Kept(Layout.Pin(name, shown));
        }

        /// <summary>Takes an app's pin off and keeps the layout; false if it was not pinned.</summary>
        public static bool Unpin(string name)
        {
            return Kept(Layout.Unpin(name));
        }

        /// <summary>Moves a pin by <paramref name="delta"/> among those <paramref name="shown"/> holds (null: all) and keeps the layout; false at that end.</summary>
        public static bool MovePin(string name, int delta, Predicate<string> shown)
        {
            return Kept(Layout.MovePin(name, delta, shown));
        }

        private static bool Kept(bool changed)
        {
            if (changed)
            {
                Save();
                Tell();
            }
            return changed;
        }

        /// <summary>Every app back in its usual place and the default pins again, the game's apps too (the options page's button).</summary>
        public static void Reset()
        {
            Layout.Reset();
            Save();
            Tell();
        }

        /// <summary>The phones lay themselves out again (the option was switched).</summary>
        public static void Tell()
        {
            try
            {
                Changed?.Invoke();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        private static void Save()
        {
            try
            {
                UnityEngine.PlayerPrefs.SetString(Pref, _layout.Write());
                UnityEngine.PlayerPrefs.Save();   // on disk now: a crash later keeps the move
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }
    }
}
