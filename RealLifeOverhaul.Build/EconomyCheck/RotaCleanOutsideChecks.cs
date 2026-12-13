using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy;

// Cleaning outside the opening hours (RotaLadder.Clean.cs, RotaFit, RotaShiftRules.Lanes): the game cleans in every hour of a day the
// business opens (BuildingCleanliness.SimulateCleaning asks only for ScheduleDay.isOpen), so a cleaner whose least hours the opening
// hours do not hold is given the rest beside them on such a day; never on a day the plan shuts, never past twelve hours a shift,
// always below fourteen a day, never in hours the cleaner will not work. Where the opening hours hold the cleaning, the ladder is the one it was
// (CleanInHours). "Fill the gaps" takes such a shift, the write keeps it, and the confirm says the HR manager's auto fill would not.
internal static partial class Program
{
    private static void RotaCleanOutsideChecks()
    {
        RotaCleanSouvenirs();
        RotaCleanNight();
        RotaCleanShutDay();
        RotaCleanBound();
        RotaCleanSupermarket();
        RotaCleanRules();
        RotaCleanGenerated();
        RotaCleanOutsideFixes();
    }

    // What breaks the rules for cleaning outside the opening hours in a rung, or null: somebody at work on a day it shuts, outside
    // the opening hours at a station that is not cleaning, there in an hour or on a day they will not work, a shift over twelve
    // hours, a day over fourteen (on a day that cleans outside the opening hours: fourteen or more), or two cleaning shifts on such a day.
    private static string RotaCleanWrong(RotaCase c, RotaRung r)
    {
        int stations = c.Shop.Stations;
        for (int d = 0; d < 7; d++)
        {
            bool on = false;
            for (int h = 0; h < 24; h++)
            {
                on |= r.Open[d * 24 + h];
            }
            for (int w = 0; w < r.Workers; w++)
            {
                int day = 0, run = 0, cleanRuns = 0, last = -2, station = -1;
                bool beyond = false;
                for (int h = 0; h < 24; h++)
                {
                    int cell = d * 24 + h, at = -1;
                    for (int s = 0; s < stations && at < 0; s++)
                    {
                        at = r.Plan.At[cell * stations + s] == w ? s : -1;
                    }
                    if (at < 0)
                    {
                        run = 0;
                        continue;
                    }
                    run = at == station ? run : 0;   // a shift is a run at one station (the game's WorkShift)
                    station = at;
                    bool cleaning = c.Shop.GroupKind[c.Shop.Group[at]] == RotaGroupKind.Cleaning;
                    if (!on)
                    {
                        return "worker " + w + " works on day " + d + ", which the plan shuts";
                    }
                    if (!r.Open[cell] && !cleaning)
                    {
                        return "worker " + w + " stands at a station that is not cleaning at " + h + ":00 on day " + d + ", outside the opening hours";
                    }
                    if (!r.Open[cell] && w < c.Problem.Workers)
                    {
                        foreach (RotaDemand q in c.Problem.Worker[w].Demands)
                        {
                            if ((q.Kind == RotaDemandKind.NoHours && ((q.Mask >> h) & 1UL) != 0) || (q.Kind == RotaDemandKind.FreeDays && ((q.Mask >> d) & 1UL) != 0))
                            {
                                return "worker " + w + " cleans at " + h + ":00 on day " + d + ", which they will not work";
                            }
                        }
                    }
                    beyond |= !r.Open[cell];
                    cleanRuns += cleaning && last != h - 1 ? 1 : 0;
                    last = cleaning ? h : last;
                    day++;
                    run++;
                    if (run > RotaCatalogue.ShiftCap)
                    {
                        return "worker " + w + " has a shift over " + RotaCatalogue.ShiftCap + " hours on day " + d;
                    }
                }
                if (day > RotaCatalogue.DayCap || (beyond && (day >= RotaCatalogue.DayCap || cleanRuns > 1)))
                {
                    return "worker " + w + " works " + day + " hours in " + cleanRuns + " cleaning shifts on day " + d;
                }
            }
        }
        return null;
    }

    private static int RotaCleanHoursOutside(RotaCase c, RotaRung r) => RotaLadder.CleanOutside(c.Shop, r.Open, r.Plan);

