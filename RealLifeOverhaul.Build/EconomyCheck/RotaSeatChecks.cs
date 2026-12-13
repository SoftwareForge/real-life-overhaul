using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy;

// A workstation kept for the owner by its name ("Michls Seat"): which names count, that a fill empties it and frees whoever sat there, and, from the
// source, that the planner never reads it as a station, a rename is seen at once, and the desk sessions take it first.
internal static partial class Program
{
    private static void RotaSeatChecks()
    {
        foreach (string mine in new[] { "Michls Seat", "michls seat", "MY SEAT", "Seat", "Michael's seat!", "Reserved", "Desk 3 (reserved)", "Reserviert für mich" })
        {
            Check(RotaSeatRules.Mine(mine), "rota seat: \"" + mine + "\" keeps the station for the owner");
        }
        foreach (string other in new[] { null, "", " ", "Seat 1", "Seat 12", "Desk 3", "Seats", "Seating plan", "Computer Workstation", "Preserves" })
        {
            Check(!RotaSeatRules.Mine(other), "rota seat: \"" + (other ?? "no name") + "\" is a station like any other");
        }

        // Somebody at the kept desk is coded as at a station gone: not fixed there, their shift taken out, and nothing of it laid on the grid.
        var week = new List<RotaShift>
        {
            new RotaShift { Day = 0, From = 8, To = 16, Worker = 0, Station = RotaLedger.Gone },
            new RotaShift { Day = 0, From = 8, To = 16, Worker = 1, Station = 0 }
        };
        var fixedWorker = new bool[2];
        RotaLedger.Fixed(week, new[] { true }, 2, fixedWorker);
        Check(!fixedWorker[0] && fixedWorker[1], "rota seat: whoever sits at the kept desk may be placed elsewhere, a headquarters' other desk keeps its holder");
        Check(RotaLedger.Removes(week[0], fixedWorker, new bool[1]), "rota seat: a fill takes the shift at the kept desk out");

        string read = CompanySource("RotaGame.Read.cs"), write = CompanySource("RotaGame.Write.cs"), game = CompanySource("RotaGame.cs");
        Check(InOrder(CompanyMethod(read, "private static void ReadStations("), "RotaSeatRules.Mine(item.alias)", "sheet.Seats.Add(Name(item))", "taken = null", "if (taken != null)"),
            "rota seat: the kept desk is no station of the planner's, and the page can name it");
        Check(InOrder(CompanyMethod(write, "private static RotaShift Coded(WorkShift shift, BuildingRegistration reg, int d)"), "StationAt.TryGetValue", "RotaSeatRules.Mine(", "RotaLedger.Gone"),
            "rota seat: a shift at the kept desk counts as at a station gone");
        Check(CompanyMethod(game, "public static long Stamp(").Contains("RotaSeatRules.Mine(item.Value.alias)"), "rota seat: a desk renamed has the week worked out again");
        string desk = ModSource(@"Sessions\SessionGame.cs").Replace("\r\n", "\n");
        Check(CompanyMethod(desk, "public static EmployeeStationController OwnDesk(").Contains("RotaSeatRules.Mine(") && CompanyMethod(desk, "public static int Roster(").Contains("RotaSeatRules.Mine("),
            "rota seat: the sessions take the kept desk first, and look again when one is renamed");
        foreach (string lang in new[] { "en", "pt", "zh-cn" })
        {
            string words = System.IO.File.ReadAllText(ModSourcePath(@"..\Locales\" + lang + ".json"));
            Check(words.Contains("\"reallife_rota_seat\""), "rota seat: the page's line in " + lang);
        }
    }
}
