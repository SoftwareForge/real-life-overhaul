using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The player's own home screen as one line: the pinned apps in their order, then only the moves away from an app's
    /// usual place, "2|pins=RealLifePlanner,Persona,RealLifeStocks|RealLifeStocks=home|Rivals=business". The pins part is
    /// written only while the pins differ from <see cref="PhoneLayoutRules.DefaultPins"/>; a pin or a move may name any
    /// button (the game's AppName, the mod's app id, another mod's), and a name no button has is kept and skipped. A version 1
    /// line ("1|RealLifeStocks=dock") is read: its apps kept first (the two by default, those moved to "dock") become the
    /// pins in the order they stood. A part this version cannot read, or a later version's whole line, is kept and written
    /// back; a later version's line kept so (from its bare version part on) is never read again, so going between versions
    /// loses nothing. Game-free; checked offline (ContractCheck PhoneLayoutChecks, PhonePinChecks).
    /// </summary>
    public sealed class PhoneLayout
    {
        public const string Version = "2";        // the line's first part
        public const string OldVersion = "1";     // read, written as this version
        public const string PinsKey = "pins";     // the part of the pins: never an app's name
        private const char Parts = '|', Sign = '=', PinMark = ',';
        public const int MostMoves = 64;          // moves kept: more than the phone has apps, so a line never grows without end
        public const int MostPins = 64;           // names pinned, those of apps gone too: no limit the player meets

        private readonly List<string> _ids = new List<string>(8);
        private readonly List<int> _places = new List<int>(8);
        private readonly List<string> _kept = new List<string>(2);   // parts read but not understood, written back as they were
        private readonly List<string> _pins = new List<string>(PhoneLayoutRules.DefaultPins);
        private readonly ReadOnlyCollection<string> _pinsShown;   // the pins for callers: read only
        private bool _ownPins;   // the pins differ from the defaults: written

        public PhoneLayout()
        {
            _pinsShown = _pins.AsReadOnly();
        }

        /// <summary>Apps standing somewhere other than their usual place.</summary>
        public int Moves => _ids.Count;

        /// <summary>The parts of the line this version could not read, kept as they were.</summary>
        public int Kept => _kept.Count;

        /// <summary>The pinned names in their order, those no button has too.</summary>
        public IReadOnlyList<string> Pins => _pinsShown;

        /// <summary>The pins are the player's own, not the defaults.</summary>
        public bool OwnPins => _ownPins;

        /// <summary>Where an app stands while not pinned: where the player put it, else its usual place (never Dock).</summary>
        public int Place(string id)
        {
            int at = Find(id);
            return at >= 0 ? _places[at] : PhoneLayoutRules.UsualPlace(id);
        }

        public bool Moved(string id)
        {
            return Find(id) >= 0;
        }

        /// <summary>
        /// Puts an app in a place, forgotten at its usual one, and takes its pin off; Dock pins it instead. False for an
        /// unknown place, a name the line cannot hold, or <see cref="MostMoves"/> reached.
        /// </summary>
        public bool Move(string id, int place)
        {
            if (!Fits(id) || !PhoneLayoutRules.Known(place))
            {
                return false;
            }
            if (place == PhoneLayoutRules.Dock)
            {
                return IsPinned(id) || Pin(id);
            }
            int at = Find(id);
            if (place == PhoneLayoutRules.UsualPlace(id))
            {
                if (at >= 0)
                {
                    _ids.RemoveAt(at);
                    _places.RemoveAt(at);
                }
                Unpin(id);
                return true;
            }
            if (at >= 0)
            {
                _places[at] = place;
                Unpin(id);
                return true;
            }
            if (_ids.Count >= MostMoves)
            {
                return false;
            }
            _ids.Add(id);
            _places.Add(place);
            Unpin(id);
            return true;
        }

        /// <summary>A name's place among the pins, from 0; -1 if not pinned.</summary>
        public int PinIndex(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return -1;
            }
            for (int i = 0; i < _pins.Count; i++)
            {
                if (string.Equals(_pins[i], name, StringComparison.Ordinal))
                {
                    return i;
                }
            }
            return -1;
        }

        public bool IsPinned(string name)
        {
            return PinIndex(name) >= 0;
        }

        /// <summary>Pins an app last among the pins; false if already pinned, a name the line cannot hold, or <see cref="MostPins"/> reached.</summary>
        public bool Pin(string name)
        {
            if (!Fits(name) || name.IndexOf(PinMark) >= 0 || IsPinned(name) || _pins.Count >= MostPins)
            {
                return false;
            }
            _pins.Add(name);
            Settle();
            return true;
        }

        /// <summary>
        /// Pins an app last; with <see cref="MostPins"/> reached, the oldest pin of an app not on the phone (<paramref name="shown"/>
        /// false) makes room. False as <see cref="Pin(string)"/> when none can.
        /// </summary>
        public bool Pin(string name, Predicate<string> shown)
        {
            if (!CanPin(name, shown))
            {
                return false;
            }
            if (_pins.Count >= MostPins)
            {
                _pins.RemoveAt(Gone(shown));
            }
            return Pin(name);
        }

        /// <summary>The app could be pinned now: a name the line holds, not pinned yet, and a pin free or one of an app gone.</summary>
        public bool CanPin(string name, Predicate<string> shown)
        {
            return Fits(name) && name.IndexOf(PinMark) < 0 && !IsPinned(name) && (_pins.Count < MostPins || Gone(shown) >= 0);
        }

        // The first pin of an app not on the phone; -1 for none, or without a way to tell.
        private int Gone(Predicate<string> shown)
        {
            for (int i = 0; shown != null && i < _pins.Count; i++)
            {
                if (!shown(_pins[i]))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>Takes an app's pin off: it stands in its place again. False if it was not pinned.</summary>
        public bool Unpin(string name)
        {
            int at = PinIndex(name);
            if (at < 0)
            {
                return false;
            }
            _pins.RemoveAt(at);
            Settle();
            return true;
        }

        /// <summary>Moves a pin by <paramref name="delta"/> places (below 0 to the front); false if not pinned or already at that end.</summary>
        public bool MovePin(string name, int delta)
        {
            return MovePin(name, delta, null);
        }

        /// <summary>
        /// As <see cref="MovePin(string, int)"/>, counting only the pins <paramref name="shown"/> holds (those of buttons on
        /// the phone): a pin of an app gone is stepped over, so every step moves the app past one the player sees.
        /// </summary>
        public bool MovePin(string name, int delta, Predicate<string> shown)
        {
            int at = PinIndex(name);
            int to = Target(at, delta, shown);
            if (to == at)
            {
                return false;
            }
            _pins.RemoveAt(at);
            _pins.Insert(to, name);
            Settle();
            return true;
        }

        /// <summary>A pin could move by <paramref name="delta"/> among those <paramref name="shown"/> holds: Move left or right is offered.</summary>
        public bool CanMovePin(string name, int delta, Predicate<string> shown)
        {
            int at = PinIndex(name);
            return Target(at, delta, shown) != at;
        }

        // Where a pin at a place would go, stepping over the pins not shown; its own place when it cannot move.
        private int Target(int at, int delta, Predicate<string> shown)
        {
            if (at < 0 || delta == 0)
            {
                return at;
            }
            int step = delta > 0 ? 1 : -1;
            int left = delta > 0 ? delta : -delta;
            int to = at;
            while (left > 0)
            {
                int next = to + step;
                while (next >= 0 && next < _pins.Count && shown != null && !shown(_pins[next]))
                {
                    next += step;
                }
                if (next < 0 || next >= _pins.Count)
                {
                    break;
                }
                to = next;
                left--;
            }
            return to;
        }

        /// <summary>Every app back in its usual place, the default pins again, and nothing kept of another version's.</summary>
        public void Reset()
        {
            _ids.Clear();
            _places.Clear();
            _kept.Clear();
            _pins.Clear();
            _pins.AddRange(PhoneLayoutRules.DefaultPins);
            _ownPins = false;
        }

        public string Write()
        {
            var line = new StringBuilder(16 + 32 * (_ids.Count + _kept.Count + _pins.Count));
            line.Append(Version);
            if (_ownPins)
            {
                line.Append(Parts).Append(PinsKey).Append(Sign);
                for (int i = 0; i < _pins.Count; i++)
                {
                    if (i > 0)
                    {
                        line.Append(PinMark);
                    }
                    line.Append(_pins[i]);
                }
            }
            for (int i = 0; i < _ids.Count; i++)
            {
                line.Append(Parts).Append(_ids[i]).Append(Sign).Append(PhoneLayoutRules.Token(_places[i]));
            }
            for (int i = 0; i < _kept.Count; i++)
            {
                line.Append(Parts).Append(_kept[i]);
            }
            return line.ToString();
        }

        /// <summary>
        /// A layout from its line; parts this version cannot read, or a whole line of a later version, are kept as read. A
        /// version 1 line holding one of ours (written back by a version 1 build) is read as ours, its version 1 moves too.
        /// </summary>
        public static PhoneLayout Read(string line)
        {
            var layout = new PhoneLayout();
            if (string.IsNullOrEmpty(line))
            {
                return layout;
            }
            string[] parts = line.Split(Parts);
            bool old = parts[0] == OldVersion;
            if (!old && parts[0] != Version)
            {
                layout._kept.Add(line);   // a later version's line: written back whole, after any change made in this one
                return layout;
            }
            var docked = new List<string>(2);   // the apps a part puts first ("dock"): pins
            bool pinsRead = false;
            for (int i = 1; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length == 0)
                {
                    continue;
                }
                if (old && part == Version)
                {
                    // our own line kept by a version 1 build (a switch between builds), which also takes our moves as its own
                    // on a later load: all of it is ours, the moves made in that build first
                    parts[0] = Version;
                    parts[i] = string.Empty;
                    return Read(string.Join(Parts.ToString(), parts));
                }
                if (int.TryParse(part, out _))
                {
                    layout._kept.Add(string.Join(Parts.ToString(), parts, i, parts.Length - i));   // a later version's line kept before: kept whole again, never read
                    break;
                }
                int sign = part.IndexOf(Sign);
                string id = sign > 0 ? part.Substring(0, sign) : null;
                if (!old && !pinsRead && id == PinsKey)
                {
                    pinsRead = true;
                    layout.ReadPins(part.Substring(sign + 1));
                    continue;
                }
                if (id == null || id == PinsKey || !PhoneLayoutRules.FromToken(part.Substring(sign + 1), out int place) || layout.Find(id) >= 0 || docked.Contains(id)
                    || layout._ids.Count >= MostMoves)
                {
                    if (layout._kept.Count < MostMoves)
                    {
                        layout._kept.Add(part);
                    }
                    continue;
                }
                if (place == PhoneLayoutRules.Dock)
                {
                    docked.Add(id);
                }
                else if (place != PhoneLayoutRules.UsualPlace(id) || old && PhoneLayoutRules.DefaultOf(id) == PhoneLayoutRules.Dock)
                {
                    layout._ids.Add(id);   // (version 1's "home" for one kept first by default only takes it out of the pins: dropped by Upgrade)
                    layout._places.Add(place);
                }
            }
            if (old)
            {
                layout.Upgrade(docked);
                return layout;
            }
            for (int i = 0; i < docked.Count; i++)
            {
                layout.Pin(docked[i]);
            }
            return layout;
        }

        // Version 1's apps kept first become the pins, in the order the phone showed them (the mod's): the two kept first
        // by default unless moved away, and those moved to "dock".
        private void Upgrade(List<string> docked)
        {
            _pins.Clear();
            for (int i = 0; i < PhoneLayoutRules.DefaultPins.Length; i++)
            {
                string id = PhoneLayoutRules.DefaultPins[i];
                int at = Find(id);
                if (at < 0)
                {
                    docked.Add(id);
                }
                else if (_places[at] == PhoneLayoutRules.UsualPlace(id))
                {
                    _ids.RemoveAt(at);
                    _places.RemoveAt(at);
                }
            }
            for (int i = 1; i < docked.Count; i++)
            {
                string id = docked[i];
                int j = i - 1;
                while (j >= 0 && Rank(docked[j]) > Rank(id))
                {
                    docked[j + 1] = docked[j];
                    j--;
                }
                docked[j + 1] = id;
            }
            for (int i = 0; i < docked.Count && _pins.Count < MostPins; i++)
            {
                if (!_pins.Contains(docked[i]) && docked[i].IndexOf(PinMark) < 0)
                {
                    _pins.Add(docked[i]);
                }
            }
            Settle();
        }

        private static int Rank(string id)
        {
            int at = PagerRules.IndexOf(id);
            return at >= 0 ? at : int.MaxValue;
        }

        private void ReadPins(string list)
        {
            _pins.Clear();
            string[] names = list.Split(PinMark);
            for (int i = 0; i < names.Length && _pins.Count < MostPins; i++)
            {
                if (Fits(names[i]) && !_pins.Contains(names[i]))
                {
                    _pins.Add(names[i]);
                }
            }
            Settle();
        }

        // The pins are written only while they differ from the defaults.
        private void Settle()
        {
            bool same = _pins.Count == PhoneLayoutRules.DefaultPins.Length;
            for (int i = 0; same && i < _pins.Count; i++)
            {
                same = string.Equals(_pins[i], PhoneLayoutRules.DefaultPins[i], StringComparison.Ordinal);
            }
            _ownPins = !same;
        }

        // A name the line can hold: not empty, none of its marks, not the pins' part.
        private static bool Fits(string name)
        {
            return !string.IsNullOrEmpty(name) && name.IndexOf(Parts) < 0 && name.IndexOf(Sign) < 0 && name != PinsKey;
        }

        private int Find(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return -1;
            }
            for (int i = 0; i < _ids.Count; i++)
            {
                if (string.Equals(_ids[i], id, StringComparison.Ordinal))
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