    // The souvenir shop: the best week opens only the cashier's 30 hours (the no-gap rule); the cleaner, who asks for 35, keeps them,
    // the five the opening hours do not hold beside them. Before, the cleaner was left out and the floor went dirty.
    private static void RotaCleanSouvenirs()
    {
        foreach (int mode in new[] { RotaMode.Auto, RotaMode.StaffFirst, RotaMode.Lean })
        {
            RotaCase o = RotaSouvenirs(), c = RotaSouvenirs();
            o.Maker.CleanInHours = true;
            RotaLadderResult before = RotaClimb(o, mode), l = RotaClimb(c, mode);
            RotaRung was = before.Rungs[1], best = l.Rungs[1], now = l.Rungs[0];
            string text = " (mode " + mode + ": " + RotaGapLadderText(l) + ")";
            Check(was.HoursOf[1] == 0 && was.Left.Count == 1 && was.Left[0].Why == RotaClash.Closed,
                "rota clean outside: in the opening hours only, the souvenir shop's best week left the cleaner out" + text);
            Check(best.Sum.Hours == 30 && best.Sum.Manned == 30 && best.HoursOf[1] == 35 && best.Left.Count == 0 && best.Usable && RotaLadder.Writable(best),
                "rota clean outside: now the best week still opens only the cashier's 30 hours, and the cleaner keeps the 35 hours they ask for" + text);
            Check(RotaCleanHoursOutside(c, best) == 5 && best.Sum.CleanHours == 35, "rota clean outside: five of them outside the opening hours (" + RotaCleanHoursOutside(c, best) + ")" + text);
            string wrong = RotaCleanWrong(c, best);
            Check(wrong == null, "rota clean outside: on days it opens, a shift a day, none over twelve hours (" + wrong + ")" + text);
            bool beside = true;
            for (int d = 0; d < 7; d++)
            {
                for (int h = 0; h < 24; h++)
                {
                    int cell = d * 24 + h;
                    bool cleans = best.Plan.At[cell * 2 + 1] == 1, prev = h > 0 && (best.Open[cell - 1] || best.Plan.At[(cell - 1) * 2 + 1] == 1),
                         next = h < 23 && (best.Open[cell + 1] || best.Plan.At[(cell + 1) * 2 + 1] == 1);
                    beside &= !cleans || best.Open[cell] || prev || next;
                }
            }
            Check(beside, "rota clean outside: each day's cleaning runs on from the opening hours" + text);
            Check(best.Sum.Net > was.Sum.Net && best.Sum.Net >= now.Sum.Net && best.Sum.Clean < was.Sum.Clean && best.Sum.Wages > was.Sum.Wages,
                "rota clean outside: and the week, the floor cleaner and the cleaner's wages paid for every hour, comes to more than it did ("
                + RotaMoneyText(best.Sum.Net) + " against " + RotaMoneyText(was.Sum.Net) + ", as it is " + RotaMoneyText(now.Sum.Net) + ")" + text);
        }
        RotaCase one = RotaSouvenirs(), two = RotaSouvenirs();
        Check(RotaLadderHash(RotaClimb(one)) == RotaLadderHash(RotaClimb(two, RotaMode.Auto, true)), "rota clean outside: the ladder made a step at a time is the one made in one go");

        // A plan that keeps the cleaning as it is (RotaProblem.Keep, nobody placed there, as RotaPickRules.Put leaves it): on a floor dirty enough that
        // cleaning hours pay, the ladder picks none, so none is uncovered and no cleaner is wanted.
        RotaCase dirty = RotaCleanDirty(), kept = RotaCleanDirty();
        kept.Problem.Keep[1] = true;
        for (int w = 0; w < kept.Problem.Workers; w++)
        {
            kept.Problem.Can[w * kept.Problem.Stations + 1] = 0;
        }
        RotaLadderResult dirtyLadder = RotaClimb(dirty), keptLadder = RotaClimb(kept);
        int keptShort = 0, keptHires = 0, group = kept.Shop.Group[1];
        for (int i = 0; i < keptLadder.Count; i++)
        {
            RotaRung r = keptLadder.Rungs[i];
            keptShort += r.Uncovered != null && r.Uncovered.Length > group ? r.Uncovered[group] : 0;
            keptHires += r.Kind == RotaRungKind.Hire && r.Hire[r.Hires - 1] == group ? 1 : 0;
        }
        Check(dirtyLadder.StopGroup == group && keptShort == 0 && keptHires == 0 && keptLadder.StopGroup != group,
            "rota clean outside: where the ladder would want a cleaner, a plan that keeps the cleaning leaves no cleaning hour uncovered and asks for none ("
            + keptShort + ", " + RotaGapLadderText(keptLadder) + ")");
    }

