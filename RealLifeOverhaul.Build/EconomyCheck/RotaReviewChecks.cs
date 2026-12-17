using System;
using RealLifeOverhaul.Economy;

// The rota review of 2026-12-17: faults found in the planner and what keeps them out.
internal static partial class Program
{
    private static void RotaReviewChecks()
    {
        RotaReviewStamp();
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
}
