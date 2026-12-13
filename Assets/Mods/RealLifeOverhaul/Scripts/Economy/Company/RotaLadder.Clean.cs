using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The cleaning of a candidate week: hours picked by what they bring, then the cleaners' own least hours, each day's as one
    /// shift. The game cleans in every hour of a day the business opens (BuildingCleanliness.SimulateCleaning asks only for
    /// ScheduleDay.isOpen), so cleaning may stand outside the opening hours of such a day, never on a day it stays shut. The
    /// hours picked by what they bring stay in the opening hours: an hour before opening is worth what the first open hour is
    /// (no customer comes between), and the blocks move the hours into the busiest run anyway. Hours outside are taken only
    /// where the cleaners' least hours do not fit inside, right beside the opening hours, after closing first.
    /// </summary>
    public sealed partial class RotaLadder
    {
        private const int CleanRun = 3;     // the longest run of hours a cleaning move puts on every day
        private const int CleanMoves = Cells + Hours * CleanRun;

        /// <summary>For the checks: the ladder as it was before, cleaning only in the opening hours.</summary>
        internal bool CleanInHours { get; set; }

        private readonly int[] _clean = new int[Cells], _cleanFree = new int[Cells];
        private readonly int[] _cleanRank = new int[Cells];   // outside the opening hours: how far from them, after closing first
        private readonly bool[] _cleanDay = new bool[Days];   // days with an open hour
        private readonly int[] _dayClean = new int[Days];
        private readonly int[] _dayPaid = new int[Days];   // cleaning hours each day picked for what they bring, before the cleaners' least hours
        private readonly bool[] _moved = new bool[Days * CleanRun];
        private int _moveAt, _moveWarm, _moveBest;
        private long _moveNow, _moveMost;
        private int _cleanCount, _cleanTarget, _cleanWage;
        private bool _cleanOn, _cleanPays;
        private ulong[] _offDays = new ulong[0], _offHours = new ulong[0];
        private bool[] _cleaner = new bool[0];

        // The free cleaning stations of each hour cleaning may be laid in: every open hour, and every other hour of a day with
        // one that some cleaner of the week may work (their free days and the hours they will not work kept).
        private void CleanRoom()
        {
            RotaShop shop = _shop;
            RotaProblem p = _work;
            int stations = shop.Stations, workers = p.Workers;
            if (_cleaner.Length < workers)
            {
                _cleaner = new bool[workers];
                _offDays = new ulong[workers];
                _offHours = new ulong[workers];
            }
            for (int w = 0; w < workers; w++)
            {
                _cleaner[w] = false;
                _offDays[w] = _offHours[w] = 0;
                for (int s = 0; s < stations; s++)
                {
                    _cleaner[w] |= p.Main(w, s) && !p.Whole[s] && shop.GroupKind[shop.Group[s]] == RotaGroupKind.Cleaning;
                }
                RotaDemand[] demands = p.Worker[w].Demands;
                for (int k = 0; demands != null && k < demands.Length; k++)
                {
                    _offDays[w] |= demands[k].Kind == RotaDemandKind.FreeDays ? demands[k].Mask : 0UL;
                    _offHours[w] |= demands[k].Kind == RotaDemandKind.NoHours ? demands[k].Mask : 0UL;
                }
            }
            for (int d = 0; d < Days; d++)
            {
                _cleanDay[d] = false;
                for (int h = 0; h < Hours; h++)
                {
                    _cleanDay[d] |= _open[d * Hours + h];
                }
                for (int h = 0; h < Hours; h++)
                {
                    int cell = d * Hours + h, free = 0;
                    bool may = _open[cell] || (!CleanInHours && _cleanDay[d] && Cleanable(d, h));
                    for (int s = 0; s < stations && may; s++)
                    {
                        free += shop.GroupKind[shop.Group[s]] == RotaGroupKind.Cleaning && !Kept(s) && !shop.Taken[cell * stations + s] ? 1 : 0;
                    }
                    _cleanFree[cell] = free;
                    _cleanRank[cell] = _open[cell] ? 0 : Rank(_open, d, h);
                }
            }
        }

        // A station of a kind the plan does not fill (RotaProblem.Keep): its shifts stay as they are.
        private bool Kept(int s) => s < _base.Keep.Length && _base.Keep[s];

        // True if somebody stands at a station of the group by their main skill: only they clean outside the opening hours.
        private bool MainIn(int w, int group)
        {
            for (int s = 0; s < _shop.Stations; s++)
            {
                if (_shop.Group[s] == group && _base.Main(w, s))
                {
                    return true;
                }
            }
            return false;
        }

        // True if some cleaner of the week may work an hour.
        private bool Cleanable(int d, int h)
        {
            for (int w = 0; w < _work.Workers; w++)
            {
                if (_cleaner[w] && ((_offDays[w] >> d) & 1UL) == 0 && ((_offHours[w] >> h) & 1UL) == 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>How far an hour shut on a day with open hours is from them: 1 the hour after closing, 2 the hour before opening, and so on.</summary>
        internal static int Rank(bool[] open, int d, int h)
        {
            int after = int.MaxValue, before = int.MaxValue;
            for (int k = h - 1; k >= 0 && after == int.MaxValue; k--)
            {
                after = open[d * Hours + k] ? h - k : after;
            }
            for (int k = h + 1; k < Hours && before == int.MaxValue; k++)
            {
                before = open[d * Hours + k] ? k - h : before;
            }
            return after <= before ? (after == int.MaxValue ? 2 * Hours : 2 * after - 1) : 2 * before;
        }

        // One more cleaning hour, the one adding most to sales while that beats a cleaner's wage; then the cleaners' own least hours.
        private void CleanOne()
        {
            RotaShop shop = _shop;
            if (_known && !NeedStep())
            {
                return;   // first what the floor needs (RotaLadder.Dirt), then what pays by itself
            }
            if (_cleanPays && _cleanCount < CleanMost)
            {
                // A move is one hour more, or the same run of one to three hours more on every day (one hour alone may change
                // nothing where the floor is dirtier than an hour cleans). A step tries a day's worth of moves, so no step is long.
                int end;
                if (_moveAt == 0)
                {
                    if (_known)
                    {
                        SettleClean();
                        _moveNow = DirtySales();
                    }
                    else
                    {
                        CleanSales(shop, _open, _servedEst, _clean, 0, out _moveWarm);
                        _moveNow = CleanSales(shop, _open, _servedEst, _clean, _moveWarm, out end);
                    }
                    _moveMost = 0;
                    _moveBest = -1;
                }
                for (int n = 0, most = _known ? NeedTries : Hours; n < most && _moveAt < CleanMoves; n++, _moveAt++)
                {
                    int added = CleanMove(_moveAt, 1);
                    if (added > 0 && (!_known || Workable(added)))
                    {
                        long left = (_known ? DirtySales() : CleanSales(shop, _open, _servedEst, _clean, _moveWarm, out end)) - _moveNow - (long)added * _cleanWage;
                        if (left > _moveMost)
                        {
                            _moveMost = left;
                            _moveBest = _moveAt;
                        }
                    }
                    CleanMove(_moveAt, -1);
                }
                if (_moveAt < CleanMoves)
                {
                    return;
                }
                _moveAt = 0;
                int best = _moveBest;
                if (best >= 0)
                {
                    _cleanCount += CleanMove(best, 1);
                    for (int d = 0; d < Days; d++)
                    {
                        _dayClean[d] = 0;
                        for (int h = 0; h < Hours; h++)
                        {
                            _dayClean[d] += _clean[d * Hours + h];
                        }
                    }
                    return;
                }
            }
            if (_cleanPays)
            {
                if (!_known)
                {
                    CleanToNeed();
                }
                Array.Copy(_dayClean, _dayPaid, Days);
            }
            _cleanPays = false;
            CleanLeast(false);
            CleanLeast(true);
            if (_known)
            {
                CleanTidy();
            }
            else
            {
                CleanBlocks();
            }
            _phase = PhaseLay;
        }

        // The cleaners' least hours, in the opening hours first: the day with the fewest cleaning hours first, its busiest hour
        // beside the cleaning it has, so a shift grows round them. Outside them (beyond): the hour nearest the opening hours.
        private void CleanLeast(bool beyond)
        {
            RotaShop shop = _shop;
            while (_cleanCount < _cleanTarget)
            {
                int last = -1;
                bool lastBeside = false;
                for (int cell = 0; cell < Cells; cell++)
                {
                    if (_clean[cell] >= _cleanFree[cell] || _open[cell] == beyond)
                    {
                        continue;
                    }
                    int h = cell % Hours;
                    bool beside = (h > 0 && _clean[cell - 1] > 0) || (h < Hours - 1 && _clean[cell + 1] > 0);
                    bool before = !beyond ? shop.Customers[cell] > shop.Customers[Math.Max(0, last)] : _cleanRank[cell] < _cleanRank[Math.Max(0, last)];
                    if (last < 0 || _dayClean[cell / Hours] < _dayClean[last / Hours]
                        || (_dayClean[cell / Hours] == _dayClean[last / Hours] && (beside && !lastBeside || (beside == lastBeside && before))))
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
                _dayClean[last / Hours]++;
                _cleanCount++;
            }
        }

        // A day's cleaning as one shift, two hours or more where there is room: the run holding most hours chosen, then most customers.
        // A second cleaner at once stands in its busiest hours. Where all of the day's cleaning is in the opening hours, so is the run.
        private void CleanBlocks()
        {
            RotaShop shop = _shop;
            for (int d = 0; d < Days; d++)
            {
                int at = d * Hours, length = 0, extra = 0, room = 0;
                bool beyond = false;
                for (int h = 0; h < Hours; h++)
                {
                    beyond |= _clean[at + h] > 0 && !_open[at + h];
                }
                for (int h = 0; h < Hours; h++)
                {
                    length += _clean[at + h] > 0 ? 1 : 0;
                    extra += Math.Max(0, _clean[at + h] - 1);
                    room += Room(at + h, beyond) ? 1 : 0;
                }
                if (length == 0)
                {
                    continue;
                }
                length = Math.Min(room, Math.Max(length, 2));
                int best = -1;
                long most = long.MinValue;
                for (int from = 0; from + length <= Hours; from++)
                {
                    long score = 0;
                    bool whole = true;
                    for (int h = from; h < from + length && whole; h++)
                    {
                        whole = Room(at + h, beyond);
                        score += (_clean[at + h] > 0 ? 1L << 40 : 0L) + (_open[at + h] ? (1L << 20) + shop.Customers[at + h] : -_cleanRank[at + h]);
                    }
                    if (whole && score > most)
                    {
                        most = score;
                        best = from;
                    }
                }
                if (best < 0)
                {
                    continue;   // no run of hours that may be cleaned is that long: the hours stay where they were chosen
                }
                _cleanCount += length - _dayClean[d] + extra;
                for (int h = 0; h < Hours; h++)
                {
                    _clean[at + h] = h >= best && h < best + length ? 1 : 0;
                }
                for (; extra > 0; extra--)
                {
                    int busiest = -1;
                    for (int h = best; h < best + length; h++)
                    {
                        if (_clean[at + h] < _cleanFree[at + h] && (busiest < 0 || _clean[at + h] < _clean[at + busiest]
                            || (_clean[at + h] == _clean[at + busiest] && shop.Customers[at + h] > shop.Customers[at + busiest])))
                        {
                            busiest = h;
                        }
                    }
                    if (busiest < 0)
                    {
                        _cleanCount -= extra;
                        break;
                    }
                    _clean[at + busiest]++;
                }
                _dayClean[d] = 0;
                for (int h = 0; h < Hours; h++)
                {
                    _dayClean[d] += _clean[at + h];
                }
            }
        }

        // An hour a day's cleaning run may hold: a free station, in the opening hours unless the day's cleaning is beyond them already.
        private bool Room(int cell, bool beyond)
        {
            return _cleanFree[cell] > 0 && (beyond || _open[cell]);
        }

        // A move of the cleaning hours, done (1) or undone (-1): below Cells one open hour of the week, from there the same run
        // of one to CleanRun hours (a block of Hours moves each) from an hour of every day, its open hours. Returns the hours it
        // adds; undoing takes back the cells it marked.
        private int CleanMove(int move, int way)
        {
            if (move < Cells)
            {
                if (way > 0)
                {
                    // Set either way: the round's best move, done for good, leaves it set, and a later try that finds no room must not undo it.
                    _moved[0] = _clean[move] < _cleanFree[move] && _open[move];
                    _clean[move] += _moved[0] ? 1 : 0;
                    return _moved[0] ? 1 : 0;
                }
                if (_moved[0])
                {
                    _clean[move]--;
                    _moved[0] = false;
                }
                return 0;
            }
            int length = (move - Cells) / Hours + 1, from = (move - Cells) % Hours, added = 0;
            for (int d = 0; d < Days; d++)
            {
                for (int k = 0; k < length; k++)
                {
                    int slot = d * CleanRun + k, cell = d * Hours + from + k;
                    if (way > 0)
                    {
                        _moved[slot] = from + k < Hours && _clean[cell] < _cleanFree[cell] && _open[cell];
                        if (_moved[slot])
                        {
                            _clean[cell]++;
                            added++;
                        }
                    }
                    else if (_moved[slot])
                    {
                        _clean[cell]--;
                        _moved[slot] = false;
                    }
                }
            }
            return added;
        }

        /// <summary>A plan's cleaning hours outside its opening hours: those the game's own auto fill (the HR manager) would take away.</summary>
        public static int CleanOutside(RotaShop shop, bool[] open, RotaPlan plan)
        {
            int stations = shop.Stations, hours = 0;
            if (plan == null || plan.Stations != stations || plan.At.Length < Cells * stations)
            {
                return 0;
            }
            for (int cell = 0; cell < Cells; cell++)
            {
                for (int s = 0; s < stations && !open[cell]; s++)
                {
                    hours += plan.At[cell * stations + s] >= 0 && shop.GroupKind[shop.Group[s]] == RotaGroupKind.Cleaning ? 1 : 0;
                }
            }
            return hours;
        }
    }
}
