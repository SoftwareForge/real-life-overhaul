using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>Somebody worth replacing: the week without them, with a wish-free stand-in of their group, comes to more.</summary>
    public struct RotaSwap
    {
        public int Worker;      // the person, as the problem counts them
        public int Group;       // the group the stand-in is for: the person's home group
        public long Gain;       // the stand-in week's net less the baseline's, hundredths a week
        public long Need;       // what it must add, as a hire must (RotaLadder.Need)
        public long BaseNet;    // the baseline week's net: the recommended hire rung, else the best week
        public int StandInHours;    // what the stand-in works in that week; 0: the person's hours are not needed at all
        public int BaseHours;       // what the person works in the baseline week
    }

    public sealed partial class RotaLadderResult
    {
        public readonly RotaSwap[] Swaps = new RotaSwap[RotaLadder.ReplaceMost];   // the best gain first, each at least its Need
        public int SwapCount;
        public int SwapTried;   // stand-in weeks made
    }

    /// <summary>
    /// The Replace phase, after the last rung: for a few people whose own wishes cost the business, the week without them and
    /// with one wish-free person of their group, made as a hire is (the advised hours, cut by blocks, 40 hours at the going
    /// wage), against the recommended hire rung or else the best week. No hiring cost, no learning time, no check that the
    /// job market has such a person. Rungs and the recommendation stay as they were.
    /// </summary>
    public sealed partial class RotaLadder
    {
        public const int ReplaceMost = 3;   // stand-in weeks one ladder makes

        private readonly int[] _swapTry = new int[ReplaceMost];
        private readonly long[] _swapGain = new long[ReplaceMost];   // each stand-in week's gain, told or not
        private int _swapTries, _swapAt;
        private int _without = -1;          // the person a stand-in week is made without; -1 none
        private RotaRung _swapBase;

        /// <summary>For the checks: the ladder without its Replace phase.</summary>
        internal bool NoReplace { get; set; }

        /// <summary>For the checks: the least a swap must add, over the hire threshold.</summary>
        internal long ReplaceNeedLeast { get; set; }

        /// <summary>For the checks: the person of the i-th stand-in week.</summary>
        internal int ReplaceTried(int i) => i < _swapTries ? _swapTry[i] : -1;

        /// <summary>For the checks: the gain of the i-th stand-in week, whether told or not.</summary>
        internal long ReplaceGain(int i) => i < _swapTries ? _swapGain[i] : 0;

        /// <summary>For the checks: the week the stand-in weeks were set against.</summary>
        internal RotaRung ReplaceBase => _swapTries > 0 ? _swapBase : null;

        // The rungs' end: picks whom to try a stand-in for and begins the first stand-in week, or goes on to the Let go phase.
        private void Replacing()
        {
            _candAsk = null;   // somebody in place of somebody asks as the player hires
            RotaLadderResult r = _into;
            r.SwapCount = r.SwapTried = 0;
            _without = -1;
            _swapTries = 0;
            _seq = SeqDone;
            if (NoReplace || !Advised || r.Count < 2 || _base.Workers + _hires + 1 > RotaCatalogue.WorkersMost)
            {
                Letting();
                return;
            }
            RotaRung rec = r.Rungs[r.Recommended];
            _swapBase = rec.Kind == RotaRungKind.Hire ? rec : r.Rungs[1];
            if (_swapBase.Hires != _hires)
            {
                Letting();
                return;   // never so: hires are only ever rungs, and the recommended is the last
            }
            Pick(_swapBase);
            if (_swapTries == 0)
            {
                Letting();
                return;
            }
            _swapAt = 0;
            _seq = SeqReplace;
            Stand();
        }

        // Up to ReplaceMost people with restricting wishes whose wishes cost: unmet ones where hours stay open, or too little work.
        // The costliest unmet wishes first, then fewer hours, then the lower index. Never somebody the planner leaves alone.
        private void Pick(RotaRung b)
        {
            bool open = b.Sum.Hours > b.Sum.Manned;
            for (int g = 0; g < b.Uncovered.Length && !open; g++)
            {
                open = b.Uncovered[g] > 0;
            }
            int workers = Math.Min(_base.Workers, b.Workers);
            while (_swapTries < ReplaceMost)
            {
                int pick = -1;
                for (int w = 0; w < workers; w++)
                {
                    RotaWorker worker = _base.Worker[w];
                    // Too little work: left out of the week (RotaClash.Hours and the like) or below their least.
                    bool little = b.HoursOf[w] < Least(worker);
                    if (Array.IndexOf(_swapTry, w, 0, _swapTries) >= 0 || Home(_base, w) < 0 || worker.Fresh || !Restricts(worker)
                        || !(little || (open && b.DemandCost[w] > 0)))
                    {
                        continue;
                    }
                    if (pick < 0 || b.DemandCost[w] > b.DemandCost[pick] || (b.DemandCost[w] == b.DemandCost[pick] && b.HoursOf[w] < b.HoursOf[pick]))
                    {
                        pick = w;
                    }
                }
                if (pick < 0)
                {
                    break;
                }
                _swapTry[_swapTries++] = pick;
            }
        }

        // A wish that narrows where or when somebody works: a least or a most of hours, days, free days, hours, a kind, a station.
        private static bool Restricts(RotaWorker worker)
        {
            for (int k = 0; k < worker.Demands.Length; k++)
            {
                RotaDemand d = worker.Demands[k];
                if (d.Kind != RotaDemandKind.Hours || d.A > 0 || d.B > 0)
                {
                    return true;
                }
            }
            return false;
        }

        private void Stand()
        {
            _without = _swapTry[_swapAt];
            _into.SwapTried++;
            Run(_outlook.Best, CutBlocks, _mode, Home(_base, _without));
        }

        // A stand-in week is made: a swap if it adds what a hire must and is no worse by the ladder's own rule.
        private void Replaced()
        {
            RotaLadderResult r = _into;
            RotaRung b = _swapBase;
            long gain = _cand.Sum.Net - b.Sum.Net, need = Math.Max(Need(b), ReplaceNeedLeast);
            _swapGain[_swapAt] = gain;
            if (gain >= need && NoWorse(b, _without))
            {
                int at = r.SwapCount++;
                for (; at > 0 && r.Swaps[at - 1].Gain < gain; at--)
                {
                    r.Swaps[at] = r.Swaps[at - 1];
                }
                r.Swaps[at] = new RotaSwap
                {
                    Worker = _without, Group = Home(_base, _without), Gain = gain, Need = need, BaseNet = b.Sum.Net,
                    StandInHours = _cand.HoursOf[_base.Workers + _hires], BaseHours = b.HoursOf[_without]
                };
            }
            if (++_swapAt < _swapTries)
            {
                Stand();
                return;
            }
            Letting();
        }

        // The stand-in week keeps the no-gap rule if the baseline does and leaves out nobody the baseline gives hours, so its
        // net is not bought by leaving somebody else without work.
        private bool NoWorse(RotaRung b, int without)
        {
            int others = b.Left.Count;
            for (int i = 0; i < b.Left.Count; i++)
            {
                others -= b.Left[i].Worker == without ? 1 : 0;
            }
            return (Gapless(_cand) || !Gapless(b)) && _cand.Out <= b.Out && _cand.Left.Count <= others;
        }

        // In a stand-in week, and in one of the Let go phase, whoever is away stands nowhere and asks for nothing: they are gone.
        private void Without(RotaProblem to, int stations)
        {
            for (int w = 0; w < _base.Workers; w++)
            {
                if (Away(w))
                {
                    to.Worker[w].Wage = 0;
                    to.Worker[w].Demands = RotaWorker.Empty;
                    Array.Clear(to.Can, w * stations, stations);
                }
            }
        }
    }
}
