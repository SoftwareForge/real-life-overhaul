namespace RealLifeOverhaul.Economy
{
    /// <summary>How a kind of decision stands over the managers of one type of business.</summary>
    public enum TypeState
    {
        None = 0,       // no manager there has it (or none could)
        All = 1,        // every manager who could has it
        Mixed = 2       // some have it, some not
    }

    /// <summary>The places of one type of business, their managers, and of those who could be given a kind of decision how many have it.</summary>
    public struct ManagerTypeCount
    {
        public int Places, Managers, Applicable, Given;
    }

    /// <summary>The switches by type of business (CompanyApp.ManagerTypes): the counts and how a kind stands. Game-free.</summary>
    public static class ManagerTypeRules
    {
        /// <summary>One place counted: with or without a manager, the kinds its place has, the manager's switches.</summary>
        public static void Add(ref ManagerTypeCount n, bool manager, int kinds, int tasks, ManagerTask task)
        {
            n.Places++;
            if (!manager)
            {
                return;
            }
            n.Managers++;
            if (ManagerRules.Has(kinds, task))
            {
                n.Applicable++;
                n.Given += ManagerRules.Has(tasks, task) ? 1 : 0;
            }
        }

        public static TypeState State(int given, int applicable)
        {
            return given <= 0 || applicable <= 0 ? TypeState.None : given >= applicable ? TypeState.All : TypeState.Mixed;
        }

        /// <summary>True if a place's manager is changed by giving (or taking back) a kind for its whole type: one who could have it and has it not (or has it).</summary>
        public static bool Changes(bool manager, int kinds, int tasks, ManagerTask task, bool on)
        {
            return manager && ManagerRules.Has(kinds, task) && ManagerRules.Has(tasks, task) != on;
        }
    }
}
