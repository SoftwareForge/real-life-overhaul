using System.Collections.Generic;

namespace RealLifeOverhaul
{
    /// <summary>A run of a contact's lines as the game's thread shows it: before which of the thread's texts, and which lines.</summary>
    public struct TalkBlock
    {
        public int Before;   // the first text it stands before; the count of the texts for the thread's end
        public int From;
        public int Count;
        public int Minute;   // its first line's, for its header
    }

    /// <summary>
    /// Where a contact's past calls (<see cref="TalkCalls.Split"/>) stand among the texts of the game's Contacts thread, as
    /// blocks under a header each. Game-free; drawn by TalkThreadWatch.
    /// </summary>
    public static class TalkThreadRules
    {
        /// <summary>
        /// The blocks in the order they stand. <paramref name="textMinutes"/>: the thread's texts, oldest first. Each call goes
        /// before the first text that is later than it (<see cref="TalkLogRules.Before"/>), and one a text falls into goes on in
        /// a new block after that text. Lines at or after <paramref name="runningSince"/> belong to the call that runs, which
        /// the game shows itself, and are left out; <c>int.MaxValue</c> when none runs.
        /// </summary>
        public static List<TalkBlock> Plan(IReadOnlyList<int> textMinutes, IReadOnlyList<TalkLine> lines, int runningSince)
        {
            var blocks = new List<TalkBlock>(4);
            int texts = textMinutes == null ? 0 : textMinutes.Count, text = 0;
            foreach (TalkCall call in TalkCalls.Split(lines, runningSince))
            {
                for (int i = call.From; i < call.From + call.Count; i++)
                {
                    int was = text;
                    while (text < texts && !TalkLogRules.Before(lines[i].Minute, textMinutes[text]))
                    {
                        text++;
                    }
                    if (i == call.From || text != was)
                    {
                        blocks.Add(new TalkBlock { Before = text, From = i, Count = 0, Minute = lines[i].Minute });
                    }
                    TalkBlock b = blocks[blocks.Count - 1];
                    b.Count++;
                    blocks[blocks.Count - 1] = b;
                }
            }
            return blocks;
        }
    }
}
