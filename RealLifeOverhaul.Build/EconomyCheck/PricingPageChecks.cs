using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy;

// The owner plays on the game's own interface, where a pricing plan's strategy (kept and applied by the company director) could only be set in the RLO
// interface. Now PricingStrategyPage puts a Strategy button beside Apply suggested prices on the game's Pricing Managers page that lists the plan's facts, its
// strategy and Reset to yesterday; the checks read the sources, since the page is the game's own, and run the button's place game-free.
internal static partial class Program
{
    private static void PricingPage()
    {
        string button = ModSource(@"Economy\Company\PricingPage\PricingStrategyPage.cs"), list = ModSource(@"Economy\Company\PricingPage\PricingStrategyPage.List.cs");
        string stand = ModSource(@"Core\GameUi\MenuStand.cs"), director = ModSource(@"Economy\Company\CompanyDirector.cs"), contract = ModSource(@"Core\GameContract.BizOps.cs");
        string kit = ModSource(@"Ui\BizMan\Ops\BizManScreen.Managers.cs"), facts = ModSource(@"Economy\Company\PricingPage\PricePlanFacts.cs"), trips = ModSource(@"Economy\Logistics\TripsPage.cs");
        // The button: a copy of Apply suggested prices, made once and looked at once a second, left alone with one line where the page is not as expected.
        Check(StrategyButtonMade(button), "pricing page: the Strategy button is a copy of Apply suggested prices, made once while the page is there and never again while it stands");
        Check(!StrategyButtonMade(button.Replace("if (_button == null)", "if (true)")), "pricing page: a button made again every second is found");
        Check(!StrategyButtonMade(button.Replace("UiClone.Fallback(\"the game's Pricing Managers page is not built as expected", "Nothing(\"")),
            "pricing page: a page not built as expected that is not told in Player.log is found");
        Check(!StrategyButtonMade(button.Replace("GameContract.PriceUiPlan.Field == null ||", "")), "pricing page: a page read without the game's chosen plan is found");
        Check(contract.Contains("PriceUiPlan = Optional(Field(BizOpsPart, Game, Biz + \"PricingManagers.PricingManagerPlanUI\", \"_currentPlan\", \"PricingManagerPlan\"))"),
            "pricing page: the plan the game's page shows is an optional line of the game contract");
        // Shown only for a plan of the player's, while the kit does not draw BizMan and the company keeps the strategies; the list goes with the page and the plan.
        Check(StrategyKept(button, director),
            "pricing page: the button stands for the player's own plan while the company keeps the strategies and the game's BizMan shows, and its list closes with the page or another plan");
        Check(!StrategyKept(button.Replace("(!show || chosen.id != _plan)", "(!show)"), director), "pricing page: a list left open on another plan is found");
        Check(!StrategyKept(button.Replace("CompanyDirector.PlanMine(plan)", "true"), director), "pricing page: a button on another player's plan is found");
        Check(!StrategyKept(button, director.Replace("PricingStrategyPage.Keep(PricePlansOn && !Ui.BizManKit.Showing)", "PricingStrategyPage.Keep(PricePlansOn)")),
            "pricing page: a button kept while the kit draws BizMan is found");
        Check(!StrategyKept(button, director.Replace("PricingStrategyPage.End();", "")), "pricing page: a window left behind by a city unloading is found");
        // Its own window, standing over the full menu as the departures' does.
        Check(ListStandsOnMenu(list, stand) && list.Contains("new DeskList(\"RealLife Pricing Strategy\"") && trips.Contains("new DeskList(\"RealLife Departures\""),
            "pricing page: the strategy's list is a window of its own, put on the full menu's canvas before it opens and back on the HUD's when it closes");
        Check(!ListStandsOnMenu(list.Replace("Stood.Stand(list);", "list.ScrollToTop();"), stand), "pricing page: a list opened without standing on the menu's canvas is found");
        Check(!ListStandsOnMenu(list.Replace("Stood.PutBack();", ""), stand), "pricing page: a list that is not put back on the HUD's canvas when it closes is found");
        // Compact for its many short lines (the owner: tall rows and a scrollbar not needed), the departures' window as it was.
        string travel = ModSource(@"Core\GameUi\TravelList.cs"), compact = ModSource(@"Core\GameUi\TravelList.Compact.cs"), desk = ModSource(@"Core\GameUi\DeskList.cs");
        Check(CompactWindow(list, trips, travel, compact, desk),
            "pricing page: its window has one-line rows, one line of room under the headline and fits its height to its rows; the departures' window keeps its look");
        Check(!CompactWindow(list.Replace("list.FitHeight(Least, Margin);", ""), trips, travel, compact, desk), "pricing page: a window not fitted to its rows is found");
        Check(!CompactWindow(list.Replace("{ OneLine = true, InfoHeight = 44f }", ""), trips, travel, compact, desk), "pricing page: a window with the tall rows is found");
        Check(!CompactWindow(list, trips.Replace("124f);", "124f) { OneLine = true };"), travel, compact, desk), "pricing page: a departures' window made compact too is found");
        Check(!CompactWindow(list, trips, travel.Replace("row.OneLine ? ", "true ? "), compact, desk), "pricing page: rows written on one line for every list are found");
        Check(!CompactWindow(list.Replace("f.ShopsLine(ShopNames)", "f.ShopsWords"), trips, travel, compact, desk), "pricing page: a shops' fact with every name is found");
        // A long list makes its entries over the frames after Open (upstream 1.0.51) and the window is fitted before Open: from the entries' heights.
        Check(FitsUnmadeRows(travel, compact), "pricing page: the window fits its height from its entries' own heights, not from their objects, made only once it opens");
        Check(!FitsUnmadeRows(travel, compact.Replace("need += Tall(_rows[i]);", "need += ((RectTransform)_rows[i].Object.transform).sizeDelta.y;")),
            "pricing page: a height read from entries not made yet is found");
        Check(NothingCut(list, travel, compact), "pricing page: the reset button has a short word, a fact takes its row's whole width and a button's word shrinks before it is cut");
        Check(!NothingCut(list.Replace("null, ResetWord,", "null, \"reallife_ui_bizops_reset_prices\","), travel, compact), "pricing page: the reset button with the long words is found");
        Check(!NothingCut(list, travel.Replace("Compact(row);", ""), compact), "pricing page: facts left as narrow as a row with a button are found");
        Check(!NothingCut(list, travel, compact.Replace("if (!OneLine)", "if (false)")), "pricing page: every list's rows reshaped is found");
        // Every change through the director, as the kit's.
        Check(StrategySet(list), "pricing page: every row sets the strategy through the director's SetPlanStrategy, and Reset to yesterday asks first, then runs ResetPlan");
        Check(!StrategySet(list.Replace("director.SetPlanStrategy(plan, s);", "")), "pricing page: a change that does not reach the director is found");
        Check(!StrategySet(list.Replace("CompanyDirector.Instance.ResetPlan(now);", "")), "pricing page: a reset that does not run the director's is found");
        Check(!StrategySet(list.Replace("director.PlanHasYesterday(plan.id)", "true")), "pricing page: Reset to yesterday offered with no yesterday is found");
        // The facts: one reading for both interfaces.
        Check(kit.Contains("PricePlanFacts.Read(plan, goods != null ? goods.data : null, out PricePlanFacts f)") && list.Contains("PricePlanFacts.Read(plan,")
              && !kit.Contains("private bool PlanBooks(") && !kit.Contains("_planShops") && facts.Contains("\"reallife_ui_bizops_rivals_over\"")
              && facts.Contains("\"reallife_ui_bizops_reprice_held\"") && facts.Contains("private static bool Books("),
            "pricing page: the plan's facts are worked out once (PricePlanFacts), for the kit's plan page and the game's page's list alike");
        // Shown with the page, not with Apply: the game hides Apply in some states of a plan, and the button then takes Apply's slot.
        Check(ShowsWithPage(button), "pricing page: the button shows while the page and a plan of the player's are on screen, whether or not the game shows Apply");
        Check(!ShowsWithPage(button.Replace("if (_apply == null || _ui == null", "if (_apply == null || !_apply.gameObject.activeInHierarchy || _ui == null")),
            "pricing page: a button that hides whenever the game hides Apply is found");
        Check(!ShowsWithPage(button.Replace("_spot = Place(copy, _apply, shown);", "_spot = Place(copy, _apply, true);")),
            "pricing page: a button placed beside a hidden Apply instead of in its slot is found");
        Check(!ShowsWithPage(button.Replace("!_ui.gameObject.activeInHierarchy", "false")), "pricing page: a button shown while the page is off screen is found");
        PricingSpot();
    }

