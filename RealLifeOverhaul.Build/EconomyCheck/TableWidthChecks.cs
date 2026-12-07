using System;
using RealLifeOverhaul.GameUi;

// Checks how a table's columns share its row (Core/GameUi/TableWidths.cs): room enough, room short, below the leasts,
// one very long cell, no columns, an unknown room, the words measured, and that the row's layout (Unity's
// HorizontalLayoutGroup, given least, need and need as weight) lays the cells out exactly as Fit says.
internal static partial class Program
{
    private static bool WidthNear(float a, float b)
    {
        return Math.Abs(a - b) < 0.01f;
    }

    private static float WidthSum(float[] values)
    {
        float sum = 0f;
        for (int i = 0; i < values.Length; i++)
        {
            sum += values[i];
        }
        return sum;
    }

    private static void TableWidthChecks()
    {
        // ---- room enough: each its need, the rest in proportion to the need
        float[] needs = { 300f, 600f, 100f }, mins = { 300f, 500f, 100f };
        float[] w = TableWidths.Fit(needs, mins, 2000f);
        Check(w.Length == 3 && WidthNear(WidthSum(w), 2000f), "with room enough the columns fill the room exactly");
        Check(w[0] >= 300f && w[1] >= 600f && w[2] >= 100f, "with room enough each column gets at least its need");
        Check(WidthNear(w[0], 600f) && WidthNear(w[1], 1200f) && WidthNear(w[2], 200f), "the room left over is shared in proportion to the needs");
        w = TableWidths.Fit(needs, mins, 1000f);
        Check(WidthNear(w[0], 300f) && WidthNear(w[1], 600f) && WidthNear(w[2], 100f), "a room exactly the needs gives each its need");

        // ---- room short: each gives up the same part of what lies between need and least, never below the least
        needs = new[] { 800f, 400f, 300f };
        mins = new[] { 300f, 400f, 120f };
        w = TableWidths.Fit(needs, mins, 1220f);   // leasts 820, needs 1500: 400 of 680 kept
        float share = 400f / 680f;
        Check(WidthNear(WidthSum(w), 1220f), "short of room the columns still fill the room exactly");
        Check(WidthNear(w[0], 300f + 500f * share) && WidthNear(w[1], 400f) && WidthNear(w[2], 120f + 180f * share), "short of room each column shrinks in proportion to what it can give up");
        Check(w[0] >= mins[0] && w[1] >= mins[1] && w[2] >= mins[2] && w[0] <= needs[0] && w[2] <= needs[2], "short of room no column is below its least or above its need");
        w = TableWidths.Fit(needs, mins, 500f);
        Check(WidthNear(w[0], 300f) && WidthNear(w[1], 400f) && WidthNear(w[2], 120f), "below the leasts every column keeps its least and the words are cut, as before");
        w = TableWidths.Fit(needs, mins, 820f);
        Check(WidthNear(w[0], 300f) && WidthNear(w[1], 400f) && WidthNear(w[2], 120f), "a room exactly the leasts gives each its least");
        w = TableWidths.Fit(new[] { 200f }, new[] { 300f }, 1000f);
        Check(WidthNear(w[0], 1000f), "a need under its least counts as the least");

        // ---- one very long cell
        Check(TableWidths.Need(200f, 5000f) == 900f && TableWidths.Need(300f, 5000f) == 1200f, "a very long cell asks for four times the column's width at most, and 900 at the least");
        Check(TableWidths.Need(300f, 100f) == 300f && TableWidths.Need(300f, 400f) == 400f + TableWidths.Slack, "a column asks for its widest words and a little more, never less than its declared width");
        Check(TableWidths.Need(300f, float.NaN) == 300f && TableWidths.Need(300f, 0f) == 300f && TableWidths.Need(300f, -5f) == 300f, "words not measured leave the declared width");
        needs = new[] { TableWidths.Need(500f, 9000f), 300f, 300f };
        mins = new[] { 500f, 300f, 300f };
        w = TableWidths.Fit(needs, mins, 2200f);
        Check(WidthNear(w[0], 1600f) && WidthNear(w[1], 300f) && WidthNear(w[2], 300f), "one very long cell takes the room up to its cap, the others keep their least");

        // ---- leasts, room, no columns, an unknown room
        Check(TableWidths.Least(500f, true) == 120f && TableWidths.Least(500f, false) == 500f && TableWidths.Least(80f, true) == 80f, "the flexible column gives way to 120 as before, the others to their width");
        Check(TableWidths.Room(1000f, 4) == 1000f - 70f - 60f && TableWidths.Room(1000f, 1) == 930f && TableWidths.Room(1000f, 0) == 930f, "a row's room is its width without its padding and the gaps");
        Check(TableWidths.Fit(new float[0], new float[0], 1000f).Length == 0 && TableWidths.Fit(null, null, 1000f).Length == 0, "a table of no columns has no widths");
        needs = new[] { 400f, 250f };
        mins = new[] { 300f, 250f };
        w = TableWidths.Fit(needs, mins, 0f);
        Check(WidthNear(w[0], 400f) && WidthNear(w[1], 250f), "an unknown room gives each column its need");
        w = TableWidths.Fit(needs, mins, -50f);
        float[] nan = TableWidths.Fit(needs, mins, float.NaN);
        Check(WidthNear(w[0], 400f) && WidthNear(nan[0], 400f) && WidthNear(nan[1], 250f), "a room below nothing or not a number is unknown too");
        w = TableWidths.Fit(new[] { float.NaN, 100f }, new[] { -1f, 100f }, 300f);
        Check(WidthNear(w[0], 0f) && WidthNear(w[1], 300f), "a need or least that is not a number counts as none");
        w = TableWidths.Fit(needs, null, 650f);
        Check(WidthNear(w[0], 400f) && WidthNear(w[1], 250f), "without leasts a column may shrink to nothing, and a room of the needs fits");

        // ---- the row's layout lays them out as Fit says
        float[][] cases =
        {
            new[] { 812f, 640f, 300f, 300f }, new[] { 620f, 120f, 300f, 300f },
            new[] { 2080f, 380f, 240f, 300f, 300f, 2400f }, new[] { 520f, 380f, 240f, 300f, 300f, 120f },
        };
        float[] rows = { 1700f, 2345f, 3100f, 4200f, 1200f };
        bool same = true;
        for (int c = 0; c < cases.Length; c += 2)
        {
            for (int r = 0; r < rows.Length; r++)
            {
                float[] fit = TableWidths.Fit(cases[c], cases[c + 1], TableWidths.Room(rows[r], cases[c].Length));
                float[] laid = LaidOut(cases[c + 1], cases[c], rows[r]);
                for (int i = 0; i < fit.Length; i++)
                {
                    same &= WidthNear(fit[i], laid[i]);
                }
            }
        }
        Check(same, "the row's layout given least, need and need as weight puts every cell where Fit says, short of room and with room to spare");

        // ---- the words measured
        Check(TableWidths.Visible("<b>Total</b>") == 5 && TableWidths.Visible("") == 0 && TableWidths.Visible(null) == 0, "tags are not counted as words shown");
        Check(TableWidths.Visible("a < b") == 5 && TableWidths.Visible("<color=#f00>12</color> h") == 4, "a lone < is a character, a tag with a value is none");
        var top = new string[8];
        var lengths = new int[8];
        for (int i = 0; i < top.Length; i++)
        {
            lengths[i] = -1;
        }
        foreach (string words in new[] { "bb", "dddd", null, "a", "cccc", "eeeee", "ff", "" })
        {
            TableWidths.Offer(words, top, lengths, 4, 3);
        }
        Check(top[4] == "eeeee" && top[5] == "dddd" && top[6] == "cccc" && top[7] == null && top[3] == null, "a column keeps its three longest words, longest first, the first of equals ahead, in its own slots");
        TableWidths.Offer("x", top, lengths, 0, 1);
        Check(top[0] == "x" && top[4] == "eeeee", "the columns' slots do not mix");

        // ---- a ruler that measures nothing
        Check(TableWidths.Blind("Hours", 0f) && TableWidths.Blind("<b>12</b>", float.NaN) && TableWidths.Blind("Hours", -1f), "words that show something and measure 0, NaN or less mean the ruler does not work");
        Check(!TableWidths.Blind("Hours", 41.5f) && !TableWidths.Blind("", 0f) && !TableWidths.Blind(null, 0f), "a real width, or no words, is no sign of a broken ruler");
        Check(!TableWidths.Blind("  ", 0f) && !TableWidths.Blind("<b></b>", 0f) && !TableWidths.Blind("<b> </b>", float.NaN), "spaces and tags alone may measure nothing");

        // ---- nothing allocated, and the same each time
        var into = new float[3];
        needs = new[] { 800f, 400f, 300f };
        mins = new[] { 300f, 400f, 120f };
        TableWidths.Fit(needs, mins, 1220f, into, 3);
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            TableWidths.Fit(needs, mins, 1000f + i, into, 3);
        }
        Check(GC.GetAllocatedBytesForCurrentThread() - bytes == 0, "fitting into the caller's array allocates nothing");
        float[] again = TableWidths.Fit(needs, mins, 1999f);
        Check(WidthNear(again[0], into[0]) && WidthNear(again[1], into[1]) && WidthNear(again[2], into[2]), "the same needs and room give the same widths");
    }

    // Unity's HorizontalOrVerticalLayoutGroup.SetChildrenAlongAxis for a row that controls its children's widths and does
    // not force them to expand (AppShell.RowLayout): each child between least and preferred by one share, then the rest
    // by weight. Written out here so that Fit is held to it.
    private static float[] LaidOut(float[] mins, float[] preferred, float rowWidth)
    {
        int n = mins.Length;
        float pad = TableWidths.PadLeft + TableWidths.PadRight + TableWidths.Gap * Math.Max(0, n - 1);
        float totalMin = pad, totalPreferred = pad, totalFlexible = 0f;
        for (int i = 0; i < n; i++)
        {
            totalMin += mins[i];
            totalPreferred += Math.Max(mins[i], preferred[i]);
            totalFlexible += preferred[i];
        }
        float multiplier = rowWidth > totalPreferred && totalFlexible > 0f ? (rowWidth - totalPreferred) / totalFlexible : 0f;
        float lerp = totalMin != totalPreferred ? Math.Clamp((rowWidth - totalMin) / (totalPreferred - totalMin), 0f, 1f) : 0f;
        var widths = new float[n];
        for (int i = 0; i < n; i++)
        {
            widths[i] = mins[i] + (Math.Max(mins[i], preferred[i]) - mins[i]) * lerp + preferred[i] * multiplier;
        }
        return widths;
    }
}
