using System;
using System.Collections.Generic;
using Entities;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// A place's staff gap (GapNeedRules, docs/features/economy-hierarchy.md "Gaps"): the staff it is filled up to and the roles
    /// that may fill it, for the day's watch and every fill (the manager's own board, the holders' boards and moves, the Fill
    /// presses). Read from the staff planner's survey of the staff there now; the last one read is kept in memory while the
    /// staff change, so a fill never chases its own hires.
    /// </summary>
    public sealed partial class CompanyDirector
    {
        private sealed class GapMemo
        {
            public StaffSurvey From;    // the survey it was read from
            public int Target;
            public GapWants Wants;
        }

        private sealed class GapStations
        {
            public int Day = -1;
            public GapWants Wants;
        }

        private readonly Dictionary<string, GapMemo> _gapMemo = new Dictionary<string, GapMemo>(16);
        private readonly Dictionary<string, GapStations> _gapStations = new Dictionary<string, GapStations>(16);
        private readonly List<string> _gapRoles = new List<string>(8);
        private static readonly GapWants GapNobody = GapWants.AnyOf(null);
        private string _gapTest;   // a place the in-game gap test fills up to its keep number, by any role
        private string _lateRole;  // while a late one's replacement is looked for: their main role

        // The staff a place is filled up to and who may fill it; known false: no survey of its staff yet, no gap known.
        private int GapState(ManagedPlace mp, out GapWants wants, out bool known)
        {
            known = true;
            wants = GapNobody;
            ManagerFile m = mp != null ? mp.Own : null;
            if (m == null || m.Keep <= 0 || mp.Place == null)
            {
                return 0;
            }
            string place = mp.Place.Place;
            if (_gapTest != null && place == _gapTest)
            {
                wants = null;
                return m.Keep;
            }
            // Past the planner's places (ShopsMost) no survey is ever made: as with the planner off, the keep number stands.
            bool planned = SurveyOn && RotaPlaceAt(place) != null;
            StaffSurvey s = planned ? SurveyOf(place) : null;
            int hires = planned ? GapNeedRules.Hires(s, mp.Place.Roster) : GapNeedRules.Unplanned;
            if (hires == GapNeedRules.Unplanned)
            {
                wants = StationWants(mp);
                return m.Keep;
            }
            _gapMemo.TryGetValue(place, out GapMemo memo);
            if (hires >= 0 && (memo == null || !ReferenceEquals(memo.From, s)))
            {
                memo = memo ?? new GapMemo();
                memo.From = s;
                memo.Target = GapNeedRules.Target(m.Keep, mp.Place.Staff, hires);
                memo.Wants = GapWants.Counted(s.HireBy, StationWants(mp));   // a role no station takes would hold a gap nobody can fill
                _gapMemo[place] = memo;
            }
            if (memo == null)
            {
                known = false;
                return mp.Place.Staff;
            }
            wants = memo.Wants;
            // The staff there now and the roles still wanted: somebody gone since the survey opens no gap of their own until it is read again.
            return Math.Min(Math.Min(m.Keep, memo.Target), (int)Math.Min(int.MaxValue / 4, (long)mp.Place.Staff + wants.Left));
        }

        // Any role the place's stations take, read once a day.
        private GapWants StationWants(ManagedPlace mp)
        {
            if (!_gapStations.TryGetValue(mp.Place.Place, out GapStations at))
            {
                at = new GapStations();
                _gapStations[mp.Place.Place] = at;
            }
            if (at.Day != Save.Day || at.Wants == null)
            {
                RotaGame.StationRoles(mp.Place.Reg, _gapRoles);
                at.Wants = GapWants.AnyOf(_gapRoles);
                at.Day = Save.Day;
            }
            return at.Wants;
        }

        /// <summary>The staff a place is filled up to now: the planner's need, never past the keep number; its staff while no gap is known.</summary>
        internal int KeepNow(ManagedPlace mp)
        {
            return GapState(mp, out _, out _);
        }

        // Whether the place's gap is filled: never while no gap is known, so an escalation is not closed as settled with nobody come.
        private bool GapClosed(ManagedPlace mp)
        {
            int target = GapState(mp, out _, out bool known);
            return known && mp.Place.Staff >= target;
        }

        // Who may fill the place's gap, read once for a loop over many (null: anybody).
        private GapWants GapWantsOf(ManagedPlace mp)
        {
            GapState(mp, out GapWants wants, out _);
            return wants;
        }

        private static bool GapTakes(GapWants wants, EmployeeInstance e)
        {
            return wants == null || wants.Allows(RotaGame.MainRole(e));
        }

        // The day's watch: false where no gap is known yet (the escalation is left as it stands). With Replacing staff off the target is none.
        private bool GapWatch(ManagedPlace mp, out int target)
        {
            ManagerFile m = mp.Own;
            if (m == null || !ManagerRules.Has(m.Tasks, ManagerTask.Hiring))
            {
                target = 0;
                return true;
            }
            target = GapState(mp, out _, out bool known);
            return known;
        }

        /// <summary>Somebody taken for the place's gap: one count of their role used up.</summary>
        internal void GapTook(ManagedPlace mp, EmployeeInstance e)
        {
            GapState(mp, out GapWants wants, out _);
            wants?.Took(RotaGame.MainRole(e));
        }

        /// <summary>
        /// Only those who may fill the place's gap left in a list of candidates; while a late one's replacement is looked for
        /// (<see cref="_lateRole"/>), only those of their role.
        /// </summary>
        internal void GapKeep(ManagedPlace mp, List<EmployeeInstance> list)
        {
            GapWants wants = _lateRole == null ? GapWantsOf(mp) : null;
            for (int i = list.Count - 1; (wants != null || _lateRole != null) && i >= 0; i--)
            {
                string role = RotaGame.MainRole(list[i]);
                if (_lateRole != null ? role != _lateRole : !wants.Allows(role))
                {
                    list.RemoveAt(i);
                }
            }
        }

        // The main role of whom a manager would let go for being late (CompanyDay.LetGo's pick: the most late days, the first of
        // equals); null for none, or while the need there is not known, so nobody is let go a place could not replace.
        private string LateRole(ManagedPlace mp)
        {
            GapState(mp, out _, out bool known);
            if (!known || mp.Own == null)
            {
                return null;
            }
            StaffFile worst = null;
            List<StaffFile> staff = _state.Staff;
            for (int i = 0; i < staff.Count; i++)
            {
                StaffFile f = staff[i];
                if (f.Place == mp.Place.Place && f.Id != mp.Own.Id && f.LeaveDay == 0 && f.LateDays >= ManagerCatalogue.HireLate && (worst == null || f.LateDays > worst.LateDays))
                {
                    worst = f;
                }
            }
            List<EmployeeInstance> all = worst != null && Save != null ? Save.EmployeeInstances : null;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                if (all[i] != null && all[i].id == worst.Id)
                {
                    string role = RotaGame.MainRole(all[i]);
                    return role.Length > 0 ? role : null;
                }
            }
            return null;
        }

        // A late one let go: their role wanted once more, so the hire that follows takes their place.
        private void GapGave(ManagedPlace mp, string role)
        {
            GapWantsOf(mp)?.Gave(role);
        }

        // The memory of the places' needs, with the surveys it was read from (a save loaded, the planner stopped).
        private void GapForget()
        {
            _gapMemo.Clear();
            _gapStations.Clear();
            _lateRole = null;
        }

        /// <summary>The manager page's line where the keep number is above what the staff planner can use there; null otherwise.</summary>
        internal string KeepOverNote(string place)
        {
            ManagedPlace mp = ManagedAt(place);
            if (mp == null || mp.Own == null || mp.Place == null || !SurveyOn)
            {
                return null;
            }
            int needed = GapNeedRules.Needed(SurveyOf(place), mp.Place.Staff, mp.Place.Roster);
            return GapNeedRules.KeepOver(mp.Own.Keep, needed) ? CompanyText.T("reallife_mgr_keep_over", "count", needed.ToString()) : null;
        }
    }
}
