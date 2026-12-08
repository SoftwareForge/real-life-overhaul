using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The paying hours a rung leaves with nobody, group by group (<see cref="RotaRung.Uncovered"/>), and the groups a hire is
    /// tried for because of them: the advisor's head count (<see cref="RotaRole.Hire"/>) takes everybody at their most hours
    /// and misses the days and times they will not work.
    /// </summary>
    public sealed partial class RotaLadder
    {
        // The worth of every station hour in the advised hours, for everybody there is and everybody advised so far, nobody left
        // out as the last candidate week left them: what the head count and the uncovered hours are read from.
        private void Valued()
        {
            Array.Clear(_benched, 0, _benched.Length);
            Build(_hires, -1, false);
            _advisor.Grid(_shop, _outlook.Best, _work);
        }

        // Station hours worth having in the advised hours that nobody stands at in a rung, by group. Where the ladder picks the
        // cleaning hours by what they bring, cleaning is left out: the advisor's cleaning hours are not the ones it keeps.
        private void Uncover(RotaRung rung)
        {
            RotaShop shop = _shop;
            int stations = shop.Stations;
            if (rung.Uncovered.Length < shop.Groups)
            {
                rung.Uncovered = new int[shop.Groups];
            }
            Array.Clear(rung.Uncovered, 0, rung.Uncovered.Length);
            bool cleanByWorth = shop.HasCustomers && !shop.Cleaned && shop.DirtPerCustomer > 0 && shop.CleanPerHour > 0;
            short[] at = rung.Plan.Stations == stations ? rung.Plan.At : null;
            for (int cell = 0; cell < Cells; cell++)
            {
                if (!_outlook.Best[cell])
                {
                    continue;
                }
                for (int s = 0; s < stations; s++)
                {
                    int i = cell * stations + s, g = shop.Group[s];
                    if (_work.Value[i] <= 0 || shop.Taken[i] || (at != null && at[i] >= 0) || (cleanByWorth && shop.GroupKind[g] == RotaGroupKind.Cleaning))
                    {
                        continue;
                    }
                    rung.Uncovered[g]++;
                }
            }
        }

        // After the head count's groups, those with paying hours the current best week leaves uncovered, the most hours first.
        private void TryGaps(RotaRung current)
        {
            int[] gaps = current.Uncovered;
            while (_tryCount < GroupsTried)
            {
                int pick = -1;
                for (int g = 0; g < gaps.Length && g < _shop.Groups; g++)
                {
                    if (gaps[g] > 0 && (pick < 0 || gaps[g] > gaps[pick]) && !Tried(g))
                    {
                        pick = g;
                    }
                }
                if (pick < 0)
                {
                    return;
                }
                _tryGroups[_tryCount++] = pick;
            }
        }

        private bool Tried(int group)
        {
            for (int i = 0; i < _tryCount; i++)
            {
                if (_tryGroups[i] == group)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
