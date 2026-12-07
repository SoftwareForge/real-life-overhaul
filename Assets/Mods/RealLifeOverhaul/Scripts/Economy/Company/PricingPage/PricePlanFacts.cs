using System;
using System.Collections.Generic;
using Buildings.Office.Headquarters;
using Entities;
using Extensions;
using Helpers;
using UI.Smartphone.Apps.BizMan.PricingManagers;
using UnityEngine;
using BizOpsRules = RealLifeOverhaul.Ui.BizOpsRules;
using UiText = RealLifeOverhaul.Ui.UiText;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// A pricing plan's facts, as both interfaces show them (the kit's plan page, BizManScreen.Managers, and the game's own page's
    /// strategy window, <see cref="PricingStrategyPage"/>): its shops (the player's in its neighbourhood the game's pricing manager
    /// prices, as its own plan finds them), its next reprice, how its prices stand today against their cost and the rivals, and what
    /// its shops took and made yesterday against the day before, by the game's own daily statements. Reads the save and the plan's
    /// goods as the game's page lists them; draws nothing. Cost: one pass over the save's buildings and its last statements, at a
    /// layout or an opening only.
    /// </summary>
    internal struct PricePlanFacts
    {
        public int Shops;
        public string Names;          // the shops' names, comma-separated
        public bool Held;             // the strategy holds the daily reprice
        public bool Unmanned;         // no pricing manager on the plan
        public int NextDay, NextHour;
        public int MarginCount, Margin;     // goods with a margin, and their mean, whole per cent
        public int AgainstCount, Against;   // goods with a rival, and their mean stand, tenths of a per cent
        public bool HasYesterday, HasDayBefore;
        public float TakingsYesterday, ProfitYesterday, TakingsDayBefore, ProfitDayBefore;

        private static readonly List<BuildingRegistration> PlanShops = new List<BuildingRegistration>(8);

        /// <summary>The plan's facts now; false with no plan or no save.</summary>
        public static bool Read(PricingManagerPlan plan, IList<PricingManagerProductModel> goods, out PricePlanFacts f)
        {
            f = default(PricePlanFacts);
            GameInstance game = SaveGameManager.Current;
            if (plan == null || game == null)
            {
                return false;
            }
            PlanShops.Clear();
            List<BuildingRegistration> all = game.BuildingRegistrations;
            string names = string.Empty;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                BuildingRegistration r = all[i];
                if (r != null && GameRegistrations.District(r) == plan.supervisedNeighborhood && PricingManagerHelper.IsManageableBusiness(r))
                {
                    names += (PlanShops.Count > 0 ? ", " : string.Empty) + r.BusinessName;
                    PlanShops.Add(r);
                }
            }
            f.Shops = PlanShops.Count;
            f.Names = names;
            CompanyDirector director = CompanyDirector.Instance;
            f.Held = director != null && director.PricePlansOn && director.PlanStrategy(plan.id).Hold;
            f.Unmanned = string.IsNullOrEmpty(plan.assignedEmployeeId);
            f.NextDay = plan.nextUpdateDay;
            f.NextHour = plan.nextUpdateHour;
            long margins = 0, against = 0;
            for (int i = 0; goods != null && i < goods.Count; i++)
            {
                PricingManagerProductModel p = goods[i];
                int price = p.CurrentPrice > 0f ? Mathf.RoundToInt(p.CurrentPrice * 100f) : 0;
                int m = PriceStrategyRules.MarginOf(price, CompanyDirector.WholesaleCents(p.Suggestion.itemName));
                int a = PriceStrategyRules.AgainstRivals(price, p.RivalsPrice > 0f ? Mathf.RoundToInt(p.RivalsPrice * 100f) : 0);
                margins += m != int.MinValue ? m : 0;
                f.MarginCount += m != int.MinValue ? 1 : 0;
                against += a != int.MinValue ? a : 0;
                f.AgainstCount += a != int.MinValue ? 1 : 0;
            }
            f.Margin = f.MarginCount > 0 ? (int)Math.Round((double)margins / f.MarginCount) : 0;
            f.Against = f.AgainstCount > 0 ? (int)Math.Round((double)against / f.AgainstCount) : 0;
            int today = TimeHelper.CurrentDay;
            f.HasYesterday = Books(game, today - 1, out f.TakingsYesterday, out f.ProfitYesterday);
            f.HasDayBefore = Books(game, today - 2, out f.TakingsDayBefore, out f.ProfitDayBefore);
            return true;
        }

        // The plan's shops' takings and profit on a day, by the game's daily statement of each; false where it has none of them.
        private static bool Books(GameInstance game, int day, out float takings, out float profit)
        {
            takings = profit = 0f;
            bool found = false;
            List<FinancialSummary> summaries = game.financialSummaries;
            for (int i = summaries != null ? summaries.Count - 1 : -1; i >= 0; i--)
            {
                FinancialSummary s = summaries[i];
                if (s == null || s.dayNumber != day || s.businessIncomeStatements == null)
                {
                    if (s != null && s.dayNumber < day)
                    {
                        break;   // the game keeps them oldest first
                    }
                    continue;
                }
                for (int b = 0; b < s.businessIncomeStatements.Count; b++)
                {
                    FinancialSummary.BusinessIncomeStatement st = s.businessIncomeStatements[b];
                    for (int k = 0; st != null && k < PlanShops.Count; k++)
                    {
                        if (st.Address == PlanShops[k].Address)
                        {
                            takings += Mathf.Max(0f, st.TotalSales);
                            profit += st.TotalProfit;
                            found = true;
                            break;
                        }
                    }
                }
            }
            return found;
        }

        // ------------------------------------------------------------------------------------------------- words

        /// <summary>The mean stand is over the rivals: the kit shows it in the warning's colour.</summary>
        public bool OverRivals => Against > 0;

        /// <summary>The shops lost money yesterday: the kit shows it in the danger's colour.</summary>
        public bool Loss => HasYesterday && ProfitYesterday < 0f;

        public string ShopsWords => ShopsLine(int.MaxValue);

        /// <summary>The shops' line with their names cut after <paramref name="most"/> characters, at a name's end, with an ellipsis.</summary>
        public string ShopsLine(int most) => Shops == 0 ? UiText.T("reallife_ui_bizops_shops_none")
            : UiText.Fill(Shops == 1 ? "reallife_ui_bizops_shops_one" : "reallife_ui_bizops_shops_line", "count", UiText.Whole(Shops), "names", Cut(Names, most));

        private static string Cut(string names, int most)
        {
            if (names == null || names.Length <= most)
            {
                return names;
            }
            int end = names.LastIndexOf(", ", Math.Max(0, most - 1), StringComparison.Ordinal);
            return (end > 0 ? names.Substring(0, end) : names.Substring(0, Math.Max(1, most))) + "\u2026";
        }

        public string RepriceWords => Held ? UiText.T("reallife_ui_bizops_reprice_held") : Unmanned ? UiText.T("reallife_ui_bizops_reprice_none") : When(NextDay, NextHour);

        public string MarginWords => MarginCount > 0 ? Percent(Margin) : "-";

        public string RivalsWords => AgainstCount == 0 ? "-" : Against == 0 ? UiText.T("reallife_ui_bizops_rivals_level")
            : UiText.Fill(Against > 0 ? "reallife_ui_bizops_rivals_over" : "reallife_ui_bizops_rivals_under", "share",
                UiText.Fill("reallife_ui_bizops_percent", "count", BizOpsRules.Tenths(Math.Abs(Against))));

        public string TakingsWords => HasYesterday ? AgainstDay(TakingsYesterday, TakingsDayBefore, HasDayBefore) : UiText.T("reallife_ui_bizops_books_none");

        public string ProfitWords => HasYesterday ? AgainstDay(ProfitYesterday, ProfitDayBefore, HasDayBefore) : UiText.T("reallife_ui_bizops_books_none");

        /// <summary>A whole per cent in the words of the language ("34%").</summary>
        public static string Percent(int whole) => UiText.Fill("reallife_ui_bizops_percent", "count", UiText.Whole(whole));

        // A day's figure and how it stands against the day before: "$2,140, up 4% on the day before".
        private static string AgainstDay(float now, float before, bool hasBefore)
        {
            string amount = now.ToCurrencyFormat();
            if (!hasBefore || Math.Abs(before) < 0.5f)
            {
                return amount;
            }
            int tenths = (int)Math.Round((now - before) * 1000.0 / Math.Abs(before));
            if (tenths == 0)
            {
                return UiText.Fill("reallife_ui_bizops_day_same", "amount", amount);
            }
            return UiText.Fill(tenths > 0 ? "reallife_ui_bizops_day_up" : "reallife_ui_bizops_day_down", "amount", amount, "share",
                UiText.Fill("reallife_ui_bizops_percent", "count", BizOpsRules.Tenths(Math.Abs(tenths))));
        }

        // A day of the game and an hour as words: "Today 06:00", "Tomorrow 06:00", "Day 214, 06:00".
        private static string When(int day, int hour)
        {
            int today = TimeHelper.CurrentDay;
            string at = hour.GetFormattedTime(0f);
            if (day < today || (day == today && hour <= TimeHelper.CurrentHour))
            {
                return UiText.T("reallife_ui_bizops_reprice_due");
            }
            return day == today ? UiText.Fill("reallife_ui_bizops_today_at", "hour", at) : day == today + 1 ? UiText.Fill("reallife_ui_bizops_tomorrow_at", "hour", at)
                : UiText.Fill("reallife_ui_bizops_day_at", "day", UiText.Whole(day), "hour", at);
        }
    }
}
