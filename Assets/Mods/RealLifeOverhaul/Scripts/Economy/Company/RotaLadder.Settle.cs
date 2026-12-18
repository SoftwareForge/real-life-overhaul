using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The best week settled before it becomes a rung, so that writing it and working the business out again finds nothing
    /// better. With the mode on Auto the advised hours are also tried in the other mode (the mode is otherwise chosen on the
    /// hours kept now, which the best week changes). Then the best week's own hours go once more through what the next reading
    /// after it is written would try: a new rota in each mode, its unmanned hours cut, its hours lengthened for somebody's least
    /// hours. A round that finds a better week is followed by another, at most <see cref="SettleRounds"/>. The plans after it
    /// are made in the mode it was made in.
    /// </summary>
    public sealed partial class RotaLadder
    {
        public const int SettleRounds = 3;
        private const int SeqAdvisedOther = 10, SeqSettle = 11;
        private const int SettleFresh = 0, SettleOther = 1, SettleCut = 2, SettleCutOther = 3, SettleExtend = 4, SettleExtendOther = 5, SettleSteps = 6;

        private int _settleRound, _settleStep;
        private bool _settleBetter, _settleUnmanned;   // a fresh rota of the round left open hours without the smallest crew
        private readonly bool[] _settleOpen = new bool[Cells];

        // Auto and the two modes differ: both are tried for the best week.
        private bool BothModes => _into.ModeAuto && _into.ModeMatters;

        private static int OtherMode(int mode)
        {
            return mode == RotaMode.StaffFirst ? RotaMode.Lean : RotaMode.StaffFirst;
        }

        private void SettleBegin()
        {
            _settleRound = 0;
            _settleStep = -1;
        }

        // After the advised hours in the mode chosen: the same in the other one. False when there is nothing more to try.
        private bool AdvisedOther()
        {
            if (!BothModes)
            {
                return false;
            }
            _seq = SeqAdvisedOther;
            Run(_outlook.Best, CutBlocks, OtherMode(_mode));
            return true;
        }

        // A candidate is kept if better, under the best week's source; one made in the other mode takes the mode with it.
        private void Keep(int source, bool other)
        {
            RunnerSee(_cand, source);
            if (!Better(_cand, _best))
            {
                return;
            }
            CopyRung(_cand, _best);
            _best.Source = source;
            _settleBetter = true;
            if (other)
            {
                _mode = _into.Mode = OtherMode(_mode);
            }
        }

        // Before the best week becomes a rung: the next try of the round started. False when it is settled.
        private bool Settle()
        {
            if ((_best.Source == 0 && !RunnerTakes()) || _settleRound >= SettleRounds)
            {
                return false;
            }
            if (_settleStep < 0)
            {
                Array.Copy(_best.Open, _settleOpen, Cells);
                _settleBetter = _settleUnmanned = false;
            }
            while (++_settleStep < SettleSteps)
            {
                if (SettleRun(_settleStep))
                {
                    _seq = SeqSettle;
                    return true;
                }
            }
            _settleRound++;
            _settleStep = -1;
            return _settleBetter && Settle();
        }

        // Starts one try on the best week's hours; false when it does not apply.
        private bool SettleRun(int step)
        {
            switch (step)
            {
                case SettleFresh:
                    Run(_settleOpen, CutNone, _mode);
                    return true;
                case SettleOther:
                    if (!BothModes)
                    {
                        return false;
                    }
                    Run(_settleOpen, CutNone, OtherMode(_mode));
                    return true;
                case SettleCut:
                case SettleCutOther:
                    if (!Advised || KeepGaps || !_settleUnmanned || (step == SettleCutOther && !BothModes))
                    {
                        return false;
                    }
                    Run(_settleOpen, CutPlain, step == SettleCut ? _mode : OtherMode(_mode));
                    return true;
                default:
                    if (!Advised || _best.Left.Count == 0 || _best.Left[0].Why == RotaClash.Service || (step == SettleExtendOther && !BothModes)
                        || !Extend(_best, _settleOpen))
                    {
                        return false;
                    }
                    Run(_ext, KeepGaps ? CutNone : CutPlain, step == SettleExtend ? _mode : OtherMode(_mode));
                    return true;
            }
        }

        // A try of the round has arrived: kept if better, then the next one, or the rung.
        private void Settled()
        {
            if (_settleStep >= SettleExtend)
            {
                _cand.FitsFor = _extFor;
            }
            if (_settleStep == SettleFresh || _settleStep == SettleOther)
            {
                _settleUnmanned |= _cand.Sum.Hours > _cand.Sum.Manned;
            }
            Keep(_best.Source, _settleStep == SettleOther || _settleStep == SettleCutOther || _settleStep == SettleExtendOther);
            BestDone();
        }
    }
}
