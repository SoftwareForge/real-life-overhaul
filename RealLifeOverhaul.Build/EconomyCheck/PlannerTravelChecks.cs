using System;
using RealLifeOverhaul.Planner;
using RealLifeOverhaul.Ui;

internal static partial class Program
{
    // The Planner's way to a place by car or taxi at the game's own rule (0.04 game minutes a metre of straight line, times the
    // game-speed option, a private driver 85% of it), and every screen asking for the pace at the game's clock.
    private static void PlannerTravel()
    {
        // The report: Garment District to Hudson City University said 1 h 57 min by car; that figure is 683 to 689 m of straight line.
        Check(PlannerRules.TravelMinutes(686f, 800) == 117, "planner travel: the old pace gave the reported 1 h 57 min for 686 m");
        int example = PlannerRules.TravelMinutes(686f, PlannerRules.DrivePerMinute);
        Check(example == 33, "planner travel: Garment District to the university, 686 m, is the game's 27.4 minutes and 5 to set off: 33 (" + example + ")");
        bool game = true;
        for (int m = 50; m <= 4000; m += 37)
        {
            int drive = PlannerRules.TravelMinutes(m, PlannerRules.DrivePerMinute) - PlannerRules.SetOffMinutes;
            game &= drive >= m * 0.04 - 0.001 && drive < m * 0.04 + 1.0;
        }
        Check(game, "planner travel: by car every way is the game's 0.04 minutes a metre of straight line, rounded up");
        Check(PlannerRules.TravelMinutes(1000f, PlannerRules.DrivePerMinute) == 45 && PlannerRules.TravelMinutes(1000f, PlannerRules.WalkPerMinute) == 377,
            "planner travel: a kilometre is 40 minutes by car and still 372 on foot, 5 to set off each");

        int ride = PlannerRules.Pace(PlannerRules.DrivePerMinute, 1f, PlannerRules.PrivateDriverRide);
        Check(PlannerRules.TravelMinutes(686f, ride) == 29, "planner travel: a private driver takes 85% of it: 24 minutes and 5 (" + PlannerRules.TravelMinutes(686f, ride) + ")");
        Check(PlannerRules.Pace(PlannerRules.DrivePerMinute, 1f) == PlannerRules.DrivePerMinute && PlannerRules.Pace(PlannerRules.WalkPerMinute, 1f) == PlannerRules.WalkPerMinute,
            "planner travel: at the game's speed of 100% the paces are as written");
        int half = PlannerRules.Pace(PlannerRules.DrivePerMinute, 0.5f);
        Check(half == 2 * PlannerRules.DrivePerMinute && PlannerRules.TravelMinutes(686f, half) == 19,
            "planner travel: at 50% the clock runs half as fast, so the way is half the game minutes: 14 and 5");
        Check(PlannerRules.Pace(PlannerRules.WalkPerMinute, 0.5f) == 2 * PlannerRules.WalkPerMinute, "planner travel: on foot too");
        Check(PlannerRules.Pace(PlannerRules.DrivePerMinute, float.NaN) == PlannerRules.DrivePerMinute && PlannerRules.Pace(0, 0.5f) == 0
              && PlannerRules.Pace(PlannerRules.DrivePerMinute, 1f, 0) == PlannerRules.DrivePerMinute,
            "planner travel: no clock, no pace or no ride leaves the pace as it is");
        Check(PlannerRules.Pace(PlannerRules.DrivePerMinute, 0f) == PlannerRules.Pace(PlannerRules.DrivePerMinute, PlannerRules.SlowestClock)
              && PlannerRules.Pace(PlannerRules.DrivePerMinute, 1e9f) == PlannerRules.Pace(PlannerRules.DrivePerMinute, PlannerRules.FastestClock)
              && PlannerRules.Pace(PlannerRules.DrivePerMinute, float.PositiveInfinity) >= 1,
            "planner travel: a clock stopped or run away is held, never a pace of nothing");

        // The kit's Planner takes the pace from its host, as the phone's app and the director take it from PlannerGame.
        PlannerFlow f = PlanRig(out PlanHost host, 1, h => { h.Specs[1].Metres = 686f; h.Specs[1].Day = h.Today + 1; });
        string note = CoffeeWay(f);
        Check(note != null && note.Contains("about 0 h 33 min by car or taxi") && note.Contains("4 h 20 min on foot"),
            "planner travel: the entry's page says 33 minutes by car for the way, 260 on foot (" + note + ")");
        int drive2 = PlannerRules.Pace(PlannerRules.DrivePerMinute, 0.5f), walk2 = PlannerRules.Pace(PlannerRules.WalkPerMinute, 0.5f);
        f = PlanRig(out host, 1, h => { h.Specs[1].Metres = 686f; h.Specs[1].Day = h.Today + 1; h.Drive = drive2; h.Walk = walk2; });
        note = CoffeeWay(f);
        Check(note != null && note.Contains("about 0 h 19 min by car or taxi") && note.Contains("2 h 13 min on foot"),
            "planner travel: with the game's clock at 50% the page uses the host's paces: 19 and 133 minutes (" + note + ")");

        // Every way in the mod's code is at the game's clock: no screen passes the paces as written.
        string[] users = { "Planner/PlannerDirector.cs", "Planner/PlannerApp.Box.cs", "Planner/PlannerApp.cs", "Planner/PlannerApp.Notes.cs", "Ui/Life/PlannerFlow.cs", "Ui/Life/PlannerScreen.cs" };
        bool clean = true, read = true;
        foreach (string u in users)
        {
            string src = ModSource(u);
            read &= src.Length > 0;
            clean &= !src.Contains("PlannerRules.DrivePerMinute") && !src.Contains("PlannerRules.WalkPerMinute");
        }
        string gameSide = ModSource("Planner/PlannerGame.cs");
        Check(read && clean, "planner travel: no screen of the Planner passes PlannerRules' paces without the game's clock");
        Check(gameSide.Contains("PlannerRules.Pace(PlannerRules.DrivePerMinute, Clock(), PrivateDriver() ? PlannerRules.PrivateDriverRide : 100)")
              && gameSide.Contains("PlannerRules.Pace(PlannerRules.WalkPerMinute, Clock())") && gameSide.Contains("PlayerPrefSettings.GameSpeed")
              && gameSide.Contains("activePrivateDriverContract"),
            "planner travel: PlannerGame reads the game-speed option and the private driver's contract for its paces");
    }

    // the Coffee delivery's way on its page, opened from the Upcoming tab (tomorrow)
    private static string CoffeeWay(PlannerFlow f)
    {
        PlanScene(f);
        for (int i = 0; i < f.Model.RowCount; i++)
        {
            if (f.Model.Rows[i].Title == "Coffee delivery" && f.Press(LifePages.Row, i))
            {
                PlanScene(f);
                return f.Model.Entry != null ? f.Model.Entry.WayNote : null;
            }
        }
        return null;
    }
}
