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
            if (place == _gapTest)
            {
                wants = null;
                return m.Keep;
            }
            StaffSurvey s = SurveyOn ? SurveyOf(place) : null;
            int hires = SurveyOn ? GapNeedRules.Hires(s, mp.Place.Roster) : GapNeedRules.Unplanned;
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
                memo.Wants = GapWants.Counted(s.HireBy);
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

        /// <summary>True if somebody may fill the place's gap by their main role.</summary>
        internal bool GapTakes(ManagedPlace mp, EmployeeInstance e)
        {
            GapState(mp, out GapWants wants, out _);
            return wants == null || wants.Allows(RotaGame.MainRole(e));
        }

        /// <summary>Somebody taken for the place's gap: one count of their role used up.</summary>
        internal void GapTook(ManagedPlace mp, EmployeeInstance e)
        {
            GapState(mp, out GapWants wants, out _);
            wants?.Took(RotaGame.MainRole(e));
        }

        /// <summary>Only those who may fill the place's gap left in a list of candidates.</summary>
        internal void GapKeep(ManagedPlace mp, List<EmployeeInstance> list)
        {
            GapState(mp, out GapWants wants, out _);
            for (int i = list.Count - 1; wants != null && i >= 0; i--)
            {
                if (!wants.Allows(RotaGame.MainRole(list[i])))
                {
                    list.RemoveAt(i);
                }
            }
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