    private static bool StrategyButtonMade(string button)
    {
        string keep = MemberText(button, "public static void Keep("), make = MemberText(button, "private static void Make()");
        return keep.Contains("if (_button == null)") && keep.Contains("Make();") && make.Contains("UnityEngine.Object.Instantiate(apply.gameObject, apply.transform.parent, false)")
            && make.Contains("UiClone.Key(Label(copy.transform), \"reallife_ui_bizops_strategy\")") && make.Contains("UiClone.Rewire(copy.transform, Clicked)")
            && make.Contains("UiClone.Fallback(\"the game's Pricing Managers page is not built as expected") && make.Contains("_failed = true;")
            && make.Contains("GameContract.PriceUiPlan.Field == null ||") && make.Contains("GameContract.PriceSuggest.Field");
    }

    private static bool StrategyKept(string button, string director)
    {
        string keep = MemberText(button, "public static void Keep("), chosen = MemberText(button, "private static PricingManagerPlan Chosen()");
        return keep.Contains("wanted && global::UI.Smartphone.FullMenu.IsOpen && Placed() ? Chosen() : null;") && keep.Contains("(!show || chosen.id != _plan)") && keep.Contains("Window.Close();")
            && chosen.Contains("CompanyDirector.PlanMine(plan)") && director.Contains("PricingStrategyPage.Keep(PricePlansOn && !Ui.BizManKit.Showing)")
            && director.Contains("PricingStrategyPage.Keep(false)") && director.Contains("PricingStrategyPage.Begin();") && director.Contains("PricingStrategyPage.End();");
    }

