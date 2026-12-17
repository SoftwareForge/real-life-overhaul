using System.Collections.Generic;
using Entities;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The Rota page's summary of a plan at the head of the box (Missing, Not needed, No hours, Plan; RotaBrief), the people's rows in
    /// short cells, and a person picked: their details in the box instead, with a link to them (.RotaLink).
    /// </summary>
    public sealed partial class CompanyApp
    {
        private const int RotaBriefNames = 6;   // people of a summary row given a button each
        private static readonly string[] RotaDoKeys =   // by RotaBrief.Does
        {
            "reallife_rota_brief_do_now", "reallife_rota_brief_do_same", "reallife_rota_brief_do_fill", "reallife_rota_brief_do_use",
            "reallife_rota_brief_do_hours", "reallife_rota_brief_do_hire", "reallife_rota_brief_do_none"
        };
        private readonly List<RotaShortage> _rotaShort = new List<RotaShortage>(4);
        private readonly List<int> _rotaUnneeded = new List<int>(4);
        private readonly List<int> _rotaNoHours = new List<int>(4);
        private readonly List<int> _rotaIdle = new List<int>(2);

        // The summary of rung `index`; its names open the person on the page it is written on (a plan's, or the business's).
        private void RotaSummary(InfoBox box, RotaSheet sheet, int index, bool onPlan)
        {
            RotaLadderResult l = sheet.Ladder;
            if (index < 0 || index >= l.Count)
            {
                return;
            }
            RotaRung r = l.Rungs[index];
            string nobody = CompanyText.T("reallife_rota_brief_nobody");
            Transform card = box.Section("reallife_rota_brief_sec");
            string missing = RotaMissingWords(sheet, r);
            if (RotaBrief.FirstRow(r) == RotaBrief.FirstHire)   // what the plan takes on: no lack, so no warning colour
            {
                box.Row("reallife_rota_brief_tohire", missing ?? nobody);
            }
            else
            {
                bool warns = RotaBrief.MissingWarns(l, index);   // not where the week as it is is the advised plan: nothing does better
                box.Row("reallife_rota_brief_missing", missing ?? nobody, missing == null ? CellTone.Green : warns ? CellTone.Yellow : CellTone.Plain);
                if (missing != null && !warns)
                {
                    box.Note(CompanyText.T("reallife_rota_brief_no_better"));
                }
            }
            int pays = RotaBrief.HirePaysMore(l, index);
            if (pays >= 0)
            {
                box.Note(CompanyText.T("reallife_rota_brief_pays_more", "plan", RotaPlanName(sheet, l.Rungs[pays])));
            }
            string unneeded = RotaUnneededWords(sheet, r);
            box.Row("reallife_rota_brief_unneeded", unneeded ?? nobody, unneeded != null ? CellTone.Yellow : CellTone.Green);
            RotaNames(box, card, sheet, _rotaUnneeded, index, onPlan);
            string noHours = RotaNoHoursWords(sheet, r);
            if (noHours != null)   // no Nobody row: only when somebody's hours fit no open hour
            {
                box.Row("reallife_rota_brief_nohours", noHours, CellTone.Yellow);
                RotaNames(box, card, sheet, _rotaNoHours, index, onPlan);
            }
            string idle = index > 0 ? RotaIdleWords(sheet, r) : null;
            if (idle != null)   // somebody hired and not on the rota yet, whom this plan gives hours
            {
                box.Row("reallife_rota_brief_idle", idle, CellTone.Yellow);
                RotaNames(box, card, sheet, _rotaIdle, index, onPlan);
            }
            RotaLetRows(box, card, sheet, index, onPlan);
            RotaReplaceRows(box, card, sheet, index, onPlan);
            RotaDemandRow(box, sheet, index);
            RotaCleanRow(box, r);
            string does = CompanyText.T(RotaDoKeys[RotaBrief.Does(r, sheet.Workers.Count)]);
            box.Row("reallife_rota_brief_plan", CompanyText.T("reallife_rota_brief_covered", "covered", r.Plan.CoveredHours.ToString(),
                "wanted", r.Plan.WantedHours.ToString(), "does", does));
            box.Note(RotaNeedsLine(sheet, r));
        }

        // A row's people, a button each that opens them on the page the summary is written on; past six the rest are said.
        private void RotaNames(InfoBox box, Transform card, RotaSheet sheet, List<int> who, int index, bool onPlan)
        {
            if (who.Count == 0)
            {
                return;
            }
            string place = sheet.Place.Place;
            Transform names = box.ButtonRow(card);
            for (int i = 0; i < who.Count && i < RotaBriefNames; i++)
            {
                int w = who[i];
                string pick = onPlan ? RotaBrief.PersonIn(place, index, RotaIdOf(sheet, w)) : RotaBrief.Person(place, RotaIdOf(sheet, w));
                InfoBox.Button(names, InfoBox.Additional, RotaGame.WorkerName(sheet.Workers[w]), () => RotaGo(pick));
            }
            if (who.Count > RotaBriefNames)
            {
                box.Note(CompanyText.T("reallife_rota_brief_more", "count", (who.Count - RotaBriefNames).ToString()));   // the rest from the table's rows
            }
        }

        private void RotaGo(string pick)
        {
            _pick = pick;
            _table.ClearSelection();
            Refresh();
        }

        // "1 Cashier for 32 h; 1 Cleaner for 8 h" for a hire rung, "6 h" in sum for the week as it is; null for none.
        private string RotaMissingWords(RotaSheet sheet, RotaRung r)
        {
            int open = RotaBrief.Missing(r, sheet.Workers.Count, sheet.Shop.Groups, _rotaShort);
            RotaBrief.MergeByName(_rotaShort, g => RotaGame.GroupSkill(sheet, g));   // one line a profession, as the list's Hire
            string words = null;
            for (int i = 0; i < _rotaShort.Count; i++)
            {
                RotaShortage s = _rotaShort[i];
                words = RotaJoin(words, CompanyText.T(s.Part == s.Hires ? "reallife_rota_brief_hire_part" : "reallife_rota_brief_hire", "count", s.Hires.ToString(),
                    "job", RotaGame.GroupSkill(sheet, s.Group),
                    "hours", s.HireHours.ToString()));
            }
            return open > 0 ? RotaJoin(words, CompanyText.T("reallife_rota_brief_open_all", "hours", open.ToString())) : words;
        }

        // "Neil Bruno: 0 h, asks 10-30 h"; null for nobody. Keeps who they are for the names' buttons.
        private string RotaUnneededWords(RotaSheet sheet, RotaRung r)
        {
            _rotaUnneeded.Clear();
            string words = null;
            for (int w = 0; w < sheet.Workers.Count && w < sheet.Problem.Workers; w++)
            {
                if (!RotaBrief.NotNeeded(r, w, sheet.Fixed))
                {
                    continue;
                }
                _rotaUnneeded.Add(w);
                RotaFit.Range(sheet.Problem.Worker[w], out int least, out int most);
                string asks = RotaAsksHours(least, most), name = RotaGame.WorkerName(sheet.Workers[w]), hours = RotaBrief.HoursOf(r, w).ToString();
                words = RotaJoin(words, asks != null ? CompanyText.T("reallife_rota_brief_person", "name", name, "hours", hours, "asks", asks)
                    : CompanyText.T("reallife_rota_brief_person_any", "name", name, "hours", hours));
            }
            return words;
        }

        // "Neil Bruno: 0 of 10-30 h, their hours don't fit the opening"; null for nobody. Keeps who they are for the buttons.
        private string RotaNoHoursWords(RotaSheet sheet, RotaRung r)
        {
            _rotaNoHours.Clear();
            string words = null;
            for (int w = 0; w < sheet.Workers.Count && w < sheet.Problem.Workers; w++)
            {
                if (!RotaBrief.NoHours(r, w, sheet.Fixed))
                {
                    continue;
                }
                _rotaNoHours.Add(w);
                RotaFit.Range(sheet.Problem.Worker[w], out int least, out int most);
                string asks = RotaAsksHours(least, most), name = RotaGame.WorkerName(sheet.Workers[w]), hours = RotaBrief.HoursOf(r, w).ToString();
                words = RotaJoin(words, asks != null ? CompanyText.T("reallife_rota_brief_nohours_person", "name", name, "hours", hours, "asks", asks)
                    : CompanyText.T("reallife_rota_brief_nohours_any", "name", name, "hours", hours));
            }
            return words;
        }

        // "Neil Bruno: 40 h" for each person not left as they are with no hours in the rota as it is and hours in the rung; null for nobody.
        private string RotaIdleWords(RotaSheet sheet, RotaRung r)
        {
            _rotaIdle.Clear();
            RotaRung now = sheet.Ladder.Rungs[0];
            string words = null;
            for (int w = 0; w < sheet.Workers.Count && w < sheet.Problem.Workers; w++)
            {
                bool kept = w < sheet.Fixed.Length && sheet.Fixed[w];
                if (kept || RotaBrief.HoursOf(now, w) > 0 || RotaBrief.HoursOf(r, w) <= 0)
                {
                    continue;
                }
                _rotaIdle.Add(w);
                words = RotaJoin(words, CompanyText.T("reallife_rota_brief_person_any", "name", RotaGame.WorkerName(sheet.Workers[w]), "hours", RotaBrief.HoursOf(r, w).ToString()));
            }
            return words;
        }

        // Cleaning against what the dirt needs (RotaRung.CleanNeed): enough, or the hours left undone in warning colour; a hire
        // advised for it alone says so. Nothing where the business needs no cleaning of its own.
        private static void RotaCleanRow(InfoBox box, RotaRung r)
        {
            if (r.CleanLow >= 0)
            {
                RotaFloorRow(box, r);
                return;
            }
            if (r.CleanNeed <= 0)
            {
                return;
            }
            string need = r.CleanNeed.ToString();
            if (r.CleanShort > 0)
            {
                box.Row("reallife_rota_brief_clean", CompanyText.T("reallife_rota_brief_clean_short", "hours", r.CleanShort.ToString(), "need", need), CellTone.Yellow);
            }
            else
            {
                box.Row("reallife_rota_brief_clean", CompanyText.T("reallife_rota_brief_clean_ok", "need", need), CellTone.Green);
            }
            if (r.ForClean)
            {
                box.Note(CompanyText.T("reallife_rota_brief_clean_hire"));
            }
        }

        // The same where the floor is known spot by spot: how clean the plan keeps it in its open hours, red where a fire inspection
        // would fail too.
        private static void RotaFloorRow(InfoBox box, RotaRung r)
        {
            string low = r.CleanLow.ToString();
            if (r.CleanShort > 0)
            {
                box.Row("reallife_rota_brief_clean", CompanyText.T("reallife_rota_brief_floor_short", "hours", r.CleanShort.ToString(), "low", low, "least", RotaDirt.Least.ToString()),
                    r.CleanLow < BusinessCatalogue.FirePass ? CellTone.Red : CellTone.Yellow);
            }
            else
            {
                box.Row("reallife_rota_brief_clean", CompanyText.T("reallife_rota_brief_floor_ok", "low", low), CellTone.Green);
            }
            if (r.ForClean)
            {
                box.Note(CompanyText.T("reallife_rota_brief_clean_hire"));
            }
        }

        // A worker's employee id, the person picks' key: an index shifts when somebody before them leaves.
        private static string RotaIdOf(RotaSheet sheet, int w) => w >= 0 && w < sheet.Workers.Count && sheet.Workers[w] != null ? sheet.Workers[w].id ?? string.Empty : string.Empty;

        /// <summary>The worker now with a picked employee id; -1 when nobody has it.</summary>
        private static int RotaWorkerOf(RotaSheet sheet, string id) =>
            RotaBrief.WorkerOf(System.Math.Min(sheet.Workers.Count, sheet.Problem.Workers), w => sheet.Workers[w] != null ? sheet.Workers[w].id : null, id);

        private static string RotaJoin(string words, string more) => words == null ? more : words + "; " + more;

        // A person picked: their details in rung `index`, every text whole, their hours by day and the link to them. False for a
        // pick no longer there (the staff changed): the page's own box then.
        private bool RotaPerson(InfoBox box, RotaSheet sheet, int index, int w)
        {
            RotaLadderResult l = sheet.Ladder;
            if (w < 0 || w >= sheet.Workers.Count || w >= sheet.Problem.Workers || index < 0 || index >= l.Count)
            {
                return false;
            }
            RotaRung r = l.Rungs[index];
            EmployeeInstance who = sheet.Workers[w];
            RotaWorker worker = sheet.Problem.Worker[w];
            bool fixedHere = w < sheet.Fixed.Length && sheet.Fixed[w];
            box.Title(RotaGame.WorkerName(who));
            box.Subtitle(RotaPlanName(sheet, r));
            string chip = RotaRangeShort(sheet, r, w, out CellTone chipTone);
            box.Chip(chip, chipTone);
            box.Section("reallife_rota_brief_sec_person");
            box.Row("reallife_rota_brief_skills", RotaGame.Skills(who));
            box.Row("reallife_rota_brief_wage", CompanyText.T("reallife_rota_person_wage", "wage", CompanyText.Wage(worker.Wage)));
            box.Row("reallife_rota_brief_asks", fixedHere ? CompanyText.T("reallife_rota_person_fixed") : RotaAsks(worker));
            box.Row("reallife_rota_brief_hours", CompanyText.T("reallife_rota_plan_person", "hours", RotaHoursOf(r, w).ToString(), "now", RotaHoursOf(l.Rungs[0], w).ToString()));
            box.Section("reallife_rota_brief_sec_why");
            string range = RotaRange(sheet, r, w, out CellTone tone);
            if (range != null)
            {
                box.Line(range, tone);
            }
            else if (RotaBrief.NotNeeded(r, w, sheet.Fixed))
            {
                box.Line(CompanyText.T("reallife_rota_brief_unneeded_line"), CellTone.Red);
            }
            RotaLetPerson(box, sheet, index, w);
            RotaReplacePerson(box, sheet, index, w);
            if (fixedHere)
            {
                box.Line(CompanyText.T("reallife_rota_person_fixed"));
            }
            else
            {
                box.Line(RotaDemandState(sheet, r, w), RotaBrief.UnmetReason(r.Plan, w) >= 0 ? CellTone.Yellow : CellTone.Plain);
                box.Section("reallife_rota_brief_sec_days");
                for (int d = 0; d < RotaCatalogue.Days; d++)
                {
                    uint mask = RotaBrief.DayMask(r.Plan, w, d);
                    box.RowWords(RotaDayName(d), mask == 0 ? CompanyText.T("reallife_rota_brief_day_off")
                        : CompanyText.T("reallife_rota_brief_day", "hours", RotaMaskWords(mask), "count", RotaBrief.Count(mask).ToString()));
                }
            }
            string id = who != null ? who.id : null, back = RotaBrief.BackOf(_pick) ?? "rota:" + sheet.Place.Place;
            bool employed = RotaEmployed(id) != null;
            if (!employed)
            {
                box.Note(CompanyText.T("reallife_rota_brief_gone"));
            }
            var buttons = box.ButtonRow();
            if (employed)
            {
                InfoBox.Button(buttons, InfoBox.Positive, "reallife_rota_brief_open_person", () => RotaOpenPerson(id));
            }
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_co_back", () => RotaGo(back));
            return true;
        }

        // A day's hours as runs of time: "9:00 to 13:00, 15:00 to 19:00".
        private static string RotaMaskWords(uint mask)
        {
            string words = null;
            for (int h = 0; h < RotaCatalogue.Hours;)
            {
                if (((mask >> h) & 1u) == 0)
                {
                    h++;
                    continue;
                }
                int from = h;
                while (h < RotaCatalogue.Hours && ((mask >> h) & 1u) != 0)
                {
                    h++;
                }
                string run = CompanyText.T("reallife_rota_from_to", "from", RotaHour(from), "to", RotaHour(h));
                words = words == null ? run : words + ", " + run;
            }
            return words ?? string.Empty;
        }

        // The people of the business in rung `index` (the advised one on the business's page), in short cells; each opens in the box.
        private void RotaYourPeople(RotaSheet sheet, int index, ref string selected)
        {
            if (sheet.Workers.Count == 0)
            {
                return;
            }
            RotaRung plan = sheet.Ladder.Rungs[index];
            string place = sheet.Place.Place;
            Say("yours", CompanyText.T("reallife_rota_head_your_people"));
            for (int w = 0; w < sheet.Workers.Count && w < sheet.Problem.Workers; w++)
            {
                EmployeeInstance who = sheet.Workers[w];
                string id = RotaBrief.Person(place, RotaIdOf(sheet, w));
                TableRow row = Row(id);
                row.Pick = true;
                selected = id == _pick ? id : selected;
                bool unmet = RotaBrief.UnmetReason(plan.Plan, w) >= 0;
                row.Set(0, RotaGame.WorkerName(who));
                row.Set(1, RotaGame.Skills(who));
                row.Set(2, CompanyText.T("reallife_rota_person_wage", "wage", CompanyText.Wage(sheet.Problem.Worker[w].Wage)));
                row.Set(3, w < sheet.Fixed.Length && sheet.Fixed[w] ? CompanyText.T("reallife_rota_person_fixed") : RotaAsksShort(sheet.Problem.Worker[w]));
                string range = RotaRangeShort(sheet, plan, w, out CellTone tone);
                row.Set(4, range, tone);
                row.Set(5, RotaDemandShort(sheet, plan, w), unmet ? TableRow.Yellow : TableRow.Plain);
            }
        }
    }
}
