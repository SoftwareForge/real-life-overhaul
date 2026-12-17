using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// One business's staffing at a glance, for the Company app's Rota list: the hires worth making, the heads short of full
    /// cover and who is surplus. Made from a finished rota sheet (ladder, those left out); game-free.
    /// </summary>
    public sealed partial class StaffSurvey
    {
        public const float GapLeast = 1f;   // real seconds between the last rota job and the next survey, at least...
        public const int GapPerMs = 50;     // ...and milliseconds of gap for each millisecond the last read of the game took
        private static readonly string[] NoNames = new string[0];
        private static readonly int[] NoFor = new int[0];
        private static readonly bool[] NoPart = new bool[0];
        public const int HirePays = 0, HireClean = 1, HireGuard = 2, HireHeld = 3;   // why a hire is advised (RotaRung.ForClean, ForGuard, Held)
        private static readonly (string role, int count)[] NoShort = new (string role, int count)[0];

        public string Place = string.Empty;
        public int Day;                 // the game day it was worked out on
        public int Roster;              // who worked there then (RosterAdd over their ids)
        public bool Ready;              // the figures were worked out; false: the planner cannot plan it (too large, unread, failed)
        public bool AsItIsAdvised;      // the ladder advises the week as it is: nothing does better, so its uncovered hours are no issue
        public bool Stale;              // set when asked for: an older day or other staff since; it is worked out again
        public bool Retry;              // a dash row of a survey that gave up: worked out again at the next reading of the places
        public int HireCount;           // hire rungs of the ladder
        public bool HireMore;           // the ladder stopped at its limit with hires: shown as "4+"
        public string[] HireGroups = NoNames;                   // the roles of those hires, each once
        public int[] HireFor = NoFor;                           // [role of HireGroups] why: HirePays, unless every hire of it is for cleaning, security or held
        public bool[] HirePart = NoPart;                        // [role of HireGroups] every hire of it part time, for a small gap (RotaRung.HirePart)
        public (string role, int count)[] HireBy = NoShort;     // those hires counted by role, in the ladder's order
        public long AsItIs;             // what the week as it is comes to, hundredths
        public long BestGain;           // what the best week with the people there are adds to it, gaps it only fills apart; 0 without either
        public bool Hurdle;             // a rota was written lately: a better plan must bring RotaHold.HurdleTimes as much
        public long GapLoss;            // ...and what it only wins back by filling shifts nobody works (RotaPlus.Gap)
        public (string role, int count)[] Short = NoShort;      // heads short of full cover, by role (ShortOf)
        public string[] Surplus = NoNames;                      // names of those the best week gives no hours (Not needed, No hours)
        public string[] Idle = NoNames;                         // names of those with no hours in the rota as it is whom the best week gives hours (a new hire)
        public int CleanShort;          // cleaning hours a week the dirt needs that the rota as it is leaves undone (RotaRung.CleanShort)...
        public bool FloorKnown;         // ...or, where the floor is known (RotaRung.CleanLow), its open hours a week under RotaDirt.Least

        /// <summary>Sort key of the hire column: "4+" above 4.</summary>
        public int HireSort => HireCount * 2 + (HireMore ? 1 : 0);

        /// <summary>Sort key of the short column: the heads summed.</summary>
        public int ShortSort
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < Short.Length; i++)
                {
                    sum += Short[i].count;
                }
                return sum;
            }
        }

        public int SurplusSort => Surplus.Length;

        /// <summary>A business the planner cannot plan: nothing but its day and roster.</summary>
        public static StaffSurvey None(string place, int day, int roster)
        {
            return new StaffSurvey { Place = place ?? string.Empty, Day = day, Roster = roster };
        }

        /// <summary>A business that kept changing while it was worked out: dashes for now, tried again at the next reading.</summary>
        public static StaffSurvey GaveUp(string place, int day, int roster)
        {
            StaffSurvey s = None(place, day, roster);
            s.Retry = true;
            return s;
        }

        /// <summary>True when this summary is to be worked out again: stale, or a survey that gave up.</summary>
        public bool Due(int today, int rosterNow) => Retry || IsStale(Day, Roster, today, rosterNow);

        /// <summary>Real seconds before the next survey, after a read of the game that took <paramref name="readMs"/>.</summary>
        public static float Gap(double readMs) => Math.Max(GapLeast, (float)(Math.Max(0.0, readMs) * GapPerMs / 1000.0));

        /// <summary>True when a summary no longer stands: another day, or other people at the business.</summary>
        public static bool IsStale(int day, int roster, int today, int rosterNow) => day != today || roster != rosterNow;

        /// <summary>
        /// The heads each of <paramref name="groups"/> station groups is short of full cover: the paying station hours the best
        /// week with the people there are leaves uncovered (<see cref="RotaRung.Uncovered"/>), a full week of 40 a head, rounded up;
        /// never fewer than the ladder advises hiring for the group.
        /// </summary>
        public static int[] ShortOf(RotaLadderResult ladder, int groups)
        {
            var into = new int[Math.Max(0, groups)];
            int count = ladder != null ? Math.Min(ladder.Count, ladder.Rungs.Length) : 0;
            RotaRung best = null, last = null;
            for (int i = 0; i < count; i++)
            {
                RotaRung r = ladder.Rungs[i];
                best = best == null && r.Kind == RotaRungKind.Best ? r : best;
                last = r.Kind == RotaRungKind.Hire ? r : last;
            }
            for (int g = 0; best != null && g < into.Length && g < best.Uncovered.Length; g++)
            {
                into[g] = (Math.Max(0, best.Uncovered[g]) + RotaCatalogue.FullWeek - 1) / RotaCatalogue.FullWeek;
            }
            int hires = last != null ? Math.Min(last.Hires, last.Hire.Length) : 0;
            for (int k = 0; k < hires; k++)
            {
                int g = last.Hire[k];
                if (g >= 0 && g < into.Length)
                {
                    int of = 0;
                    for (int j = 0; j < hires; j++)
                    {
                        of += last.Hire[j] == g ? 1 : 0;
                    }
                    into[g] = Math.Max(into[g], of);
                }
            }
            return into;
        }

        /// <summary>
        /// Whether the planner can plan a business at all: not a warehouse (its drivers get their vehicles from the game), not too
        /// large, and with stations. Otherwise its people would all have no hours, and none of them is surplus.
        /// </summary>
        public static bool Plans(bool warehouse, bool tooLarge, int stations) => !warehouse && !tooLarge && stations > 0;

        /// <summary>A roster with one more person: the same people in any order give the same number.</summary>
        public static int RosterAdd(int roster, string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return roster;
            }
            uint hash = 2166136261;   // FNV-1a: the same in every runtime, unlike string.GetHashCode
            for (int i = 0; i < id.Length; i++)
            {
                hash = unchecked((hash ^ id[i]) * 16777619);
            }
            return unchecked(roster + (int)(hash | 1));
        }

        /// <summary>
        /// The summary of a finished sheet. <paramref name="groupNames"/> is each station group's role, <paramref name="shortOf"/>
        /// the heads each group is short, <paramref name="workers"/> the people in the sheet's order and <paramref name="fixedOf"/>
        /// those left as they are (sheet.Fixed), <paramref name="ids"/> their ids (for the swaps' names). Surplus: left out for Shared or Service, or no hours in the best week without
        /// being fixed, or left out because the plan closes the hours they need (Closed), or for their own Hours (the page's No hours), or
        /// better without (the ladder's Let go phase). <paramref name="past"/>: what the business came to before somebody left lately.
        /// </summary>
        public static StaffSurvey Summarize(string place, int day, int roster, RotaLadderResult ladder, int[] shortOf,
            string[] groupNames, string[] workers, bool[] fixedOf, string[] ids = null, RotaPast past = null)
        {
            var s = new StaffSurvey { Place = place ?? string.Empty, Day = day, Roster = roster, Ready = true, AsItIsAdvised = RotaBrief.AsItIsAdvised(ladder) };
            RotaRung last = null, best = null;
            int count = ladder != null ? Math.Min(ladder.Count, ladder.Rungs.Length) : 0;
            for (int i = 0; i < count; i++)
            {
                RotaRung r = ladder.Rungs[i];
                last = r.Kind == RotaRungKind.Hire ? r : last;
                best = r.Kind == RotaRungKind.Best && best == null ? r : best;
            }
            if (last != null && last.Hires > 0)
            {
                s.HireCount = Math.Min(last.Hires, last.Hire.Length);
                var by = new List<(string role, int count)>(s.HireCount);
                for (int i = 0; i < s.HireCount; i++)
                {
                    Tally(by, Role(groupNames, last.Hire[i]), 1);
                }
                s.HireBy = by.ToArray();
                s.HireGroups = new string[by.Count];
                s.HireFor = new int[by.Count];
                s.HirePart = new bool[by.Count];
                for (int i = 0; i < by.Count; i++)
                {
                    s.HireGroups[i] = by[i].role;
                    s.HireFor[i] = -1;
                    s.HirePart[i] = true;
                }
                for (int k = 0; k < s.HireCount; k++)
                {
                    int g = Array.IndexOf(s.HireGroups, Role(groupNames, last.Hire[k]));
                    s.HirePart[g] &= last.HirePart[k] > 0;
                }
                for (int i = 0; i < count; i++)
                {
                    RotaRung r = ladder.Rungs[i];
                    int k = r.Hires - 1, g = r.Kind == RotaRungKind.Hire && k >= 0 && k < s.HireCount ? Array.IndexOf(s.HireGroups, Role(groupNames, last.Hire[k])) : -1;
                    if (g >= 0)
                    {
                        int why = r.ForClean ? HireClean : r.ForGuard ? HireGuard : r.Held ? HireHeld : HirePays;
                        s.HireFor[g] = s.HireFor[g] < 0 || s.HireFor[g] == why ? why : HirePays;   // one hire of the role that pays: it is shown plain
                    }
                }
                for (int i = 0; i < by.Count; i++)
                {
                    s.HireFor[i] = Math.Max(s.HireFor[i], HirePays);
                }
            }
            s.HireMore = s.HireCount > 0 && ladder.Stop == RotaEnd.Most;
            s.Short = Shorts(shortOf, groupNames);
            s.Surplus = SurplusOf(best, workers, fixedOf, ladder);
            s.Swaps = SwapsOf(ladder, groupNames, workers, ids);
            RotaRung now = count > 0 && ladder.Rungs[0].Kind == RotaRungKind.AsItIs ? ladder.Rungs[0] : null;
            s.AsItIs = now != null ? now.Sum.Net : 0;
            RotaPlus plus = now != null && best != null ? RotaPlus.Of(ladder, best, past) : new RotaPlus();
            s.BestGain = plus.Gain;
            s.GapLoss = plus.Gap;
            s.Idle = IdleOf(now, best, workers, fixedOf);
            s.CleanShort = now != null ? now.CleanShort : 0;
            s.FloorKnown = now != null && now.CleanLow >= 0;
            return s;
        }

        // Nobody left as they are who has no hours in the rota as it is and hours in the best week: somebody hired, not yet on it.
        private static string[] IdleOf(RotaRung now, RotaRung best, string[] workers, bool[] fixedOf)
        {
            if (now == null || best == null || workers == null)
            {
                return NoNames;
            }
            var into = new List<string>(1);
            for (int w = 0; w < workers.Length && w < now.Workers && w < best.Workers; w++)
            {
                bool kept = fixedOf != null && w < fixedOf.Length && fixedOf[w];
                if (!kept && now.HoursOf[w] == 0 && best.HoursOf[w] > 0)
                {
                    into.Add(workers[w] ?? "?");
                }
            }
            return into.Count > 0 ? into.ToArray() : NoNames;
        }

        private static (string role, int count)[] Shorts(int[] shortOf, string[] groupNames)
        {
            var into = new List<(string role, int count)>(4);
            for (int g = 0; shortOf != null && g < shortOf.Length; g++)
            {
                if (shortOf[g] > 0)
                {
                    Tally(into, Role(groupNames, g), shortOf[g]);
                }
            }
            return into.Count > 0 ? into.ToArray() : NoShort;
        }

        // Adds a count to its role's line; two groups of the same role are one line.
        private static void Tally(List<(string role, int count)> into, string role, int count)
        {
            for (int k = 0; k < into.Count; k++)
            {
                if (into[k].role == role)
                {
                    into[k] = (role, into[k].count + count);
                    return;
                }
            }
            into.Add((role, count));
        }

        private static string[] SurplusOf(RotaRung best, string[] workers, bool[] fixedOf, RotaLadderResult ladder)
        {
            if (best == null || workers == null)
            {
                return NoNames;
            }
            var into = new List<string>(2);
            int lets = Math.Min(ladder.LetCount, ladder.Lets.Length);
            for (int w = 0; w < workers.Length; w++)
            {
                bool without = false;   // the week does better without them, though it gives them hours
                for (int i = 0; i < lets; i++)
                {
                    without |= ladder.Lets[i].Worker == w;
                }
                if (without || RotaBrief.NotNeeded(best, w, fixedOf) || RotaBrief.NoHours(best, w, fixedOf))   // the page's Better without, Not needed and No hours, for the best week
                {
                    into.Add(workers[w] ?? "?");
                }
            }
            return into.Count > 0 ? into.ToArray() : NoNames;
        }

        private static string Role(string[] groupNames, int group)
        {
            string name = groupNames != null && group >= 0 && group < groupNames.Length ? groupNames[group] : null;
            return string.IsNullOrEmpty(name) ? "?" : name;
        }
    }
}
