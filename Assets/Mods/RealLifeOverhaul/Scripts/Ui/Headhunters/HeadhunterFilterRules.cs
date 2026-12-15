using System;
using System.Collections.Generic;
using System.Text;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The player's standard deal breakers for the game's headhunters (HeadhunterFilters): one list for every plan, what it learns
    /// from the player's ticks, and what a plan gets from it. Kept as "reallife:headhunter_filters": "v=1", then '^' and one deal
    /// breaker each. A save without the line has no list yet. Game-free.
    /// </summary>
    public static class HeadhunterFilterRules
    {
        public const string Key = "reallife:headhunter_filters";
        public const int Version = 1;
        public const int Most = 64;         // deal breakers on the list
        public const int LongestName = 80;

        /// <summary>The standard list, in the order the player ticked them.</summary>
        public static readonly List<string> Wanted = new List<string>(8);

        /// <summary>True once the player has a list: a save with the line, or the first plan seen gave it.</summary>
        public static bool Known;

        public static void Reset()
        {
            Wanted.Clear();
            Known = false;
        }

        /// <summary>A deal breaker the list can hold: a name, not too long, without the line's divider.</summary>
        public static bool Fits(string type)
        {
            return !string.IsNullOrEmpty(type) && type.Length <= LongestName && type.IndexOf('^') < 0;
        }

        public static void Add(List<string> wanted, string type)
        {
            if (!Fits(type) || wanted.Contains(type))
            {
                return;
            }
            if (wanted.Count >= Most)
            {
                wanted.RemoveAt(0);   // full: the oldest goes, so a new tick is never undone
            }
            wanted.Add(type);
        }

        /// <summary>Clear all on a job type: none of its deal breakers (the game's groups) is wanted any more.</summary>
        public static void Drop(List<string> wanted, string[][] groups)
        {
            for (int g = 0; groups != null && g < groups.Length; g++)
            {
                for (int i = 0; groups[g] != null && i < groups[g].Length; i++)
                {
                    wanted.Remove(groups[g][i]);
                }
            }
        }

        /// <summary>
        /// A plan's deal breakers from the list: those its job type has (<paramref name="groups"/>, the game's groups), while the
        /// plan's points last; the ones already ticked on the plan (<paramref name="ticked"/>, the player's latest choice there)
        /// first, then the others, each in the game's order. One with no cost known (below 0) is left out.
        /// </summary>
        public static void Pick(List<string> wanted, string[][] groups, Func<string, int> cost, int points, List<string> ticked, List<string> into)
        {
            into.Clear();
            int used = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int g = 0; groups != null && g < groups.Length; g++)
                {
                    string[] group = groups[g];
                    for (int i = 0; group != null && i < group.Length; i++)
                    {
                        string type = group[i];
                        bool on = ticked != null && ticked.Contains(type);
                        if ((pass == 0) != on || !wanted.Contains(type) || into.Contains(type))
                        {
                            continue;
                        }
                        int c = cost(type);
                        if (c >= 0 && used + c <= points)
                        {
                            into.Add(type);
                            used += c;
                        }
                    }
                }
            }
        }

        /// <summary>True when both hold the same deal breakers, in any order.</summary>
        public static bool Same(List<string> a, List<string> b)
        {
            if (a.Count != b.Count)
            {
                return false;
            }
            for (int i = 0; i < a.Count; i++)
            {
                if (!b.Contains(a[i]) || !a.Contains(b[i]))
                {
                    return false;
                }
            }
            return true;
        }

        public static string Write()
        {
            var t = new StringBuilder(16 + Wanted.Count * 24);
            t.Append("v=").Append(Version);
            for (int i = 0; i < Wanted.Count && i < Most; i++)
            {
                t.Append('^').Append(Wanted[i]);
            }
            return t.ToString();
        }

        /// <summary>Reads a line into the list (replacing it); no line leaves no list. False for another version.</summary>
        public static bool Read(string text)
        {
            Reset();
            if (string.IsNullOrEmpty(text))
            {
                return true;
            }
            string[] parts = text.Split('^');
            if (parts[0] != "v=" + Version)
            {
                return false;
            }
            for (int i = 1; i < parts.Length; i++)
            {
                Add(Wanted, parts[i]);
            }
            Known = true;
            return true;
        }

        /// <summary>From the mod's load of a save; a line this version cannot read is kept as it was.</summary>
        public static void ReadSave(Dictionary<string, string> data)
        {
            data.TryGetValue(Key, out string text);
            if (!Read(text))
            {
                SaveLines.Unreadable(data, Key, "its version is not one this version of the mod reads");
            }
        }

        /// <summary>At a save: the list written once there is one, unless the line was kept as it was read.</summary>
        public static void WriteSave(Dictionary<string, string> data)
        {
            if (Known && !SaveLines.IsKept(data, Key))
            {
                data[Key] = Write();
            }
        }
    }
}
