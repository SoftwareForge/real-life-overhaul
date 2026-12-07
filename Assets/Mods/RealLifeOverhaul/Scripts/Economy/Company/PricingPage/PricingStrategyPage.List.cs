using System;
using Buildings.Office.Headquarters;
using Helpers;
using RealLifeOverhaul.GameUi;
using UI.Smartphone.Apps.BizMan.PricingManagers;
using UiText = RealLifeOverhaul.Ui.UiText;

namespace RealLifeOverhaul.Economy
{
    // The list: the plan's facts, its strategy's rows and Reset to yesterday, or the choices of one row.
    internal static partial class PricingStrategyPage
    {
        private const string Select = "common_select";                  // the game's own word on a list's button
        private const string Change = "reallife_travel_list_change";    // the mod's on a list's button that switches a setting
        private const string ResetWord = "reallife_opt_caption_reset";   // the mod's short "Reset": the row says what it resets
        private const int PageMenu = 0, PageStance = 1, PageMargin = 2, PageStep = 3;
        private const int RowFollow = 1, RowStance = 2, RowMargin = 3, RowNinety = 4, RowCost = 5, RowStep = 6, RowReset = 7, RowBack = -1;

        // Compact: every row one line where it fits (the facts' value beside its label), one line of room under the headline, and the
        // window as tall as its rows, so the plan's facts and strategy show without a scrollbar. The departures' window keeps its own look.
        private static readonly DeskList Window = new DeskList("RealLife Pricing Strategy", 1100f, RowHeight) { OneLine = true, InfoHeight = 44f };
        private const float RowHeight = 76f;      // a row with its button
        private const float FactHeight = 46f;     // a fact's line; the shops' may take two
        private const int ShopNames = 80;         // the shops' names, at most, before an ellipsis (two lines)
        private const int FactLine = 56;          // characters of a fact's label and value on one line
        private const float Least = 700f, Margin = 60f;   // the window's least height, and its room from the canvas's edges
        private static readonly object Owner = new object();
        private static readonly MenuStand Stood = new MenuStand();
        private static readonly Action<int> OnPick = Picked;
        private static readonly Action OnClosed = Closed;

        private static string _plan;   // the plan whose list is open
        private static int _page;

        private static void Clicked()
        {
            PricingManagerPlan plan = Chosen();
            if (plan == null || CompanyDirector.Instance == null || !CompanyDirector.Instance.PricePlansOn)
            {
                return;
            }
            _plan = plan.id;
            Fill(PageMenu);
        }

        // The plan as the game keeps it, while its strategy can still be set from here.
        private static PricingManagerPlan Settable(out CompanyDirector director)
        {
            director = CompanyDirector.Instance;
            PricingManagerPlan plan = _plan != null ? PricingManagerHelper.GetPlanFromId(_plan) : null;
            return director != null && director.PricePlansOn && plan != null && CompanyDirector.PlanMine(plan) ? plan : null;
        }

        // The game's list window written with a page: the plan's facts and strategy, or the choices of one of its rows.
        private static void Fill(int page)
        {
            PricingManagerPlan plan = Settable(out CompanyDirector director);
            if (plan == null)
            {
                Window.Close();
                return;
            }
            TravelList list = Window.Take(Owner);
            if (list == null)
            {
                UiClone.Fallback("the game's list window cannot be made, so the pricing plan's strategy is not listed");
                return;
            }
            _page = page;
            PriceStrategy s = director.PlanStrategy(plan.id);
            string title = !string.IsNullOrEmpty(plan.supervisedNeighborhood) ? UiText.T(plan.supervisedNeighborhood) : UiText.T("common_unassigned");
            if (page == PageMenu)
            {
                list.Begin(title, UiText.T("reallife_ui_bizops_strategy"));
                Facts(list, plan);
                bool rules = s.Hold;   // the rows the daily reprice applies are not set while it is held, as the kit greys them
                list.Add(RowFollow, UiText.T("reallife_ui_bizops_strategy_follow"), OnOff(!s.Hold), Change, true);
                list.Add(RowStance, UiText.T("reallife_ui_bizops_strategy_stance"), UiText.T(PriceStrategyRules.StanceKeys[(int)s.Stance]), Select, !rules);
                list.Add(RowMargin, UiText.T("reallife_ui_bizops_strategy_margin"), Share(s.Margin, "reallife_ui_bizops_margin_none"), Select, !rules);
                list.Add(RowNinety, UiText.T("reallife_ui_bizops_strategy_ninety"), OnOff(s.Ninety), Change, !rules);
                list.Add(RowCost, UiText.T("reallife_ui_bizops_strategy_cost"), OnOff(s.OverCost), Change, !rules);
                list.Add(RowStep, UiText.T("reallife_ui_bizops_strategy_step"), Share(s.Step, "reallife_ui_bizops_step_none"), Select, !rules);
                list.Add(RowReset, UiText.T("reallife_ui_bizops_reset_prices"), null, ResetWord, director.PlanHasYesterday(plan.id));
            }
            else
            {
                list.Begin(UiText.T(page == PageStance ? "reallife_ui_bizops_strategy_stance" : page == PageMargin ? "reallife_ui_bizops_strategy_margin"
                    : "reallife_ui_bizops_strategy_step"), title);
                list.Add(RowBack, UiText.T("common_back"), null, "common_back", true);
                if (page == PageStance)
                {
                    for (int i = 0; i < PriceStrategyRules.StanceKeys.Length; i++)
                    {
                        list.Add(i, UiText.T(PriceStrategyRules.StanceKeys[i]), null, Select, i != (int)s.Stance);   // the one it is now is not offered again
                    }
                }
                else
                {
                    int[] choices = page == PageMargin ? PriceStrategyRules.Margins : PriceStrategyRules.Steps;
                    string none = page == PageMargin ? "reallife_ui_bizops_margin_none" : "reallife_ui_bizops_step_none";
                    for (int i = 0; i < choices.Length; i++)
                    {
                        list.Add(i, Share(choices[i], none), null, Select, choices[i] != (page == PageMargin ? s.Margin : s.Step));
                    }
                }
                list.ScrollToTop();
            }
            Stood.Stand(list);
            list.FitHeight(Least, Margin);   // on the canvas it stands on
            list.Open(OnPick, OnClosed);
            if (Meta.Dev.Verbose)
            {
                CompanyDirector.Logger?.Info("Company check (the game's pricing page): page " + page + " of a plan's strategy is open, " + list.Count + " entries: PASS.");
            }
        }

