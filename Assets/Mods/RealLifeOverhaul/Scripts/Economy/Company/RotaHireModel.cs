using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// Who a hire rung takes on, as the player hires (owner 2026-12-17): by group, the skill and the hours a week of the
    /// people taken on there lately (<see cref="RecentDays"/>), the middle one of each; with nobody lately, of the group's
    /// staff. A group with nobody keeps the planner's own guess (<see cref="RotaLadder.HireSkill"/>, any hours up to a full
    /// week), and so does a shop nobody learned for (the checks' made-up shops). Game-free; one pass over the staff a group.
    /// </summary>
    public static class RotaHireModel
    {
        public const int RecentDays = 90;   // a hire this recent shows how the player hires now

        private static int[] _skill = new int[0], _least = new int[0], _most = new int[0];

        /// <summary>Learns each group's hire from the people read (<see cref="RotaWorker.Joined"/>, their demands and skills).</summary>
        public static void Learn(RotaShop shop, RotaProblem problem)
        {
            int workers = problem.Workers, stations = shop.Stations;
            if (_skill.Length < workers)
            {
                _skill = new int[workers];
                _least = new int[workers];
                _most = new int[workers];
            }
            for (int g = 0; g < shop.Groups; g++)
            {
                int count = Gather(shop, problem, g, workers, stations, true);
                count = count > 0 ? count : Gather(shop, problem, g, workers, stations, false);
                if (count == 0)
                {
                    shop.GroupHireSkill[g] = 0;
                    shop.GroupHireAsk[g] = null;
                    continue;
                }
                shop.GroupHireSkill[g] = (byte)Math.Max(1, Math.Min(100, Middle(_skill, count)));
                int least = Middle(_least, count), most = Math.Max(least, Middle(_most, count));
                shop.GroupHireAsk[g] = new[] { new RotaDemand { Kind = RotaDemandKind.Hours, Priority = RotaCatalogue.PriorityHigh, A = least, B = most } };
            }
        }

        /// <summary>How well a person taken on for a group does the job.</summary>
        public static int Skill(RotaShop shop, int group)
        {
            return group >= 0 && group < shop.GroupHireSkill.Length && shop.GroupHireSkill[group] > 0 ? shop.GroupHireSkill[group] : RotaLadder.HireSkill;
        }

        /// <summary>What a person taken on for a group asks: the hours a week learned, else <paramref name="otherwise"/>.</summary>
        public static RotaDemand[] Asks(RotaShop shop, int group, RotaDemand[] otherwise)
        {
            return group >= 0 && group < shop.GroupHireAsk.Length && shop.GroupHireAsk[group] != null ? shop.GroupHireAsk[group] : otherwise;
        }

        // The skills and hours of a group's people, those taken on lately only or all; how many.
        private static int Gather(RotaShop shop, RotaProblem problem, int group, int workers, int stations, bool lately)
        {
            int count = 0;
            for (int w = 0; w < workers; w++)
            {
                RotaWorker worker = problem.Worker[w];
                if (lately && (worker.Joined < 0 || worker.Joined > RecentDays))
                {
                    continue;
                }
                int skill = 0;
                for (int s = 0; s < stations; s++)
                {
                    skill = shop.Group[s] == group ? Math.Max(skill, problem.Can[w * stations + s]) : skill;
                }
                if (skill == 0)
                {
                    continue;
                }
                RotaFit.Range(worker, out int least, out int most);
                _skill[count] = skill;
                _least[count] = least;
                _most[count] = most == int.MaxValue ? RotaCatalogue.FullWeek : most;
                count++;
            }
            return count;
        }

        /// <summary>The middle of the first <paramref name="count"/> values (the lower of the two middle ones); sorts them.</summary>
        internal static int Middle(int[] values, int count)
        {
            for (int i = 1; i < count; i++)
            {
                int v = values[i], j = i - 1;
                for (; j >= 0 && values[j] > v; j--)
                {
                    values[j + 1] = values[j];
                }
                values[j + 1] = v;
            }
            return count > 0 ? values[(count - 1) / 2] : 0;
        }
    }
}