    private static bool CompactWindow(string list, string trips, string travel, string compact, string desk)
    {
        string fill = MemberText(list, "private static void Fill(");
        int stand = fill.IndexOf("Stood.Stand(list);", StringComparison.Ordinal), fit = fill.IndexOf("list.FitHeight(Least, Margin);", StringComparison.Ordinal);
        int open = fill.IndexOf("list.Open(OnPick, OnClosed);", StringComparison.Ordinal);
        return list.Contains("new DeskList(\"RealLife Pricing Strategy\", 1100f, RowHeight) { OneLine = true, InfoHeight = 44f };")
            && stand >= 0 && fit > stand && open > fit && list.Contains("f.ShopsLine(ShopNames)")
            && trips.Contains("new DeskList(\"RealLife Departures\", 1000f, 124f);")
            && travel.Contains("(row.OneLine ? \"   <size=90%>\" : \"\\n<size=80%>\")") && travel.Contains("row.OneLine = OneLine;")
            && compact.Contains("public void InfoRoom(float height)") && compact.Contains("public void FitHeight(float least, float margin)")
            && desk.Contains("_list.OneLine = OneLine;") && desk.Contains("if (InfoHeight >= 0f)");
    }

    private static bool FitsUnmadeRows(string travel, string compact)
    {
        string fit = MemberText(compact, "public void FitHeight(");
        return fit.Contains("need += Tall(_rows[i]);") && !fit.Contains(".Object")
            && compact.Contains("private float Tall(Row row) => row.Height > 0f ? row.Height")
            && travel.Contains("float high = row.Height > 0f ? row.Height : ((RectTransform)_template.transform).sizeDelta.y;");
    }

    // The owner: the reset button read "RESET TO YES..." and yesterday's takings were cut. A short word on the button, the facts as wide as their row.
    private static bool NothingCut(string list, string travel, string compact)
    {
        return list.Contains("ResetWord = \"reallife_opt_caption_reset\";") && list.Contains("null, ResetWord, director.PlanHasYesterday(plan.id)")
            && travel.Contains("Compact(row);") && compact.Contains("float right = row.Note ? -Mathf.Abs(label.offsetMin.x) : row.LabelRight;")
            && compact.Contains("words.enableAutoSizing = true;") && compact.Contains("if (!OneLine)");
    }

    private static bool ShowsWithPage(string button)
    {
        string placed = MemberText(button, "private static bool Placed()"), place = MemberText(button, "private static bool Place(");
        return placed.Contains("!_ui.gameObject.activeInHierarchy") && !placed.Contains("!_apply.gameObject.activeInHierarchy")
            && placed.Contains("bool shown = _apply.gameObject.activeInHierarchy;") && placed.Contains("shown == _placedShown")
            && placed.Contains("_spot = Place(copy, _apply, shown);") && place.Contains("PricingPageRules.Spot(at, shown, ");
    }

    private static bool StrategySet(string list)
    {
        string fill = MemberText(list, "private static void Fill("), picked = MemberText(list, "private static void Picked("), reset = MemberText(list, "private static void Reset(");
        string[] rows = { "reallife_ui_bizops_strategy_follow", "reallife_ui_bizops_strategy_stance", "reallife_ui_bizops_strategy_margin", "reallife_ui_bizops_strategy_ninety",
            "reallife_ui_bizops_strategy_cost", "reallife_ui_bizops_strategy_step", "reallife_ui_bizops_reset_prices" };
        foreach (string row in rows)
        {
            if (!fill.Contains("\"" + row + "\""))
            {
                return false;
            }
        }
        return fill.Contains("director.PlanHasYesterday(plan.id)") && picked.Contains("director.SetPlanStrategy(plan, s);")
            && reset.Contains("GameConfirm.Show(\"reallife_ui_bizops_reset_title\", \"reallife_ui_bizops_reset_body\"")
            && reset.Contains("CompanyDirector.Instance.ResetPlan(now);");
    }

