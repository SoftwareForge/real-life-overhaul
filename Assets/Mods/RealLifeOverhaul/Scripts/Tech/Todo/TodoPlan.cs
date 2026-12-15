using System;
using RealLifeOverhaul.Planner;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The to do list's tasks that have a day, as the Planner's entries (Wiring/TechPlanLinks). Game-free: EconomyCheck compiles this file.
    /// Read only; one entry for each task, so a group is one, as in the To do tab.
    /// </summary>
    public static class TodoPlan
    {
        /// <summary>The Planner source's id; it is saved with a reminder the player sets there, so it never changes.</summary>
        public const string SourceId = "techfirms";

        /// <summary>Adds an entry for each task whose day is within the list's days (the Planner's own span check), under work; the texts only when it wants them.</summary>
        public static void Fill(TodoList list, PlannerList into, Func<ViewLine, string> words)
        {
            for (int i = 0; i < list.Tasks.Count; i++)
            {
                TechTask t = list.Tasks[i];
                if (t.Day < 0)
                {
                    continue;
                }
                PlannerEntry e = into.Add(SourceId, PlannerLogic.Stable(t.Id), 0, PlannerCategory.Work, t.Day);
                if (e != null && into.WantText)
                {
                    e.Title = words(t.What);
                    e.Where = t.Firm;
                }
            }
        }
    }
}
