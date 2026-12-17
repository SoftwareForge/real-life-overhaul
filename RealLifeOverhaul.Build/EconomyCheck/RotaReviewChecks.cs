using System;
using RealLifeOverhaul.Economy;

// The rota review of 2026-12-17: faults found in the planner and what keeps them out.
internal static partial class Program
{
    private static void RotaReviewChecks()
    {
        RotaReviewStamp();
        RotaReviewUnmet();
    }

    // The stamp says whether a sheet still stands. Satisfaction moves a little every game hour, so with it in the stamp a
    // large business never finished, a confirmed fill was refused when an hour passed and the managers' rota failed.
    private static void RotaReviewStamp()
    {
        string stamp = CompanyMethod(CompanySource("RotaGame.cs"), "public static long Stamp(");
        Check(!stamp.Contains("satisfaction"), "rota review: the stamp holds no satisfaction, which moves every game hour (the day in it reads the figures afresh)");
        Check(stamp.Contains("if (day == null)") && stamp.Contains("if (shift == null)"),
            "rota review: a missing day or shift in the week is passed over in the stamp, as the read does, not a fault that drops the business for the session");
    }

    // Thirty people who each ask for seven days and work one: every one of them has a demand unmet, though the list the
    // page tells from holds 24. The cost of it and the person's row are read from every one, not from the list.
    private static void RotaReviewUnmet()
    {
        const int people = 30;
        RotaCase c = RotaShopCase(1, 0, people);
        RotaOpenHours(c, 0x7F, 0, 24);
        for (int w = 0; w < people; w++)
        {
            c.Problem.Can[w] = 50;
            c.Problem.Worker[w].Wage = 1500;
            c.Problem.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Days, 2, 7, 7) };
            c.Now.At[w * c.Shop.Stations] = (short)w;   // one hour each, Monday from midnight on
        }
        c.Solver.Rate(c.Problem, c.Now);
        Check(c.Now.UnmetCount == people && c.Now.Unmet.Count == RotaCatalogue.ReasonsMost && c.Now.UnmetMask.Length >= people && c.Now.UnmetMask[people - 1] == 1
              && RotaBrief.UnmetReason(c.Now, people - 1) >= 0,
            "rota review: somebody past the 24 demands the page tells is still known to have one unmet (" + c.Now.UnmetCount + " unmet, " + c.Now.Unmet.Count + " told)");
        RotaLadderResult l = RotaClimb(c);
        RotaRung now = l.Rungs[0];
        Check(now.DemandCost[0] > 0 && now.DemandCost[people - 1] == now.DemandCost[0],
            "rota review: what an unmet demand costs is counted for the last of thirty as for the first (" + RotaMoneyText(now.DemandCost[0]) + ", " + RotaMoneyText(now.DemandCost[people - 1]) + ")");
    }
}
