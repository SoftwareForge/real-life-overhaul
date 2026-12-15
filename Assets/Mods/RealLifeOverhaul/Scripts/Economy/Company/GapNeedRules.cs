using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// What a staff gap is (docs/features/economy-hierarchy.md, "Gaps"): the staff a place can use by the staff planner's
    /// survey, capped by the number its manager keeps. Without the planner, or where it cannot plan the place, the keep number
    /// as before. Game-free.
    /// </summary>
    public static class GapNeedRules
    {
        public const int Unknown = -1;      // no survey of the staff there now: no gap is known
        public const int Unplanned = -2;    // the planner is off or cannot plan the place: the keep number stands

        /// <summary>The hires the survey recommends; Unknown without one of today's staff, Unplanned where the planner cannot plan the place.</summary>
        public static int Hires(StaffSurvey s, int roster)
        {
            if (s == null || s.Retry || s.Roster != roster)
            {
                return Unknown;
            }
            return s.Ready ? Math.Max(0, s.HireCount) : Unplanned;
        }

        /// <summary>The staff a place is filled up to: none without a keep number, the keep number unplanned, the staff there with no gap known.</summary>
        public static int Target(int keep, int staff, int hires)
        {
            if (keep <= 0)
            {
                return 0;
            }
            if (hires == Unplanned)
            {
                return keep;
            }
            return hires < 0 ? Math.Max(0, staff) : Math.Min(keep, Math.Max(0, staff) + hires);
        }

        /// <summary>The staff the planner can use now: those the best week gives hours and the hires it recommends; Unknown without a planned survey of today's staff.</summary>
        public static int Needed(StaffSurvey s, int staff, int roster)
        {
            int hires = Hires(s, roster);
            return hires < 0 ? Unknown : Math.Max(0, staff - s.Surplus.Length) + hires;
        }

        /// <summary>True where the keep number is above what the planner can use: more than that is never hired or moved in.</summary>
        public static bool KeepOver(int keep, int needed) => needed >= 0 && keep > needed;
    }

    /// <summary>
    /// The roles a gap may be filled with, by a person's main role: counted per role where the survey names its hires, any
    /// role a station takes otherwise. Each person taken uses up one count of their role.
    /// </summary>
    public sealed class GapWants
    {
        private readonly List<string> _role = new List<string>(4);
        private readonly List<int> _left = new List<int>(4);
        private bool _counted;

        /// <summary>The survey's hires by role, each with its count; only roles <paramref name="within"/> allows where given (one nobody can be is left out).</summary>
        public static GapWants Counted((string role, int count)[] by, GapWants within = null)
        {
            var w = new GapWants { _counted = true };
            for (int i = 0; by != null && i < by.Length; i++)
            {
                if (!string.IsNullOrEmpty(by[i].role) && by[i].count > 0 && (within == null || within.Allows(by[i].role)))
                {
                    int at = w._role.IndexOf(by[i].role);
                    if (at >= 0)
                    {
                        w._left[at] += by[i].count;
                    }
                    else
                    {
                        w._role.Add(by[i].role);
                        w._left.Add(by[i].count);
                    }
                }
            }
            return w;
        }

        /// <summary>Any of these roles, as often as the gap lasts.</summary>
        public static GapWants AnyOf(IList<string> roles)
        {
            var w = new GapWants();
            for (int i = 0; roles != null && i < roles.Count; i++)
            {
                if (!string.IsNullOrEmpty(roles[i]) && w._role.IndexOf(roles[i]) < 0)
                {
                    w._role.Add(roles[i]);
                    w._left.Add(0);
                }
            }
            return w;
        }

        /// <summary>The roles named, each once.</summary>
        public int Count => _role.Count;

        /// <summary>How many more may come: the counts left, summed; without counts as many as the gap lasts.</summary>
        public int Left
        {
            get
            {
                if (!_counted)
                {
                    return int.MaxValue / 4;
                }
                int sum = 0;
                for (int i = 0; i < _left.Count; i++)
                {
                    sum += _left[i];
                }
                return sum;
            }
        }

        /// <summary>True if somebody of this main role may fill the gap.</summary>
        public bool Allows(string role)
        {
            int at = string.IsNullOrEmpty(role) ? -1 : _role.IndexOf(role);
            return at >= 0 && (!_counted || _left[at] > 0);
        }

        /// <summary>Somebody of this role left to be replaced: one count of it wanted again.</summary>
        public void Gave(string role)
        {
            if (!_counted || string.IsNullOrEmpty(role))
            {
                return;
            }
            int at = _role.IndexOf(role);
            if (at >= 0)
            {
                _left[at]++;
            }
            else
            {
                _role.Add(role);
                _left.Add(1);
            }
        }

        /// <summary>Somebody of this role was taken: one count of it used up.</summary>
        public void Took(string role)
        {
            int at = string.IsNullOrEmpty(role) ? -1 : _role.IndexOf(role);
            if (_counted && at >= 0 && _left[at] > 0)
            {
                _left[at]--;
            }
        }
    }
}
