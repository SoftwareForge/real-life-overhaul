using System;
using System.Text;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// The hour's figures for the line Player.log always gets: the share of lines your own AI, the pack and the written line
    /// showed, why the written ones were shown, and how your own AI's answers fared. COST: an increment a line; the line once an hour.
    /// </summary>
    public sealed partial class TextShown
    {
        private const int OwnAi = 0, ThePack = 1, Written = 2;

        private readonly int[] _hourShown = new int[3];
        private readonly int[] _hourWhy = new int[Whys];
        private readonly int[] _hourRule = new int[Verdicts];
        private readonly int[] _ownRule = new int[Verdicts];   // your own AI's answers by the checker's verdict, Ok first
        private int _ownSlow, _ownFailed, _ownMended;

        // One line shown, for the hour.
        private void HourCount(string pack, TextShownWhy why, TextVerdict rule)
        {
            if (why == TextShownWhy.Model)
            {
                _hourShown[pack == TextsHub.ServiceTally ? OwnAi : ThePack]++;
                return;
            }
            _hourShown[Written]++;
            _hourWhy[(int)why]++;
            if (why == TextShownWhy.Refused)
            {
                _hourRule[(int)rule]++;
            }
        }

        /// <summary>An answer of your own AI judged: by which rule, and whether it was mended first (TextServiceNormal).</summary>
        public void ServiceChecked(TextVerdict verdict, bool mended)
        {
            _ownRule[(int)verdict]++;
            _ownMended += mended && verdict == TextVerdict.Ok ? 1 : 0;   // of those that passed
        }

        /// <summary>A request your own AI gave no answer to: too slow, or it failed (an error, a rest, no words).</summary>
        public void ServiceMissed(bool slow)
        {
            if (slow)
            {
                _ownSlow++;
            }
            else
            {
                _ownFailed++;
            }
        }

        private void ClearHour()
        {
            Array.Clear(_hourShown, 0, _hourShown.Length);
            Array.Clear(_hourWhy, 0, _hourWhy.Length);
            Array.Clear(_hourRule, 0, _hourRule.Length);
            Array.Clear(_ownRule, 0, _ownRule.Length);
            _ownSlow = _ownFailed = _ownMended = 0;
        }

        /// <summary>
        /// The hour's line, as "RLO Texts this hour (day 12, 15:00): 42 line(s) shown: your own AI (LM Studio) 18 (43%), the pack
        /// 20 (48%), the written line 4 (10%: slow 3; refused 1: Number 1). Your own AI answered 23 of 25: ..."; null with
        /// nothing a model could have worded this hour. <paramref name="service"/> names your own AI, null while it is off. Starts the next hour.
        /// </summary>
        public string Hourly(string when, string service)
        {
            int shown = _hourShown[OwnAi] + _hourShown[ThePack] + _hourShown[Written];
            int refused = Sum(_ownRule, 1);
            int answered = _ownRule[0] + refused;
            int asked = answered + _ownSlow + _ownFailed;
            if (asked == 0 && _hourWhy[(int)TextShownWhy.Off] + _hourWhy[(int)TextShownWhy.NoPack] == shown)
            {
                ClearHour();
                return null;   // nothing this hour, or RLO Texts off or without a pack: no line
            }
            var b = new StringBuilder(320);
            b.Append("RLO Texts this hour").Append(when != null ? " (" + when + ")" : string.Empty).Append(": ").Append(shown.ToString(Inv)).Append(" line(s) shown: ");
            if (service == null && _hourShown[OwnAi] == 0)
            {
                b.Append("your own AI off");
            }
            else
            {
                b.Append(service ?? TextsHub.ServiceTally).Append(' ').Append(_hourShown[OwnAi].ToString(Inv)).Append(" (").Append(Share(_hourShown[OwnAi], shown)).Append(')');
            }
            b.Append(", the pack ").Append(_hourShown[ThePack].ToString(Inv)).Append(" (").Append(Share(_hourShown[ThePack], shown)).Append(')');
            b.Append(", the written line ").Append(_hourShown[Written].ToString(Inv)).Append(" (").Append(Share(_hourShown[Written], shown));
            bool first = true;
            for (int k = 1; k < Whys; k++)
            {
                if (_hourWhy[k] == 0)
                {
                    continue;
                }
                b.Append(first ? ": " : "; ").Append(Name((TextShownWhy)k)).Append(' ').Append(_hourWhy[k].ToString(Inv));
                first = false;
                if (k == (int)TextShownWhy.Refused && Sum(_hourRule, 1) > 0)
                {
                    Rules(_hourRule, b.Append(": "));
                }
            }
            b.Append(").");
            if (asked > 0)
            {
                b.Append(" Your own AI answered ").Append(answered.ToString(Inv)).Append(" of ").Append(asked.ToString(Inv)).Append(" asked: ")
                    .Append(_ownRule[0].ToString(Inv)).Append(" passed the check");
                if (_ownMended > 0)
                {
                    b.Append(" (").Append(_ownMended.ToString(Inv)).Append(" mended first: only the first line kept, \"!\" or a dash, sentence starts made capitals, or cut to a whole sentence)");
                }
                b.Append(", ").Append(refused.ToString(Inv)).Append(" refused");
                if (refused > 0)
                {
                    Rules(_ownRule, b.Append(" ("));
                    b.Append(')');
                }
                b.Append(", missed ").Append((_ownSlow + _ownFailed).ToString(Inv)).Append(" (slow ").Append(_ownSlow.ToString(Inv)).Append(", failed ")
                    .Append(_ownFailed.ToString(Inv)).Append(").");
                if (refused + _ownSlow + _ownFailed > 0)
                {
                    b.Append(" What it did not word went to the pack, else the written line.");
                }
            }
            ClearHour();
            return b.ToString();
        }

        private static string Share(int n, int all) => (all > 0 ? (n * 200 + all) / (2 * all) : 0).ToString(Inv) + "%";

        // "Long 2, Number 1" for the rules counted.
        private static void Rules(int[] rule, StringBuilder b)
        {
            bool first = true;
            for (int v = 1; v < rule.Length; v++)
            {
                if (rule[v] > 0)
                {
                    b.Append(first ? string.Empty : ", ").Append(((TextVerdict)v).ToString()).Append(' ').Append(rule[v].ToString(Inv));
                    first = false;
                }
            }
        }
    }
}
