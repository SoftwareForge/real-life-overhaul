using System;
using RealLifeOverhaul.Economy;

// The ladder's hire candidates from the paying hours a week leaves uncovered (RotaLadder.Gaps.cs): a supermarket whose
// till people's day and time wishes keep only about half its hours (the owner's GM Foods IV) is advised a cashier or told
// why not, never "covered"; a business already covered keeps the ladder it had.
internal static partial class Program
{
    private static void RotaHireGapChecks()
    {
        RotaHireGapSupermarket();
        RotaHireGapCovered();
    }

    // Wishes of one till worker: 10 to 30 hours, working only on the days of workDays (bit 0 Monday), never in banned hours.
    private static RotaDemand[] RotaGapWishes(int workDays, ulong bannedHours)
    {
        return new[]
        {
            RotaAsk(RotaDemandKind.Hours, 2, 10, 30),
            RotaAsk(RotaDemandKind.FreeDays, 2, 0, 0, (ulong)(~workDays & 0x7F)),
            RotaAsk(RotaDemandKind.NoHours, 2, 0, 0, bannedHours)
        };
    }

    private static ulong RotaGapHours(int from, int to)
    {
        ulong mask = 0;
        for (int h = from; h < to; h++)
        {
            mask |= 1UL << h;
        }
        return mask;
    }

