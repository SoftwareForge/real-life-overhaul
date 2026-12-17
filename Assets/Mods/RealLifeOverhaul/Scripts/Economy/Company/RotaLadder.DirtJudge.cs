using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// How clean a week's people really keep the floor (<see cref="RotaDirt"/>), and the week laid again where that is too little:
    /// by what they clean, then with those who clean beside their own work, then by the mean dirt. The best of the
    /// weeks laid stays.
    /// </summary>
    public sealed partial class RotaLadder
    {
        /// <summary>What each hour of a plan is cleaned by: everybody at a cleaning station by their own skill and satisfaction, on the days it opens.</summary>
        private void PowersOf(RotaPlan plan, bool[] open, int[] into)
        {
            RotaShop shop = _shop;
            int stations = shop.Stations;
            short[] at = plan.Stations == stations ? plan.At : null;
            RotaFit.DaysOn(open, _judgeDays);
            for (int cell = 0; cell < Cells; cell++)
            {
                into[cell] = 0;
                for (int s = 0; s < stations && _judgeDays[cell / Hours]; s++)
                {
                    int i = cell * stations + s, w = at != null ? at[i] : -1;
                    if (shop.GroupKind[shop.Group[s]] == RotaGroupKind.Cleaning)
                    {
                        into[cell] += shop.Taken[i] ? shop.CleanPerHour : w < 0 ? 0
                            : w < _base.Workers ? shop.Dirt.Power(_base.Can[w * stations + s], _base.Worker[w].Mood) : shop.Dirt.Power(RotaHireModel.Skill(shop, shop.Group[s]), 100);
                    }
                }
            }
        }

        /// <summary>
        /// How clean the hours <paramref name="open"/> are with the people of a plan at work: the open hours under
        /// <see cref="RotaDirt.Least"/>, the lowest cleanliness of any, and how much they lack in all, in tens of points begun.
        /// </summary>
        internal int Judge(RotaPlan plan, bool[] days, bool[] open, int[] served, out int low, out int missing)
        {
            int hours = 0;
            low = 100;
            missing = 0;
            PowersOf(plan, days, _powerAt);
            _shop.Dirt.Settle(served, _powerAt);
            _shop.Dirt.Week(served, _powerAt, _judged);
            for (int cell = 0; cell < Cells; cell++)
            {
                if (!open[cell])
                {
                    continue;
                }
                int clean = _judged[cell] / 1000;   // the game rounds down
                low = Math.Min(low, clean);
                hours += clean < RotaDirt.Least ? 1 : 0;
                missing += clean < RotaDirt.Least ? (RotaDirt.Least - clean + 9) / 10 : 0;
            }
            return hours;
        }

        // A week whose floor stays too dirty is laid again, by what the people it went to clean (Weaker), then once more with those
        // who clean beside their own work, and last by the mean dirt, whose longer shifts sometimes find the cleaners more hours;
        // the best of them stays the candidate. True while it is being laid again.
        private bool Again()
        {
            if (!_cleanOn || !KnowsDirt(_shop))
            {
                return false;
            }
            bool weaker = Weaker();
            if (_laidAgain > 0 && !Better(_cand, _laid))
            {
                CopyRung(_laid, _cand);
            }
            if (!weaker && (_byMean || CleanLeft(_cand) <= 0))
            {
                return false;
            }
            CopyRung(_cand, _laid);
            int laid = _laidAgain + 1, round = _powerRound;
            bool help = _helping || (!weaker && _helpers), mean = !weaker && help == _helping;
            if (weaker)
            {
                Build(_hires, _runExtra, _runStrict);
                _phase = PhaseGrid;
            }
            else
            {
                Run(_runOpen, _runCut, _runStrict ? RotaMode.StaffFirst : RotaMode.Lean, _runExtra);
                round = 0;
            }
            _laidAgain = laid;
            _powerRound = round;
            _helping = help;
            _byMean = mean;
            return true;
        }

        // Where the people a week's cleaning went to clean less than it was laid for and it leaves the floor too dirty, it is laid
        // once more by what they clean, day by day. True if so.
        private bool Weaker()
        {
            if (!_known || _powerRound >= PowerRounds || _cleanCount >= _cleanCap || Judge(_plan, _open, _open, _cand.Served, out _, out _) == 0)
            {
                return false;
            }
            RotaShop shop = _shop;
            int stations = shop.Stations;
            bool weaker = false;
            for (int d = 0; d < Days; d++)
            {
                long sum = 0;
                int hours = 0;
                for (int i = d * Hours * stations; i < (d + 1) * Hours * stations; i++)
                {
                    int s = i % stations, w = _plan.At[i];
                    if (w >= 0 && shop.GroupKind[shop.Group[s]] == RotaGroupKind.Cleaning)
                    {
                        sum += shop.Dirt.Power(_work.Can[w * stations + s], _work.Worker[w].Mood);
                        hours++;
                    }
                }
                int power = hours > 0 ? Math.Max(1, (int)(sum / hours)) : _powerDay[d];
                weaker |= power * 100L < _powerDay[d] * 97L;
                _powerDay[d] = power;
            }
            _powerRound += weaker ? 1 : PowerRounds;
            return weaker;
        }
    }
}
