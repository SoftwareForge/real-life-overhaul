using System;
using System.Text;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What a professional's row in Open Roles › Team answers to: the first eleven in the owner's order of urgency (first what
    /// has a deadline, then problems, then the wish not met, then pay under the going rate, last an exam or course under way),
    /// then what may be given and where they work. Also the switches of the filter panel (GameUi.TableRow.Flags).
    /// </summary>
    [Flags]
    public enum TeamFlag : ulong
    {
        None = 0,
        Offer = 1, Leaving = 2, Asks = 4, Promote = 8,
        Sick = 16, NoDesk = 32, NoShift = 64, Worn = 128,
        Wish = 256, Underpaid = 512, Course = 1024,
        CanCourse = 2048, CanExam = 4096, CanRise = 8192,
        OnSite = 16384, Hybrid = 32768, Remote = 65536
    }

    /// <summary>The state column of Open Roles › Team: the most urgent of a row's flags and how many more. Game-free.</summary>
    public static class TeamStateRules
    {
        public const int UnderpaidBp = 500;    // under the going rate from 5% under it
        private const int States = 11;          // the flags with a state of their own, from Offer to Course

        /// <summary>Paid at least 5% under the going rate (cents an hour, both at the same prices).</summary>
        public static bool Underpaid(int paidCents, int goingCents)
        {
            return goingCents > 0 && (long)(goingCents - paidCents) * 10000 >= (long)goingCents * UnderpaidBp;
        }

        /// <summary>The first of the eleven state flags set, in order; None for none.</summary>
        public static TeamFlag Top(TeamFlag flags)
        {
            for (int i = 0; i < States; i++)
            {
                var flag = (TeamFlag)(1UL << i);
                if ((flags & flag) != 0)
                {
                    return flag;
                }
            }
            return TeamFlag.None;
        }

        /// <summary>How many of the eleven are set besides the first.</summary>
        public static int Rest(TeamFlag flags)
        {
            int n = 0;
            for (int i = 0; i < States; i++)
            {
                n += ((ulong)flags & (1UL << i)) != 0 ? 1 : 0;
            }
            return Math.Max(0, n - 1);
        }

        /// <summary>Something to see to: any of the eleven but a course under way.</summary>
        public static bool Attention(TeamFlag flags)
        {
            return ((ulong)flags & ((1UL << States) - 1) & ~(ulong)TeamFlag.Course) != 0;
        }

        /// <summary>
        /// "Wants Hybrid +2": the most urgent's words and the count of the rest, at most <paramref name="mostChars"/> wide (a
        /// Chinese or Japanese character counts two). Cut in the words, with "...", never in the count.
        /// </summary>
        public static string Text(string top, int rest, int mostChars)
        {
            top = top ?? string.Empty;
            string count = rest > 0 ? " +" + rest : string.Empty;
            int room = mostChars - count.Length;
            if (Width(top) <= room)
            {
                return top + count;
            }
            var sb = new StringBuilder(mostChars);
            int used = 0;
            for (int i = 0; i < top.Length; i++)
            {
                int w = Wide(top[i]) ? 2 : 1;
                if (used + w > room - 3)
                {
                    break;
                }
                sb.Append(top[i]);
                used += w;
            }
            return sb.ToString().TrimEnd() + "..." + count;
        }

        private static int Width(string s)
        {
            int w = 0;
            for (int i = 0; i < s.Length; i++)
            {
                w += Wide(s[i]) ? 2 : 1;
            }
            return w;
        }

        private static bool Wide(char c) => c >= '⺀';
    }
}
