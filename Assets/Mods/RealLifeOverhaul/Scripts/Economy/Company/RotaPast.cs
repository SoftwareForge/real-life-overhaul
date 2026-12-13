using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>What a business's last plans came to before somebody left it. Money in hundredths a week.</summary>
    public sealed class RotaPast
    {
        public int Day;             // the day they were first missed
        public string[] Names;      // who left, all of that day
        public long AsItIs, Best;   // the week as it was and the best week with them
    }

    /// <summary>
    /// The last finished plans of each business, to set a dismissal against the week before it. Two departures of one day are one
    /// note against the week before the first. The note goes when somebody joins, when the plans are made in the other mode
    /// or after <see cref="DaysMost"/> days. Kept in memory only, like the overview. Game-free.
    /// </summary>
    public sealed class RotaMemory
    {
        public const int DaysMost = 7;

        private sealed class Week
        {
            public string[] Ids, Names;
            public long AsItIs, Best;
            public int Mode;
        }

        private readonly Dictionary<string, Week> _last = new Dictionary<string, Week>(16);
        private readonly Dictionary<string, RotaPast> _left = new Dictionary<string, RotaPast>(4);

        public void Clear()
        {
            _last.Clear();
            _left.Clear();
        }

        /// <summary>The note of a business on <paramref name="day"/>; null where nobody left lately or nothing can be compared.</summary>
        public RotaPast Of(string place, int day)
        {
            return place != null && _left.TryGetValue(place, out RotaPast past) && day >= past.Day && day - past.Day <= DaysMost ? past : null;
        }

        /// <summary>A finished ladder of a business whose people have these ids and names, in the same order.</summary>
        public void Keep(string place, int day, string[] ids, string[] names, RotaLadderResult l)
        {
            if (place == null || ids == null || names == null || l == null || l.Count < 2 || l.Rungs[0].Kind != RotaRungKind.AsItIs)
            {
                return;
            }
            var now = new Week { Ids = ids, Names = names, AsItIs = l.Rungs[0].Sum.Net, Best = l.Rungs[1].Sum.Net, Mode = l.Mode };
            _last.TryGetValue(place, out Week last);
            _last[place] = now;
            _left.TryGetValue(place, out RotaPast past);
            if (last == null)
            {
                return;
            }
            if (Missing(ids, last.Ids) > 0 || last.Mode != now.Mode || (past != null && (day < past.Day || day - past.Day > DaysMost)))
            {
                _left.Remove(place);   // somebody joined, the plans were made in the other mode, or it is long ago: not the same week any more
                past = null;
            }
            int gone = Missing(last.Ids, ids);
            if (gone == 0 || Missing(ids, last.Ids) > 0 || last.Mode != now.Mode)
            {
                return;
            }
            bool sameDay = past != null && past.Day == day;
            var who = new List<string>(gone + 1);
            if (sameDay)
            {
                who.AddRange(past.Names);
            }
            for (int i = 0; i < last.Ids.Length; i++)
            {
                if (!string.IsNullOrEmpty(last.Ids[i]) && Array.IndexOf(ids, last.Ids[i]) < 0)
                {
                    who.Add(i < last.Names.Length ? last.Names[i] ?? "?" : "?");
                }
            }
            _left[place] = new RotaPast
            {
                Day = day, Names = who.ToArray(), AsItIs = sameDay ? past.AsItIs : last.AsItIs, Best = sameDay ? past.Best : last.Best
            };
        }

        // How many of these ids the others do not have.
        private static int Missing(string[] of, string[] among)
        {
            int n = 0;
            for (int i = 0; i < of.Length; i++)
            {
                n += !string.IsNullOrEmpty(of[i]) && Array.IndexOf(among, of[i]) < 0 ? 1 : 0;
            }
            return n;
        }
    }

    /// <summary>
    /// What a plan adds to the week as it is, in two parts: what only fills shifts nobody works now, and what is really more. The
    /// week as it is has such shifts where it keeps open hours with nobody at work, or where somebody left lately. The gap
    /// is what the full week was worth: the week before they left, or a rota for the hours kept. The parts add up to the whole.
    /// </summary>
    public struct RotaPlus
    {
        public long Gap, Gain;

        /// <summary>Worth a word: at least what a hire must add.</summary>
        public bool Fills => Gap >= RotaLadder.GainLeast;

        public bool Gains => Gain >= RotaLadder.GainLeast;

        public static RotaPlus Of(RotaLadderResult l, RotaRung to, RotaPast past)
        {
            RotaRung now = l.Rungs[0];
            long all = to.Sum.Net - now.Sum.Net, full = now.Sum.Net;
            if (past != null)
            {
                full = Math.Max(full, past.AsItIs);
            }
            if (now.Sum.Hours > now.Sum.Manned)
            {
                full = Math.Max(full, l.FillSum.Net);
            }
            long gap = all <= 0 ? 0 : Math.Min(all, full - now.Sum.Net);
            return new RotaPlus { Gap = gap, Gain = all - gap };
        }
    }
}
