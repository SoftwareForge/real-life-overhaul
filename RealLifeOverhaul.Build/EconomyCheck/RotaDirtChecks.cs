using System;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.GameUi;

// The floor spot by spot (owner 2026-12-13): RotaDirt runs a week as the game dirties and cleans it, the ladder lays the
// cleaning so that no open hour falls under the least (RotaLadder.Dirt), in one to three shifts a day, and
// judges a week by the people it went to: their skill and their satisfaction (RotaLadder.DirtJudge).
internal static partial class Program
{
    private static void RotaDirtChecks()
    {
        RotaDirtArithmetic();
        RotaDirtAgainstSpots();
        RotaDirtSplit();
        RotaDirtPeople();
        RotaDirtHelpers();
        RotaDirtHire();
        RotaDirtNone();
        RotaDirtSteps();
        RotaDirtGenerated();
        RotaDirtSources();
    }

    // A floor of 100 spots: half are never dirtied, a till's 10 get most of it, the rest a little.
    private static void RotaDirtFloor(RotaShop shop, float scale = 1f, int force = 1)
    {
        var spots = new float[100];
        for (int i = 0; i < 50; i++)
        {
            spots[i] = (i < 10 ? 0.8f : 0.2f) * scale;
        }
        shop.Dirt.Read(spots, spots.Length, force);
        shop.DirtPerCustomer = Math.Max(1, shop.Dirt.Mean());
        shop.CleanPerHour = 50000 / force;
        shop.DirtEvents = 100;
        shop.CleanHours = Math.Max(1, 1000 * shop.DirtPerCustomer / shop.CleanPerHour);
    }

