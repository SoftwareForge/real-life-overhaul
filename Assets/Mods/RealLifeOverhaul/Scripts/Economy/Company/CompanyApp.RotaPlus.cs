using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The Rota page's honest plus: what a plan adds only by filling shifts nobody works is said as a gap to fill, never as a gain
    /// (RotaPlus), and after somebody left, what that did to the best week (RotaPast). And the people the business does better
    /// without (the ladder's Let go phase), as rows of the summary and a line in their own box.
    /// </summary>
    public sealed partial class CompanyApp
    {
        private readonly List<int> _rotaLet = new List<int>(RotaLadder.LetMost);   // the people the rows name, for their buttons

        // What rung `index` adds, the first against the week as it is (its gap apart), the others against the one before.
        private static RotaPlus RotaPlusOf(RotaSheet sheet, int index, RotaPast past)
        {
            RotaLadderResult l = sheet.Ladder;
            return index == 1 && sheet.Shop.HasCustomers ? RotaPlus.Of(l, l.Rungs[1], past) : new RotaPlus { Gain = l.Rungs[index].Gain };
        }

        // The table's Gain cell of a rung: the first against the week as it is, the others against the one before.
        private void RotaGainCell(TableRow row, RotaSheet sheet, int i)
        {
            RotaRung r = sheet.Ladder.Rungs[i];
            if (i == 0)
            {
                row.Set(4, string.Empty);
                return;
            }
            RotaPast past = _director.RotaPastOf(sheet);
            RotaPlus plus = RotaPlusOf(sheet, i, past);
            string gain = RotaGainWords(sheet, i, past)
                ?? CompanyText.T(r.ForGuard ? "reallife_rota_plan_guard" : r.ForClean ? "reallife_rota_plan_clean" : "reallife_rota_plan_gain_none");
            row.Set(4, gain, plus.Fills && !plus.Gains ? TableRow.Yellow : r.Gain > 0 ? TableRow.Green : TableRow.Plain);
        }

        /// <summary>What a rung adds, in a cell's words: the real gain, else the gap it fills; null for nothing.</summary>
        internal static string RotaGainWords(RotaSheet sheet, int i, RotaPast past)
        {
            if (i <= 0 || sheet.Ladder.Rungs[i].Gain <= 0)
            {
                return null;
            }
            RotaPlus plus = RotaPlusOf(sheet, i, past);
            return plus.Fills && !plus.Gains ? CompanyText.T("reallife_rota_plan_fills", "amount", RotaMoney(plus.Gap))
                : CompanyText.T("reallife_rota_plan_gain", "amount", RotaMoney(plus.Fills ? plus.Gain : sheet.Ladder.Rungs[i].Gain));
        }

        /// <summary>The advice in one text for the kit's face: the gap and what comes on top where there is one, else <paramref name="usual"/>; then what a departure did.</summary>
        internal static string RotaAdviceNote(RotaSheet sheet, RotaPast past, string usual)
        {
            string note = RotaGapWords(sheet, past, out string gap, out string gain) ? gain == null ? gap : gap + " " + gain : usual;
            string left = RotaPastWords(sheet, past, out _);
            return left == null ? note : note + " " + left;
        }

        /// <summary>The advice where the advised plan fills shifts nobody works: the gap, then what it brings beyond it (null for nothing). False where there is no gap.</summary>
        internal static bool RotaGapWords(RotaSheet sheet, RotaPast past, out string gap, out string gain)
        {
            RotaLadderResult l = sheet.Ladder;
            gap = gain = null;
            if (l.Count < 2 || l.Recommended == 0 || !sheet.Shop.HasCustomers)
            {
                return false;
            }
            RotaPlus plus = RotaPlus.Of(l, l.Rungs[l.Recommended], past);
            if (!plus.Fills)
            {
                return false;
            }
            gap = CompanyText.T("reallife_rota_gap_advice", "plan", RotaPlanName(sheet, l.Rungs[l.Recommended]), "amount", RotaMoney(plus.Gap));
            gain = plus.Gains ? CompanyText.T("reallife_rota_gap_more", "amount", RotaMoney(plus.Gain)) : null;
            return true;
        }

        /// <summary>What it did to the best week that somebody left; null where nobody did lately.</summary>
        internal static string RotaPastWords(RotaSheet sheet, RotaPast past, out CellTone tone)
        {
            tone = CellTone.Plain;
            if (past == null || sheet.Ladder.Count < 2 || !sheet.Shop.HasCustomers)
            {
                return null;
            }
            long more = sheet.Ladder.Rungs[1].Sum.Net - past.Best;
            bool same = System.Math.Abs(more) < RotaLadder.GainLeast;
            tone = same ? CellTone.Plain : more > 0 ? CellTone.Green : CellTone.Yellow;
            return CompanyText.T(same ? "reallife_rota_past_same" : more > 0 ? "reallife_rota_past_more" : "reallife_rota_past_less",
                "names", string.Join(", ", past.Names), "amount", RotaMoney(System.Math.Abs(more)));
        }

        // The advice's lines where there is a gap; false where the usual line is to be written.
        private bool RotaGapAdvice(InfoBox box, RotaSheet sheet)
        {
            if (!RotaGapWords(sheet, _director.RotaPastOf(sheet), out string gap, out string gain))
            {
                return false;
            }
            box.Line(gap, CellTone.Yellow);
            if (gain != null)
            {
                box.Line(gain, CellTone.Green);
            }
            return true;
        }

        private void RotaPastLine(InfoBox box, RotaSheet sheet)
        {
            string words = RotaPastWords(sheet, _director.RotaPastOf(sheet), out CellTone tone);
            if (words != null)
            {
                box.Line(words, tone);
            }
        }

        // A plan's own page: what it adds to the plan before it, the part that only fills shifts said apart.
        private void RotaGainLines(InfoBox box, RotaSheet sheet, int index)
        {
            RotaLadderResult l = sheet.Ladder;
            RotaRung r = l.Rungs[index];
            RotaPlus plus = RotaPlusOf(sheet, index, _director.RotaPastOf(sheet));
            if (plus.Fills)
            {
                box.Line(CompanyText.T("reallife_rota_gap_fills", "amount", RotaMoney(plus.Gap)), CellTone.Yellow);
                if (plus.Gains)
                {
                    box.Line(CompanyText.T("reallife_rota_gap_more", "amount", RotaMoney(plus.Gain)), CellTone.Green);
                }
                return;
            }
            box.Line(r.Gain > 0 ? CompanyText.T("reallife_rota_sum_gain", "amount", RotaMoney(r.Gain), "plan", RotaPlanName(sheet, l.Rungs[index - 1]))
                : CompanyText.T("reallife_rota_plan_gain_none"), r.Gain > 0 ? CellTone.Green : CellTone.Plain);
        }

        // The people the week does better without, in the order they would go; only on the recommended plan, as the swaps.
        private void RotaLetRows(InfoBox box, Transform card, RotaSheet sheet, int index, bool onPlan)
        {
            RotaLadderResult l = sheet.Ladder;
            int count = RotaBrief.LetCount(l, index);
            _rotaLet.Clear();
            for (int i = 0; i < count && RotaReplaceWho(sheet, l.Lets[i].Worker); i++)   // a later one counts on those before
            {
                string line = RotaLetLine(sheet, l.Lets[i]);
                if (i == 0)
                {
                    box.Row("reallife_rota_brief_let", line, CellTone.Yellow);
                }
                else
                {
                    box.RowWords(string.Empty, line, CellTone.Yellow);
                }
                _rotaLet.Add(l.Lets[i].Worker);
            }
            RotaNames(box, card, sheet, _rotaLet, index, onPlan);
            if (_rotaLet.Count > 0)
            {
                box.Note(CompanyText.T(_rotaLet.Count > 1 ? "reallife_rota_brief_let_notes" : "reallife_rota_brief_let_note"));
            }
        }

        /// <summary>"Neil Bruno +$420/wk: works 35 h, nobody needed in their place".</summary>
        internal static string RotaLetLine(RotaSheet sheet, RotaLet let)
        {
            string who = CompanyText.T("reallife_rota_sv_replace", "name", RotaGame.WorkerName(sheet.Workers[let.Worker]), "amount", RotaMoney(let.Gain));
            return CompanyText.T("reallife_rota_brief_let_line", "who", who, "hours", let.Hours.ToString());
        }

        // The person's own line, when the week does better without them.
        private void RotaLetPerson(InfoBox box, RotaSheet sheet, int index, int w)
        {
            int at = RotaBrief.LetOf(sheet.Ladder, index, w);
            if (at < 0)
            {
                return;
            }
            string before = null;
            for (int i = 0; i < at; i++)
            {
                if (!RotaReplaceWho(sheet, sheet.Ladder.Lets[i].Worker))
                {
                    return;
                }
                string name = RotaGame.WorkerName(sheet.Workers[sheet.Ladder.Lets[i].Worker]);
                before = before == null ? name : before + ", " + name;
            }
            string amount = RotaMoney(sheet.Ladder.Lets[at].Gain);
            box.Line(before == null ? CompanyText.T("reallife_rota_brief_let_person", "amount", amount)
                : CompanyText.T("reallife_rota_brief_let_person_after", "amount", amount, "names", before), CellTone.Yellow);
        }
    }
}
