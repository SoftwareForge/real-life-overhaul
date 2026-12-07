using System;
using System.Collections.Generic;
using RealLifeOverhaul.Ui;

internal static partial class Program
{
    private static bool _bizManChecked;

    // BizMan, every state of it: the portfolio and each section of a place's page laid out by the screen checks in every
    // language and frame, with the keys, a pad and the mouse leading; its rules checked once beside them.
    static partial void UiCasesBizMan(UiScreenDef def, List<UiScreenCase> cases)
    {
        if (def.Id != "bizman")
        {
            return;
        }
        foreach (string state in UiSamples.BizManStates)
        {
            string st = state;
            cases.Add(new UiScreenCase
            {
                Def = def, Name = "bizman (" + st + ")", Title = "BizMan", Commands = BizManPages.Commands,
                Lay = (s, f, dark, k, t) => BizManPages.Lay(s, UiSamples.BizMan(t, st), f, dark, k)
            });
        }
        if (!_bizManChecked)
        {
            _bizManChecked = true;
            BizManRuleChecks();
            BizManCardChecks();
        }
    }

    // Every state of BizMan, the portfolio and each page of a place, stands in cards on the window's surface: no word or glyph lies
    // bare on it, each state has cards, and a band is never drawn inside a card (a section is a card, not a band in one).
    private static void BizManCardChecks()
    {
        UiWords t = UiWords("en");
        UiFrame frame = UiFrame.FullMenu(16f / 9f, "BizMan");
        int scrims = 0, covered = 0;
        foreach (string state in UiSamples.BizManStates)
        {
            var s = new UiScene();
            BizManPages.Lay(s, UiSamples.BizMan(t, state), frame, true, UiDefaultKeys.Keyboard);
            var said = new List<string>();
            int bare = UiCardRules.BareOnSurface(s, said.Add), cards = 0, banded = 0;
            for (int i = 0; i < s.ItemCount; i++)
            {
                if (s.Items[i].Kind != UiKind.Box)
                {
                    continue;
                }
                cards += s.Items[i].Edge == UiRole.CardEdge ? 1 : 0;
                for (int up = s.Items[i].Fill == UiRole.Band ? s.Items[i].Parent : -1, hops = 0; up >= 0 && hops < 16; up = s.Items[up].Parent, hops++)
                {
                    if (s.Items[up].Kind == UiKind.Box && s.Items[up].Edge == UiRole.CardEdge)
                    {
                        banded++;
                        break;
                    }
                }
            }
            for (int i = 0; i < s.ItemCount; i++)
            {
                if (s.Items[i].Kind != UiKind.Box || s.Items[i].Fill != UiRole.Scrim || s.Items[i].Layer != 1)
                {
                    continue;
                }
                scrims++;
                for (int k = 0; k < s.ItemCount; k++)
                {
                    covered += s.Items[k].Kind == UiKind.Box && s.Items[k].Edge == UiRole.CardEdge && s.Items[k].Y < s.Items[i].Y && s.Items[k].Y + s.Items[k].H > s.Items[i].Y + 0.01f ? 1 : 0;
                }
            }
            // A card holds something besides its head: no title over nothing.
            int hollow = 0;
            for (int i = 0; i < s.ItemCount; i++)
            {
                if (s.Items[i].Kind != UiKind.Box || s.Items[i].Edge != UiRole.CardEdge)
                {
                    continue;
                }
                float top = s.Items[i].Y, foot = top + s.Items[i].H;
                bool titled = false, held = false;
                for (int k = i + 1; k < s.ItemCount; k++)
                {
                    titled |= s.Items[k].Parent == i && s.Items[k].Fill == UiRole.Rule && Math.Abs(s.Items[k].Y - (top + UiTokens.CardHead - UiTokens.Hairline)) < 0.5f;
                }
                for (int k = i + 1; k < s.ItemCount && !held; k++)
                {
                    bool head = titled && s.Items[k].Parent == i && (s.Items[k].Fill == UiRole.Rule || s.Items[k].Y < top + UiTokens.CardHead);
                    for (int up = s.Items[k].Parent, hops = 0; !head && up >= 0 && hops < 16; up = s.Items[up].Parent, hops++)
                    {
                        if (up == i)
                        {
                            held = true;
                            break;
                        }
                    }
                }
                for (int c = 0; c < s.ClipCount && !held; c++)
                {
                    held = s.Clips[c].X >= s.Items[i].X - 0.5f && s.Clips[c].X + s.Clips[c].W <= s.Items[i].X + s.Items[i].W + 0.5f && s.Clips[c].Y >= top - 0.5f && s.Clips[c].Y + s.Clips[c].H <= foot + 0.5f;   // a scroll region inside it
                }
                hollow += held ? 0 : 1;
            }
            Check(hollow == 0, "bizman (" + state + "): no card stands empty under its title (" + hollow + " empty)");
            said.Clear();
            int loose = UiCardRules.StretchedWithoutReason(s, said.Add);
            Check(loose == 0, "bizman (" + state + "): a card is as tall as what it holds: none stretched unless its list scrolls or it is an empty state (" + loose + " stretched" + (loose > 0 ? ", first " + said[0] : "") + ")");
            Check(bare == 0 && cards > 0 && banded == 0,
                "bizman (" + state + "): every block stands in a card and no band lies in one (" + cards + " cards, " + bare + " bare" + (bare > 0 ? ", first " + said[0] : "") + ", " + banded + " bands in cards)");
        }
        MarketingCampaignChecks(t, frame);
        InsightCapacityChecks(t, frame);
        // An open list or card dims the page under the cards that stay above it, never their lower edge.
        Check(scrims > 0 && covered == 0, "bizman: the scrim under an open list starts under the cards above it, covering none of them (" + scrims + " scrims, " + covered + " cards covered)");
    }

