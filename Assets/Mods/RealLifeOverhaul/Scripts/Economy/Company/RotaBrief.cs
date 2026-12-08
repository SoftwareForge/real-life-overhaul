using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>One profession a rung is short of: the people it hires for it and their hours, and the paying hours still uncovered.</summary>
    public struct RotaShortage
    {
        public int Group, Hires, HireHours, Open;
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

        /// <summary>
        /// The professions a rung is short of, in group order: the people it hires for each with their hours (hired people come
        /// after the <paramref name="staff"/> there are), and the paying hours nobody stands at (best and hire rungs). Returns the
        /// hours the week as it is leaves uncovered, which it knows only in sum; 0 for the other rungs.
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
                    int w = staff + k;
                    s.HireHours += w < r.Workers && w < r.HoursOf.Length ? r.HoursOf[w] : 0;
                }
                s.Open = r.Kind != RotaRungKind.AsItIs && g < r.Uncovered.Length ? System.Math.Max(0, r.Uncovered[g]) : 0;
                if (s.Hires > 0 || s.Open > 0)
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
                    a.Open += b.Open;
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
            return -1;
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
