using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The hire rungs: the groups one more person is tried for, the pick among them, and the paying hours a rung leaves with
    /// nobody (<see cref="RotaRung.Uncovered"/>). The advisor's head count (<see cref="RotaRole.Hire"/>) takes everybody at their
    /// most hours and misses the days and times they will not work, so groups with paying hours uncovered are tried as well.
    /// </summary>
    public sealed partial class RotaLadder
    {
        private readonly RotaRung _hirePass = new RotaRung();   // the best candidate of a round that adds enough
        private readonly RotaRung _hireGuard = new RotaRung();  // the candidate that leaves the fewest guard hours empty, paying or not
        private int _tryHead, _passGroup, _guardGroup, _guardHours;   // groups from the head count; the group of _hirePass, of _hireGuard, its empty guard hours
        private bool _passAny, _guardAny;

        /// <summary>For the checks: hires tried only for the groups the head count names, as the ladder was before the gap groups.</summary>
        internal bool HeadCountOnly { get; set; }

        private void NextHire()
        {
            RotaLadderResult r = _into;
            if (_hires >= HiresMost || _base.Workers + _hires + 1 > RotaCatalogue.WorkersMost)
            {
                r.Stop = RotaEnd.Most;
                Replacing();
                return;
            }
            // Who the hours worth opening still lack (Valued): the head count first, then the paying hours left uncovered.
            // A guard's group with hours nobody mans goes first: security is wanted every open hour.
            _advisor.Roles(_shop, _work, _roles);
            _tryCount = 0;
            int[] gaps = r.Rungs[r.Count - 1].Uncovered;
            for (int g = 0; g < _shop.Groups && g < gaps.Length && _tryCount < GroupsTried; g++)
            {
                if (_shop.GroupGuard[g] && gaps[g] > 0)
                {
                    _tryGroups[_tryCount++] = g;
                }
            }
            CleanFirst(r.Rungs[r.Count - 1]);   // then a cleaner's group where the dirt needs more cleaning than the week does
            for (int i = 0; i < _roles.Count && _tryCount < GroupsTried; i++)
            {
                if (_roles[i].Hire > 0 && Array.IndexOf(_tryGroups, _roles[i].Group, 0, _tryCount) < 0)
                {
                    _tryGroups[_tryCount++] = _roles[i].Group;
                }
            }
            _tryHead = _tryCount;
            _tryCount = HeadCountOnly ? _tryCount : AddGaps(r.Rungs[r.Count - 1].Uncovered, _shop.Groups, _tryGroups, _tryCount);
            if (_tryCount == 0)
            {
                r.Stop = RotaEnd.Covered;
                Replacing();
                return;
            }
            _tryAt = 0;
            _hireAny = _passAny = _guardAny = _cleanAny = false;
            _seq = SeqHire;
            Hire();
        }

        private void Hire()
        {
            int g = _tryGroups[_tryAt];
            _candAsk = AskFor(g, _into.Rungs[_into.Count - 1], out _candPart);
            Run(_outlook.Best, CutBlocks, _mode, g);
        }

        // Every group has been tried for the next person: the best of them is a rung if it adds enough.
        private void Hired()
        {
            RotaLadderResult r = _into;
            RotaRung before = r.Rungs[r.Count - 1];
            long gain = _hireBest.Sum.Net - before.Sum.Net, full = Need(before), need = _hires < _shop.HireHold ? full / 2 : full;   // advised lately: half (RotaHold)
            RotaRung chosen = _hireBest;
            int group = _hireGroup;
            bool guard = false;
            if (gain < need && _passAny)
            {
                chosen = _hirePass;
                group = _passGroup;
                gain = chosen.Sum.Net - before.Sum.Net;
            }
            if (gain < need && _guardAny)
            {
                // Security is hired for even where it adds too little: a guard every open hour (owner 2026-12-12).
                chosen = _hireGuard;
                group = _guardGroup;
                gain = chosen.Sum.Net - before.Sum.Net;
                guard = true;
            }
            bool clean = false;
            if (gain < need && !guard && _cleanAny)
            {
                // A cleaner too, where the cleaning the dirt needs is left undone (owner 2026-12-12).
                chosen = _hireClean;
                group = _cleanGroup;
                gain = chosen.Sum.Net - before.Sum.Net;
                clean = true;
            }
            if (gain < need && !guard && !clean)
            {
                // Where the goods ran out more with that person than without, the stock holds the plans back.
                r.Stop = _hireBest.Sum.StockShort > 0 && _hireBest.Sum.StockLost > before.Sum.StockLost ? RotaEnd.Stock : RotaEnd.TooLittle;
                r.StopGroup = _hireGroup;
                r.StopGain = gain;
                r.StopNeed = need;
                Replacing();
                return;
            }
            RotaRung rung = r.Rungs[r.Count];
            CopyRung(chosen, rung);
            _hiredAsk[_hires] = AskFor(group, before, out bool part);
            _hiredPart[_hires] = part;
            _hired[_hires++] = group;
            rung.Kind = RotaRungKind.Hire;
            rung.ForGuard = guard;
            rung.ForClean = clean;
            rung.Held = gain < full && !guard && !clean;
            rung.Source = 3;
            rung.Hires = _hires;
            rung.Staff = _base.Workers;
            Array.Copy(_hired, rung.Hire, HiresMost);
            for (int k = 0; k < HiresMost; k++)
            {
                rung.HirePart[k] = k < _hires && _hiredPart[k] ? _hiredAsk[k][0].B : 0;
            }
            rung.Gain = gain;
            // Paid once for everybody the plan takes on, against what they add together over the best week without them.
            long together = rung.Sum.Net - r.Rungs[1].Sum.Net;
            rung.OneOff = (long)_shop.HireCost * _hires;
            rung.WeeksBack = rung.OneOff <= 0 ? 0 : together <= 0 ? 999 : (int)Math.Min(999, (rung.OneOff + together - 1) / together);
            Changes(rung);
            r.Count++;
            r.Recommended = r.Count - 1;
            Valued();
            Uncover(rung);
            Short(rung);
            NextHire();
        }


        public const string LosesKey = "reallife_rota_stop_loses";

        /// <summary>True where the ladder ends at a hire that would not even pay for itself: its stop line says it costs more than it brings.</summary>
        public static bool Loses(RotaLadderResult l)
        {
            return l != null && (l.Stop == RotaEnd.TooLittle || l.Stop == RotaEnd.Stock) && l.StopGain <= 0;
        }

        // A candidate for a guard's group with hours nobody mans is kept aside where the person to hire works and the guard
        // hours left empty are fewer than in the rung before, both counted in the advised hours: the fewest, then the better week.
        private void Guarding()
        {
            int g = _tryGroups[_tryAt];
            RotaRung before = _into.Rungs[_into.Count - 1];
            if (!_shop.GroupGuard[g] || g >= before.Uncovered.Length || before.Uncovered[g] <= 0 || _cand.HoursOf[_base.Workers + _hires] <= 0)
            {
                return;
            }
            int empty = GuardGap(_cand);
            if (empty < GuardGap(before) && (!_guardAny || empty < _guardHours || (empty == _guardHours && Better(_cand, _hireGuard))))
            {
                CopyRung(_cand, _hireGuard);
                _guardGroup = g;
                _guardHours = empty;
                _guardAny = true;
            }
        }

        /// <summary>The station hours at guards' stations nobody stands at in the advised hours (<see cref="RotaOutlook.Best"/>), whatever a rung keeps open.</summary>
        internal int GuardGap(RotaRung rung)
        {
            RotaShop shop = _shop;
            int stations = shop.Stations, n = 0;
            short[] at = rung.Plan.Stations == stations ? rung.Plan.At : null;
            for (int cell = 0; cell < Cells; cell++)
            {
                for (int s = 0; _outlook.Best[cell] && s < stations; s++)
                {
                    int i = cell * stations + s;
                    n += shop.GroupGuard[shop.Group[s]] && !shop.Taken[i] && (at == null || at[i] < 0) ? 1 : 0;
                }
            }
            return n;
        }

        private static long Need(RotaRung before) => Math.Max(GainLeast, before.Sum.Net > 0 ? before.Sum.Net * ShareLeast / 100 : 0);

        // A candidate that adds enough is kept aside while gap groups are tried: where the round's best on people kept adds too
        // little, it is the hire, so no group's paying hire is lost to another's that does not pay. Rounds of head count groups
        // alone are as they were.
        private void Passing()
        {
            if (_tryCount <= _tryHead)
            {
                return;
            }
            RotaRung before = _into.Rungs[_into.Count - 1];
            if (_cand.Sum.Net - before.Sum.Net >= Need(before) && (!_passAny || Better(_cand, _hirePass)))
            {
                CopyRung(_cand, _hirePass);
                _passGroup = _tryGroups[_tryAt];
                _passAny = true;
            }
        }

        /// <summary>
        /// Adds to <paramref name="tried"/> (holding <paramref name="count"/>) the groups with uncovered hours, the most first, a
        /// tie to the lower group, none twice, up to <see cref="GroupsTried"/>. Returns the new count.
        /// </summary>
        internal static int AddGaps(int[] gaps, int groups, int[] tried, int count)
        {
            int most = Math.Min(GroupsTried, tried.Length);
            while (count < most)
            {
                int pick = -1;
                for (int g = 0; g < gaps.Length && g < groups; g++)
                {
                    if (gaps[g] > 0 && (pick < 0 || gaps[g] > gaps[pick]) && Array.IndexOf(tried, g, 0, count) < 0)
                    {
                        pick = g;
                    }
                }
                if (pick < 0)
                {
                    break;
                }
                tried[count++] = pick;
            }
            return count;
        }

        // The worth of every station hour in the advised hours, for everybody there is and everybody advised so far, nobody left
        // out as the last candidate week left them: what the head count and the uncovered hours are read from.
        private void Valued()
        {
            Array.Clear(_benched, 0, _benched.Length);
            Build(_hires, -1, false);
            _advisor.Grid(_shop, _outlook.Best, _work);
        }

        // Station hours worth having in the advised hours that nobody stands at in a rung, by group. Where the ladder picks the
        // cleaning hours by what they bring, cleaning is left as CleanGaps counted it for the week itself.
        private void Uncover(RotaRung rung)
        {
            RotaShop shop = _shop;
            int stations = shop.Stations;
            bool byWorth = CleanByWorth(shop);
            Grow(rung, shop.Groups);
            for (int g = 0; g < rung.Uncovered.Length; g++)
            {
                rung.Uncovered[g] = byWorth && g < shop.Groups && shop.GroupKind[g] == RotaGroupKind.Cleaning ? rung.Uncovered[g] : 0;
            }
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
                    if (_work.Value[i] <= 0 || shop.Taken[i] || (at != null && at[i] >= 0) || (byWorth && shop.GroupKind[g] == RotaGroupKind.Cleaning))
                    {
                        continue;
                    }
                    rung.Uncovered[g]++;
                }
            }
        }

        // The cleaning hours a candidate week picked for what they bring that nobody stands at in a rota of it, day by day: those
        // the day was given only for the cleaners' least hours are not counted, nor where a block moved them.
        private void CleanGaps(RotaRung rung, short[] at)
        {
            RotaShop shop = _shop;
            int stations = shop.Stations, group = -1;
            Grow(rung, shop.Groups);
            for (int g = 0; g < shop.Groups; g++)
            {
                rung.Uncovered[g] = shop.GroupKind[g] == RotaGroupKind.Cleaning ? 0 : rung.Uncovered[g];
            }
            for (int s = 0; s < stations && group < 0; s++)
            {
                group = shop.GroupKind[shop.Group[s]] == RotaGroupKind.Cleaning && !Kept(s) ? shop.Group[s] : -1;
            }
            if (!_cleanOn || !CleanByWorth(shop) || group < 0 || at == null || at.Length < Cells * stations || _work.Stations != stations)
            {
                return;
            }
            for (int d = 0; d < Days; d++)
            {
                int staffed = 0;
                for (int i = d * Hours * stations; _dayPaid[d] > 0 && i < (d + 1) * Hours * stations; i++)
                {
                    staffed += shop.GroupKind[shop.Group[i % stations]] == RotaGroupKind.Cleaning && _work.Value[i] > 0 && !shop.Taken[i] && at[i] >= 0 ? 1 : 0;
                }
                rung.Uncovered[group] += Math.Max(0, _dayPaid[d] - staffed);
            }
        }

        // The ladder picks cleaning hours by what they bring (Grid in RotaLadder.Week): the advisor's own are not the ones it keeps.
        private static bool CleanByWorth(RotaShop shop) => shop.HasCustomers && !shop.Cleaned && shop.DirtPerCustomer > 0 && shop.CleanPerHour > 0;

        private static void Grow(RotaRung rung, int groups)
        {
            if (rung.Uncovered.Length < groups)
            {
                var grown = new int[groups];
                Array.Copy(rung.Uncovered, grown, rung.Uncovered.Length);
                rung.Uncovered = grown;
            }
        }
    }
}