    // The button's place: beside Apply on its left, else its right, else under it, inside their box and clear of the box's other parts.
    private static void PricingSpot()
    {
        var apply = new PageBox(1000f, 0f, 1300f, 60f);
        var bar = new PageBox(0f, 0f, 1400f, 80f);
        Check(PricingPageRules.Spot(apply, true, bar, new List<PageBox>(), 16f, out PageBox at) == PricingPageRules.Left && Near(at.Left, 684f) && Near(at.Right, 984f) && Near(at.Bottom, 0f),
            "pricing button: in a free bar it stands on Apply's left, as large, 16 apart");
        var search = new List<PageBox> { new PageBox(600f, 0f, 900f, 60f) };
        Check(PricingPageRules.Spot(apply, true, bar, search, 16f, out _) == PricingPageRules.None,
            "pricing button: with a part on Apply's left, the bar's end on its right and no room under it, it is not put anywhere");
        var tall = new PageBox(0f, -200f, 1400f, 80f);
        Check(PricingPageRules.Spot(apply, true, tall, search, 16f, out PageBox under) == PricingPageRules.Below && Near(under.Left, 1000f) && Near(under.Top, -16f),
            "pricing button: with room under Apply it stands there, 16 under it");
        var wide = new PageBox(0f, 0f, 2000f, 80f);
        Check(PricingPageRules.Spot(apply, true, wide, search, 16f, out PageBox right) == PricingPageRules.Right && Near(right.Left, 1316f),
            "pricing button: with a part on Apply's left and room on its right it stands on the right");
        var backdrop = new List<PageBox> { new PageBox(-10f, -10f, 1410f, 90f) };
        Check(PricingPageRules.Spot(apply, true, bar, backdrop, 16f, out _) == PricingPageRules.Left, "pricing button: the bar's own picture behind Apply is no part it would lie across");
        Check(PricingPageRules.Spot(apply, true, new PageBox(0f, 0f, 0f, 0f), search, 16f, out _) == PricingPageRules.Right,
            "pricing button: a box with no size of its own does not hold it in");
        // Apply hidden: its own slot first, unless a part lies across it.
        Check(PricingPageRules.Spot(apply, false, bar, search, 16f, out PageBox slot) == PricingPageRules.Slot && Near(slot.Left, 1000f) && Near(slot.Right, 1300f),
            "pricing button: while the game hides Apply it stands in Apply's slot, though a part on Apply's left leaves no room beside it");
        var across = new List<PageBox> { new PageBox(1100f, 10f, 1200f, 50f) };
        Check(PricingPageRules.Spot(apply, false, bar, across, 16f, out PageBox moved) == PricingPageRules.Left && Near(moved.Left, 684f),
            "pricing button: a part lying in a hidden Apply's slot sends it beside the slot");
        Check(PricingPageRules.Spot(apply, true, bar, new List<PageBox>(), 16f, out _) == PricingPageRules.Left,
            "pricing button: Apply's slot is never taken while Apply shows");
        // Wherever it is put, it overlaps none of the parts and lies in the box.
        var random = new Random(7);
        bool clear = true;
        for (int n = 0; n < 2000; n++)
        {
            var parts = new List<PageBox>();
            for (int k = random.Next(0, 5); k > 0; k--)
            {
                float x = random.Next(-200, 1800), y = random.Next(-300, 120);
                parts.Add(new PageBox(x, y, x + random.Next(20, 500), y + random.Next(20, 120)));
            }
            var room = new PageBox(random.Next(-100, 600), random.Next(-300, 0), random.Next(1300, 2200), random.Next(60, 200));
            bool applyShown = random.Next(2) == 0;
            int where = PricingPageRules.Spot(apply, applyShown, room, parts, 16f, out PageBox put);
            if (where == PricingPageRules.None)
            {
                continue;
            }
            clear &= put.Inside(room, 0.5f) && (applyShown ? where != PricingPageRules.Slot && !put.Overlaps(apply, 0.5f) : true);
            foreach (PageBox p in parts)
            {
                clear &= apply.Inside(p, 0.5f) || !put.Overlaps(p, 0.5f);
            }
        }
        Check(clear, "pricing button: wherever it is put it lies in its box, clear of every other part, and of Apply while Apply shows");
    }

}