    // The campaigns stand in ONE card titled with the Campaigns label (no card to an agency): each agency's name is in it, with its small
    // Cancel at the right of its row and a hairline between sections; more than the room holds, the card scrolls.
    private static void MarketingCampaignChecks(UiWords t, UiFrame frame)
    {
        foreach (string state in new[] { "store_marketing", "store_marketing_campaign", "store_marketing_many" })
        {
            BizManModel m = UiSamples.BizMan(t, state);
            var s = new UiScene();
            BizManPages.Lay(s, m, frame, true, UiDefaultKeys.Keyboard);
            int card = -1, titled = 0, cards = 0;
            for (int i = 0; i < s.ItemCount; i++)
            {
                if (s.Items[i].Kind == UiKind.Text && s.Items[i].Style == UiStyle.SectionHeader && s.Items[i].Text == m.ItemsTitle && s.Items[i].Parent >= 0
                    && s.Items[s.Items[i].Parent].Edge == UiRole.CardEdge)
                {
                    titled++;
                    card = s.Items[i].Parent;
                }
            }
            for (int i = 0; card >= 0 && i < s.ItemCount; i++)
            {
                // The cards in the left column under the head and the band: the column's own x, below the page's first row.
                cards += s.Items[i].Kind == UiKind.Box && s.Items[i].Edge == UiRole.CardEdge && Math.Abs(s.Items[i].X - s.Items[card].X) < 0.5f && s.Items[i].Y >= s.Items[card].Y - 0.5f ? 1 : 0;
            }
            int named = 0, cancels = 0, small = 0, rules = 0;
            for (int g = 0; card >= 0 && g < m.Items.Length; g++)
            {
                for (int i = 0; i < s.ItemCount; i++)
                {
                    named += s.Items[i].Kind == UiKind.Text && s.Items[i].Text == m.Items[g].Name && Within(s, i, card) ? 1 : 0;
                }
            }
            for (int n = 0; card >= 0 && n < s.NodeCount; n++)
            {
                if (s.Nodes[n].Command == BizManPages.Cancel)
                {
                    // In a scroll region a node's place is the region's own; its edge is the region's then.
                    float right = s.Nodes[n].Clip >= 0 ? s.Clips[s.Nodes[n].Clip].X + s.Nodes[n].X + s.Nodes[n].W : s.Nodes[n].X + s.Nodes[n].W;
                    cancels++;
                    small += Math.Abs(s.Nodes[n].H - UiTokens.ControlSmall) < 0.01f && Math.Abs(right - (s.Items[card].X + s.Items[card].W - UiTokens.CardPad)) < 0.01f + (s.Nodes[n].Clip >= 0 ? UiTokens.S4 : 0f) ? 1 : 0;
                }
            }
            for (int i = 0; card >= 0 && i < s.ItemCount; i++)
            {
                rules += s.Items[i].Kind == UiKind.Box && s.Items[i].Fill == UiRole.Rule && s.Items[i].Parent == card ? 1 : 0;
            }
            bool scrolls = false;
            for (int c = 0; c < s.ClipCount; c++)
            {
                scrolls |= s.Clips[c].ContentHeight > s.Clips[c].H + 0.5f && card >= 0 && s.Clips[c].Y >= s.Items[card].Y && s.Clips[c].Y + s.Clips[c].H <= s.Items[card].Y + s.Items[card].H + 0.5f;
            }
            Check(titled == 1 && cards == 1 && named == m.Items.Length && cancels == m.Items.Length && small == cancels,
                "bizman (" + state + "): the " + m.Items.Length + " campaigns are one card titled Campaigns, each agency's name and its small Cancel inside it (" + titled + " titled, " + cards
                + " cards in the column, " + named + " names, " + cancels + " cancels, " + small + " small)");
            Check(state == "store_marketing_many" ? scrolls : rules == 1 + (m.Items.Length - 1) && !scrolls,
                "bizman (" + state + "): " + (state == "store_marketing_many" ? "more campaigns than the room holds scroll inside the one card" : "a hairline separates the sections (" + rules + " rules, one of them the head's)"));
        }
    }

