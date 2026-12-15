using RealLifeOverhaul.Planner;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The tech firms' tasks that have a day, in the Planner under work (<see cref="TodoPlan"/>), while the tech sector runs. The Planner's entries carry no
        /// press, so they only show; the calendar has a tech source of its own, so the id is not in its list of the Planner's sources. Nothing is reminded here.
        /// </summary>
        public static class TechPlanLinks
        {
            private sealed class TechTasks : IPlannerSource
            {
                public string Id => TodoPlan.SourceId;

                public bool Available => _linked && TechDirector.Instance != null && TechDirector.Instance.Firms != null;

                public void Collect(int fromDay, int toDay, PlannerList into)
                {
                    TechDirector director = TechDirector.Instance;
                    // the hourly look takes the kept list; the page, the morning line and a reminder (texts wanted) may build it, as with the RLO interface no badge does
                    TodoPlan.Fill(into.WantText ? director.Todo() : director.TodoKept(), into, TechText.Say);
                }
            }

            private static readonly TechTasks Source = new TechTasks();
            private static bool _linked;

            internal static void Connect()
            {
                _linked = true;
                PlannerDirector.Instance?.AddSource(Source);
            }

            internal static void Disconnect()
            {
                _linked = false;   // the Planner's director goes with the city, and its sources with it
            }
        }
    }
}
