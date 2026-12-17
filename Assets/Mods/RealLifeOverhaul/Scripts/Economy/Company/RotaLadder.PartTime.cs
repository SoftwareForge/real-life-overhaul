namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// What somebody new asks (owner 2026-12-17): as the player hires (<see cref="RotaHireModel"/>), or part time for the hours
    /// of the gap where the gap is smaller than the least hours the player's hires ask. A full-timer taken on for four hours of
    /// weekend cleaning works their thirty, and the cleaner who was there is not needed any more: the hire was a swap.
    /// </summary>
    public sealed partial class RotaLadder
    {
        private readonly RotaDemand[][] _hiredAsk = new RotaDemand[HiresMost][];   // [hire] what each person to hire asks
        private readonly bool[] _hiredPart = new bool[HiresMost];                    // [hire] part time, for a small gap
        private RotaDemand[] _candAsk;   // what the person tried in a hire round asks; null: as the player hires
        private bool _candPart;

        // What somebody new for a group asks where the rung before leaves its gap.
        private RotaDemand[] AskFor(int group, RotaRung before, out bool part)
        {
            RotaDemand[] full = RotaHireModel.Asks(_shop, group, HireDemands);
            int least = full.Length > 0 && full[0].Kind == RotaDemandKind.Hours ? full[0].A : 0, gap = GapOf(group, before);
            part = least > 0 && gap > 0 && gap < least;
            return part ? new[] { new RotaDemand { Kind = RotaDemandKind.Hours, Priority = RotaCatalogue.PriorityHigh, A = 0, B = gap } } : full;
        }

        // A group the plan hires somebody full for.
        private bool HiresFull(int group)
        {
            for (int k = 0; k < _hires; k++)
            {
                if (_hired[k] == group && !_hiredPart[k])
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The hours a group lacks in a rung: the cleaning the dirt needs left undone, guard hours nobody mans, or paying hours uncovered.</summary>
        internal int GapOf(int group, RotaRung before)
        {
            if (group < 0 || group >= _shop.Groups)
            {
                return 0;
            }
            if (_shop.GroupKind[group] == RotaGroupKind.Cleaning)
            {
                return Undone(before, _needBest);
            }
            return _shop.GroupGuard[group] ? GuardGap(before) : group < before.Uncovered.Length ? before.Uncovered[group] : 0;
        }
    }
}
