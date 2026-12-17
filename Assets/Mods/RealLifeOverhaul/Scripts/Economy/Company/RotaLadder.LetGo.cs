using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>Somebody the business does better without: the week is made again with nobody in their place and comes to more.</summary>
    public struct RotaLet
    {
        public int Worker;      // the person, as the problem counts them
        public int Group;       // their home group
        public long Gain;       // what the week adds without them over the week before, those named earlier gone already; hundredths a week
        public int Hours;       // what they work in that week before
    }

    public sealed partial class RotaLadderResult
    {
        public readonly RotaLet[] Lets = new RotaLet[RotaLadder.LetMost];   // in the order they would go, each counted with those before gone
        public int LetCount;
        public int LetTried;    // weeks made without somebody
        public long LetNeed;    // what each must add
    }

    /// <summary>
    /// The Let go phase, the ladder's last: the week without somebody and nobody in their place, against the week Replace is set
    /// against. One person after another, the best of a few tried each time. Told only where the week adds enough, keeps as many
    /// hours open and manned, leaves the floor no dirtier, guards as much and leaves out nobody else. It names; it never fires.
    /// Rungs and the recommendation stay as they were.
    /// </summary>
    public sealed partial class RotaLadder
    {
        public const int LetMost = 5;   // people one ladder names
        public const int LetTries = 4;  // weeks made for each of them

        private bool[] _gone = new bool[0];         // left out of the weeks of this phase: those named, and those without hours anyway
        private long[] _letGuess = new long[0];     // [worker] the week with their hours simply left empty, against the week before
        private readonly RotaRung _letBase = new RotaRung(), _letBest = new RotaRung(), _letEmpty = new RotaRung();
        private readonly RotaPlan _letPlan = new RotaPlan();
        private readonly int[] _letTry = new int[LetTries];
        private int _letTries, _letAt, _letRank, _letWho;

        /// <summary>For the checks: the ladder without its Let go phase.</summary>
        internal bool NoLetGo { get; set; }

        /// <summary>For the checks: the last week kept, with everybody named gone.</summary>
        internal RotaRung LetWeek => _letBase;

        /// <summary>What a week without somebody must add: twice the least a hire must, since nobody is told to go for small change.</summary>
        public static long LetLeast => 2 * GainLeast;

        // In a week made without them: the one a stand-in replaces, or somebody gone in this phase.
        private bool Away(int w) => w == _without || (w < _gone.Length && _gone[w]);

        private void ClearGone()
        {
            Array.Clear(_gone, 0, _gone.Length);
        }

        // After the Replace phase: the week it is set against is the first to better. Whoever has no hours in it is gone already.
        private void Letting()
        {
            RotaLadderResult r = _into;
            r.LetCount = r.LetTried = 0;
            r.LetNeed = LetLeast;
            _without = -1;
            _seq = SeqDone;
            if (NoLetGo || !Advised || r.Count < 2)
            {
                return;
            }
            RotaRung rec = r.Rungs[r.Recommended], from = rec.Kind == RotaRungKind.Hire ? rec : r.Rungs[1];
            if (from.Hires != _hires)
            {
                return;   // never so (Replacing)
            }
            if (_gone.Length < _base.Workers)
            {
                _gone = new bool[_base.Workers];
                _letGuess = new long[_base.Workers];
            }
            ClearGone();
            CopyRung(from, _letBase);
            for (int w = 0; w < _base.Workers; w++)
            {
                _gone[w] = Home(_base, w) >= 0 && _letBase.HoursOf[w] == 0 && !Holds(w);
            }
            LetRound();
        }

        // Ranks everybody once more against the week now kept.
        private void LetRound()
        {
            _letRank = 0;
            _letTries = 0;
            _letWho = -1;
            Build(_hires, -1, _mode == RotaMode.StaffFirst);
            _seq = SeqLetGo;
            _phase = PhaseRank;
        }

        // One person a step: the week with their hours left empty. Then the weeks of the most promising are made.
        private void LetRank()
        {
            for (; _letRank < _base.Workers; _letRank++)
            {
                int w = _letRank;
                _letGuess[w] = long.MinValue;
                if (!MayGo(w))
                {
                    continue;
                }
                CopyPlan(_letBase.Plan, _letPlan);
                for (int i = 0; i < Cells * _letPlan.Stations; i++)
                {
                    _letPlan.At[i] = _letPlan.At[i] == w ? (short)-1 : _letPlan.At[i];
                }
                Evaluate(_advisor, _shop, _work, _letBase.Open, _letPlan, _letEmpty, _base);
                _letGuess[w] = _letEmpty.Sum.Net - _letBase.Sum.Net;
                _letRank++;
                return;
            }
            while (_letTries < LetTries)
            {
                int pick = -1;
                for (int w = 0; w < _base.Workers; w++)
                {
                    if (_letGuess[w] != long.MinValue && (pick < 0 || _letGuess[w] > _letGuess[pick]))
                    {
                        pick = w;
                    }
                }
                if (pick < 0)
                {
                    break;
                }
                _letGuess[pick] = long.MinValue;
                _letTry[_letTries++] = pick;
            }
            _phase = PhaseIdle;
            if (_letTries == 0)
            {
                LetDone();
                return;
            }
            _letAt = 0;
            LetMake();
        }

        // Somebody whose hours cost at least what must be gained; never somebody the planner leaves alone, nor one of a group the plan hires
        // somebody full for (that would be a swap; a part-time hire fills a gap and leaves the others to be judged as they are).
        private bool MayGo(int w)
        {
            int home = Home(_base, w);
            return home >= 0 && !_gone[w] && !_base.Worker[w].Fresh && _letBase.HoursOf[w] > 0 && !Holds(w) && !HiresFull(home)
                   && (long)_letBase.HoursOf[w] * _base.Worker[w].Wage + _letBase.DemandCost[w] >= LetLeast;
        }

        // Keeps hours at a station the plan does not fill: their work there is not the planner's to judge.
        private bool Holds(int w)
        {
            for (int d = 0; d < Days && w * Days + d < _base.Held.Length; d++)
            {
                if (_base.Held[w * Days + d] != 0)
                {
                    return true;
                }
            }
            return false;
        }

        // The hours are chosen as those of the week to better were: the advised ones anew, or the ones it kept.
        private void LetMake()
        {
            _without = _letTry[_letAt];
            _into.LetTried++;
            bool advised = _letBase.Hires > 0 || _letBase.Source == 3;
            Run(advised ? _outlook.Best : _letBase.Open, advised ? CutBlocks : KeepGaps ? CutNone : CutPlain, _mode);
        }

        private void LetMade()
        {
            RotaLadderResult r = _into;
            Short(_cand);
            if (_cand.Sum.Net - _letBase.Sum.Net >= LetLeast && Unharmed(_cand, _letBase) && (_letWho < 0 || _cand.Sum.Net > _letBest.Sum.Net))
            {
                CopyRung(_cand, _letBest);
                _letWho = _without;
            }
            if (++_letAt < _letTries)
            {
                LetMake();
                return;
            }
            _without = -1;
            if (_letWho < 0)
            {
                LetDone();
                return;
            }
            r.Lets[r.LetCount++] = new RotaLet
            {
                Worker = _letWho, Group = Home(_base, _letWho), Gain = _letBest.Sum.Net - _letBase.Sum.Net, Hours = _letBase.HoursOf[_letWho]
            };
            _gone[_letWho] = true;
            _letBest.Source = _letBase.Source;
            _letBest.Hires = _letBase.Hires;
            CopyRung(_letBest, _letBase);
            if (r.LetCount >= LetMost)
            {
                LetDone();
                return;
            }
            LetRound();
        }

        private void LetDone()
        {
            ClearGone();
            _without = -1;
            _seq = SeqDone;
        }

        // Nothing but the money changes hands: as many hours manned, the floor no dirtier, the guards' hours kept, nobody else left out.
        // The floor by the cleaning hire's own measure as well (CleanLeft: what the open hours lack in all), so a cleaner advised for
        // the dirt is never let go again for the same hours.
        private bool Unharmed(RotaRung without, RotaRung before)
        {
            int others = 0;
            for (int i = 0; i < before.Left.Count; i++)
            {
                others += Away(before.Left[i].Worker) ? 0 : 1;
            }
            return (Gapless(without) || !Gapless(before)) && without.Out <= before.Out && without.Left.Count <= others && without.Sum.Manned >= before.Sum.Manned
                   && without.CleanShort <= before.CleanShort && without.CleanLow >= Math.Min(RotaDirt.Least, before.CleanLow) && GuardGap(without) <= GuardGap(before)
                   && (!KnowsDirt(_shop) || CleanLeft(without) <= CleanLeft(before));
        }
    }
}