        // The plan's facts as lines to read over the rows, the kit's own (PricePlanFacts).
        private static void Facts(TravelList list, PricingManagerPlan plan)
        {
            var goodsUi = _ui != null && GameContract.PriceGoods.Field != null ? GameContract.PriceGoods.Field.GetValue(_ui) as PricingManagerProductsScrollerController : null;
            if (!PricePlanFacts.Read(plan, goodsUi != null ? goodsUi.data : null, out PricePlanFacts f))
            {
                return;
            }
            Fact(list, "reallife_ui_bizops_shops", f.ShopsLine(ShopNames));
            Fact(list, "reallife_ui_bizops_next_reprice", f.RepriceWords);
            Fact(list, "reallife_ui_bizops_average_margin", f.MarginWords);
            Fact(list, "reallife_ui_bizops_against_rivals", f.RivalsWords);
            Fact(list, "reallife_ui_bizops_takings_yesterday", f.TakingsWords);
            Fact(list, "reallife_ui_bizops_profit_yesterday", f.ProfitWords);
        }

        private static void Fact(TravelList list, string labelKey, string value)
        {
            string label = UiText.T(labelKey);
            int length = label.Length + (value != null ? value.Length : 0);
            list.AddNote(label, value, length > FactLine ? FactHeight * 2f - 10f : FactHeight);
        }

        private static void Picked(int id)
        {
            PricingManagerPlan plan = Settable(out CompanyDirector director);
            if (plan == null)
            {
                Window.Close();
                return;
            }
            if (id == RowBack)
            {
                Fill(PageMenu);
                return;
            }
            PriceStrategy s = director.PlanStrategy(plan.id);
            if (_page == PageMenu)
            {
                switch (id)
                {
                    case RowStance: Fill(PageStance); return;
                    case RowMargin: Fill(PageMargin); return;
                    case RowStep: Fill(PageStep); return;
                    case RowReset:
                        string held = _plan;
                        Window.Close();
                        Reset(held);
                        return;
                    case RowFollow: s.Hold = !s.Hold; break;
                    case RowNinety: s.Ninety = !s.Ninety; break;
                    case RowCost: s.OverCost = !s.OverCost; break;
                    default: return;
                }
            }
            else if (_page == PageStance && id >= 0 && id < PriceStrategyRules.StanceKeys.Length)
            {
                s.Stance = (PriceStance)id;
            }
            else if (_page == PageMargin && id >= 0 && id < PriceStrategyRules.Margins.Length)
            {
                s.Margin = PriceStrategyRules.Margins[id];
            }
            else if (_page == PageStep && id >= 0 && id < PriceStrategyRules.Steps.Length)
            {
                s.Step = PriceStrategyRules.Steps[id];
            }
            else
            {
                return;
            }
            director.SetPlanStrategy(plan, s);
            CompanyDirector.Logger?.Info("Company: a pricing plan's strategy changed from the game's own page");
            Fill(PageMenu);
        }

        private static void Closed()
        {
            _plan = null;
            Stood.PutBack();
        }

        // Reset to yesterday: the game's question box first, then the plan's prices put back by the company, and its list again.
        private static void Reset(string id)
        {
            GameConfirm.Show("reallife_ui_bizops_reset_title", "reallife_ui_bizops_reset_body", () =>
            {
                PricingManagerPlan now = PricingManagerHelper.GetPlanFromId(id);
                if (now == null || CompanyDirector.Instance == null)
                {
                    return;
                }
                CompanyDirector.Instance.ResetPlan(now);
                bool onScreen = _button != null && global::UI.Smartphone.FullMenu.IsOpen && _ui != null && _ui.gameObject.activeInHierarchy;
                PricingManagerPlan shown = onScreen ? Chosen() : null;   // asked now: the button's state is up to a second old
                if (shown != null && shown.id == id)
                {
                    _plan = id;
                    Fill(PageMenu);
                }
            }, null, "reallife_ui_bizops_reset_prices", null, true, false);
        }

        // ------------------------------------------------------------------------------------------------- words

        private static string OnOff(bool on) => UiText.T(on ? "reallife_meta_on" : "reallife_meta_off");

        // A whole per cent, or the list's first (none) in words, as the kit's choices write them.
        private static string Share(int percent, string noneKey) => percent > 0 ? PricePlanFacts.Percent(percent) : UiText.T(noneKey);
    }
}