    // One till open 7 to 23 every day with two till people, and cleaners of these skills who ask for 35 to 45 hours.
    private static RotaCase RotaDirtCase(params int[] skills)
    {
        RotaCase c = RotaShopCase(1, 1, 3 + skills.Length, 200);
        RotaShop shop = c.Shop;
        shop.Margin = 2000;
        shop.Takings = 4000;
        shop.Content = 70;
        shop.CleanNow = 80;
        shop.StationWage[1] = 900;
        shop.Cap[0] = 40;
        for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
        {
            int h = cell % 24;
            shop.Wanting[cell] = shop.Customers[cell] = h >= 7 && h < 23 ? Math.Min(40, shop.Wanting[cell]) : 0;
        }
        RotaOpenHours(c, 0x7F, 7, 23);
        RotaProblem p = c.Problem;
        for (int w = 0; w < 3; w++)
        {
            p.Can[w * 2] = 50;
            p.Worker[w].Wage = 1500;
            p.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 30, 45) };
        }
        RotaRoster(c, 0, 0, 0x7F, 7, 13);
        RotaRoster(c, 1, 0, 0x7F, 13, 18);
        RotaRoster(c, 2, 0, 0x7F, 18, 23);
        for (int k = 0; k < skills.Length; k++)
        {
            p.Can[(3 + k) * 2 + 1] = (byte)skills[k];
            p.Worker[3 + k].Wage = 900;
            p.Worker[3 + k].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 30, 45) };
        }
        RotaDirtFloor(shop, 0.5f);   // one good cleaner can just keep it at the least
        return c;
    }

    private static void RotaDirtArithmetic()
    {
        var d = new RotaDirt();
        Check(!d.Known && d.Cleanliness() == 100000, "rota dirt: a floor not read is not known and clean");
        d.Read(new[] { 1f, 1f, 0f, 0f }, 4, 2);
        Check(d.Known && d.Mean() == 500, "rota dirt: two of four spots take a point a customer, half a point on average (" + d.Mean() + ")");
        d.Serve(4);
        Check(d.Cleanliness() == 98000, "rota dirt: dirt under five points counts once (" + d.Cleanliness() + ")");
        d.Serve(6);
        Check(d.Cleanliness() == 90000, "rota dirt: dirt that shows counts twice (" + d.Cleanliness() + ")");
        Check(d.Power(80, 50) == 20000 && d.Power(0, 100) == 0 && d.Power(80, 0) == 0, "rota dirt: an hour takes off skill by satisfaction over the cleaners the floor needs");
        d.Clean(7000);
        Check(d.Cleanliness() == 98500, "rota dirt: cleaning takes it off every spot (" + d.Cleanliness() + ")");
        d.Clean(50000);
        Check(d.Cleanliness() == 100000, "rota dirt: a clean floor gets no cleaner");
        d.Serve(1000);
        Check(d.Cleanliness() == 0, "rota dirt: a spot is never dirtier than the game lets it be (" + d.Cleanliness() + ")");
        d.Clear();
        Check(!d.Known, "rota dirt: cleared, it is not known");
        d.Read(new float[5], 5, 1);
        Check(!d.Known, "rota dirt: a floor no customer dirties is not known");
        Check(RotaDirt.Aim > RotaDirt.Least, "rota dirt: a plan is laid for more than the least, as customers come by chance");
    }

    // The kinds of spots against every spot run for itself, over random floors, customers and cleaning.
    private static void RotaDirtAgainstSpots()
    {
        double worst = 0;
        for (int seed = 1; seed <= 60; seed++)
        {
            _rotaSeed = (uint)(seed * 6007 + 3);
            int n = 60 + RotaNext(200), force = 1 + RotaNext(3);
            var rate = new float[n];
            var level = new double[n];
            for (int i = 0; i < n; i++)
            {
                rate[i] = RotaNext(3) == 0 ? 0f : RotaNext(1000) * RotaNext(1000) / 1000000f;
            }
            var d = new RotaDirt();
            d.Read(rate, n, force);
            var served = new int[RotaCatalogue.Cells];
            var power = new int[RotaCatalogue.Cells];
            var clean = new int[RotaCatalogue.Cells];
            for (int cell = 0; cell < served.Length; cell++)
            {
                served[cell] = cell % 24 >= 7 ? RotaNext(25) : 0;
                power[cell] = RotaNext(6) == 0 ? d.Power(30 + RotaNext(70), 100) : 0;
            }
            d.Spotless();
            d.Week(served, power, clean);
            for (int cell = 0; cell < served.Length; cell++)
            {
                double mean = 0, shows = 0;
                for (int i = 0; i < n; i++)
                {
                    mean += level[i] / n;
                    shows += level[i] >= 5 ? level[i] / n : 0;
                    level[i] = Math.Max(0, Math.Min(100, level[i] + served[cell] * rate[i]) - power[cell] / 1000.0);
                }
                worst = Math.Max(worst, Math.Abs(Math.Max(0, 100 - mean - shows) - clean[cell] / 1000.0));
            }
        }
        Check(worst < 5, "rota dirt: a few kinds of spots come to what every spot for itself does (at most " + worst.ToString("0.0") + " points apart over 60 floors)");
    }

    // The shifts a station is cleaned in on a day by the main cleaners, and the shortest of them.
    private static int RotaDirtRuns(RotaRung r, int day, int station, int stations, out int shortest, out bool same)
    {
        int runs = 0, run = 0, who = -1;
        shortest = 24;
        same = false;
        for (int h = 0; h <= 24; h++)
        {
            int w = h < 24 ? r.Plan.At[(day * 24 + h) * stations + station] : -1;
            if (w >= 0)
            {
                same |= run == 0 && runs > 0 && w == who;
                who = w;
                run++;
                continue;
            }
            runs += run > 0 ? 1 : 0;
            shortest = run > 0 ? Math.Min(shortest, run) : shortest;
            run = 0;
        }
        return runs;
    }

    // A long day and one good cleaner: a few shifts a day by the same person keep every open hour clean, where the mean dirt's one block does not.
    private static void RotaDirtSplit()
    {
        RotaCase c = RotaDirtCase(90);
        RotaRung best = RotaClimb(c).Rungs[1];
        int most = 0, least = 24;
        bool same = false;
        for (int d = 0; d < 7; d++)
        {
            most = Math.Max(most, RotaDirtRuns(best, d, 1, 2, out int shortest, out bool again));
            least = Math.Min(least, shortest);
            same |= again;
        }
        Check(best.CleanShort == 0 && best.CleanLow >= RotaDirt.Least, "rota dirt: no open hour of a long day is under the least (lowest " + best.CleanLow + ")");
        Check(most >= 2 && most <= RotaLadder.RunsMost && least >= RotaLadder.RunLeast && same && best.HoursOf[3] >= 30 && best.HoursOf[3] <= 45,
            "rota dirt: it is cleaned in two or three shifts a day of two hours or more by the same person, inside the hours they ask for (" + most + " a day, shortest " + least + ", "
            + best.HoursOf[3] + " h)");
        RotaCase plain = RotaDirtCase(90);
        plain.Shop.Dirt.Clear();
        RotaRung block = RotaClimb(plain).Rungs[1];
        var judge = new RotaLadderResult();
        RotaClimb(c, RotaMode.Auto, false, judge);
        int short_ = c.Maker.Judge(block.Plan, block.Open, block.Open, block.Served, out int low, out _);
        Check(short_ > 0 && low < best.CleanLow && block.CleanLow == -1, "rota dirt: one shift a day by the mean dirt would leave " + short_ + " open hours too dirty (lowest " + low + ")");
    }

    // The same rota by a poor or an unhappy cleaner is told as dirty as it is, and the better cleaner is put to it first at any wage.
    private static void RotaDirtPeople()
    {
        RotaRung good = RotaClimb(RotaDirtCase(90)).Rungs[1], poor = RotaClimb(RotaDirtCase(15)).Rungs[1];
        Check(good.CleanShort == 0 && poor.CleanShort > 0 && poor.CleanLow < good.CleanLow, "rota dirt: somebody who cleans badly is not counted as a cleaner like any other ("
            + poor.CleanShort + " hours too dirty, lowest " + poor.CleanLow + ")");
        RotaCase sad = RotaDirtCase(90);
        sad.Problem.Worker[3].Mood = 20;
        RotaRung unhappy = RotaClimb(sad).Rungs[1];
        Check(unhappy.CleanShort > 0 && unhappy.CleanLow < good.CleanLow, "rota dirt: nor somebody good but unhappy (" + unhappy.CleanShort + " hours, lowest " + unhappy.CleanLow + ")");
        RotaCase two = RotaDirtCase(15, 90);
        two.Problem.Worker[3].Wage = 500;
        two.Problem.Worker[4].Wage = 2500;
        for (int w = 3; w < 5; w++)
        {
            two.Problem.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 0, 45) };
        }
        RotaRung both = RotaClimb(two).Rungs[1];
        Check(both.CleanShort == 0 && both.HoursOf[4] > both.HoursOf[3], "rota dirt: the better cleaner is put to it first though they cost more (" + both.HoursOf[4] + " h against " + both.HoursOf[3] + ", " + both.CleanShort + " hours too dirty)");
    }

    // A cleaner with too few hours: the till people who can clean a little help in hours their till leaves them, and only then.
    private static void RotaDirtHelpers()
    {
        RotaRung[] best = new RotaRung[3];
        for (int k = 0; k < 3; k++)
        {
            RotaCase c = RotaDirtCase(90);
            c.Problem.Worker[3].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 10, k < 2 ? 14 : 45) };
            for (int w = 0; w < 3 && k > 0; w++)
            {
                c.Problem.Can[w * 2 + 1] = 60;
                c.Problem.Side[w * 2 + 1] = 1;
            }
            best[k] = RotaClimb(c).Rungs[1];
        }
        int helped = best[1].Sum.CleanHours - best[1].HoursOf[3];
        Check(best[0].CleanShort > 0 && best[1].CleanShort < best[0].CleanShort && helped > 0 && best[1].Out == 0, "rota dirt: where the cleaner has too few hours, till people who can clean help ("
            + best[1].CleanShort + " hours too dirty against " + best[0].CleanShort + ", " + helped + " h by them)");
        Check(best[2].CleanShort == 0 && best[2].Sum.CleanHours == best[2].HoursOf[3], "rota dirt: where the cleaner does it alone, nobody else cleans");
    }

    // Nobody, or nobody good enough: a cleaner is advised, and the floor is cleaner with them.
    private static void RotaDirtHire()
    {
        foreach (int[] skills in new[] { new int[0], new[] { 12 } })
        {
            RotaCase c = RotaDirtCase(skills);
            RotaLadderResult l = RotaClimb(c);
            RotaRung best = l.Rungs[1], last = l.Rungs[l.Count - 1];
            bool cleaner = false;
            for (int i = 0; i < last.Hires; i++)
            {
                cleaner |= last.Hire[i] == 1;
            }
            Check(best.CleanShort > 0 && cleaner && last.CleanShort < best.CleanShort && last.CleanLow > best.CleanLow,
                "rota dirt: with " + (skills.Length == 0 ? "nobody to clean" : "only a poor cleaner") + " a cleaner is advised and the floor is cleaner with them (" + best.CleanShort + " hours too dirty, then "
                + last.CleanShort + "; " + RotaGapLadderText(l) + ")");
        }
        RotaLadderResult enough = RotaClimb(RotaDirtCase(90));
        bool none = true;
        for (int i = 0; i < enough.Count; i++)
        {
            none &= !enough.Rungs[i].ForClean;
        }
        Check(none, "rota dirt: where the floor stays clean nobody is hired for cleaning alone");
    }

    private static void RotaDirtNone()
    {
        RotaCase service = RotaDirtCase(90), shut = RotaDirtCase(90);
        service.Shop.Cleaned = true;
        RotaRung r = RotaClimb(service).Rungs[1];
        Check(r.CleanLow == -1 && r.CleanShort == 0 && r.Sum.CleanHours == 0, "rota dirt: where a service cleans, the floor is nobody's here");
        for (int cell = 6 * 24; cell < 7 * 24; cell++)
        {
            shut.Shop.Open[cell] = false;
            shut.Shop.Customers[cell] = shut.Shop.Wanting[cell] = 0;
        }
        RotaRung week = RotaClimb(shut).Rungs[1];
        Check(RotaHoursOf(week.Plan, 3, 6) == 0 && week.CleanShort == 0, "rota dirt: a day it stays shut is not cleaned, as the game would not, and the next day still opens clean enough");
    }

    private static void RotaDirtSteps()
    {
        RotaCase a = RotaDirtCase(60, 30), b = RotaDirtCase(60, 30);
        RotaLadderResult once = RotaClimb(a), stepped = RotaClimb(b, RotaMode.Auto, true);
        bool same = once.Count == stepped.Count && once.Steps == stepped.Steps;
        for (int i = 0; same && i < once.Count; i++)
        {
            same &= once.Rungs[i].Sum.Net == stepped.Rungs[i].Sum.Net && once.Rungs[i].CleanLow == stepped.Rungs[i].CleanLow;
            for (int k = 0; same && k < RotaCatalogue.Cells * 2; k++)
            {
                same &= once.Rungs[i].Plan.At[k] == stepped.Rungs[i].Plan.At[k];
            }
        }
        Check(same, "rota dirt: made a few steps a frame it is the same ladder");
    }

    // The hire checks' generated shops with a floor of their own: nobody outside what they ask for, shifts of the shape promised,
    // and over all of them far fewer open hours too dirty than cleaning by the mean dirt leaves.
    private static void RotaDirtGenerated()
    {
        int shops = 0, now = 0, before = 0, wrong = 0, worse = 0;
        string first = null;
        for (int seed = 1; seed <= 300; seed++)
        {
            RotaCase c = RotaHireRandom(seed), plain = RotaHireRandom(seed);
            int stations = c.Shop.Stations;
            if (c.Shop.GroupKind[c.Shop.Groups - 1] != RotaGroupKind.Cleaning)
            {
                continue;
            }
            shops++;
            float scale = 0.2f + seed % 5 * 0.15f;
            c.Shop.Content = plain.Shop.Content = 70;
            c.Shop.CleanNow = plain.Shop.CleanNow = 80;
            RotaDirtFloor(c.Shop, scale);
            RotaDirtFloor(plain.Shop, scale);
            plain.Shop.Dirt.Clear();
            RotaRung mean = RotaClimb(plain).Rungs[1];
            RotaRung spot = RotaClimb(c).Rungs[1];
            var served = new int[RotaCatalogue.Cells];
            for (int cell = 0; cell < served.Length; cell++)
            {
                served[cell] = c.Outlook.Best[cell] ? c.Shop.Customers[cell] : 0;
            }
            int left = c.Maker.Judge(spot.Plan, spot.Open, c.Outlook.Best, served, out _, out _);
            int was = c.Maker.Judge(mean.Plan, mean.Open, c.Outlook.Best, served, out _, out _);
            now += left;
            before += was;
            worse += left > was + 5 ? 1 : 0;
            bool ok = spot.Out == 0;
            for (int d = 0; d < 7 && ok; d++)
            {
                ok &= RotaDirtRuns(spot, d, stations - 1, stations, out _, out _) <= RotaLadder.RunsMost + 1;
            }
            wrong += ok ? 0 : 1;
            first = first ?? (ok ? null : "seed " + seed);
        }
        Console.WriteLine("  rota dirt over " + shops + " generated shops with cleaning: " + now + " open hours too dirty in the best weeks, " + before + " by the mean dirt; more in " + worse);
        Check(shops > 50 && wrong == 0, "rota dirt: over generated shops everybody stays inside the hours they ask for and the day's cleaning in a few shifts" + (first != null ? " (" + first + ")" : string.Empty));
        Check(now < before && worse == 0, "rota dirt: over generated shops fewer open hours are too dirty than by the mean dirt (" + now + " against " + before + ", more than five more in " + worse + ")");
    }

    private static void RotaDirtSources()
    {
        string read = CompanySource("RotaGame.Dirt.cs"), hook = CompanySource("RotaGame.Read.cs"), brief = CompanySource("CompanyApp.RotaBrief.cs");
        string survey = CompanySource("CompanyApp.RotaSurvey.cs");
        Check(hook.Contains("ReadDirt(sheet, reg, Mathf.RoundToInt(force));") && read.Contains("entry.itemSales[k]") && read.Contains("DirtPerTime * Mathf.Ceil(DirtShare * affects.Count) / affects.Count * times"),
            "rota dirt: the floor is read from what the last days' customers bought and the spots each item touches");
        Check(read.Contains("shop.Dirt.Clear();") && read.Contains("its cleaning is planned by the mean dirt"), "rota dirt: a fault reading it falls back on the mean dirt and says so once");
        Check(MemberText(brief, "private static void RotaCleanRow(").Contains("RotaFloorRow(box, r);") && brief.Contains("\"reallife_rota_brief_floor_short\"")
              && brief.Contains("\"reallife_rota_brief_floor_ok\"") && brief.Contains("r.CleanLow < BusinessCatalogue.FirePass ? CellTone.Red : CellTone.Yellow"),
            "rota dirt: the summary says how clean the plan keeps the floor, red where a fire inspection would fail too");
        Check(survey.Contains("_statusWords.Floor = CompanyText.T(\"reallife_rota_st_floor\");"), "rota dirt: the list names a floor too dirty");
        RotaLadderResult l = SurveyLadder(0, RotaEnd.Covered);
        l.Rungs[0].Sum.Net = l.Rungs[1].Sum.Net = 100000;
        l.Rungs[0].CleanShort = 9;
        l.Rungs[0].CleanLow = 40;
        StaffSurvey s = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, new string[0], null);
        Check(SvStatus(s, 3, 0, out CellTone tone) == "Too dirty: 9 h a week" && tone == CellTone.Yellow, "rota dirt: a rota that leaves open hours too dirty is not optimal in the list");
        Check(CompanySource("../../Business/BusinessCatalogue.cs").Contains("HealthPass = 75;") && RotaDirt.Least == 90, "rota dirt: the least is 90, well over what a health inspection passes at");
    }
}
