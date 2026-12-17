using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>One profession a hire rung takes people on for: how many and their hours.</summary>
    public struct RotaShortage
    {
        public int Group, Hires, HireHours;
        public int Part;    // of the hires, those part time for a small gap (RotaRung.HirePart)
    }

    /// <summary>
    /// The Rota page's summary of one rung (Missing, Not needed, No hours, Plan), the short forms of a person's cells, a person's hours by
    /// day, and the picks that open a person in the box. Game-free; the words are the app's (CompanyApp.RotaBrief.cs).
    /// </summary>
    public static class RotaBrief
    {
        // What a button does with a rung: it is the week you have; nothing better was found; Fill the rota writes it; Use this
        // plan writes it, with or without new opening hours; hire first; nothing writes it.
        public const int DoNow = 0, DoSame = 1, DoFill = 2, DoUse = 3, DoUseHours = 4, DoHire = 5, DoNone = 6;

        // How a person's hours stand against their ask, for the short cell.
        public const int RangePlain = 0, RangeIn = 1, RangeOut = 2, RangeUnneeded = 3, RangeNoRoom = 4, RangeFixed = 5;

        // What a rung's first summary row is: Missing (the week as it is), To hire (a hire rung), Missing with nobody (the best week).
        public const int FirstMissing = 0, FirstHire = 1, FirstNobody = 2;

        public const string PersonPrefix = "rwho:", PersonInPrefix = "rpwho:";
        public const char IdMark = '~';   // before the employee's id, the pick's last part (the game's ids are base64: no '~', ':' or '#')

        /// <summary>What the page's buttons do with a rung, for a sheet of <paramref name="staff"/> people.</summary>
        public static int Does(RotaRung r, int staff)
        {
            if (r == null)
            {
                return DoNone;
            }
            if (r.Kind == RotaRungKind.AsItIs)
            {
                return DoNow;
            }
            if (r.Kind == RotaRungKind.Hire || r.Hires > 0)
            {
                return DoHire;
            }
            if (r.Source == 0)
            {
                return DoSame;
            }
            if (r.Source == 1)
            {
                return DoFill;   // the rota Fill writes (RotaLadder.Moded), somebody outside their hours or not: Fill asks first then
            }
            if (!RotaLadder.Writable(r) || r.Workers != staff)
            {
                return DoNone;
            }
            return r.Changes.Count > 0 ? DoUseHours : DoUse;
        }

        /// <summary>True for a rung that takes people on (its first row reads To hire).</summary>
        public static bool Hiring(RotaRung r) => r != null && (r.Kind == RotaRungKind.Hire || r.Hires > 0);

        /// <summary>
        /// What a rung's first row is. Only the week as it is lacks anything; a hire rung says what it takes on; the best week with
        /// the people there are lacks nothing: paying hours nobody covers are a hire rung of their own where hiring pays, else not missing.
        /// </summary>
        public static int FirstRow(RotaRung r) => r != null && r.Kind == RotaRungKind.AsItIs ? FirstMissing : Hiring(r) ? FirstHire : FirstNobody;

        /// <summary>
        /// True when the ladder's advised plan is the week as it is (the page titles it "As it is (advised)"): there is more than the
        /// one rung and none of them does better, so what the week lacks cannot be bettered.
        /// </summary>
        public static bool AsItIsAdvised(RotaLadderResult l) =>
            l != null && l.Count > 1 && l.Recommended == 0 && l.Rungs.Length > 0 && l.Rungs[0].Kind == RotaRungKind.AsItIs;

        /// <summary>
        /// True when the first row of rung <paramref name="index"/> warns of what is missing: the week as it is, unless it is the
        /// advised plan (then nothing does better, and what is missing is no warning).
        /// </summary>
        public static bool MissingWarns(RotaLadderResult l, int index) =>
            l != null && index >= 0 && index < l.Count && FirstRow(l.Rungs[index]) == FirstMissing && !AsItIsAdvised(l);

        /// <summary>
        /// The rung of a ladder that says hiring pays more than rung <paramref name="index"/> (the best week with the people there are):
        /// the hire rung worth most a week, if it is worth more than that rung; -1 for none or for any other rung.
        /// </summary>
        public static int HirePaysMore(RotaLadderResult l, int index)
        {
            if (l == null || index < 0 || index >= l.Count || FirstRow(l.Rungs[index]) != FirstNobody)
            {
                return -1;
            }
            int found = -1;
            long most = l.Rungs[index].Sum.Net;
            for (int i = 0; i < l.Count; i++)
            {
                RotaRung h = l.Rungs[i];
                if (h.Kind == RotaRungKind.Hire && h.Sum.Net > most)
                {
                    most = h.Sum.Net;
                    found = i;
                }
            }
            return found;
        }

        /// <summary>
        /// The professions a hire rung takes people on for, in group order, with their hours (hired people come after the
        /// <paramref name="staff"/> there are). Paying station hours nobody covers are never listed: where hiring for them pays
        /// there is a hire rung, where it does not they are not missing. Returns the hours the week as it is leaves uncovered,
        /// which it knows only in sum; 0 for the other rungs.
        /// </summary>
        public static int Missing(RotaRung r, int staff, int groups, List<RotaShortage> into)
        {
            into.Clear();
            if (r == null)
            {
                return 0;
            }
            int hires = System.Math.Min(r.Hires, r.Hire.Length);
            for (int g = 0; g < groups; g++)
            {
                var s = new RotaShortage { Group = g };
                for (int k = 0; k < hires; k++)
                {
                    if (r.Hire[k] != g)
                    {
                        continue;
                    }
                    s.Hires++;
                    s.Part += r.HirePart[k] > 0 ? 1 : 0;
                    int w = staff + k;
                    s.HireHours += w < r.Workers && w < r.HoursOf.Length ? r.HoursOf[w] : 0;
                }
                if (s.Hires > 0)
                {
                    into.Add(s);
                }
            }
            return r.Kind == RotaRungKind.AsItIs ? System.Math.Max(0, r.Plan.WantedHours - r.Plan.CoveredHours) : 0;
        }

        /// <summary>
        /// Merges the shortages of groups whose profession has the same name into the first of them, counts and hours summed, as
        /// the list counts hires by role (StaffSurvey.Tally): two till groups are one "Cashier".
        /// </summary>
        public static void MergeByName(List<RotaShortage> into, System.Func<int, string> nameOf)
        {
            for (int i = 0; i < into.Count; i++)
            {
                string name = nameOf(into[i].Group);
                for (int j = into.Count - 1; j > i; j--)
                {
                    if (nameOf(into[j].Group) != name)
                    {
                        continue;
                    }
                    RotaShortage a = into[i], b = into[j];
                    a.Hires += b.Hires;
                    a.HireHours += b.HireHours;
                    a.Part += b.Part;
                    into[i] = a;
                    into.RemoveAt(j);
                }
            }
        }

        /// <summary>
        /// True when a rung has no use for worker <paramref name="w"/>: left out for Shared, Service or Closed, or given no hours
        /// without being fixed; left out for their own Hours is not (they are wanted, the hours do not fit: NoHours). StaffSurvey's Surplus.
        /// </summary>
        public static bool NotNeeded(RotaRung r, int w, bool[] fixedOf)
        {
            if (r == null || w < 0)
            {
                return false;
            }
            int left = LeftOf(r, w);
            int why = left >= 0 ? r.Left[left].Why : -1;
            bool fixedHere = fixedOf != null && w < fixedOf.Length && fixedOf[w];
            bool idle = w < r.Workers && w < r.HoursOf.Length && r.HoursOf[w] == 0 && !fixedHere;
            return why == RotaClash.Shared || why == RotaClash.Service || why == RotaClash.Closed || (why != RotaClash.Hours && idle);
        }

        /// <summary>
        /// True when a rung leaves worker <paramref name="w"/> without hours for their own Hours (wanted, but what they ask fits
        /// no open hour) and their rota is not fixed; never when Not needed. The summary's No hours; StaffSurvey's Surplus too.
        /// </summary>
        public static bool NoHours(RotaRung r, int w, bool[] fixedOf)
        {
            int left = LeftOf(r, w);
            bool fixedHere = fixedOf != null && w >= 0 && w < fixedOf.Length && fixedOf[w];
            return left >= 0 && r.Left[left].Why == RotaClash.Hours && !fixedHere && !NotNeeded(r, w, fixedOf);
        }

        /// <summary>The worker's entry in the rung's left-out list; -1 when not left out.</summary>
        public static int LeftOf(RotaRung r, int w)
        {
            for (int i = 0; r != null && i < r.Left.Count; i++)
            {
                if (r.Left[i].Worker == w)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>Hours a week a rung gives somebody.</summary>
        public static int HoursOf(RotaRung r, int w) => r != null && w >= 0 && w < r.Workers && w < r.HoursOf.Length ? r.HoursOf[w] : 0;

        /// <summary>
        /// How somebody's hours in a rung stand, for the short cell, with the hours and the range they ask for (most is
        /// int.MaxValue for no upper end). The same decisions as the long words (CompanyApp.RotaRange), plus Not needed.
        /// </summary>
        public static int Range(RotaRung r, RotaWorker worker, int w, bool[] fixedOf, out int hours, out int least, out int most)
        {
            hours = HoursOf(r, w);
            least = 0;
            most = int.MaxValue;
            if (fixedOf != null && w < fixedOf.Length && fixedOf[w])
            {
                return RangeFixed;
            }
            if (worker != null)
            {
                RotaFit.Range(worker, out least, out most);
            }
            if (NotNeeded(r, w, fixedOf))
            {
                return RangeUnneeded;
            }
            if (LeftOf(r, w) >= 0)
            {
                return RangeNoRoom;   // left out for their own Hours
            }
            if (least <= 0 && most == int.MaxValue)
            {
                return RangePlain;
            }
            return (hours > 0 && hours >= least && hours <= most) || (hours == 0 && least <= 0) ? RangeIn : RangeOut;
        }

        /// <summary>The reason of the first demand of somebody a rota leaves unmet; -1 when it meets them all.</summary>
        public static int UnmetReason(RotaPlan plan, int w)
        {
            for (int i = 0; plan != null && i < plan.Unmet.Count; i++)
            {
                if (plan.Unmet[i].Worker == w)
                {
                    return (int)plan.Unmet[i].Reason;
                }
            }
            // Past the list the page tells from: the plan's bits still know, and the reason is the general one.
            return plan != null && w >= 0 && w < plan.UnmetMask.Length && plan.UnmetMask[w] != 0 ? (int)RotaReason.Stretched : -1;
        }

        /// <summary>The hours of a day somebody works in a rota, a bit an hour (bit h: the hour from h).</summary>
        public static uint DayMask(RotaPlan plan, int w, int day)
        {
            uint mask = 0;
            if (plan == null || w < 0 || day < 0 || day >= RotaCatalogue.Days || plan.Stations <= 0)
            {
                return 0;
            }
            for (int h = 0; h < RotaCatalogue.Hours; h++)
            {
                int at = (day * RotaCatalogue.Hours + h) * plan.Stations;
                for (int s = 0; s < plan.Stations && at + s < plan.At.Length; s++)
                {
                    if (plan.At[at + s] == w)
                    {
                        mask |= 1u << h;
                        break;
                    }
                }
            }
            return mask;
        }

        /// <summary>The hours set in a day's mask.</summary>
        public static int Count(uint mask)
        {
            int n = 0;
            for (; mask != 0; mask &= mask - 1)
            {
                n++;
            }
            return n;
        }

        /// <summary>The pick of a person on the business's page (its advised plan), by their employee id.</summary>
        public static string Person(string place, string id) => PersonPrefix + place + IdMark + id;

        /// <summary>The pick of a person on a plan's page, by their employee id.</summary>
        public static string PersonIn(string place, int rung, string id) => PersonInPrefix + place + ":" + rung + IdMark + id;

        /// <summary>
        /// Reads a person pick: the place, the rung (-1: the business's page, its advised plan) and the employee id. False for any
        /// other pick.
        /// </summary>
        public static bool Parse(string pick, out string place, out int rung, out string id)
        {
            place = null;
            rung = -1;
            id = null;
            bool onPlan = pick != null && pick.StartsWith(PersonInPrefix, System.StringComparison.Ordinal);
            if (pick == null || (!onPlan && !pick.StartsWith(PersonPrefix, System.StringComparison.Ordinal)))
            {
                return false;
            }
            string rest = pick.Substring(onPlan ? PersonInPrefix.Length : PersonPrefix.Length);
            int mark = rest.LastIndexOf(IdMark);
            if (mark <= 0 || mark == rest.Length - 1)
            {
                return false;
            }
            string head = rest.Substring(0, mark);
            if (onPlan)
            {
                int at = head.LastIndexOf(':');
                if (at <= 0 || !int.TryParse(head.Substring(at + 1), out rung) || rung < 0)
                {
                    rung = -1;
                    return false;
                }
                head = head.Substring(0, at);
            }
            place = head;
            id = rest.Substring(mark + 1);
            return true;
        }

        /// <summary>
        /// The worker of a sheet with that employee id, wherever the staff now puts them; -1 when none has it (gone since): never
        /// somebody else at their old place in the list.
        /// </summary>
        public static int WorkerOf(int count, System.Func<int, string> idAt, string id)
        {
            for (int w = 0; !string.IsNullOrEmpty(id) && w < count; w++)
            {
                if (idAt(w) == id)
                {
                    return w;
                }
            }
            return -1;
        }

        /// <summary>
        /// How many of the ladder's swaps rung <paramref name="index"/> shows: all of them on the recommended plan, whose week they are
        /// measured against, none on any other (their figures would not match that plan).
        /// </summary>
        public static int ReplaceCount(RotaLadderResult l, int index) =>
            l != null && index >= 0 && index < l.Count && index == l.Recommended ? System.Math.Min(l.SwapCount, l.Swaps.Length) : 0;

        /// <summary>The place of worker <paramref name="w"/> among the swaps rung <paramref name="index"/> shows (best gain first); -1 for none.</summary>
        public static int SwapOf(RotaLadderResult l, int index, int w)
        {
            int count = ReplaceCount(l, index);
            for (int i = 0; i < count; i++)
            {
                if (l.Swaps[i].Worker == w)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>How many of the people the week does better without rung <paramref name="index"/> names: all on the recommended plan, as the swaps.</summary>
        public static int LetCount(RotaLadderResult l, int index) =>
            l != null && index >= 0 && index < l.Count && index == l.Recommended ? System.Math.Min(l.LetCount, l.Lets.Length) : 0;

        /// <summary>The place of worker <paramref name="w"/> among them (in the order they would go); -1 for none.</summary>
        public static int LetOf(RotaLadderResult l, int index, int w)
        {
            int count = LetCount(l, index), at = -1;
            for (int i = 0; i < count && at < 0; i++)
            {
                at = l.Lets[i].Worker == w ? i : -1;
            }
            return at;
        }

        /// <summary>Where Back goes from a person: the page they were picked on; null for any other pick.</summary>
        public static string BackOf(string pick)
        {
            if (!Parse(pick, out string place, out int rung, out string _))
            {
                return null;
            }
            return rung < 0 ? "rota:" + place : "rung:" + place + ":" + rung;
        }
    }
}
