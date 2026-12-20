using System;
using System.Collections.Generic;
using System.Text;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What Open Roles › Team can do to every ticked professional at once (RolesApp.Marks).</summary>
    public enum TeamBulk { Rise, CourseA, CourseB, Wish, Promote, Exam, Clause, LayOff, Going }

    /// <summary>Why a ticked professional is left out of a bulk action; None: it reaches them.</summary>
    public enum TeamBulkWhy { None, Rested, Leaving, OnCourse, NoPromotion, NoExam, HasClause, AlreadyWished, Gone, Refused, Count }

    /// <summary>A bulk action over the ticked rows: whom it reaches, how many of those ticked a filter hides, who is left out and why, and what it costs.</summary>
    public sealed class TeamBulkPlan
    {
        private readonly int[] _why = new int[(int)TeamBulkWhy.Count];

        public int Reached, Hidden, Left;
        public long Cost;

        public int Reason(TeamBulkWhy why) => why > TeamBulkWhy.None && why < TeamBulkWhy.Count ? _why[(int)why] : 0;

        public void Add(bool reached, TeamBulkWhy why, long cost, bool hidden)
        {
            Hidden += hidden ? 1 : 0;
            if (reached && why == TeamBulkWhy.None)
            {
                Reached++;
                Cost += cost;
                return;
            }
            Left++;
            int at = why > TeamBulkWhy.None && why < TeamBulkWhy.Count ? (int)why : (int)TeamBulkWhy.Refused;
            _why[at]++;
        }

        public void Clear()
        {
            Reached = Hidden = Left = 0;
            Cost = 0;
            System.Array.Clear(_why, 0, _why.Length);
        }
    }

    /// <summary>The rules of the bulk actions: each leaves out whom its one-person action would refuse, said before it runs. Game-free.</summary>
    public static class TeamBulkRules
    {
        /// <summary>Why <paramref name="act"/> would not reach this professional (None if it would), as the one-person action decides.</summary>
        public static TeamBulkWhy Why(TeamBulk act, Profile p, int day, int year, int mainPoints, int cert, int seed)
        {
            if (p == null)
            {
                return TeamBulkWhy.Gone;
            }
            if (p.NoticeEnd > 0)
            {
                return TeamBulkWhy.Leaving;
            }
            switch (act)
            {
                case TeamBulk.Rise:
                    return TalentRules.CanRise(p, day) ? TeamBulkWhy.None : TeamBulkWhy.Rested;
                case TeamBulk.CourseA:
                case TeamBulk.CourseB:
                    return p.OnCourse(day) ? TeamBulkWhy.OnCourse : TeamBulkWhy.None;
                case TeamBulk.Wish:
                    return Target(p, seed) == p.Work ? TeamBulkWhy.AlreadyWished : TeamBulkWhy.None;
                case TeamBulk.Promote:
                    return !TalentRules.CanPromote(p, day, year, mainPoints) ? TeamBulkWhy.NoPromotion : !TalentRules.CanRise(p, day) ? TeamBulkWhy.Rested : TeamBulkWhy.None;
                case TeamBulk.Exam:
                    if (p.OnCourse(day))
                    {
                        return TeamBulkWhy.OnCourse;
                    }
                    return cert < 0 || cert >= TalentCatalogue.CertCount || p.Has(cert) || TalentRules.ExamChance(p, cert) <= 0 ? TeamBulkWhy.NoExam : TeamBulkWhy.None;
                case TeamBulk.Clause:
                    return p.NonCompete ? TeamBulkWhy.HasClause : TeamBulkWhy.None;
                default:
                    return TeamBulkWhy.None;   // a lay-off: only one already leaving is left out
            }
        }

        /// <summary>The arrangement their wish comes to: one the game employs who would rather be at home gets hybrid, as far as they go.</summary>
        public static int Target(Profile p, int seed)
        {
            var want = TalentRules.Wants(p, seed);
            return want == Arrangement.Remote && !p.Payroll ? (int)Arrangement.Hybrid : (int)want;
        }

        /// <summary>True for an action paid from the money there is (a course, an exam): one refused means the rest would be refused too.</summary>
        public static bool Money(TeamBulk act)
        {
            return act == TeamBulk.CourseA || act == TeamBulk.CourseB || act == TeamBulk.Exam;
        }

        /// <summary>
        /// The one-person action for each of <paramref name="ids"/>, counted into <paramref name="done"/>: a refusal is counted refused,
        /// and once a paid one is refused (<paramref name="money"/>) the rest are counted refused without being asked.
        /// </summary>
        public static void Run(IList<string> ids, bool money, Func<string, bool> one, TeamBulkPlan done)
        {
            bool broke = false;
            for (int i = 0; ids != null && i < ids.Count; i++)
            {
                bool ok = !broke && one(ids[i]);
                broke |= !ok && money;
                done.Add(ok, ok ? TeamBulkWhy.None : TeamBulkWhy.Refused, 0, false);
            }
        }

        /// <summary>"Ana, Ben and 3 more": the first <paramref name="most"/> names, then how many besides.</summary>
        public static string Names(IList<string> names, int most, string andWord, string moreWord)
        {
            int n = names != null ? names.Count : 0;
            var sb = new StringBuilder();
            int shown = System.Math.Min(n, System.Math.Max(1, most));
            for (int i = 0; i < shown; i++)
            {
                sb.Append(i == 0 ? string.Empty : i == shown - 1 && shown == n ? " " + andWord + " " : ", ").Append(names[i]);
            }
            if (n > shown)
            {
                sb.Append(" ").Append(andWord).Append(" ").Append(n - shown).Append(" ").Append(moreWord);
            }
            return sb.ToString();
        }
    }
}
