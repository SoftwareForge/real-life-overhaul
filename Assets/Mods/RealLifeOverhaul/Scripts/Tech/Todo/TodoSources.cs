using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>One source of the to do list's rows, with the name its fault is logged by.</summary>
    public readonly struct TodoSource
    {
        public readonly string Part;
        public readonly Action<TodoWorld, TodoList> Add;

        public TodoSource(string part, Action<TodoWorld, TodoList> add)
        {
            Part = part;
            Add = add;
        }
    }

    /// <summary>Builds the to do list of its sources, each on its own: one that fails costs its own rows and no others. Game-free: EconomyCheck compiles this file.</summary>
    public static class TodoSources
    {
        /// <summary>In the order they must run: the meetings last, because they take what no other row has taken in.</summary>
        public static readonly TodoSource[] All =
        {
            new TodoSource("contracts and products", TodoWork.Add), new TodoSource("people and hiring", TodoPeople.Add), new TodoSource("money and startups", TodoMoney.Add),
            new TodoSource("data centres", TodoInfra.Add), new TodoSource("roles and meetings", TodoMeetings.Add)
        };

        /// <summary>Fills the list and finishes it. <paramref name="fault"/> is told which part threw what; that part leaves no row, no count and no meeting taken in.</summary>
        public static void Run(TodoWorld w, TodoList into, TodoSource[] sources, Action<string, Exception> fault)
        {
            for (int i = 0; i < sources.Length; i++)
            {
                int rows = into.Tasks.Count, handled = into.Handled;
                SessionWait[] taken = w.TakenNow();
                try
                {
                    sources[i].Add(w, into);
                }
                catch (Exception e)
                {
                    into.Tasks.RemoveRange(rows, into.Tasks.Count - rows);
                    into.Handled = handled;
                    w.TakenBack(taken);
                    fault(sources[i].Part, e);
                }
            }
            // before Finish, which counts for the firms it finds and adds only those that have a row
            for (int i = 0; i < w.Places.Count; i++)
            {
                if (!Holds(into, w.Places[i].Place))
                {
                    into.Firms.Add(new TodoFirm { Place = w.Places[i].Place, Name = w.Places[i].Name });
                }
            }
            TodoRules.Finish(into, w.Day);
        }

        private static bool Holds(TodoList list, string place)
        {
            for (int i = 0; i < list.Firms.Count; i++)
            {
                if (list.Firms[i].Place == place)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