    // Many shelves cap the capacity: they scroll in their card (every one reachable, none dropped) and the second grades card keeps its
    // room under it, so neither card passes the page's foot.
    private static void InsightCapacityChecks(UiWords t, UiFrame frame)
    {
        BizManModel m = UiSamples.BizMan(t, "store_insight_capacity");
        var s = new UiScene();
        BizManPages.Lay(s, m, frame, true, UiDefaultKeys.Keyboard);
        short clip = m.ListClip[BizManPages.ScrollCapacity];
        bool whole = clip >= 0 && Math.Abs(s.Clips[clip].ContentHeight - m.Capacity.Length * UiTokens.PairRow * 2f) < 0.5f && s.Clips[clip].ContentHeight > s.Clips[clip].H;
        int card = -1, second = -1;
        for (int i = 0; i < s.ItemCount; i++)
        {
            if (s.Items[i].Kind != UiKind.Text || s.Items[i].Style != UiStyle.SectionHeader || s.Items[i].Parent < 0)
            {
                continue;
            }
            card = s.Items[i].Text == m.CapacityTitle ? s.Items[i].Parent : card;
            second = s.Items[i].Text == m.SecondTitle ? s.Items[i].Parent : second;
        }
        float room = frame.Height;
        bool placed = card >= 0 && second >= 0 && s.Items[second].Y >= s.Items[card].Y + s.Items[card].H + UiTokens.CardGap - 0.5f
            && s.Items[second].Y + s.Items[second].H <= room && (s.Items[card].Flags & UiFlags.Chrome) != 0;
        Check(whole && placed, "bizman (store_insight_capacity): " + m.Capacity.Length + " shelves scroll whole in the capacity card and the second grades card stands under it, inside the page (" + whole + ", " + placed + ")");
    }

