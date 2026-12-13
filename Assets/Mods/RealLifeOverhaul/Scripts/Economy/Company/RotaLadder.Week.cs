using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>One candidate week of the ladder: its hours' worth, its cleaning, the fit to everybody's hours, the hours cut.</summary>
    public sealed partial class RotaLadder
    {
        private const int BenchMost = 8;    // people one week may leave out, one after another, before whoever is still short gets no hours

        private readonly bool[] _blocked = new bool[Cells];
        private readonly int[] _servedEst = new int[Cells], _cellOrder = new int[Cells];
        private readonly RotaFit _fit = new RotaFit();
        private bool[] _benched = new bool[0];
        private bool _rescuing;             // whoever has no hours is having the last try, a person a step
        private bool _rescued;              // the last try gave somebody a week: the fit runs once more
        private int _benchRounds;

        private void Grid()
        {
            RotaShop shop = _shop;
            int stations = shop.Stations;
            _advisor.Grid(shop, _open, _work);
            int cleaning = -1;
            for (int s = 0; s < stations && cleaning < 0; s++)
            {
                cleaning = shop.GroupKind[shop.Group[s]] == RotaGroupKind.Cleaning && !Kept(s) ? s : -1;   // a plan that keeps the cleaning plans none
            }
            _cleanOn = shop.HasCustomers && !shop.Cleaned && cleaning >= 0 && shop.DirtPerCustomer > 0 && shop.CleanPerHour > 0;
            _cleanCount = _cleanTarget = _moveAt = 0;
            _cleanPays = true;
            _known = false;
            Array.Clear(_clean, 0, Cells);
            Array.Clear(_dayClean, 0, Days);
            Array.Clear(_dayPaid, 0, Days);
            if (!_cleanOn)
            {
                _phase = PhaseLay;
                return;
            }
            _cleanWage = shop.StationWage[cleaning];
            DirtNeed(_open, _needDay);   // the least the week cleans, whatever the hours bring (CleanToNeed)
            for (int cell = 0; cell < Cells; cell++)
            {
                int served = 0, wage, count;
                if (_open[cell])
                {
                    _advisor.Crew(shop, shop.Customers[cell], _need, out served, out wage, out count);
                }
                _servedEst[cell] = served;
            }
            CleanRoom();
            _known = KnowsDirt(shop) && !_byMean;
            if (_known)
            {
                DirtBegin();
            }
            for (int w = 0; w < _base.Workers; w++)
            {
                int home = Home(_base, w);
                _cleanTarget += !_benched[w] && w != _without && home >= 0 && shop.GroupKind[home] == RotaGroupKind.Cleaning ? Least(_base.Worker[w]) : 0;
            }
            _phase = PhaseClean;
        }

        // The cleaning hours chosen, and the least hours people ask for at stations otherwise empty, go into the hours' worth.
        private void Lay()
        {
            RotaShop shop = _shop;
            int stations = shop.Stations;
            for (int cell = 0; _cleanOn && cell < Cells; cell++)
            {
                int n = _clean[cell];
                for (int s = 0; s < stations; s++)
                {
                    if (shop.GroupKind[shop.Group[s]] != RotaGroupKind.Cleaning)
                    {
                        continue;
                    }
                    int i = cell * stations + s;
                    _work.Value[i] = 0;
                    if (n > 0 && !shop.Taken[i])
                    {
                        _work.Value[i] = RotaCatalogue.ValueSupport;
                        n--;
                    }
                }
            }
            // The busiest first, the earlier of two as busy.
            for (int cell = 0; cell < Cells; cell++)
            {
                int j = cell;
                while (j > 0 && shop.Customers[_cellOrder[j - 1]] < shop.Customers[cell])
                {
                    _cellOrder[j] = _cellOrder[j - 1];
                    j--;
                }
                _cellOrder[j] = cell;
            }
            for (int g = 0; g < shop.Groups; g++)
            {
                if (shop.GroupKind[g] == RotaGroupKind.Cleaning)
                {
                    continue;
                }
                int asked = 0, wanted = 0;
                for (int w = 0; w < _base.Workers; w++)
                {
                    asked += Home(_base, w) == g && !_benched[w] && w != _without ? Least(_base.Worker[w]) : 0;
                }
                for (int i = 0; asked > 0 && i < Cells * stations; i++)
                {
                    wanted += shop.Group[i % stations] == g && _work.Value[i] > 0 ? 1 : 0;
                }
                for (int k = 0; k < Cells && wanted < asked; k++)
                {
                    int cell = _cellOrder[k];
                    for (int s = 0; s < stations && _open[cell] && wanted < asked; s++)
                    {
                        int i = cell * stations + s;
                        if (shop.Group[s] == g && _work.Value[i] == 0 && !shop.Taken[i] && !_work.Whole[s])
                        {
                            _work.Value[i] = RotaCatalogue.ValueSupport + Math.Min(1000, shop.Customers[cell]);   // the busier hour the more wanted
                            wanted++;
                        }
                    }
                }
            }
            RotaShiftRules.Lanes(_work, _open, shop.Taken, shop.Cleaned);   // after the cleaning above, which wants only the hours it chose
        }

        // Whoever is still outside their range is left out and the week made again: the least skilled of them, or somebody less
        // skilled at the same stations when there is room. At the end whoever has no hours has a last try, the better first.
        private void Fitted()
        {
            int stations = _work.Stations, real = _base.Workers;
            int worst = -1, low = int.MaxValue;
            if (_rescued)
            {
                _rescued = false;
                _solver.Rate(_work, _plan);
                _phase = PhaseCut;
                return;
            }
            for (int w = 0; w < real; w++)
            {
                int hours = _fit.HoursOf(w), skill = RotaFit.Skill(_base, w);
                if (hours != 0 && !RotaFit.Inside(_base.Worker[w], hours) && !_benched[w] && skill <= low)
                {
                    low = skill;
                    worst = w;
                }
            }
            if (worst >= 0 && _benchRounds++ < BenchMost)
            {
                int home = Home(_base, worst), least = Least(_base.Worker[worst]);
                bool room = _fit.HoursOf(worst) < least && RotaFit.Room(_shop, _base, _open, worst, !CleanInHours) >= least;
                for (int v = 0; room && v < real; v++)
                {
                    int skill = RotaFit.Skill(_base, v);
                    if (v != worst && !_benched[v] && skill < low && _fit.HoursOf(v) > 0 && Least(_base.Worker[v]) > 0 && Home(_base, v) == home)
                    {
                        low = skill;
                        worst = v;
                    }
                }
                _benched[worst] = true;
                Build(_hires, _runExtra, _runStrict);
                _phase = PhaseGrid;
                return;
            }
            bool tried = false;
            for (int w = 0; w < real; w++)
            {
                if (!RotaFit.Inside(_base.Worker[w], _fit.HoursOf(w)))
                {
                    _fit.Drop(w);
                }
                // Whoever was left out may stand at their stations again for the last try.
                for (int s = 0; _benched[w] && s < stations; s++)
                {
                    _work.Can[w * stations + s] = _base.Can[w * stations + s];
                }
                tried |= w != _without && _fit.HoursOf(w) == 0;
            }
            if (tried)
            {
                _fit.RescueBegin();
                _rescuing = true;
                return;
            }
            _solver.Rate(_work, _plan);
            _phase = PhaseCut;
        }

        // After the last try, whoever was left out and still has no hours stands nowhere again; if it gave anybody a week, the fit runs once more.
        private void Rescued()
        {
            int stations = _work.Stations;
            _rescuing = false;
            for (int w = 0; w < _base.Workers; w++)
            {
                for (int s = 0; _benched[w] && _fit.HoursOf(w) == 0 && s < stations; s++)
                {
                    _work.Can[w * stations + s] = 0;
                }
            }
            if (_fit.Given > 0)
            {
                _rescued = true;
                return;
            }
            _solver.Rate(_work, _plan);
            _phase = PhaseCut;
        }
    }
}
