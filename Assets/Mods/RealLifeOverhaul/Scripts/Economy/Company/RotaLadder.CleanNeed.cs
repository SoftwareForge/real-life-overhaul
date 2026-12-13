using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The cleaning the dirt needs (owner 2026-12-12, as for security): each open day the hours a cleaner takes to clean away
    /// what that day's customers dirty (the crew where none come), counted as the advisor counts it (RotaAdvisor.Grid). A week
    /// that picks its cleaning by what it brings cleans at least that much; what a rung leaves undone is its
    /// <see cref="RotaRung.CleanShort"/>; and a cleaner is advised for it even where the hire adds less than a rung must
    /// (<see cref="RotaRung.ForClean"/>).
    /// </summary>
    public sealed partial class RotaLadder
    {
        private readonly int[] _needDay = new int[Days], _needRung = new int[Days], _needBest = new int[Days];
        private readonly RotaRung _hireClean = new RotaRung();   // the candidate that leaves the least of that undone, paying or not
        private const int CleanWorth = 3;   // a hire for cleaning alone lifts the floor by at least so much (Judge's tens of points) where it is known
        private int _cleanGroup, _cleanLeft;
        private bool _cleanAny;

        /// <summary>
        /// Into <paramref name="into"/>, a day each: the cleaning hours the dirt of the hours <paramref name="open"/> needs, at most
        /// a day of every cleaning station; none where the business has no cleaning station, needs none, or a service cleans it.
        /// </summary>
        internal void DirtNeed(bool[] open, int[] into)
        {
            RotaShop shop = _shop;
            Array.Clear(into, 0, Days);
            int cleaning = 0;
            for (int s = 0; s < shop.Stations; s++)
            {
                cleaning += shop.GroupKind[shop.Group[s]] == RotaGroupKind.Cleaning ? 1 : 0;
            }
            if (shop.Cleaned || shop.CleanHours <= 0 || cleaning == 0)
            {
                return;
            }
            if (_need.Length < shop.Stations)
            {
                _need = new bool[shop.Stations];
            }
            for (int d = 0; d < Days; d++)
            {
                long dirt = 0;   // hundredths of the game's dirtying
                for (int h = 0; h < Hours; h++)
                {
                    int cell = d * Hours + h;
                    if (open[cell])
                    {
                        _advisor.Crew(shop, shop.Customers[cell], _need, out int served, out int wage, out int count);
                        dirt += shop.HasCustomers ? (long)served * shop.DirtEvents : count * 100L;
                    }
                }
                into[d] = dirt > 0 ? (int)Math.Min((long)cleaning * Hours, Math.Max(1L, (dirt * shop.CleanHours + 99999L) / 100000L)) : 0;
            }
        }

        /// <summary>
        /// The cleaning hours the dirt of the hours <paramref name="open"/> needs that <paramref name="rung"/> leaves undone, day by
        /// day: every hour of the day a cleaning station is worked counts (the game cleans all day on a day the business opens).
        /// </summary>
        internal int CleanShortOf(RotaRung rung, bool[] open, int[] need)
        {
            DirtNeed(open, need);
            return Undone(rung, need);
        }

        private int Undone(RotaRung rung, int[] need)
        {
            RotaShop shop = _shop;
            int stations = shop.Stations, left = 0;
            short[] at = rung.Plan.Stations == stations ? rung.Plan.At : null;
            for (int d = 0; d < Days; d++)
            {
                int done = 0;
                for (int i = d * Hours * stations; need[d] > 0 && i < (d + 1) * Hours * stations; i++)
                {
                    done += shop.GroupKind[shop.Group[i % stations]] == RotaGroupKind.Cleaning && (shop.Taken[i] || (at != null && at[i] >= 0)) ? 1 : 0;
                }
                left += Math.Max(0, need[d] - done);
            }
            return left;
        }

        /// <summary>
        /// The cleaning the dirt of the advised hours needs (<see cref="RotaOutlook.Best"/>, worked out as the ladder starts) that a
        /// rung leaves undone: one target for every week, so a week closing hours is not cleaner for it. Weeks are compared by it
        /// before what they come to, and a hire for cleaning is judged by it.
        /// </summary>
        internal int CleanLeft(RotaRung rung)
        {
            if (!KnowsDirt(_shop))
            {
                return Undone(rung, _needBest);
            }
            Judge(rung.Plan, rung.Open, _outlook.Best, _servedBest, out _, out int missing);
            return missing;
        }

        private void Short(RotaRung rung)
        {
            if (KnowsDirt(_shop))
            {
                rung.CleanShort = Judge(rung.Plan, rung.Open, rung.Open, rung.Served, out rung.CleanLow, out _);
                rung.CleanNeed = 0;
                return;
            }
            rung.CleanLow = -1;
            rung.CleanShort = CleanShortOf(rung, rung.Open, _needRung);
            rung.CleanNeed = 0;
            for (int d = 0; d < Days; d++)
            {
                rung.CleanNeed += _needRung[d];
            }
        }

        // A week picking its cleaning by what it brings cleans at least what the dirt needs, inside the opening hours: the day's
        // hour beside the cleaning it has first, then the busier, so a shift grows round it.
        private void CleanToNeed()
        {
            RotaShop shop = _shop;
            for (int d = 0; d < Days; d++)
            {
                while (_dayClean[d] < _needDay[d])
                {
                    int last = -1;
                    bool lastBeside = false;
                    for (int h = 0; h < Hours; h++)
                    {
                        int cell = d * Hours + h;
                        if (!_open[cell] || _clean[cell] >= _cleanFree[cell])
                        {
                            continue;
                        }
                        bool beside = (h > 0 && _clean[cell - 1] > 0) || (h < Hours - 1 && _clean[cell + 1] > 0);
                        if (last < 0 || (beside && !lastBeside) || (beside == lastBeside && shop.Customers[cell] > shop.Customers[last]))
                        {
                            last = cell;
                            lastBeside = beside;
                        }
                    }
                    if (last < 0)
                    {
                        break;
                    }
                    _clean[last]++;
                    _dayClean[d]++;
                    _cleanCount++;
                }
            }
        }

        // Where the rung before leaves some of the cleaning the dirt needs undone, in the advised hours, a cleaner's group is
        // tried next, after the guards'.
        private void CleanFirst(RotaRung before)
        {
            if (CleanLeft(before) <= 0)
            {
                return;
            }
            for (int g = 0; g < _shop.Groups && _tryCount < GroupsTried; g++)
            {
                if (_shop.GroupKind[g] == RotaGroupKind.Cleaning && Array.IndexOf(_tryGroups, g, 0, _tryCount) < 0)
                {
                    _tryGroups[_tryCount++] = g;
                }
            }
        }

        // A candidate for a cleaner's group is kept aside where the person to hire works and less of the cleaning the dirt needs
        // is left undone than in the rung before, both counted in the advised hours: the least, then the better week.
        private void Cleaning()
        {
            int g = _tryGroups[_tryAt];
            if (_shop.GroupKind[g] != RotaGroupKind.Cleaning || _cand.HoursOf[_base.Workers + _hires] <= 0)
            {
                return;
            }
            int was = CleanLeft(_into.Rungs[_into.Count - 1]), left = CleanLeft(_cand);
            if (left < was && (!KnowsDirt(_shop) || was - left >= CleanWorth) && (!_cleanAny || left < _cleanLeft || (left == _cleanLeft && Better(_cand, _hireClean))))
            {
                CopyRung(_cand, _hireClean);
                _cleanGroup = g;
                _cleanLeft = left;
                _cleanAny = true;
            }
        }
    }
}
