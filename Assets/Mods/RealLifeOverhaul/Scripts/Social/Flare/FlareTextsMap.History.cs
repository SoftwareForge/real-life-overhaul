using System.Collections.Generic;
using RealLifeOverhaul.Texts;

namespace RealLifeOverhaul.Flare
{
    /// <summary>
    /// The earlier messages of a thread that only Your own AI's card carries ahead of the typed one: up to three of the same account,
    /// before the message asked, oldest first. Game-free. Cost: one pass over the messages a DM request, a few short strings.
    /// </summary>
    public static partial class FlareTextsMap
    {
        public const int DmHistoryMost = 3;

        /// <summary>
        /// Fills <paramref name="into"/> (at most <see cref="DmHistoryMost"/>) with the latest messages of the asked one's account that
        /// come before it in the list, oldest first, and returns how many. Whatever follows the asked message (an earlier answer that
        /// came later) is not in the thread yet, and nor is an answer whose time (game minutes) has not come at <paramref name="now"/>:
        /// the player has not read it. None when the message is not in the list.
        /// </summary>
        public static int DmEarlier(List<FlareDm> dms, FlareDm asked, FlareDm[] into, long now)
        {
            int cap = into == null ? 0 : into.Length < DmHistoryMost ? into.Length : DmHistoryMost;
            int count = 0;
            for (int i = 0; dms != null && asked != null && cap > 0 && i < dms.Count; i++)
            {
                FlareDm m = dms[i];
                if (m == asked)
                {
                    return count;
                }
                if (m == null || m.With != asked.With || (!m.Mine && m.At > now))
                {
                    continue;
                }
                if (count == cap)
                {
                    for (int k = 1; k < cap; k++)
                    {
                        into[k - 1] = into[k];
                    }
                    count--;
                }
                into[count++] = m;
            }
            return 0;
        }

        /// <summary>Adds one earlier message to the service's history under its speaker's name, its words cut short; an empty one adds nothing.</summary>
        public static void DmHistoryLine(TextRequest r, string who, string words)
        {
            string said = string.IsNullOrWhiteSpace(words) ? string.Empty : TextServiceExtras.Cut(words.Trim());
            if (said.Length > 0)
            {
                r.AddServiceLine(who, said);
            }
        }
    }
}