    // GM Foods IV: one till open 7 to 22 every day (105 hours), four till people of 10 to 30 hours whose wishes keep the
    // mornings of Monday to Saturday and Sunday's late morning (48 hours), and three cleaners at two cleaning stations.
    private static RotaCase RotaGapSupermarketCase()
    {
        RotaCase c = RotaShopCase(1, 2, 7, 300);
        RotaShop shop = c.Shop;
        shop.Cap[0] = 40;
        for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
        {
            int h = cell % 24;
            bool open = h >= 7 && h < 22;
            shop.Wanting[cell] = open ? shop.Wanting[cell] : 0;
            shop.Customers[cell] = Math.Min(shop.Wanting[cell], 40);
        }
        shop.DirtPerCustomer = 360;
        shop.CleanPerHour = 50000;
        shop.Content = 70;
        shop.CleanNow = 80;
        RotaOpenHours(c, 0x7F, 7, 22);
        RotaProblem p = c.Problem;
        ulong afternoons = RotaGapHours(14, 24), sunday = RotaGapHours(0, 8) | afternoons;
        p.Worker[0].Demands = RotaGapWishes(0x03, afternoons);    // Monday, Tuesday mornings
        p.Worker[1].Demands = RotaGapWishes(0x0C, afternoons);    // Wednesday, Thursday
        p.Worker[2].Demands = RotaGapWishes(0x30, afternoons);    // Friday, Saturday
        p.Worker[3].Demands = RotaGapWishes(0x60, sunday);        // Saturday, Sunday from eight
        for (int w = 0; w < 4; w++)
        {
            p.Can[w * 3] = 50;
            p.Worker[w].Wage = 1500;
        }
        // Robin and Harry ask for at least 30 hours and never come on Sundays: the cleaning laid on for their least hours spreads
        // over every open day, so Sunday's share of it stays with nobody, which is no paying hour.
        p.Worker[4].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 30, 50), RotaAsk(RotaDemandKind.FreeDays, 2, 0, 0, 0x40) };   // Robin
        p.Worker[5].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 30, 50), RotaAsk(RotaDemandKind.FreeDays, 2, 0, 0, 0x40) };   // Harry
        p.Worker[6].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 1, 10, 30) };   // Linda
        for (int w = 4; w < 7; w++)
        {
            p.Can[w * 3 + 1] = p.Can[w * 3 + 2] = 50;
            p.Worker[w].Wage = 1200;
        }
        RotaRoster(c, 0, 0, 0x03, 7, 14);
        RotaRoster(c, 1, 0, 0x0C, 7, 14);
        RotaRoster(c, 2, 0, 0x10, 7, 14);
        RotaRoster(c, 2, 0, 0x20, 7, 10);
        RotaRoster(c, 3, 0, 0x20, 10, 14);
        RotaRoster(c, 3, 0, 0x40, 8, 14);
        RotaRoster(c, 4, 1, 0x3F, 17, 22);
        RotaRoster(c, 5, 2, 0x3F, 17, 22);
        RotaRoster(c, 6, 1, 0x40, 12, 22);
        return c;
    }

    private static string RotaGapLadderText(RotaLadderResult l)
    {
        string text = l.Count + " rungs, stop " + l.Stop + " (group " + l.StopGroup + ", gain " + RotaMoneyText(l.StopGain) + " of " + RotaMoneyText(l.StopNeed) + ")";
        for (int i = 0; i < l.Count; i++)
        {
            RotaRung r = l.Rungs[i];
            text += "; " + (r.Kind == RotaRungKind.Hire ? "hire " + r.Hires + " group " + r.Hire[r.Hires - 1] : r.Kind == RotaRungKind.Best ? "best" : "as it is") + " " + r.Sum.Manned + "/" + r.Sum.Hours
                    + " h manned, " + (r.Sum.LostUnmanned + r.Sum.LostFull) + " lost, net " + RotaMoneyText(r.Sum.Net);
        }
        return text;
    }

    private static void RotaHireGapSupermarket()
    {
        RotaCase c = RotaGapSupermarketCase();
        RotaLadderResult l = RotaClimb(c);
        RotaRung now = l.Rungs[0], best = l.Rungs[1];
        string text = RotaGapLadderText(l);
        int tillHire = 0;
        for (int i = 0; i < c.Outlook.Roles.Count; i++)
        {
            tillHire += c.Outlook.Roles[i].Group == 0 ? c.Outlook.Roles[i].Hire : 0;
        }
        Console.WriteLine("  rota hire gaps, GM Foods IV: " + text + "; till hours uncovered in the best week " + (best.Uncovered.Length > 0 ? best.Uncovered[0] : -1));
        Check(now.Sum.Hours == 105 && now.Sum.Manned == 48 && now.Sum.LostUnmanned > 0, "rota hire gaps: GM Foods IV as it is, open 105 hours with somebody at the till in 48 (" + text + ")");
        Check(best.Sum.Manned <= 48 + 2 && tillHire == 0, "rota hire gaps: the people there are keep no more till hours, and the advisor's head count says no cashier is missing (" + tillHire + ")");
        Check(l.Stop != RotaEnd.Covered, "rota hire gaps: with paying till hours uncovered the ladder never ends as covered (" + text + ")");
        bool cashier = l.Count > 2 && l.Rungs[2].Kind == RotaRungKind.Hire && l.Rungs[2].Hire[0] == 0;
        bool told = (l.Stop == RotaEnd.TooLittle || l.Stop == RotaEnd.Stock) && l.StopGroup == 0;
        Check(cashier || told, "rota hire gaps: a cashier is advised where one pays, otherwise the ladder names the till as the one tried (" + text + ")");
        Check(cashier && l.Rungs[2].Sum.Manned > best.Sum.Manned && l.Rungs[2].Gain >= Math.Max(RotaLadder.GainLeast, best.Sum.Net * RotaLadder.ShareLeast / 100),
            "rota hire gaps: here the cashier pays: more till hours manned, five per cent and the least a rung must add");
        int[] shortOf = StaffSurvey.ShortOf(l, c.Shop.Groups);
        Check(best.Uncovered[0] == now.Sum.Hours - now.Sum.Manned && shortOf[0] == (best.Uncovered[0] + 39) / 40 && shortOf[0] == 2,
            "rota hire gaps: the overview's Short counts the best week's uncovered till hours over a full week: about 2 cashiers (" + best.Uncovered[0] + " hours, " + shortOf[0] + ")");
        Check(best.Uncovered[1] == 0 && shortOf[1] == 0, "rota hire gaps: cleaning laid on only for Robin's and Harry's least hours, left with nobody on their free Sunday, is no paying hour: nobody short of a cleaner (" + best.Uncovered[1] + " hours, " + shortOf[1] + ")");
        bool falls = true;
        for (int i = 2; i < l.Count; i++)
        {
            falls &= l.Rungs[i].Uncovered[0] < l.Rungs[i - 1].Uncovered[0];
        }
        Check(falls, "rota hire gaps: each cashier advised leaves fewer till hours uncovered");
    }

    // Two cashiers who can work every hour a till keeps: nothing paying is uncovered, so no hire is tried.
    private static void RotaHireGapCovered()
    {
        RotaCase c = RotaShopCase(1, 0, 2);
        c.Problem.Can[0] = c.Problem.Can[1] = 50;
        c.Problem.Worker[0].Wage = c.Problem.Worker[1].Wage = 1500;
        c.Problem.Worker[0].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 20, 40) };
        c.Problem.Worker[1].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 20, 40) };
        RotaOpenHours(c, 0x7F, 9, 17);
        for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
        {
            int h = cell % 24;
            c.Shop.Customers[cell] = c.Shop.Wanting[cell] = h >= 9 && h < 17 ? c.Shop.Customers[cell] : 0;
        }
        RotaRoster(c, 0, 0, 0x0F, 9, 17);
        RotaRoster(c, 1, 0, 0x70, 9, 17);
        RotaLadderResult l = RotaClimb(c);
        string text = RotaGapLadderText(l);
        Check(l.Count == 2 && l.Stop == RotaEnd.Covered && l.Rungs[1].Sum.Manned == l.Rungs[1].Sum.Hours,
            "rota hire gaps: a shop whose people keep every paying hour keeps its ladder of two rungs, ending as covered (" + text + ")");
        Check(l.Rungs[1].Uncovered.Length >= 1 && l.Rungs[1].Uncovered[0] == 0 && StaffSurvey.ShortOf(l, c.Shop.Groups)[0] == 0,
            "rota hire gaps: and it has no uncovered hours and nobody short");
    }
}
