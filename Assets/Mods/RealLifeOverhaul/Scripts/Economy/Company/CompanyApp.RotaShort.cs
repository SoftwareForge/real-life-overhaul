using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The short forms of the Rota page's cells ("6 of 10-30 h", "Not needed", "Not enough work"); the whole sentences
    /// (CompanyApp.Rota.cs) stand in the box: a person's in their details, a plan's in the summary.
    /// </summary>
    public sealed partial class CompanyApp
    {
        // An hours ask, short: "10-30 h", "10+ h", "up to 30 h"; null for none.
        private static string RotaAsksHours(int least, int most)
        {
            bool top = most > 0 && most != int.MaxValue;
            return least > 0 && top ? CompanyText.T("reallife_rota_short_ask_range", "least", least.ToString(), "most", most.ToString())
                : least > 0 ? CompanyText.T("reallife_rota_short_ask_least", "least", least.ToString())
                : top ? CompanyText.T("reallife_rota_short_ask_most", "most", most.ToString()) : null;
        }

        // What somebody asks for, short: "10-30 h, 2 days off, barred hours".
        private static string RotaAsksShort(RotaWorker worker) => RotaAsksShortOrNull(worker) ?? CompanyText.T("reallife_rota_asks_any");

        // The same, null when no demand has short words.
        private static string RotaAsksShortOrNull(RotaWorker worker)
        {
            string words = null;
            for (int i = 0; i < worker.Demands.Length; i++)
            {
                RotaDemand d = worker.Demands[i];
                string one = d.Kind == RotaDemandKind.Hours ? RotaAsksHours(d.A, d.B > 0 ? d.B : int.MaxValue)
                    : d.Kind == RotaDemandKind.Days ? CompanyText.T("reallife_rota_short_ask_days", "count", d.A.ToString())
                    : d.Kind == RotaDemandKind.FreeDays ? CompanyText.T("reallife_rota_short_ask_free", "count", RotaBrief.Count((uint)(d.Mask & 0x7FUL)).ToString())
                    : d.Kind == RotaDemandKind.NoHours ? CompanyText.T("reallife_rota_short_ask_not") : null;
                words = one == null ? words : words == null ? one : words + ", " + one;
            }
            return words;
        }

        // Somebody's hours in a rung against their ask, short; the tone as the long words give it (RotaRange).
        private static string RotaRangeShort(RotaSheet sheet, RotaRung r, int w, out CellTone tone)
        {
            int kind = RotaBrief.Range(r, sheet.Problem.Worker[w], w, sheet.Fixed, out int hours, out int least, out int most);
            tone = kind == RotaBrief.RangeIn && hours > 0 ? TableRow.Green
                : kind == RotaBrief.RangeOut || kind == RotaBrief.RangeUnneeded || kind == RotaBrief.RangeNoRoom ? TableRow.Red : TableRow.Plain;
            switch (kind)
            {
                case RotaBrief.RangeUnneeded:
                    return CompanyText.T("reallife_rota_short_not_needed");
                case RotaBrief.RangeNoRoom:
                    return CompanyText.T("reallife_rota_short_no_room");
                case RotaBrief.RangeIn:
                case RotaBrief.RangeOut:
                    return CompanyText.T("reallife_rota_short_range", "hours", hours.ToString(), "asks", RotaAsksHours(least, most));
                default:
                    return CompanyText.T("reallife_rota_plan_person", "hours", hours.ToString(), "now", RotaHoursOf(sheet.Ladder.Rungs[0], w).ToString());
            }
        }

        // Whether a rung meets somebody's demands, short: "Every demand met", "Not enough work".
        private static string RotaDemandShort(RotaSheet sheet, RotaRung r, int w)
        {
            if (w < sheet.Fixed.Length && sheet.Fixed[w])
            {
                return string.Empty;
            }
            int why = RotaBrief.UnmetReason(r.Plan, w);
            if (why < 0)
            {
                return CompanyText.T(sheet.Problem.Worker[w].Demands.Length > 0 ? "reallife_rota_demands_met" : "reallife_rota_demands_none");
            }
            return CompanyText.T(why == (int)RotaReason.Short ? "reallife_rota_short_unmet_short"
                : why == (int)RotaReason.NoStation ? "reallife_rota_short_unmet_station" : "reallife_rota_short_unmet_needed");
        }

        /// <summary>What a rung needs, short, for the plans' column: "New rota · 1 without hours". The sentence is in the summary.</summary>
        internal static string RotaNeedsShort(RotaSheet sheet, RotaRung r)
        {
            string needs = r.Kind == RotaRungKind.AsItIs ? CompanyText.T("reallife_rota_short_needs_now")
                : r.Kind == RotaRungKind.Best
                    ? CompanyText.T(r.Source == 0 ? "reallife_rota_short_needs_same" : r.Source == 1 ? "reallife_rota_short_needs_rota" : "reallife_rota_short_needs_hours")
                : CompanyText.T("reallife_rota_short_needs_hire", "who", RotaGame.GroupSkill(sheet, r.Hires > 0 ? r.Hire[r.Hires - 1] : -1));
            string more = r.Left.Count > 0 ? CompanyText.T("reallife_rota_short_left", "count", r.Left.Count.ToString())
                : r.Out > 0 ? CompanyText.T("reallife_rota_short_outside", "count", r.Out.ToString()) : null;
            return more == null ? needs : needs + StaffSurveyStatus.Join + more;
        }
    }
}
