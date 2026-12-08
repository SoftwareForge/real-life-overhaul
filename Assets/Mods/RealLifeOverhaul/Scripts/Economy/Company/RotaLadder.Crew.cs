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
        // without hours), then what the week comes to. The mode is chosen by this, on the hours kept now.
        private bool Ahead(RotaRung a, RotaRung b)
        {
            int wrongA = a.Out * 1000 + a.Left.Count, wrongB = b.Out * 1000 + b.Left.Count;
            if (wrongA != wrongB)
            {
                return wrongA < wrongB;
            }
            if (_shop.HasCustomers)
            {
                return a.Sum.Net > b.Sum.Net;
            }
            return a.Plan.CoveredValue > b.Plan.CoveredValue || (a.Plan.CoveredValue == b.Plan.CoveredValue && a.Sum.Wages + a.Sum.Demands < b.Sum.Wages + b.Sum.Demands);
        }

        // The hours nobody keeps the smallest crew for are closed, and the week is made once more without them, until none is
        // left (each round closes one hour more at least). Hours closed stay closed when the advised blocks are laid again.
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
                for (int cell = 0; cell < Cells; cell++)
                {
                    _open[cell] &= !_blocked[cell];
                }
            }
            else
            {
                _advisor.Blocks(_outlook.Net, _blocked, _shop.DayFee, _open);
            }
            _cut = KeepGaps ? CutNone : _cut;
            _phase = PhaseGrid;
        }
    }
}
