using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The no-gap rule: where the ladder advises hours, every rung above the week as it is opens only hours in which the
    /// smallest selling crew is there (<see cref="RotaAdvisor.Crewed"/>, <c>Sum.Hours == Sum.Manned</c>). A week that keeps
    /// such an hour open always loses to one that does not, and a cut week is cut again until none is left; whoever that
    /// takes below their least hours is left out (<see cref="RotaRung.Left"/>).
    /// </summary>
    public sealed partial class RotaLadder
    {
        /// <summary>For the checks: the ladder as it was before the rule, keeping hours nobody crews where that keeps people's hours.</summary>
        internal bool KeepGaps { get; set; }

        // Rounds that lay the advised blocks again; after these a run only closes the hours still without a crew.
        private const int CutBlockRounds = 3;

        private int _cutRounds;

        private void ClearCut()
        {
            Array.Clear(_blocked, 0, Cells);
            _cutRounds = 0;
        }

        /// <summary>
        /// True where a plan worth less than the week as it is is so because it closes hours nobody can sell in (and the work
        /// done in them), not because more people get the hours they ask for: the week as it is keeps such hours, the plan
        /// opens fewer hours, and it gives no more people a week inside their range than it does.
        /// </summary>
        public static bool ClosesWork(RotaProblem problem, RotaLadderResult ladder, RotaRung rung)
        {
            if (problem == null || ladder == null || rung == null || ladder.Count < 1)
            {
                return false;
            }
            RotaRung now = ladder.Rungs[0];
            return rung.Sum.Net < now.Sum.Net && now.Sum.Hours > now.Sum.Manned && rung.Sum.Hours < now.Sum.Hours && InRange(problem, rung) <= InRange(problem, now);
        }

        // Those who ask for hours a week (a least, a most or both) and work a week inside that range.
        private static int InRange(RotaProblem problem, RotaRung rung)
        {
            int n = 0, workers = Math.Min(Math.Min(rung.Staff, problem.Workers), rung.HoursOf.Length);
            for (int w = 0; w < workers; w++)
            {
                RotaFit.Range(problem.Worker[w], out int least, out int most);
                n += (least > 0 || most < int.MaxValue) && rung.HoursOf[w] > 0 && RotaFit.Inside(problem.Worker[w], rung.HoursOf[w]) ? 1 : 0;
            }
            return n;
        }

        // True for a week the rule allows: nothing advised, or no open hour without the smallest crew.
        private bool Gapless(RotaRung rung)
        {
            return KeepGaps || !Advised || rung.Sum.Hours == rung.Sum.Manned;
        }

        private bool Better(RotaRung a, RotaRung b)
        {
            bool gaplessA = Gapless(a), gaplessB = Gapless(b);
            return gaplessA != gaplessB ? gaplessA : Ahead(a, b);
        }

        // Without the rule: first the one that keeps the hours rule for more people (nobody outside their range, fewer left
        // without hours), then the one leaving less of the cleaning the dirt needs undone, then what the week comes to. The mode is
        // chosen by this, on the hours kept now.
        private bool Ahead(RotaRung a, RotaRung b)
        {
            int wrongA = a.Out * 1000 + a.Left.Count, wrongB = b.Out * 1000 + b.Left.Count;
            if (wrongA != wrongB)
            {
                return wrongA < wrongB;
            }
            int leftA = CleanLeft(a), leftB = CleanLeft(b);
            if (leftA != leftB)
            {
                return leftA < leftB;   // the cleaning the dirt needs before what the week comes to (owner 2026-12-12)
            }
            if (_shop.HasCustomers)
            {
                return a.Sum.Net > b.Sum.Net;
            }
            return a.Plan.CoveredValue > b.Plan.CoveredValue || (a.Plan.CoveredValue == b.Plan.CoveredValue && a.Sum.Wages + a.Sum.Demands < b.Sum.Wages + b.Sum.Demands);
        }

        // The hours nobody keeps the smallest crew for are closed, and the week is made once more without them, until none is
        // left (each round closes one hour more at least). Hours closed stay closed when the advised blocks are laid again, so
        // an hour one round left without a crew does not come back when a later round frees somebody for it. After
        // CutBlockRounds rounds the blocks are no longer laid again: later rounds only close the hours still without a crew,
        // and where nobody at all stands in them the week is kept as it is with them closed, without another round.
        private void Cut()
        {
            if (_cut == CutNone)
            {
                _phase = PhaseSum;
                return;
            }
            bool any = false;
            for (int cell = 0; cell < Cells; cell++)
            {
                bool unmanned = _open[cell] && !_advisor.Crewed(_shop, cell, _plan.At);
                _blocked[cell] |= unmanned || (_cut == CutBlocks && _barred != null && _barred[cell]);
                any |= unmanned;
            }
            if (!any)
            {
                _phase = PhaseSum;
                return;
            }
            if (_cut == CutPlain)
            {
                bool empty = _cutRounds >= CutBlockRounds;
                for (int cell = 0; cell < Cells; cell++)
                {
                    empty &= !_open[cell] || !_blocked[cell] || Empty(cell);
                    _open[cell] &= !_blocked[cell];
                }
                if (empty && !ShutWorked())
                {
                    // Nobody stands in the hours left without a crew, so closing them changes nobody's rota: no new round.
                    _phase = PhaseSum;
                    return;
                }
            }
            else
            {
                _advisor.Blocks(_outlook.Net, _blocked, _shop.DayFee, _open);
            }
            _cutRounds++;
            _cut = KeepGaps ? CutNone : _cut == CutBlocks && _cutRounds >= CutBlockRounds ? CutPlain : _cut;
            _phase = PhaseGrid;
        }

        // True if somebody works on a day the cut has shut: cleaning beyond its hours, which the game does not do then.
        private bool ShutWorked()
        {
            for (int d = 0; d < Days; d++)
            {
                bool on = false, worked = false;
                for (int h = 0; h < Hours; h++)
                {
                    on |= _open[d * Hours + h];
                    worked |= !Empty(d * Hours + h);
                }
                if (worked && !on)
                {
                    return true;
                }
            }
            return false;
        }

        private bool Empty(int cell)
        {
            for (int s = 0; s < _work.Stations; s++)
            {
                if (_plan.At[cell * _work.Stations + s] >= 0)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
