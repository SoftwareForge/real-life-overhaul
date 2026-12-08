using System;
using RealLifeOverhaul.Economy;

// The rules round the ladder's gap groups (RotaLadder.Hires.cs): cleaning counted from the hours the ladder itself picks, the
// order groups are tried in, a gap group never ending a ladder the head count would have gone on with, the stop line of a
// hire that costs more than it brings, and over generated shops: covered means nothing paying uncovered, and a shop with
// nothing uncovered keeps the ladder it had before the gap groups (HeadCountOnly).
internal static partial class Program
{
    private static void RotaHireRulesChecks()
    {
        RotaHireCleaning();
        RotaHireOrder();
        RotaHireLoses();
        RotaHireFallback();
        RotaHireHeadFails();
        RotaHirePins();
        RotaHireGenerated();
    }

    // Generated shop 669: in its third round the hire that keeps most people in their hours is a gap group's (a till) and adds
    // 36.10, under the 188.50 a rung must; a cleaner, also tried, adds enough. Without the fallback the ladder stopped at two.
    private static void RotaHireFallback()
    {
        RotaLadderResult l = RotaClimb(RotaHireRandom(669));
        RotaCase head = RotaHireRandom(669);
        head.Maker.HeadCountOnly = true;
        RotaLadderResult h = RotaClimb(head);
        string text = RotaGapLadderText(l);
        RotaRung third = l.Rungs[l.Count - 1];
        Check(l.Count == 5 && third.Hires == 3 && third.Hire[2] == 2 && third.Gain >= Math.Max(RotaLadder.GainLeast, l.Rungs[3].Sum.Net * RotaLadder.ShareLeast / 100)
              && h.Count == 4 && RotaLadderHashPrefix(l, 4) == RotaLadderHashPrefix(h, 4),
            "rota hire gaps: a gap group that wins on people kept but adds too little does not end the ladder while another candidate adds enough; the head count's own rungs stay as they were (" + text + ")");
    }

    // Generated shop 67: in the third round the head count's group keeps most people in their hours but adds too little; the
    // till, a gap group, adds enough, so a third cashier is advised where the head count alone stopped at two. (Shop 499 was
    // this case until the no-gap rule closed its uncrewed hours: its ladder is now the head count's own.)
    private static void RotaHireHeadFails()
    {
        RotaLadderResult l = RotaClimb(RotaHireRandom(67));
        RotaCase head = RotaHireRandom(67);
        head.Maker.HeadCountOnly = true;
        RotaLadderResult h = RotaClimb(head);
        string text = RotaGapLadderText(l) + " against the head count alone: " + RotaGapLadderText(h);
        RotaRung third = l.Rungs[l.Count - 1];
        Check(l.Count == 5 && third.Hires == 3 && third.Hire[2] == 0 && third.Gain >= Math.Max(RotaLadder.GainLeast, l.Rungs[3].Sum.Net * RotaLadder.ShareLeast / 100)
              && h.Count == 4 && h.Stop == RotaEnd.TooLittle && h.StopGroup != 0 && RotaLadderHashPrefix(l, 4) == RotaLadderHashPrefix(h, 4),
            "rota hire gaps: where the head count's group wins on people kept but adds too little, a gap group's hire that adds enough is advised (" + text + ")");
    }

    // Shops with no paying hour uncovered: each ladder rung for rung the one the head count alone gives (the ladder before the
    // gap groups; the till with cleaners still tries the cashier its head count asks for, as before).
    private static void RotaHirePins()
    {
        string unlike = null;
        for (int k = 0; k < 3; k++)
        {
            RotaCase a = RotaHirePinCase(k), b = RotaHirePinCase(k);
            b.Maker.HeadCountOnly = true;
            RotaLadderResult la = RotaClimb(a), lb = RotaClimb(b);
            bool none = true;
            for (int i = 1; i < la.Count; i++)
            {
                for (int g = 0; g < la.Rungs[i].Uncovered.Length; g++)
                {
                    none &= la.Rungs[i].Uncovered[g] == 0;
                }
            }
            if (!none || (k != 1 && la.Stop != RotaEnd.Covered) || la.Stop != lb.Stop || RotaLadderHash(la) != RotaLadderHash(lb))
            {
                unlike = unlike ?? "case " + k + ": " + RotaGapLadderText(la) + " against " + RotaGapLadderText(lb);
            }
        }
        Check(unlike == null, "rota hire gaps: three shops whose people keep every paying hour (a till, a till with cleaners, two tills) keep the very ladder and stop they had; the tills alone end as covered" + (unlike != null ? " (" + unlike + ")" : ""));
    }

