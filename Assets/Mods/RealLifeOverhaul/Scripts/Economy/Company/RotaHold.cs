using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// What the planner advised and wrote lately, per business, so that the advice does not swing from day to day (owner 2026-12-15):
    /// a hire advised stays advised for <see cref="HoldDays"/> while it brings half of what a hire must, nobody hired in the last
    /// <see cref="FreshDays"/> is named to go, and for <see cref="HoldDays"/> after a rota was written a better plan must bring
    /// <see cref="HurdleTimes"/> as much. Save line: "v=1^hireDay,hires,staff,wrote:Main Street"; '%' and '^' in a place are
    /// written %25 and %5E. Game-free.
    /// </summary>
    public sealed class RotaHold
    {
        public const string Key = "reallife:economy_rota_hold";
        public const int Version = 1;
        public const int FreshDays = 14;    // hired so lately: never named to go or to be replaced
        public const int HoldDays = 7;      // a hire advised, and a rota written, are remembered so long
        public const int HurdleTimes = 2;   // what a better plan must bring after a rota was written, against what it must otherwise

        private sealed class Note
        {
            public int HireDay = -1, Hires, Staff, Wrote = -1;
        }

        private readonly Dictionary<string, Note> _notes = new Dictionary<string, Note>(16);

        public int Count => _notes.Count;

        public void Clear()
        {
            _notes.Clear();
        }

        /// <summary>Hired on <paramref name="hired"/>, so lately on <paramref name="day"/> that nobody names them to go.</summary>
        public static bool Fresh(int hired, int day)
        {
            return hired > 0 && day >= hired && day - hired < FreshDays;
        }

        /// <summary>The hires still held for a business with <paramref name="staff"/> people: those advised less those taken on since.</summary>
        public int Held(string place, int day, int staff)
        {
            Note n = Of(place);
            if (n == null || n.Hires <= 0 || !Within(n.HireDay, day))
            {
                return 0;
            }
            return Math.Max(0, n.Hires - Math.Max(0, staff - n.Staff));
        }

        /// <summary>
        /// A finished ladder advised <paramref name="full"/> hires that paid in full (not held): they renew the note where at least as many
        /// as are held, or where the note has run out.
        /// </summary>
        public void Advised(string place, int day, int staff, int full)
        {
            if (string.IsNullOrEmpty(place))
            {
                return;
            }
            Note n = Of(place);
            if (n != null && full < Held(place, day, staff))
            {
                return;   // held: the note keeps its day, so holding never lengthens itself
            }
            if (full <= 0 && (n == null || n.Hires == 0))
            {
                return;
            }
            n = n ?? Add(place);
            n.HireDay = full > 0 ? day : -1;
            n.Hires = Math.Max(0, full);
            n.Staff = staff;
        }

        /// <summary>A rota was written for the business today.</summary>
        public void Wrote(string place, int day)
        {
            if (!string.IsNullOrEmpty(place))
            {
                (Of(place) ?? Add(place)).Wrote = day;
            }
        }

        /// <summary>True while a better plan must bring <see cref="HurdleTimes"/> as much: a rota was written in the last days.</summary>
        public bool Hurdle(string place, int day)
        {
            Note n = Of(place);
            return n != null && Within(n.Wrote, day);
        }

        /// <summary>A business moved to another building: its note goes with it, unless one is there already. Returns the notes moved.</summary>
        public int Moved(string from, string to)
        {
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || from == to || !_notes.TryGetValue(from, out Note n) || _notes.ContainsKey(to))
            {
                return 0;
            }
            _notes.Remove(from);
            _notes[to] = n;
            return 1;
        }

        /// <summary>The save line; notes past their days on <paramref name="day"/> are left out.</summary>
        public string Write(int day)
        {
            var t = new StringBuilder(16 + _notes.Count * 40);
            t.Append("v=").Append(Version);
            var places = new List<string>(_notes.Keys);
            places.Sort(string.CompareOrdinal);
            for (int i = 0; i < places.Count; i++)
            {
                Note n = _notes[places[i]];
                bool hire = n.Hires > 0 && Within(n.HireDay, day), wrote = Within(n.Wrote, day);
                if (!hire && !wrote)
                {
                    continue;
                }
                t.Append('^').Append(hire ? n.HireDay : -1).Append(',').Append(hire ? n.Hires : 0).Append(',').Append(hire ? n.Staff : 0)
                 .Append(',').Append(wrote ? n.Wrote : -1).Append(':').Append(places[i].Replace("%", "%25").Replace("^", "%5E"));
            }
            return t.ToString();
        }

        /// <summary>Reads a save line; false, with no notes, for another version or a bad line.</summary>
        public bool Read(string text)
        {
            _notes.Clear();
            if (string.IsNullOrEmpty(text))
            {
                return true;
            }
            string[] parts = text.Split('^');
            if (parts[0] != "v=" + Version)
            {
                return false;
            }
            for (int i = 1; i < parts.Length; i++)
            {
                int at = parts[i].IndexOf(':');
                string[] f = at > 0 ? parts[i].Substring(0, at).Split(',') : null;
                if (f == null || f.Length != 4 || at + 1 >= parts[i].Length
                    || !Int(f[0], out int hireDay) || !Int(f[1], out int hires) || !Int(f[2], out int staff) || !Int(f[3], out int wrote) || hires < 0 || staff < 0)
                {
                    _notes.Clear();
                    return false;
                }
                _notes[parts[i].Substring(at + 1).Replace("%5E", "^").Replace("%25", "%")] = new Note { HireDay = hireDay, Hires = hires, Staff = staff, Wrote = wrote };
            }
            return true;
        }

        private static bool Within(int from, int day) => from >= 0 && day >= from && day - from < HoldDays;

        private static bool Int(string s, out int v) => int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v);

        private Note Of(string place) => place != null && _notes.TryGetValue(place, out Note n) ? n : null;

        private Note Add(string place)
        {
            var n = new Note();
            _notes[place] = n;
            return n;
        }
    }
}
