namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The best week made, where the week as it is stays ahead of all of them (owner 2026-12-18, Apex Electronics IC). Somebody
    /// gone leaves their shifts empty in the rota as it is; everybody else keeps theirs and their hours, so it beats every week
    /// made afresh, whose first tries leave somebody short of their least hours. Unsettled, those weeks never show that the
    /// staff there are can fill the empty hours, and a guard or a cleaner is advised for them, then the one hired makes an old
    /// one surplus. So where the week as it is leaves guard hours empty or cleaning undone, the best week made settles in its
    /// place (<see cref="RotaLadder.Settle"/>) and is kept where it is better by the usual order.
    /// </summary>
    public sealed partial class RotaLadder
    {
        private readonly RotaRung _runner = new RotaRung();   // the best of the weeks made for the best week, the week as it is aside
        private bool _runnerAny, _runnerSettling;

        /// <summary>For the checks: the ladder as it was, the week as it is never set against the best week made settled.</summary>
        internal bool NoRunner { get; set; }

        private void RunnerBegin()
        {
            _runnerAny = _runnerSettling = false;
        }

        // A week made for the best week.
        private void RunnerSee(RotaRung cand, int source)
        {
            if (_runnerSettling || (_runnerAny && !Better(cand, _runner)))
            {
                return;
            }
            CopyRung(cand, _runner);
            _runner.Source = source;
            _runnerAny = true;
        }

        // The week as it is ahead with guard hours empty or cleaning undone: the best week made takes its place to settle. Once.
        private bool RunnerTakes()
        {
            RotaRung now = _into.Rungs[0];
            if (NoRunner || _runnerSettling || !_runnerAny || _best.Source != 0 || !Advised || (GuardGap(now) <= 0 && CleanLeft(now) <= 0))
            {
                return false;
            }
            _runnerSettling = true;
            CopyRung(_runner, _best);
            return true;
        }

        // Settled: the week as it is again unless the settled week is the better.
        private void RunnerBack()
        {
            if (_runnerSettling && _best.Source != 0 && !Better(_best, _into.Rungs[0]))
            {
                CopyRung(_into.Rungs[0], _best);
                _best.Source = 0;
            }
        }
    }
}