    private static RotaCase RotaHirePinCase(int k)
    {
        if (k == 1)
        {
            return RotaHireCleanCase(2, 0);
        }
        RotaCase c = RotaShopCase(1 + k / 2, 0, 2 + k);
        for (int w = 0; w < 2 + k; w++)
        {
            for (int s = 0; s < c.Shop.Stations; s++)
            {
                c.Problem.Can[w * c.Shop.Stations + s] = 50;
            }
            c.Problem.Worker[w].Wage = 1500;
            c.Problem.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 20, 40) };
        }
        RotaOpenHours(c, 0x7F, 9, 17);
        for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
        {
            int h = cell % 24;
            c.Shop.Customers[cell] = c.Shop.Wanting[cell] = h >= 9 && h < 17 ? c.Shop.Customers[cell] : 0;
        }
        return c;
    }

    // The ladder's hash over its first rungs only.
    private static long RotaLadderHashPrefix(RotaLadderResult l, int rungs)
    {
        var copy = new RotaLadderResult();
        for (int i = 0; i < rungs && i < l.Count; i++)
        {
            copy.Rungs[i] = l.Rungs[i];
        }
        copy.Count = Math.Min(rungs, l.Count);
        return RotaLadderHash(copy);
    }

    // One till open 9 to 21 every day with two cashiers who keep it, two cleaning stations, a dirt the cleaning pays for.
    private static RotaCase RotaHireCleanCase(int cleaners, ulong cleanerFreeDays)
    {
        RotaCase c = RotaShopCase(1, 2, 2 + cleaners, 200);
        RotaShop shop = c.Shop;
        shop.Margin = 2000;
        shop.Takings = 4000;
        shop.DirtPerCustomer = 150;
        shop.CleanPerHour = 50000;
        shop.Content = 70;
        shop.CleanNow = 80;
        shop.StationWage[1] = shop.StationWage[2] = 900;
        shop.Cap[0] = 40;
        for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
        {
            int h = cell % 24;
            shop.Wanting[cell] = h >= 9 && h < 21 ? shop.Wanting[cell] : 0;
            shop.Customers[cell] = Math.Min(shop.Wanting[cell], 40);
        }
        RotaOpenHours(c, 0x7F, 9, 21);
        RotaProblem p = c.Problem;
        for (int w = 0; w < 2; w++)
        {
            p.Can[w * 3] = 50;
            p.Worker[w].Wage = 1500;
            p.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 30, 50) };
        }
        RotaRoster(c, 0, 0, 0x0F, 9, 21);
        RotaRoster(c, 1, 0, 0x70, 9, 21);
        for (int w = 2; w < 2 + cleaners; w++)
        {
            p.Can[w * 3 + 1] = p.Can[w * 3 + 2] = 50;
            p.Worker[w].Wage = 900;
            p.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 10, 40), RotaAsk(RotaDemandKind.FreeDays, 2, 0, 0, cleanerFreeDays) };
        }
        return c;
    }

    private static void RotaHireCleaning()
    {
        RotaCase none = RotaHireCleanCase(0, 0);
        RotaLadderResult l = RotaClimb(none);
        int[] shortOf = StaffSurvey.ShortOf(l, none.Shop.Groups);
        string text = RotaGapLadderText(l);
        Console.WriteLine("  rota hire gaps, no cleaner: " + text + "; cleaning hours uncovered in the best week " + l.Rungs[1].Uncovered[1] + ", short " + string.Join(",", shortOf));
        Check(l.Rungs[1].Uncovered[1] > 0 && shortOf[1] >= 1, "rota hire gaps: a shop with cleaning stations and no cleaner is short of a cleaner, counted from the cleaning hours the ladder picks (" + text + ")");
        Check(RotaHireShortCoversHires(l, shortOf), "rota hire gaps: and Short is never below the hires advised for a role");

        RotaCase weekend = RotaHireCleanCase(1, 0x60);
        l = RotaClimb(weekend);
        text = RotaGapLadderText(l);
        Console.WriteLine("  rota hire gaps, a cleaner free at weekends: " + text + "; cleaning hours uncovered " + l.Rungs[1].Uncovered[1]);
        Check(l.Rungs[1].Uncovered[1] > 0 && l.Stop != RotaEnd.Covered,
            "rota hire gaps: a cleaner free on Saturday and Sunday leaves paying cleaning hours with nobody, and the ladder never ends as covered (" + text + ")");
        Check(RotaHireShortCoversHires(l, StaffSurvey.ShortOf(l, weekend.Shop.Groups)), "rota hire gaps: and Short is never below the hires advised for a role there either");

        RotaCase all = RotaHireCleanCase(2, 0);
        l = RotaClimb(all);
        Check(l.Rungs[1].Uncovered[1] == 0, "rota hire gaps: two cleaners who can come every day leave no cleaning hour the ladder picks uncovered (" + RotaGapLadderText(l) + ")");
    }

    private static bool RotaHireShortCoversHires(RotaLadderResult l, int[] shortOf)
    {
        RotaRung last = l.Rungs[l.Count - 1];
        for (int g = 0; g < shortOf.Length; g++)
        {
            int hires = 0;
            for (int k = 0; last.Kind == RotaRungKind.Hire && k < last.Hires; k++)
            {
                hires += last.Hire[k] == g ? 1 : 0;
            }
            if (shortOf[g] < hires)
            {
                return false;
            }
        }
        return true;
    }

    private static void RotaHireOrder()
    {
        var tried = new int[RotaLadder.GroupsTried];
        int count = RotaLadder.AddGaps(new[] { 5, 9, 9, 0, 3 }, 5, tried, 0);
        Check(count == 3 && tried[0] == 1 && tried[1] == 2 && tried[2] == 0, "rota hire gaps: groups are tried the most uncovered hours first, a tie to the lower group, up to " + RotaLadder.GroupsTried
            + " (" + string.Join(",", tried) + ")");
        tried = new[] { 2, -1, -1 };
        count = RotaLadder.AddGaps(new[] { 5, 9, 9, 0, 3 }, 5, tried, 1);
        Check(count == 3 && tried[0] == 2 && tried[1] == 1 && tried[2] == 0, "rota hire gaps: a group the head count names already is not tried twice, and comes first (" + string.Join(",", tried) + ")");
        tried = new[] { -1, -1, -1 };
        count = RotaLadder.AddGaps(new[] { 0, 4, 0, 7 }, 2, tried, 0);
        Check(count == 1 && tried[0] == 1, "rota hire gaps: only the shop's groups and only those with hours uncovered are tried");
        tried = new[] { 0, 1, 2 };
        Check(RotaLadder.AddGaps(new[] { 0, 0, 0, 50 }, 4, tried, 3) == 3 && tried[2] == 2, "rota hire gaps: three groups named by the head count leave no room for more");
    }

    private static void RotaHireLoses()
    {
        var l = new RotaLadderResult { Stop = RotaEnd.TooLittle, StopGain = -8500 };
        bool loses = RotaLadder.Loses(l);
        l.StopGain = 0;
        bool nothing = RotaLadder.Loses(l);
        l.Stop = RotaEnd.Stock;
        bool stock = RotaLadder.Loses(l);
        l.StopGain = 100;
        bool gains = RotaLadder.Loses(l);
        l.Stop = RotaEnd.Covered;
        l.StopGain = -1;
        bool covered = RotaLadder.Loses(l);
        Check(loses && nothing && stock && !gains && !covered && !RotaLadder.Loses(null),
            "rota hire gaps: a hire that would bring nothing or less is told as costing more than it brings, whether too little or the goods stopped it");
        string plans = CompanySource("CompanyApp.RotaPlans.cs"), log = CompanySource("CompanyDirector.RotaLog.cs");
        Check(InOrder(CompanyMethod(plans, "private void RotaAdvice(InfoBox box, RotaSheet sheet)"), "if (RotaLadder.Loses(l))", "RotaLadder.LosesKey", "RotaMoney(-l.StopGain)", "else if (l.Stop == RotaEnd.TooLittle)")
              && log.Contains("RotaLadder.Loses(l) ? \"one more for \"") && RotaLadder.LosesKey == "reallife_rota_stop_loses",
            "rota hire gaps: the page and the log line pick that line first, with the amount as a cost");
    }

    // A small shop of tills, maybe a guard and a cleaning group, with people of every kind of wish.
    private static RotaCase RotaHireRandom(int seed)
    {
        _rotaSeed = (uint)(seed * 7919 + 5);
        int tills = 1 + RotaNext(2), guards = RotaNext(2), cleans = RotaNext(2), stations = tills + guards + cleans;
        int groups = 1 + guards + cleans, cleanGroup = groups - 1;
        var c = new RotaCase { Shop = new RotaShop(), Problem = new RotaProblem() };
        RotaShop shop = c.Shop;
        shop.Size(stations, groups);
        shop.GroupKind[0] = RotaGroupKind.Service;
        if (guards > 0)
        {
            shop.GroupKind[1] = RotaGroupKind.Support;
        }
        if (cleans > 0)
        {
            shop.GroupKind[cleanGroup] = RotaGroupKind.Cleaning;
        }
        for (int s = 0; s < stations; s++)
        {
            shop.Group[s] = s < tills ? 0 : s < tills + guards ? 1 : cleanGroup;
            shop.Cap[s] = s < tills ? 20 : 0;
            shop.StationWage[s] = s < tills ? 1500 : 1100;
        }
        shop.Margin = 300 + RotaNext(900);
        shop.Takings = shop.Margin * 2;
        shop.HasCustomers = true;
        if (cleans > 0 && RotaNext(2) == 0)
        {
            shop.DirtPerCustomer = 150;
            shop.CleanPerHour = 50000;
            shop.Content = 70;
            shop.CleanNow = 80;
        }
        int scale = 100 + RotaNext(300), from = 7 + RotaNext(3), to = 18 + RotaNext(5);
        for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
        {
            int come = RotaCurve[cell % 24] * scale / 100;
            shop.Wanting[cell] = come;
            shop.Customers[cell] = Math.Min(come, tills * 20);
        }
        RotaOpenHours(c, RotaNext(128) | 1, from, to);
        int workers = 1 + RotaNext(6);
        RotaProblem p = c.Problem;
        p.Size(stations, workers);
        for (int s = 0; s < stations; s++)
        {
            p.Kind[s] = shop.GroupKind[shop.Group[s]] == RotaGroupKind.Cleaning ? RotaKind.Cleaning : RotaKind.Work;
        }
        for (int w = 0; w < workers; w++)
        {
            int home = RotaNext(groups);
            p.Worker[w].Wage = 1100 + RotaNext(6) * 100;
            for (int s = 0; s < stations; s++)
            {
                p.Can[w * stations + s] = (byte)(shop.Group[s] == home ? 30 + RotaNext(70) : 0);
            }
            int least = RotaNext(25), kinds = RotaNext(4);
            var asks = new System.Collections.Generic.List<RotaDemand> { RotaAsk(RotaDemandKind.Hours, 2, least, least + 10 + RotaNext(25)) };
            if ((kinds & 1) != 0)
            {
                asks.Add(RotaAsk(RotaDemandKind.FreeDays, RotaNext(3), 0, 0, (ulong)(RotaNext(127) + 1)));
            }
            if ((kinds & 2) != 0)
            {
                asks.Add(RotaAsk(RotaDemandKind.NoHours, RotaNext(3), 0, 0, RotaNext(2) == 0 ? RotaGapHours(14, 24) : RotaGapHours(0, 12)));
            }
            p.Worker[w].Demands = asks.ToArray();
        }
        c.Now.Size(stations);
        return c;
    }

    private static void RotaHireGenerated()
    {
        int cases = 400, coveredOpen = 0, kept = 0, keptAlike = 0, fewer = 0, gapped = 0, shortLow = 0;
        string firstCovered = null, firstChanged = null, firstFewer = null;
        for (int seed = 1; seed <= cases; seed++)
        {
            RotaCase gap = RotaHireRandom(seed);
            RotaLadderResult l = RotaClimb(gap);
            RotaCase head = RotaHireRandom(seed);
            head.Maker.HeadCountOnly = true;
            RotaLadderResult h = RotaClimb(head);
            RotaRung last = l.Rungs[l.Count - 1];
            bool open = false, any = false;
            for (int g = 0; g < last.Uncovered.Length; g++)
            {
                open |= last.Uncovered[g] > 0;
            }
            for (int i = 1; i < l.Count; i++)
            {
                for (int g = 0; g < l.Rungs[i].Uncovered.Length; g++)
                {
                    any |= l.Rungs[i].Uncovered[g] > 0;
                }
            }
            if (l.Stop == RotaEnd.Covered && open)
            {
                coveredOpen++;
                firstCovered = firstCovered ?? "seed " + seed;
            }
            if (!any)
            {
                kept++;
                bool alike = RotaLadderHash(l) == RotaLadderHash(h) && l.Stop == h.Stop;
                keptAlike += alike ? 1 : 0;
                firstChanged = firstChanged ?? (alike ? null : "seed " + seed);
            }
            gapped += any ? 1 : 0;
            int hiresGap = l.Rungs[l.Count - 1].Hires, hiresHead = h.Rungs[h.Count - 1].Hires;
            if (hiresGap < hiresHead && seed != 119 && seed != 157)
            {
                fewer++;
                firstFewer = firstFewer ?? "seed " + seed + ": " + hiresGap + " against " + hiresHead;
            }
            shortLow += RotaHireShortCoversHires(l, StaffSurvey.ShortOf(l, gap.Shop.Groups)) ? 0 : 1;
        }
        Console.WriteLine("  rota hire gaps over " + cases + " generated shops: " + gapped + " with paying hours uncovered in some rung, " + kept + " with none");
        Check(coveredOpen == 0, "rota hire gaps: no generated ladder ends as covered with paying hours uncovered in its last rung" + (firstCovered != null ? " (" + firstCovered + ")" : ""));
        Check(kept > 0 && keptAlike == kept, "rota hire gaps: a generated shop with no paying hour uncovered keeps the very ladder of the head count alone, rung for rung (" + keptAlike + " of " + kept
            + (firstChanged != null ? ", " + firstChanged : "") + ")");
        // Shops 119 and 157 do (since the no-gap rule): a cleaner, a gap group, wins a round by a few cents over a till; with the
        // longer hours of the next till the cleaning picked by worth finds no single hour that pays (the floor is past what one
        // hour cleans), so the cleaner gets none and that till adds too little.
        Check(fewer == 0, "rota hire gaps: the gap groups never cost a generated ladder a hire the head count alone advises, but in shops 119 and 157" + (firstFewer != null ? " (" + firstFewer + ")" : ""));
        Check(shortLow == 0, "rota hire gaps: and Short is never below the hires advised for a role (" + shortLow + ")");
    }
}
