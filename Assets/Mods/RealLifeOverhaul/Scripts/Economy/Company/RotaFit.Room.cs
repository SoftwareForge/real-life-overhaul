using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>What the opening hours could give somebody at most, were nobody else there.</summary>
    public sealed partial class RotaFit
    {
        /// <summary>
        /// The most hours a week somebody could be given in these opening hours were nobody else there; with
        /// <paramref name="dayClean"/>, at a cleaning station every hour of a day the business opens.
        /// </summary>
        public static int Room(RotaShop shop, RotaProblem problem, bool[] open, int worker, bool dayClean = false)
        {
            int stations = problem.Stations, least, most, daysMost = Days, sum = 0, used = 0;
            ulong free = 0, not = 0, kinds = 0;
            long rooms = 0;
            RotaWorker who = problem.Worker[worker];
            Range(who, out least, out most);
            for (int i = 0; i < who.Demands.Length; i++)
            {
                RotaDemand d = who.Demands[i];
                daysMost = d.Kind == RotaDemandKind.Days ? Math.Min(daysMost, d.A) : daysMost;
                free |= d.Kind == RotaDemandKind.FreeDays ? d.Mask : 0UL;
                not |= d.Kind == RotaDemandKind.NoHours ? d.Mask : 0UL;
                kinds |= d.Kind == RotaDemandKind.NoShiftKind ? d.Mask : 0UL;
            }
            int first = stations, last = -1;    // the cleaning stations they stand at, so may be given hours beyond the opening hours
            for (int s = 0; s < stations && dayClean && !shop.Cleaned; s++)
            {
                bool cleaning = problem.Main(worker, s) && shop.GroupKind[shop.Group[s]] == RotaGroupKind.Cleaning;
                first = cleaning ? Math.Min(first, s) : first;
                last = cleaning ? s : last;
            }
            bool cleans = last >= 0;
            // Each day's room, six bits a day, then the days with the most, as many as they work. A day holds no more than one
            // shift: Reach never begins a second one on a day, and a shift is twelve hours at most.
            for (int d = 0; d < Days; d++)
            {
                int room = 0;
                bool dayOn = false;
                for (int h = 0; h < Hours && cleans; h++)
                {
                    dayOn |= open[d * Hours + h];
                }
                for (int h = 0; h < Hours && ((free >> d) & 1UL) == 0; h++)
                {
                    bool can = false, inside = open[d * Hours + h];
                    for (int s = inside ? 0 : first; s < (inside ? stations : last + 1) && !can && (dayOn || inside) && ((not >> h) & 1UL) == 0; s++)
                    {
                        bool cleaning = shop.GroupKind[shop.Group[s]] == RotaGroupKind.Cleaning;
                        can = (open[d * Hours + h] || (dayOn && cleaning)) && !(shop.Cleaned && cleaning) && !problem.Whole[s]
                              && (inside ? problem.Can[worker * stations + s] != 0 : problem.Main(worker, s))   // outside: by their main skill
                              && !shop.Taken[(d * Hours + h) * stations + s] && ((kinds >> problem.Kind[s]) & 1UL) == 0;
                    }
                    room += can ? 1 : 0;
                }
                room = Math.Min(room, RotaCatalogue.ShiftCap);
                rooms |= (long)room << (d * 6);
            }
            for (int taken = 0; taken < daysMost; taken++)
            {
                int best = -1, bestRoom = 0;
                for (int d = 0; d < Days; d++)
                {
                    int room = (int)((rooms >> (d * 6)) & 63);
                    if (((used >> d) & 1) == 0 && room > bestRoom)
                    {
                        bestRoom = room;
                        best = d;
                    }
                }
                if (best < 0)
                {
                    break;
                }
                used |= 1 << best;
                sum += bestRoom;
            }
            return Math.Min(sum, most);
        }

        /// <summary>Which days have an open hour.</summary>
        public static void DaysOn(bool[] open, bool[] into)
        {
            for (int d = 0; d < Days; d++)
            {
                into[d] = false;
                for (int h = 0; h < Hours; h++)
                {
                    into[d] |= open[d * Hours + h];
                }
            }
        }
    }
}
