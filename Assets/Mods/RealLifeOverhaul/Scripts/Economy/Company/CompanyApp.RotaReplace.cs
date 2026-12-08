using System.Collections.Generic;
using Entities;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The Rota page's Replace rows (a row per swap of the ladder: who, what it adds a week, the wishes that cost and the stand-in's role)
    /// and the same line in a person's box. Only on the recommended plan, whose week the figures are measured against.
    /// </summary>
    public sealed partial class CompanyApp
    {
        private readonly List<int> _rotaReplace = new List<int>(3);   // the people the rows name, for their buttons

        // The ladder's swaps as rows after No hours; the first has the label, the others stand under it. Nothing when there is none.
        private void RotaReplaceRows(InfoBox box, Transform card, RotaSheet sheet, int index, bool onPlan)
        {
            RotaLadderResult l = sheet.Ladder;
            int count = RotaBrief.ReplaceCount(l, index);
            _rotaReplace.Clear();
            for (int i = 0; i < count; i++)
            {
                if (!RotaReplaceWho(sheet, l.Swaps[i].Worker))
                {
                    continue;
                }
                string line = RotaReplaceLine(sheet, l.Swaps[i]);
                if (_rotaReplace.Count == 0)
                {
                    box.Row("reallife_rota_brief_replace", line);
                }
                else
                {
                    box.RowWords(string.Empty, line);
                }
                _rotaReplace.Add(l.Swaps[i].Worker);
            }
            RotaNames(box, card, sheet, _rotaReplace, index, onPlan);
        }

        // Somebody still on the sheet and not fixed (a fixed person is never a swap; the roster may have moved since the ladder ran).
        private static bool RotaReplaceWho(RotaSheet sheet, int w)
        {
            return !(w < 0 || w >= sheet.Workers.Count || w >= sheet.Problem.Workers || (w < sheet.Fixed.Length && sheet.Fixed[w]));
        }

        // "Margaret Louis +$420/wk: asks 10-20 h, 2 days off; a full-time Cashier in their place".
        private string RotaReplaceLine(RotaSheet sheet, RotaSwap swap)
        {
            string who = CompanyText.T("reallife_rota_sv_replace", "name", RotaGame.WorkerName(sheet.Workers[swap.Worker]), "amount", RotaMoney(swap.Gain));
            return CompanyText.T(swap.StandInHours > 0 ? "reallife_rota_brief_replace_line" : "reallife_rota_brief_replace_empty", "who", who,
                "asks", RotaReplaceAsks(sheet.Problem.Worker[swap.Worker]), "role", RotaGame.GroupSkill(sheet, swap.Group));
        }

        // The person's own line, when they are one of the page's swaps.
        private void RotaReplacePerson(InfoBox box, RotaSheet sheet, int index, int w)
        {
            int at = RotaBrief.SwapOf(sheet.Ladder, index, w);
            if (at < 0)
            {
                return;
            }
            RotaSwap swap = sheet.Ladder.Swaps[at];
            string text = CompanyText.T(swap.StandInHours > 0 ? "reallife_rota_brief_replace_person" : "reallife_rota_brief_replace_person_empty",
                "amount", RotaMoney(swap.Gain), "asks", RotaReplaceAsks(sheet.Problem.Worker[w]), "role", RotaGame.GroupSkill(sheet, swap.Group));
            box.Line(text);
        }

        // The wishes that cost, in the people rows' words; wishes those have none for (a shift kind, a station) get words of their own.
        private static string RotaReplaceAsks(RotaWorker worker)
        {
            string asks = RotaAsksShort(worker);
            return asks == CompanyText.T("reallife_rota_asks_any") ? CompanyText.T("reallife_rota_brief_replace_wishes") : asks;
        }
    }
}
