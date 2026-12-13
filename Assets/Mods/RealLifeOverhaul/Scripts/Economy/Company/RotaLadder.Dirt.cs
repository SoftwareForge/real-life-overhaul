using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The cleaning of a candidate week where the floor is known spot by spot (<see cref="RotaShop.Dirt"/>; owner 2026-12-13): laid
    /// so that no open hour falls under <see cref="RotaDirt.Least"/>. The dirtiest open hour is looked for, and the run of cleaning in
    /// the day before it that helps most an hour is added, until every hour is clean or the cleaners have no more hours; so a long
    /// day is cleaned in two or three shifts rather than one. What the week does not need is taken out again, and hours that pay
    /// by themselves are added as before. The week is then judged by the people it was really given to, and laid again where
    /// they clean less than it was laid for, then with those who clean beside their own work; the best of these weeks stays.
    /// </summary>
    public sealed partial class RotaLadder
    {
        internal const int RunsMost = 3;    // cleaning shifts a day at one station
        internal const int RunLeast = 2;    // hours in one
        private const int NeedSizes = 4;    // the longest run one move adds
        private const int NeedMoves = Hours * NeedSizes;
        private const int NeedTries = 8, TrimTries = 2;     // weeks a step tries; a try while trimming runs several weeks
        private const int NeedRounds = 3;   // times the cleaners' hours a trim freed are laid again
        private const int PowerRounds = 2;  // times a week is laid again for the people it was given to
        private const int HelpShare = 75;   // of the hours their own stations leave those who help: all of them would leave a till alone somewhere
        private const int NeedAdds = 0, NeedTrims = 1, NeedDone = 2;

        private readonly int[] _servedBest = new int[Cells], _powerAt = new int[Cells], _judged = new int[Cells], _cleanAt = new int[Cells], _cleanMay = new int[Cells];
        private readonly int[] _settled = new int[RotaDirt.KindsMost], _powerDay = new int[Days], _dayMay = new int[Days];
        private readonly bool[] _hopeless = new bool[Cells], _judgeDays = new bool[Days];
        private bool _trimmed;
        private bool _helping, _helpers;    // those who clean by a second skill count too; there are such with hours to spare
        private bool _byMean;               // the week is laid by the mean dirt after all
        private bool _known;                // this week's cleaning is laid by the floor itself
        private int _powerRound, _laidAgain, _needRound, _needStage, _needAt, _needTarget, _needPick, _needAdded, _cleanCap;
        private long _needNow, _needGain;
        private readonly RotaRung _laid = new RotaRung();   // the best of the weeks laid so far, where one was laid again

        /// <summary>Whether a business's floor is known spot by spot and its own people clean it.</summary>
        internal static bool KnowsDirt(RotaShop shop) => shop.HasCustomers && !shop.Cleaned && shop.Dirt.Known;

        // Who cleans and for how long at most: a usual hour's power, the hours of the week they have, and how many can at each hour.
        // Those who clean by a second skill count only where they are to help, with the hours their own stations leave them.
        private void DirtBegin()
        {
            RotaShop shop = _shop;
            RotaProblem p = _work;
            long rooms = 0, spare = 0, side = 0;
            int sides = 0, best = 0;
            Array.Clear(_dayMay, 0, Days);
            Array.Clear(_cleanMay, 0, Cells);
            for (int i = 0; i < Cells * p.Stations; i++)
            {
                int s = i % p.Stations;
                spare -= shop.GroupKind[shop.Group[s]] != RotaGroupKind.Cleaning && !Kept(s) && p.Value[i] > 0 && !shop.Taken[i] ? 1 : 0;
            }
            for (int w = 0; w < p.Workers; w++)
            {
                int power = 0;
                for (int s = 0; s < p.Stations; s++)
                {
                    power = shop.GroupKind[shop.Group[s]] == RotaGroupKind.Cleaning ? Math.Max(power, shop.Dirt.Power(p.Can[w * p.Stations + s], p.Worker[w].Mood)) : power;
                }
                int room = RotaFit.Room(shop, p, _open, w, !CleanInHours);
                if (_cleaner[w])
                {
                    best = room > 0 ? Math.Max(best, power) : best;
                    rooms += room;
                    Counts(w, room);
                    continue;
                }
                spare += room;
                side += power;
                sides += power > 0 ? 1 : 0;
            }
            _helpers = spare > 0 && sides > 0;
            for (int w = 0; _helping && _helpers && w < p.Workers; w++)
            {
                if (!_cleaner[w] && Cleans(p, w))
                {
                    Counts(w, 1);
                }
            }
            rooms += _helping && _helpers ? spare * HelpShare / 100 : 0;
            _cleanCap = rooms > 0 ? (int)Math.Min(rooms, Cells * p.Stations) : int.MaxValue;
            for (int cell = 0; cell < Cells; cell++)
            {
                _cleanMay[cell] = rooms > 0 ? Math.Min(_cleanFree[cell], _cleanMay[cell]) : _cleanFree[cell];
                _hopeless[cell] = false;
            }
            // The best cleaner's hours first (RotaSolver.Price); where others must help, the week is laid again by what they clean (Weaker).
            int usual = best > 0 ? best : sides > 0 ? (int)(side / sides) : shop.Dirt.Power(HireSkill, 100);
            for (int d = 0; d < Days; d++)
            {
                _dayMay[d] = rooms > 0 ? _dayMay[d] : int.MaxValue;
                _powerDay[d] = _powerRound == 0 ? Math.Max(1, usual) : _powerDay[d];
            }
            _needStage = NeedAdds;
            _needAt = _needRound = 0;
        }

        // One more who can clean, in the hours and on the days they work.
        private void Counts(int w, int room)
        {
            for (int cell = 0; room > 0 && cell < Cells; cell++)
            {
                int d = cell / Hours;
                bool on = ((_offDays[w] >> d) & 1UL) == 0;
                _cleanMay[cell] += on && ((_offHours[w] >> (cell % Hours)) & 1UL) == 0 ? 1 : 0;
                _dayMay[d] += cell % Hours == 0 && on ? RotaCatalogue.ShiftCap : 0;
            }
        }

        // Whether somebody can stand at a cleaning station by any skill and does not refuse cleaning.
        private bool Cleans(RotaProblem p, int w)
        {
            bool can = false;
            for (int s = 0; s < p.Stations && !can; s++)
            {
                can = _shop.GroupKind[_shop.Group[s]] == RotaGroupKind.Cleaning && p.Can[w * p.Stations + s] != 0;
            }
            RotaDemand[] demands = p.Worker[w].Demands;
            for (int k = 0; can && k < demands.Length; k++)
            {
                can = demands[k].Kind != RotaDemandKind.NoShiftKind || ((demands[k].Mask >> RotaKind.Cleaning) & 1UL) == 0;
            }
            return can;
        }

        // The cleaning of each hour by the hours chosen and whoever the planner leaves alone at a cleaning station.
        private void Powers()
        {
            RotaShop shop = _shop;
            int stations = shop.Stations;
            for (int cell = 0; cell < Cells; cell++)
            {
                int power = _clean[cell] * _powerDay[cell / Hours];
                for (int s = 0; s < stations && _cleanDay[cell / Hours]; s++)
                {
                    power += shop.Taken[cell * stations + s] && shop.GroupKind[shop.Group[s]] == RotaGroupKind.Cleaning ? shop.CleanPerHour : 0;
                }
                _powerAt[cell] = power;
            }
        }

        private void SettleClean()
        {
            Powers();
            _shop.Dirt.Settle(_servedEst, _powerAt);
            _shop.Dirt.Keep(_settled);
            _shop.Dirt.Week(_servedEst, _powerAt, _cleanAt);
            _needNow = Missing(_open, _cleanAt, RotaDirt.Aim);
        }

        // What the open hours lack of a cleanliness, all together.
        private static long Missing(bool[] open, int[] clean, int wanted)
        {
            long missing = 0;
            for (int cell = 0; cell < Cells; cell++)
            {
                missing += open[cell] ? Math.Max(0, wanted * 1000 - clean[cell]) : 0;
            }
            return missing;
        }

        // One step of the cleaning the floor needs. True when it is laid.
        private bool NeedStep()
        {
            if (_needStage == NeedTrims)
            {
                TrimStep();
            }
            else if (_needStage == NeedAdds)
            {
                AddStep();
            }
            return _needStage == NeedDone;
        }

        private void AddStep()
        {
            if (_needAt == 0)
            {
                SettleClean();
                _needTarget = -1;
                for (int cell = 0; cell < Cells; cell++)
                {
                    if (_open[cell] && !_hopeless[cell] && _cleanAt[cell] < RotaDirt.Aim * 1000 && (_needTarget < 0 || _cleanAt[cell] < _cleanAt[_needTarget]))
                    {
                        _needTarget = cell;
                    }
                }
                if (_needTarget < 0 || _cleanCount >= _cleanCap)
                {
                    _needStage = NeedTrims;
                    return;
                }
                _needGain = 0;
                _needPick = -1;
                _needAdded = 1;
            }
            for (int n = 0; n < NeedTries && _needAt < NeedMoves; _needAt++)
            {
                int added = NeedMove(_needAt);
                if (added == 0)
                {
                    continue;
                }
                n++;
                _shop.Dirt.PutBack(_settled);
                _shop.Dirt.Week(_servedEst, _powerAt, _judged);
                long gain = _needNow - Missing(_open, _judged, RotaDirt.Aim);
                // An hour outside the opening hours only where it does twice as much: the game's own auto fill would take it away.
                gain = Outside(_needAt) ? gain / 2 : gain;
                if (gain * _needAdded > _needGain * added)
                {
                    _needGain = gain;
                    _needPick = _needAt;
                    _needAdded = added;
                }
                NeedLay(_needAt, -1);
            }
            if (_needAt < NeedMoves)
            {
                return;
            }
            _needAt = 0;
            if (_needPick < 0)
            {
                _hopeless[_needTarget] = true;   // nothing in the day before it helps
                return;
            }
            _cleanCount += NeedMove(_needPick);
            _dayClean[NeedLast(_needPick) / Hours] += _needAdded;
        }

        // A move: a run of one to NeedSizes hours ending so many hours before the hour looked at, round the week.
        private int NeedLast(int move) => (_needTarget - 1 - move / NeedSizes + Cells) % Cells;

        private bool Outside(int move)
        {
            int last = NeedLast(move);
            bool outside = false;
            for (int cell = last - move % NeedSizes; cell <= last; cell++)
            {
                outside |= !_open[cell];
            }
            return outside;
        }

        // Adds a move's hours if they are one day's, somebody can clean in each, and the day's shifts stay few and long enough. Returns the hours added.
        private int NeedMove(int move)
        {
            int size = move % NeedSizes + 1, last = NeedLast(move), d = last / Hours;
            if (last - size + 1 < d * Hours || _cleanCount + size > _cleanCap || _dayClean[d] + size > _dayMay[d])
            {
                return 0;
            }
            for (int cell = last - size + 1; cell <= last; cell++)
            {
                if (_clean[cell] >= _cleanMay[cell])
                {
                    return 0;
                }
            }
            NeedLay(move, 1);
            if (Shaped(d))
            {
                return size;
            }
            NeedLay(move, -1);
            return 0;
        }

        private void NeedLay(int move, int way)
        {
            int last = NeedLast(move), power = _powerDay[last / Hours] * way;
            for (int cell = last - move % NeedSizes; cell <= last; cell++)
            {
                _clean[cell] += way;
                _powerAt[cell] += power;
            }
        }

        // Whether a day's cleaning is a few shifts of two hours or more, at each of the stations it takes.
        private bool Shaped(int d)
        {
            for (int layer = 1; ; layer++)
            {
                int runs = 0, run = 0;
                for (int h = 0; h <= Hours; h++)
                {
                    if (h < Hours && _clean[d * Hours + h] >= layer)
                    {
                        run++;
                        continue;
                    }
                    if (run > 0 && run < RunLeast)
                    {
                        return false;
                    }
                    runs += run > 0 ? 1 : 0;
                    run = 0;
                }
                if (runs == 0)
                {
                    return true;
                }
                if (runs > RunsMost)
                {
                    return false;
                }
            }
        }

        // Takes out again what a later hour made needless: an hour at the end of a shift, or a whole shift of two.
        private void TrimStep()
        {
            if (_needAt == 0)
            {
                SettleClean();
                _trimmed = false;
            }
            for (int n = 0; n < TrimTries && _needAt < Cells * 2; _needAt++)
            {
                int cell = _needAt / 2, d = cell / Hours, size = 2 - _needAt % 2;
                if (cell % Hours + size > Hours || _clean[cell] == 0 || _clean[cell + size - 1] == 0)
                {
                    continue;
                }
                TrimAt(cell, size, -1);
                if (Shaped(d))
                {
                    n++;
                    Powers();
                    _shop.Dirt.Settle(_servedEst, _powerAt);
                    _shop.Dirt.Week(_servedEst, _powerAt, _judged);
                    if (Missing(_open, _judged, RotaDirt.Aim) <= _needNow)
                    {
                        _cleanCount -= size;
                        _dayClean[d] -= size;
                        _trimmed = true;
                        continue;
                    }
                }
                TrimAt(cell, size, 1);
            }
            if (_needAt < Cells * 2)
            {
                return;
            }
            // Where the cleaners' hours ran out, those freed go to the hours still too dirty.
            bool again = _trimmed && _needNow > 0 && ++_needRound < NeedRounds;
            _needStage = again ? NeedAdds : NeedDone;
            _needAt = 0;
            for (int cell = 0; again && cell < Cells; cell++)
            {
                _hopeless[cell] = false;
            }
        }

        private void TrimAt(int cell, int size, int way)
        {
            for (int k = 0; k < size; k++)
            {
                _clean[cell + k] += way;
            }
        }

        // Whether the cleaning with a worthwhile move added can still be worked: the days' shifts, the cleaners' hours, and somebody for each hour.
        private bool Workable(int added)
        {
            bool fits = _cleanCount + added <= _cleanCap;
            for (int d = 0; d < Days && fits; d++)
            {
                int day = 0;
                for (int cell = d * Hours; cell < (d + 1) * Hours; cell++)
                {
                    day += _clean[cell];
                    fits &= _clean[cell] <= _cleanMay[cell];
                }
                fits &= day <= _dayMay[d] && Shaped(d);
            }
            return fits;
        }

        // What the week's customers leave with the cleaning chosen, from the floor as it was before the move tried.
        private long DirtySales()
        {
            RotaShop shop = _shop;
            RotaDirt dirt = shop.Dirt;
            long sales = 0;
            Powers();
            dirt.PutBack(_settled);
            for (int cell = 0; cell < Cells; cell++)
            {
                if (_servedEst[cell] > 0)
                {
                    sales += (long)_servedEst[cell] * shop.Margin * FactorAt(shop, dirt.Cleanliness()) / 1000;
                    dirt.Serve(_servedEst[cell]);
                }
                if (_powerAt[cell] > 0)
                {
                    dirt.Clean(_powerAt[cell]);
                }
            }
            return sales;
        }

        // The cleaners' least hours may begin a shift with one hour: it is lengthened by the hour beside it, an open one first.
        private void CleanTidy()
        {
            for (int cell = 0; cell < Cells; cell++)
            {
                int h = cell % Hours, n = _clean[cell];
                if (n == 0 || (h > 0 && _clean[cell - 1] >= n) || (h < Hours - 1 && _clean[cell + 1] >= n))
                {
                    continue;
                }
                bool after = h < Hours - 1 && _clean[cell + 1] < _cleanMay[cell + 1], before = h > 0 && _clean[cell - 1] < _cleanMay[cell - 1];
                int to = after && (_open[cell + 1] || !before || !_open[cell - 1]) ? cell + 1 : before ? cell - 1 : -1;
                if (to >= 0)
                {
                    _clean[to]++;
                    _dayClean[to / Hours]++;
                    _cleanCount++;
                }
            }
        }
    }
}