    // A cleaner who asks for 60 hours and no shift between 22:00 and 6:00: the hours they get outside the opening hours are never in
    // those, and no day is over twelve hours.
    private static void RotaCleanNight()
    {
        foreach (int mode in new[] { RotaMode.Auto, RotaMode.StaffFirst, RotaMode.Lean })
        {
            RotaCase c = RotaSouvenirs();
            c.Problem.Worker[1].Demands = new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 60, 70), RotaAsk(RotaDemandKind.NoHours, RotaCatalogue.PriorityHigh, 0, 0, RotaGapHours(22, 24) | RotaGapHours(0, 6)) };
            RotaLadderResult l = RotaClimb(c, mode);
            RotaRung best = l.Rungs[1];
            string wrong = RotaCleanWrong(c, best), text = " (mode " + mode + ": " + RotaGapLadderText(l) + ")";
            Check(best.Sum.Hours == best.Sum.Manned && best.HoursOf[1] >= 60 && best.HoursOf[1] <= 70 && best.Left.Count == 0,
                "rota clean outside: a cleaner who asks for 60 hours is given them in a week open 30 (" + best.HoursOf[1] + ", " + RotaCleanHoursOutside(c, best) + " outside)" + text);
            Check(wrong == null, "rota clean outside: never between 22:00 and 6:00, which they will not work, nor over twelve hours a day (" + wrong + ")" + text);
        }
    }

    // The cashier never comes on Sundays: the best week shuts Sunday, and the cleaner cleans on none of it.
    private static void RotaCleanShutDay()
    {
        RotaCase c = RotaSouvenirs();
        c.Problem.Worker[0].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 1, 20, 30), RotaAsk(RotaDemandKind.FreeDays, RotaCatalogue.PriorityHigh, 0, 0, 0x40) };
        RotaLadderResult l = RotaClimb(c);
        bool sundayShut = true, wrongAny = false;
        string first = null;
        for (int i = 1; i < l.Count; i++)
        {
            string wrong = RotaCleanWrong(c, l.Rungs[i]);
            wrongAny |= wrong != null;
            first = first ?? wrong;
        }
        RotaRung best = l.Rungs[1];
        for (int h = 0; h < 24; h++)
        {
            sundayShut &= !best.Open[6 * 24 + h] && best.Plan.At[(6 * 24 + h) * 2 + 1] < 0;
        }
        Check(sundayShut && best.HoursOf[1] >= 35 && best.Left.Count == 0, "rota clean outside: a day the no-gap rule shuts has no cleaning, and the cleaner has their hours on the others ("
            + best.HoursOf[1] + ", " + RotaGapLadderText(l) + ")");
        Check(!wrongAny, "rota clean outside: nor does any rung clean on a day it shuts (" + first + ")");
    }

    // A cleaner who works only at weekends, where the cashier never does: the best week shuts the weekend, and with it their work. The
    // page and the confirm say it closes the work done in those hours.
    private static void RotaCleanBound()
    {
        RotaCase c = RotaSouvenirs();
        c.Problem.Worker[0].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 1, 20, 30), RotaAsk(RotaDemandKind.FreeDays, RotaCatalogue.PriorityHigh, 0, 0, 0x60) };
        c.Problem.Worker[1].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 1, 20, 24), RotaAsk(RotaDemandKind.FreeDays, RotaCatalogue.PriorityHigh, 0, 0, 0x1F) };
        Array.Fill(c.Now.At, (short)-1);
        RotaRoster(c, 0, 0, 0x1F, 10, 16);
        RotaRoster(c, 1, 1, 0x60, 8, 18);
        RotaLadderResult l = RotaClimb(c, RotaMode.StaffFirst);
        RotaRung best = l.Rungs[1];
        Check(best.HoursOf[1] == 0 && best.Left.Count == 1 && best.Left[0].Why == RotaClash.Closed && RotaCleanHoursOutside(c, best) == 0,
            "rota clean outside: a weekend cleaner gets no hours on the weekdays they will not work, and is left out because the plan shut the weekend (" + RotaGapLadderText(l) + ")");
        Check(best.Sum.Net < l.Rungs[0].Sum.Net && RotaLadder.ClosesWork(c.Problem, l, best) && l.Count > 2 && !RotaLadder.ClosesWork(c.Problem, l, l.Rungs[2]),
            "rota clean outside: so that week is worth less, and the page says it closes the work done in those hours; the hire's week does not");
    }

    // GM Foods IV with Robin and Harry asking for 45 hours: the best week opens the 48 hours with a cashier, and both keep their 45.
    private static void RotaCleanSupermarket()
    {
        foreach (int mode in new[] { RotaMode.Auto, RotaMode.Lean, RotaMode.StaffFirst })
        {
            RotaCase o = RotaGapCleanersCase(), c = RotaGapCleanersCase();
            o.Maker.CleanInHours = true;
            c.Maker.NoLetGo = true;   // whether the shop does better without one of them is RotaLetGoChecks' matter: here, that the week left nobody out
            RotaLadderResult before = RotaClimb(o, mode), l = RotaClimb(c, mode);
            RotaRung best = l.Rungs[1], was = before.Rungs[1];
            string wrong = RotaCleanWrong(c, best), text = " (mode " + mode + ": " + RotaGapLadderText(l) + ")";
            Check(was.Left.Count == 2 && was.HoursOf[4] == 0 && was.HoursOf[5] == 0, "rota clean outside: in the opening hours only, GM Foods IV's best week left Robin and Harry out" + text);
            Check(best.Sum.Hours == 48 && best.Sum.Manned == 48 && best.Left.Count == 0 && best.HoursOf[4] >= 45 && best.HoursOf[5] >= 45 && RotaCleanHoursOutside(c, best) > 0,
                "rota clean outside: now its best week still opens only the 48 hours with a cashier, and Robin and Harry keep their 45 (" + best.HoursOf[4] + ", " + best.HoursOf[5] + ", "
                + RotaCleanHoursOutside(c, best) + " outside)" + text);
            Check(wrong == null, "rota clean outside: never on their free Sunday, a shift a day, none over twelve hours (" + wrong + ")" + text);
            StaffSurvey s = StaffSurvey.Summarize("p", 1, 0, l, StaffSurvey.ShortOf(l, c.Shop.Groups), new[] { "Cashier", "Cleaner" }, new[] { "Ann", "Bob", "Cid", "Dee", "Robin", "Harry", "Linda" }, new bool[7]);
            Check(s.Surplus.Length == 0, "rota clean outside: and the staff overview names nobody as surplus (" + string.Join(", ", s.Surplus) + ")" + text);
        }
    }

    // The pieces: how far an hour is from the opening hours, a cleaner's room, the lanes, Fill the gaps, the write, the confirm.
    private static void RotaCleanRules()
    {
        var open = new bool[RotaCatalogue.Cells];
        for (int h = 10; h < 15; h++)
        {
            open[h] = true;
        }
        Check(RotaLadder.Rank(open, 0, 15) == 1 && RotaLadder.Rank(open, 0, 9) == 2 && RotaLadder.Rank(open, 0, 16) == 3 && RotaLadder.Rank(open, 0, 8) == 4 && RotaLadder.Rank(open, 0, 0) == 20,
            "rota clean outside: hours outside are taken nearest the opening hours first, the hour after closing before the hour before opening");

        RotaCase room = RotaShopCase(1, 1, 1);
        room.Problem.Can[1] = 50;
        RotaOpenHours(room, 0x7F, 10, 12);
        Check(RotaFit.Room(room.Shop, room.Problem, room.Shop.Open, 0) == 14 && RotaFit.Room(room.Shop, room.Problem, room.Shop.Open, 0, true) == 7 * RotaCatalogue.ShiftCap,
            "rota clean outside: a cleaner's room is every hour of the days the business opens, a shift a day (" + RotaFit.Room(room.Shop, room.Problem, room.Shop.Open, 0, true) + ")");
        Array.Clear(room.Shop.Open, 0, RotaCatalogue.Cells);
        RotaOpenHours(room, 0x01, 10, 12);
        Check(RotaFit.Room(room.Shop, room.Problem, room.Shop.Open, 0, true) == RotaCatalogue.ShiftCap, "rota clean outside: and none on a day it shuts");
        room.Problem.Can[1] = 0;
        room.Problem.Can[0] = 50;
        Check(RotaFit.Room(room.Shop, room.Problem, room.Shop.Open, 0, true) == 2, "rota clean outside: a cashier's room stays the opening hours");
        room.Problem.Can[1] = 50;
        room.Problem.Side[1] = 1;
        Check(RotaFit.Room(room.Shop, room.Problem, room.Shop.Open, 0, true) == 2, "rota clean outside: and so does a cashier's who cleans only by a second skill");
        room.Problem.Side[1] = 0;

        // The lanes: a cleaning station may be worked in the hours wanted of it outside the opening hours of a day the business opens.
        var p = RotaMake(2, 1);
        p.Kind[0] = RotaKind.Work;
        p.Kind[1] = RotaKind.Cleaning;
        p.Value[16 * 2 + 1] = p.Value[17 * 2 + 1] = p.Value[(24 + 16) * 2 + 1] = 100;
        p.Value[16 * 2] = 100;
        var taken = new bool[RotaCatalogue.Cells * 2];
        RotaShiftRules.Lanes(p, open, taken, false);
        uint inside = 0x1Fu << 10;
        Check(p.Open[1] == (inside | 0x3u << 16) && p.Open[0] == inside && p.Open[2 + 1] == 0,
            "rota clean outside: the lanes hold a cleaning station's wanted hours outside the opening hours, not a till's, nor on a shut day");
        p.Shift = new RotaShiftRule { NoGaps = true };
        RotaShiftRules.Lanes(p, open, taken, false);
        Check(p.Open[1] == (inside | 0x3u << 16) && p.Value[18 * 2 + 1] == 0 && p.Value[12 * 2 + 1] == RotaCatalogue.ValueSupport,
            "rota clean outside: with no gaps the opening hours are wanted, the hours outside them only where the ladder chose them");
        RotaShiftRules.Lanes(p, open, taken, true);
        Check(p.Open[1] == 0, "rota clean outside: and none where the cleaning service cleans");

        // Fill the gaps takes a cleaning shift outside the opening hours, not one at a till; the write keeps it on a day the business opens.
        var busy = new bool[24];
        var free = new bool[24];
        for (int h = 0; h < 24; h++)
        {
            free[h] = true;
        }
        var dayOpen = new bool[24];
        for (int h = 10; h < 15; h++)
        {
            dayOpen[h] = true;
        }
        int[] starts = new int[4], ends = new int[4];
        int runs = RotaLedger.GapRuns(20, 23, true, dayOpen, busy, free, starts, ends);
        Check(runs == 1 && starts[0] == 20 && ends[0] == 23 && RotaLedger.GapRuns(20, 23, false, dayOpen, busy, free, starts, ends) == 0,
            "rota clean outside: \"Fill the gaps\" takes a cleaning shift from 20:00 to 23:00 on a day open ten to three, as the game does, and no till shift then");
        var plan = new RotaPlan();
        plan.Size(2);
        for (int h = 20; h < 23; h++)
        {
            plan.At[h * 2 + 1] = 0;
            plan.At[(24 + h) * 2 + 1] = 0;
        }
        var shifts = new List<RotaShift>();
        RotaLedger.Shifts(plan, new[] { true, false, false, false, false, false, false }, new[] { true, true }, new[] { true }, new bool[1], shifts);
        Check(shifts.Count == 1 && shifts[0].Day == 0 && shifts[0].From == 20 && shifts[0].To == 23 && shifts[0].Station == 1,
            "rota clean outside: the write keeps a cleaning shift outside the opening hours on a day the business opens, and none on a day it shuts");

        // The confirm says it where the plan or the rota cleans outside the opening hours.
        RotaCase c = RotaSouvenirs();
        RotaLadderResult l = RotaClimb(c);
        Check(RotaLadder.CleanOutside(c.Shop, l.Rungs[1].Open, l.Rungs[1].Plan) == 5 && RotaLadder.CleanOutside(c.Shop, l.Rungs[0].Open, l.Rungs[0].Plan) == 0
              && RotaLadder.CleanOutside(c.Shop, open, null) == 0, "rota clean outside: the hours a plan cleans outside its opening hours are counted (5, none as it is)");
        string fill = CompanySource("CompanyDirector.RotaFill.cs");
        Check(fill.Contains("int fillOutside = RotaLadder.CleanOutside(sheet.Shop, sheet.Shop.Open, sheet.Ladder.Fill);")
              && fill.Contains("sheet.Ladder.FillLeft.Count == 0 && fillOutside == 0)")
              && fill.Contains("RotaOutsideNote(\"reallife_rota_confirm\".Localize(), fillOutside)")
              && fill.Contains("RotaLadder.CleanOutside(sheet.Shop, plan.Open, plan.Plan)), () => RotaConfirmed(place, kind, rung, stamp)")
              && fill.Contains("can != null ? RotaLadder.CleanOutside(sheet.Shop, can.Open, can.Plan) : fillOutside)")
              && fill.Contains("\"reallife_rota_confirm_outside\".Localize(new { hours = outside })"),
            "rota clean outside: \"Use this plan\" and \"Fill the rota\" ask first and say that the HR manager's auto fill would delete the shifts outside the opening hours");
        bool keys = true;
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            string text = System.IO.File.ReadAllText(System.IO.Path.Combine(LocalesFolder(), code + ".json"));
            keys &= text.Contains("\"reallife_rota_confirm_outside\": \"") && text.Contains("{hours}");
        }
        Check(keys, "rota clean outside: the text is there in English, Portuguese and Chinese");
    }

    // Generated shops in every mode, against the ladder that cleaned in the opening hours only: no rung breaks the rules above or the
    // no-gap rule; where that ladder left no cleaner out, the ladder is the very one it was or its best week brings more; and a cleaner
    // still left out has no room for their least on the days the week opens, or shares the stations with people who ask for more
    // than the hours they could be given there (only then may the staff overview call them surplus). Each shop is climbed four
    // times, as the game plans and cleaning in the opening hours only, each with the no-gap rule and without it, for these checks
    // and the no-gap rule's own (RotaNoGapAdd).
    private static void RotaCleanGenerated()
    {
        int ladders = 0, fits = 0, alike = 0, better = 0, worse = 0, shortBefore = 0, keptNow = 0, outsideRungs = 0, broken = 0, gaps = 0, unfair = 0, slow = 0, shared = 0;
        long steps = 0, stepsBefore = 0;
        string firstBroken = null, firstWorse = null, firstUnfair = null, firstSlow = null;
        RotaGapTally game = new RotaGapTally(), inHours = new RotaGapTally { InHours = true };
        foreach (int mode in new[] { RotaMode.Auto, RotaMode.Lean, RotaMode.StaffFirst })
        {
            for (int seed = 1; seed <= 455; seed++)
            {
                RotaCase c = RotaGenCase(seed), o = RotaGenCase(seed), ck = RotaGenCase(seed), ok = RotaGenCase(seed);
                o.Maker.CleanInHours = ok.Maker.CleanInHours = true;
                ck.Maker.KeepGaps = ok.Maker.KeepGaps = true;
                c.Maker.NoLetGo = o.Maker.NoLetGo = ck.Maker.NoLetGo = ok.Maker.NoLetGo = true;   // the steps counted are those of the rungs
                RotaLadderResult l = RotaClimb(c, mode), before = RotaClimb(o, mode);
                RotaNoGapAdd(game, seed, mode, c, l, RotaClimb(ck, mode));
                RotaNoGapAdd(inHours, seed, mode, o, before, RotaClimb(ok, mode));
                ladders++;
                steps += l.Steps;
                stepsBefore += before.Steps;
                if (l.Steps > 2 * before.Steps + 200)
                {
                    slow++;
                    firstSlow = firstSlow ?? "seed " + seed + ", mode " + mode + ": " + l.Steps + " against " + before.Steps;
                }
                for (int i = 1; i < l.Count; i++)
                {
                    RotaRung r = l.Rungs[i];
                    string wrong = RotaCleanWrong(c, r) ?? (r.Usable || !c.Outlook.Advised ? null : "somebody outside their range");
                    broken += wrong != null ? 1 : 0;
                    firstBroken = firstBroken ?? (wrong != null ? "seed " + seed + ", mode " + mode + ", rung " + i + ": " + wrong : null);
                    gaps += c.Outlook.Advised && r.Sum.Hours != r.Sum.Manned ? 1 : 0;
                    outsideRungs += RotaCleanHoursOutside(c, r) > 0 ? 1 : 0;
                }
                bool leftBefore = RotaCleanerLeft(o, before, 1, before.Count), leftNow = RotaCleanerLeft(c, l, 1, 2);
                if (!leftBefore)
                {
                    fits++;
                    bool same = RotaLadderHash(l) == RotaLadderHash(before);
                    alike += same ? 1 : 0;
                    better += !same && l.Rungs[1].Sum.Net > before.Rungs[1].Sum.Net ? 1 : 0;
                    if (!same && l.Rungs[1].Sum.Net <= before.Rungs[1].Sum.Net)
                    {
                        worse++;
                        firstWorse = firstWorse ?? "seed " + seed + ", mode " + mode + ": " + RotaGapLadderText(l) + " against " + RotaGapLadderText(before);
                    }
                }
                if (RotaCleanerLeft(o, before, 1, 2))
                {
                    shortBefore++;
                    keptNow += leftNow ? 0 : 1;
                }
                foreach (RotaLeft left in l.Rungs[1].Left)
                {
                    if (!RotaCleans(c, left.Worker))
                    {
                        continue;
                    }
                    shared += left.Why == RotaClash.Shared ? 1 : 0;
                    if (left.Why == RotaClash.Shared ? left.Held >= left.Asked : RotaFit.Room(c.Shop, c.Problem, l.Rungs[1].Open, left.Worker, true) >= left.Least)
                    {
                        unfair++;
                        firstUnfair = firstUnfair ?? "seed " + seed + ", mode " + mode + ": worker " + left.Worker + " why " + left.Why + ", least " + left.Least + ", room " + left.Room
                                      + ", asked " + left.Asked + ", held " + left.Held;
                    }
                }
            }
        }
        Console.WriteLine("  rota clean outside over " + ladders + " generated ladders in the three modes: " + outsideRungs + " rungs clean outside the opening hours; of " + shortBefore
                          + " best weeks that left a cleaner out, " + keptNow + " now keep every cleaner; " + steps + " steps against " + stepsBefore);
        Check(broken == 0, "rota clean outside: no rung above the week as it is works on a day it shuts, outside the opening hours anywhere but at cleaning, in hours somebody will not work, "
                           + "over twelve hours a shift or fourteen a day, or anybody outside their range (" + broken + (firstBroken != null ? ", " + firstBroken : "") + ")");
        Check(gaps == 0, "rota clean outside: and none keeps an hour open without the smallest selling crew (" + gaps + ")");
        Check(outsideRungs > 0 && keptNow > 0, "rota clean outside: (it had something to do: " + outsideRungs + " rungs, " + keptNow + " cleaners' weeks kept)");
        Check(fits > 0 && worse == 0, "rota clean outside: where the cleaning fitted the opening hours, the ladder is the one it was (" + alike + " of " + fits + "), or its best week brings more ("
                                      + better + (firstWorse != null ? "; worse: " + firstWorse : "") + ")");
        Check(unfair == 0, "rota clean outside: a cleaner a best week still leaves out has no room for their least on the days it opens, or shares the stations with people who ask "
                           + "for more than the hours they could be given there (" + unfair + " of them; " + shared + " share" + (firstUnfair != null ? "; " + firstUnfair : "") + ")");
        Check(slow == 0, "rota clean outside: no ladder takes more than twice the steps it took cleaning in the opening hours only (" + slow + (firstSlow != null ? ", " + firstSlow : "") + ")");
        RotaNoGapReport(game);
        RotaNoGapReport(inHours);
    }

    // The souvenir shop with a floor so dirty and so busy that cleaning hours pay for themselves.
    private static RotaCase RotaCleanDirty()
    {
        RotaCase c = RotaSouvenirs();
        c.Shop.CleanNow = 5;
        for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
        {
            c.Shop.Customers[cell] += c.Shop.Open[cell] ? 20 : 0;
            c.Shop.Wanting[cell] += c.Shop.Open[cell] ? 20 : 0;
        }
        return c;
    }

    private static bool RotaCleans(RotaCase c, int worker)
    {
        int stations = c.Problem.Stations;
        for (int s = 0; worker < c.Problem.Workers && s < stations; s++)
        {
            if (c.Problem.Can[worker * stations + s] != 0 && c.Shop.GroupKind[c.Shop.Group[s]] == RotaGroupKind.Cleaning)
            {
                return true;
            }
        }
        return false;
    }

    // True if a rung from..to (not counting to) leaves a cleaner out.
    private static bool RotaCleanerLeft(RotaCase c, RotaLadderResult l, int from, int to)
    {
        for (int i = from; i < to && i < l.Count; i++)
        {
            foreach (RotaLeft left in l.Rungs[i].Left)
            {
                if (RotaCleans(c, left.Worker))
                {
                    return true;
                }
            }
        }
        return false;
    }
}
