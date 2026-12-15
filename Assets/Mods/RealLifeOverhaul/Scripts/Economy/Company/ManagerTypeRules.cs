using System.Collections.Generic;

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
        public int Kinds;       // the kinds any of the places has, with a manager or not
    }

    /// <summary>The switches set for a type of business ("*" for every business): which kinds were set, and to what. A new manager starts with them.</summary>
    public sealed class TypeSwitches
    {
        public string Type = string.Empty;
        public int Set;         // kinds set for this type, a bit each (ManagerTask)
        public int On;          // of those, the ones given
    }

    /// <summary>The switches by type of business (CompanyApp.ManagerTypes): the counts and how a kind stands. Game-free.</summary>
    public static class ManagerTypeRules
    {
        public const string Every = "*";   // every business, whatever its type
        /// <summary>One place counted: with or without a manager, the kinds its place has, the manager's switches.</summary>
        public static void Add(ref ManagerTypeCount n, bool manager, int kinds, int tasks, ManagerTask task)
        {
            n.Places++;
            n.Kinds |= kinds;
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

        public const int TypesMost = 64;   // types remembered, "*" among them

        /// <summary>A kind set for a type is remembered; set for every business ("*"), it replaces what single types had of it.</summary>
        public static void Record(List<TypeSwitches> list, string type, ManagerTask task, bool on)
        {
            if (list == null || string.IsNullOrEmpty(type) || task < 0 || task >= ManagerTask.Count)
            {
                return;
            }
            int bit = ManagerRules.Bit(task);
            if (type == Every)
            {
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    list[i].Set &= ~bit;
                    list[i].On &= ~bit;
                    if (list[i].Set == 0)
                    {
                        list.RemoveAt(i);
                    }
                }
            }
            TypeSwitches t = Find(list, type);
            if (t == null)
            {
                if (list.Count >= TypesMost - (type != Every && Find(list, Every) == null ? 1 : 0))
                {
                    return;   // full; a place is always kept for every business
                }
                t = new TypeSwitches { Type = type };
                list.Add(t);
            }
            t.Set |= bit;
            t.On = on ? t.On | bit : t.On & ~bit;
        }

        /// <summary>The kinds a new manager of a type starts with: those of the place, as set for every business and then for the type.</summary>
        public static int StartTasks(List<TypeSwitches> list, string type, int kinds)
        {
            int tasks = kinds;
            tasks = Overlay(tasks, Find(list, Every));
            if (!string.IsNullOrEmpty(type) && type != Every)
            {
                tasks = Overlay(tasks, Find(list, type));
            }
            return tasks & kinds;
        }

        /// <summary>Whether a new manager of a type starts with a kind (if the place has it).</summary>
        public static bool StartsWith(List<TypeSwitches> list, string type, ManagerTask task)
        {
            return ManagerRules.Has(StartTasks(list, type, ManagerRules.Bit(task)), task);
        }

        public static TypeSwitches Find(List<TypeSwitches> list, string type)
        {
            for (int i = 0; list != null && i < list.Count; i++)
            {
                if (list[i].Type == type)
                {
                    return list[i];
                }
            }
            return null;
        }

        private static int Overlay(int tasks, TypeSwitches t)
        {
            return t == null ? tasks : (tasks & ~t.Set) | (t.On & t.Set);
        }
    }
}