    private static bool Within(UiScene s, int item, int ancestor)
    {
        if (s.Items[item].Clip >= 0)
        {
            ref UiClip c = ref s.Clips[s.Items[item].Clip];
            return c.X >= s.Items[ancestor].X && c.X + c.W <= s.Items[ancestor].X + s.Items[ancestor].W + 0.5f && c.Y >= s.Items[ancestor].Y && c.Y + c.H <= s.Items[ancestor].Y + s.Items[ancestor].H + 0.5f;
        }
        for (int up = s.Items[item].Parent, hops = 0; up >= 0 && hops < 32; up = s.Items[up].Parent, hops++)
        {
            if (up == ancestor)
            {
                return true;
            }
        }
        return false;
    }

    private static void BizManRuleChecks()
    {
        // The kit draws the everyday tabs and the mod's own Interior tab, and the operations while their own switch is on;
        // another mod's tab, and the operations with their switch off, open the game's own view.
        Check(BizManRules.Drawn("Presentation", false) && BizManRules.Drawn("Insight", false) && BizManRules.Drawn("InventoryPricing", false) && BizManRules.Drawn("Deliveries", false)
              && BizManRules.Drawn("Marketing", false) && BizManRules.Drawn("Settings", false) && BizManRules.Drawn("RealEstate", false) && BizManRules.Drawn(BizManRules.Interiors, false),
            "bizman: the kit draws the presentation, insight, prices, deliveries, marketing, settings, real estate and the mod's Interior tab");
        Check(BizManRules.Drawn("Schedule", true) && BizManRules.Drawn("PricingManagers", true) && BizManRules.Drawn("LogisticsManagers", true) && BizManRules.Drawn("PurchasingAgents", true)
              && BizManRules.Drawn(BizManRules.HrManagers, true) && BizManRules.Drawn("Headhunters", true) && BizManRules.Drawn("Factory", true) && BizManRules.Drawn("Drivers", true)
              && BizManRules.Drawn("Inventory", true) && !BizManRules.Drawn("BizSuite_Tab", true),
            "bizman: the schedule, the managers, the factory and the warehouse's tabs are drawn while their switch is on; another mod's opens the game's own view");
        Check(!BizManRules.Drawn("Schedule", false) && !BizManRules.Drawn("PricingManagers", false) && !BizManRules.Drawn("Headhunters", false) && !BizManRules.Drawn("Factory", false)
              && !BizManRules.Drawn("Drivers", false) && !BizManRules.Drawn("Inventory", false) && BizManRules.PartOf("Schedule", false) == BizManPart.Classic,
            "bizman: with the operations' switch off, the schedule, the managers, the factory and the warehouse's tabs open the game's own view, with a handover");
        // Another mod's child of the tab bar is told from the game's and the mod's own.
        Check(UiHostRules.Own("Insight", BizManRules.GameTabs) && UiHostRules.Own(BizManRules.Interiors, BizManRules.GameTabs)
              && !UiHostRules.Own("EmpireMotorsManagementButton", BizManRules.GameTabs) && !UiHostRules.Own("MeaningfulAmbience", BizManRules.GameTabs),
            "bizman: another mod's tab in BizMan is told from the game's and the mod's own");
        // One glyph a role, each tab's and each kind's set.
        var seen = new HashSet<UiIcon>();
        bool unique = true;
        foreach (string tab in BizManRules.GameTabs)
        {
            unique &= seen.Add(BizManRules.TabIcon(tab));
        }
        Check(unique && BizManRules.TabIcon("SomeModTab") == UiIcon.Code && BizManRules.TabIcon(BizManRules.Interiors) == UiIcon.Sofa,
            "bizman: every tab has a glyph of its own, another mod's the other mods' glyph");
        Check(BizManRules.KindIcon("ba:businesstype_coffeeshop", null) == UiIcon.Coffee && BizManRules.KindIcon("ba:businesstype_fastfoodrestaurant", null) == UiIcon.ForkKnife
              && BizManRules.KindIcon("ba:businesstype_warehouse", null) == UiIcon.Package
              && BizManRules.KindIcon("ba:businesstype_empty", "ba:buildingtype_residential") == UiIcon.Home && BizManRules.KindIcon("ba:businesstype_somethingnew", null) == UiIcon.Store
              && BizManRules.KindIcon(null, null) == UiIcon.MapPin && BizManRules.KindIcon("ba:businesstype_headquarters", null) != UiIcon.Building,
            "bizman: each kind of business wears its own glyph, a kind the game adds later the store's");
        // An amount steps by about a hundredth of itself, on a round figure, never below its least and never below nothing.
        Check(BizManRules.Step(245000, 1) == 2000 && BizManRules.Step(3.40, 0.05) == 0.05 && BizManRules.Step(8400000, 1) == 50000 && BizManRules.Step(0, 1) == 1
              && System.Math.Abs(BizManRules.Stepped(245000, 1, 1) - 246000) < 0.01 && System.Math.Abs(BizManRules.Stepped(3.40, -1, 0.05) - 3.35) < 0.001
              && BizManRules.Stepped(0.5, -1, 1) == 0,
            "bizman: an offer steps by a round hundredth of itself, a price by its least, and nothing goes below nothing");
        // A table of amounts is stepped through by its figures, never by its rows.
        var s = new UiScene();
        BizManPages.Lay(s, UiSamples.BizMan(UiWords("en"), "store_pricing"), UiFrame.FullMenu(16f / 9f, "BizMan"), true, UiDefaultKeys.Keyboard);
        Check(s.FindNode(BizManPages.Goods + UiDataTable.Row, 0) < 0 && s.FindNode(BizManPages.Goods + UiDataTable.Type, 0) >= 0
              && s.FindNode(BizManPages.Goods + UiDataTable.More, 0) >= 0,
            "bizman: the prices' table is stepped by its figures, each row's minus, figure and plus a target, the row itself none");
        s = new UiScene();
        BizManPages.Lay(s, UiSamples.BizMan(UiWords("en"), "portfolio"), UiFrame.FullMenu(16f / 9f, "BizMan"), true, UiDefaultKeys.Keyboard);
        Check(s.FindNode(UiDataTable.First + UiDataTable.Row, 9) >= 0 && s.FindNode(UiDataTable.First + UiDataTable.Filter, 3) >= 0 && s.FindNode(UiDataTable.First + UiDataTable.Search, 0) >= 0,
            "bizman: the portfolio shows all ten businesses with the game's four filters and its search");
        // The owner's crash (3 Nov 2026): the list has seven columns, set destination the last, and the game six heads; the
        // screen read a head for each column and ran past the names. Every column of every list the screen heads asks for its
        // head safely, and the kit's own last column has none.
        foreach (string state in new[] { "portfolio", "portfolio_long", "store_pricing" })
        {
            BizManModel b = UiSamples.BizMan(UiWords("en"), state);
            UiDataTableModel table = state == "store_pricing" ? b.Goods : b.Table;
            string[] names = state == "store_pricing" ? BizManRules.PriceHeads : BizManRules.ShopHeads;
            bool safe = table != null && table.Columns != null;
            for (int c = 0; safe && c <= table.Columns.Length; c++)
            {
                try
                {
                    BizManRules.HeadOf(names, c);
                }
                catch (IndexOutOfRangeException)
                {
                    safe = false;
                }
            }
            Check(safe && (state == "store_pricing" || (table.Columns.Length == 7 && BizManRules.HeadOf(names, table.Columns.Length - 1) == null)),
                "bizman: every column of the " + state + " list asks for the game's head safely, the kit's own set destination column with none");
        }
    }
}
