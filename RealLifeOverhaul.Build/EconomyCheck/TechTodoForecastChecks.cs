using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using RealLifeOverhaul.Tech;

// The forecast of a tech firm's work (Tech/Todo/FirmForecast): when each contract is done, when a product gets its next feature, and how many
// people are short. Held to the real day's rules run forward by the checks' own loop. Run with --tech-todo.
internal static partial class Program
{
    private static void TodoForecast()
    {
        TodoForecastLate();
        TodoForecastPool();
        TodoWeekend();
        TodoWeekendRule();
        TodoHealthyBesideLate();
        TodoNoWeek();
        TodoNobody();
        TodoOwnerAlone();
        TodoOwnerBeside();
        TodoTwenty();
        TodoDesignersApart();
        TodoServiceAhead();
        TodoReason();
        TodoProductAhead();
        TodoSectorProduct();
        TodoUntouched();
        TodoDaySource();
        TodoForecastTime();
    }

    private static Firm TodoFirm(int engineering, int design, int web, int builders, int designers, int own = 0)
    {
        var f = new Firm { Place = "todo", Kind = (int)FirmKind.Software };
        for (int d = 1; d <= 5; d++)
        {
            f.Week.Saw(d, new Crew { Engineering = engineering, Design = design, Web = web }, builders, designers, new Crew { Engineering = own });
        }
        f.Week.Saw(6, default(Crew), builders, designers);
        f.Week.Saw(7, default(Crew), builders, designers);
        return f;
    }

    private static Contract TodoWork(int id, WorkKind kind, int points, int done, int start, int due) => new Contract
    {
        Id = id, Place = "todo", Kind = (int)kind, Client = "Client " + id, Points = points, Done = done, Value = 100000, Start = start, Due = due, LastBilled = start, Stage = (int)WorkStage.Active
    };

    private static ForecastAsk TodoAsk(Firm firm, int day, int builders, int designers, params Contract[] work)
    {
        var file = new FirmsFile { Seed = 3 };
        file.Firms.Add(firm);
        file.Contracts.AddRange(work);
        return new ForecastAsk { File = firm, Firms = file, Day = day, Builders = builders, Designers = designers, Crew = firm.Week.On(day - 1, builders, designers, 0, 0) };
    }

    // The real day's contracts (TechDirector.FirmsDay) from the rules: what is left of the builders' points for the products.
    private static int TodoRealDay(ForecastAsk a, int day, Crew c)
    {
        int engineering = c.Engineering, design = c.Design, web = c.Web;
        foreach (Contract w in a.Firms.Contracts)
        {
            if (w.Place == a.File.Place && w.Stage == (int)WorkStage.Active)
            {
                FirmsRules.Work(w, a.File, FirmsRules.Give(w.K, FirmsRules.Need(w, day), ref engineering, ref design, ref web), day, null);
            }
        }
        return engineering;
    }

    private static void TodoForecastLate()
    {
        Forecast f = FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), 212, 1, 0, TodoWork(7, WorkKind.Website, 240, 149, 190, 210)));
        WorkAhead w = f.Of(7);
        Check(f.Known && f.Work.Count == 1 && w.Id == 7 && w.Finish == 227 && w.Late && !w.Threatened,
            "todo forecast late: 91 points at 9 a working day from Tuesday 212 are done on day 227 (" + w.Finish + ")");
        Check(f.Short.Builders == 2 && f.Short.Because == 7 && f.Short.Designers == 0 && f.Short.BecauseDesign == 0,
            "todo forecast late: two more engineers do it within the week to catch up, not everything at once (" + f.Short.Builders + ")");
        Check(w.PerDay == 9 && w.InTimePerDay == 19, "todo forecast late: it gets 9 points a working day, and 19 on the five to day 219 would be in time (" + w.PerDay + ", " + w.InTimePerDay + ")");
        Check(f.Of(99).Finish == -1 && !f.Of(99).Late && !f.Of(99).Threatened, "todo forecast late: a contract it does not know has no finish day");
        Forecast due = FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), 212, 1, 0, TodoWork(7, WorkKind.Website, 240, 149, 190, 227)));
        Check(due.Of(7).Finish >= 0 && due.Of(7).Finish <= 227 && !due.Of(7).Late && !due.Of(7).Threatened && due.Short.Builders == 0,
            "todo forecast late: due on day 227 the same work is in time and nobody is short");
    }

    // Many pools with several kinds of contract, from every weekday: the forecast's finish days are those of the real day's rules run forward.
    private static void TodoForecastPool()
    {
        int wrong = 0, finished = 0, failed = 0, late = 0;
        string first = "none";
        for (int n = 0; n < 84; n++)
        {
            int day = 200 + n % 7, people = 1 + n % 4;
            Func<ForecastAsk> make = () =>
            {
                Contract a = TodoWork(1, WorkKind.Website, 90 + n * 5, n, day - 6, day + 4 + n % 9), b = TodoWork(2, WorkKind.Integration, 240 + n * 3, 20, day - 4, day + 20 + n % 5);
                Contract c = TodoWork(3, n % 3 == 0 ? WorkKind.Branding : WorkKind.Audit, 70, 0, day, day + 12), m = TodoWork(4, WorkKind.Managed, 0, 0, day - 350, 0);
                m.End = day + 15;
                m.Satisfaction = 400 + n;
                b.Deal = n % 4;   // a department's, an individual's and a company's projects have their own working
                return TodoAsk(TodoFirm(people * 9, 12, 5, people, 2), day, people, 2, n % 2 == 0 ? new[] { a, b, c } : new[] { m, a, b, c });
            };
            Forecast f = FirmForecast.Run(make());
            ForecastAsk real = make();
            for (int d = day + 1; d <= day + 180; d++)
            {
                var before = real.Firms.Contracts.ConvertAll(w => w.Stage);
                TodoRealDay(real, d, real.File.Week.On(d - 1, people, 2, 0, 0));
                for (int i = 0; i < before.Count; i++)
                {
                    Contract w = real.Firms.Contracts[i];
                    if (before[i] == w.Stage)
                    {
                        continue;
                    }
                    int said = f.Of(w.Id).Finish, right = w.Stage == (int)WorkStage.Done ? d : -1;
                    finished += right >= 0 ? 1 : 0;
                    failed += right < 0 ? 1 : 0;
                    late += right > w.Due && !w.Monthly ? 1 : 0;
                    if (said != right)
                    {
                        first = wrong++ == 0 ? "pool " + n + ", contract " + w.Id + ": " + said + " for " + right : first;
                    }
                }
            }
            wrong += f.Work.Count == real.Firms.Contracts.Count && real.Firms.Contracts.TrueForAll(w => w.Stage != (int)WorkStage.Active) ? 0 : 1;
        }
        Check(wrong == 0 && finished > 150 && failed > 5 && late > 20,
            "todo forecast pool: every finish day in 84 pools is the rules' (" + finished + " done, " + late + " of them late, " + failed + " failed; " + wrong + " wrong, first: " + first + ")");
    }

    private static void TodoWeekend()
    {
        ForecastAsk a = TodoAsk(TodoFirm(9, 0, 0, 1, 0), 215, 1, 0, TodoWork(1, WorkKind.Website, 240, 140, 170, 210));   // a Friday
        Forecast friday = FirmForecast.Run(a);
        TodoRealDay(a, 216, a.File.Week.On(215, 1, 0, 0, 0));
        TodoRealDay(a, 217, default(Crew));
        a.Day = 217;
        a.Crew = default(Crew);
        Forecast sunday = FirmForecast.Run(a);
        TodoRealDay(a, 218, default(Crew));
        a.Day = 218;
        Forecast monday = FirmForecast.Run(a);
        Check(friday.Of(1).Finish > 218 && sunday.Of(1).Finish == friday.Of(1).Finish && monday.Of(1).Finish == friday.Of(1).Finish,
            "todo weekend: asked on Friday, Sunday and Monday the finish day is the same (" + friday.Of(1).Finish + ", " + sunday.Of(1).Finish + ", " + monday.Of(1).Finish + ")");
        Check(friday.Short.Builders == 2 && sunday.Short.Builders == 2 && monday.Short.Builders == 2 && sunday.Of(1).PerDay == 9,
            "todo weekend: and so is the shortage, though nobody worked the day before (" + friday.Short.Builders + ", " + sunday.Short.Builders + ", " + monday.Short.Builders + ")");
    }

    private static void TodoWeekendRule()
    {
        Forecast f = FirmForecast.Run(TodoAsk(TodoFirm(90, 0, 0, 10, 0), 215, 10, 0, TodoWork(1, WorkKind.Website, 100, 50, 200, 218)));
        Check(f.Of(1).Finish == 219 && !f.Of(1).Late && !f.Of(1).Threatened && f.Short.Builders == 0,
            "todo weekend rule: due on a Monday, the day's need leaves a rest for Tuesday whatever the staff: nobody is asked for (" + f.Of(1).Finish + ")");
        Forecast few = FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), 215, 1, 0, TodoWork(1, WorkKind.Website, 100, 50, 200, 218)));
        Check(few.Of(1).Finish > 219 && few.Of(1).Threatened && few.Short.Builders > 0 && few.Short.Because == 1, "todo weekend rule: with one engineer the same work is threatened, and people help");
    }

    private static void TodoHealthyBesideLate()
    {
        Forecast f = FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), 212, 1, 0, TodoWork(1, WorkKind.Website, 240, 149, 190, 210), TodoWork(2, WorkKind.Integration, 60, 0, 211, 256)));
        Check(f.Of(1).Late && f.Of(2).Finish > f.Of(1).Finish && f.Of(2).Finish <= 256 && !f.Of(2).Late && !f.Of(2).Threatened,
            "todo healthy: a contract with much time behind a late one is not threatened");
        Forecast tight = FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), 212, 1, 0, TodoWork(1, WorkKind.Website, 240, 149, 190, 210), TodoWork(2, WorkKind.Integration, 60, 0, 205, 226)));
        Check(tight.Of(2).Threatened && tight.Of(2).Finish > 226, "todo healthy: the same one due while the late one takes every point is threatened");
    }

    private static void TodoNoWeek()
    {
        foreach (bool weekend in new[] { false, true })
        {
            var firm = new Firm { Place = "todo" };
            if (weekend)
            {
                firm.Week.Saw(6, default(Crew), 2, 1);
            }
            ForecastAsk a = TodoAsk(firm, 218, 2, 1, TodoWork(1, WorkKind.Website, 90, 0, 217, 219), TodoWork(2, WorkKind.Branding, 90, 0, 150, 210));
            a.Firms.Products.Add(new Product { Id = 9, Place = "todo" });
            Forecast f = FirmForecast.Run(a);
            Check(!f.Known && f.Work.Count == 2 && f.Products.Count == 1 && f.Of(1).Finish == -1 && !f.Of(1).Threatened && !f.Of(2).Threatened && f.Of(2).Late
                  && f.Short.Builders == 0 && f.Short.Designers == 0 && f.Short.Because == 0 && f.Short.BecauseDesign == 0,
                "todo no week: with no working day seen " + (weekend ? "but an idle Saturday " : "") + "nothing is threatened and nobody is short");
        }
        Forecast none = FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), 218, 1, 0));
        Check(none.Known && none.Work.Count == 0 && none.Products.Count == 0 && none.Short.Builders == 0, "todo no week: a firm with no work has an empty forecast");
    }

    private static void TodoNobody()
    {
        Forecast f = FirmForecast.Run(TodoAsk(TodoFirm(0, 0, 0, 0, 0), 212, 0, 0, TodoWork(1, WorkKind.Website, 60, 0, 211, 231), TodoWork(2, WorkKind.Branding, 60, 0, 211, 231)));
        Check(f.Known && f.Of(1).Finish == -1 && f.Of(1).Threatened && f.Of(1).PerDay == 0 && f.Of(1).InTimePerDay > 0, "todo nobody: with no people the work has no finish day and is threatened");
        Check(f.Short.Builders == 1 && f.Short.Because == 1 && f.Short.Designers == 1 && f.Short.BecauseDesign == 2, "todo nobody: one engineer and one designer at the usual points would do it");
        // people who are there and brought nothing all week: a newcomer counts by the usual points, not as nothing
        Forecast idle = FirmForecast.Run(TodoAsk(TodoFirm(0, 0, 0, 2, 0), 212, 2, 0, TodoWork(1, WorkKind.Website, 60, 0, 211, 231)));
        Check(idle.Of(1).Finish == -1 && idle.Short.Builders == 1, "todo nobody: a team that brought nothing all week does not make twenty too few (" + idle.Short.Builders + ")");
    }

    // Nobody employed, the owner at a desk: the owner's points do the work, and people are asked for only where those are too few.
    private static void TodoOwnerAlone()
    {
        Forecast f = FirmForecast.Run(TodoAsk(TodoFirm(8, 0, 0, 0, 0, 8), 212, 0, 0, TodoWork(1, WorkKind.Website, 60, 0, 211, 231)));
        Check(f.Of(1).Finish > 212 && f.Of(1).Finish <= 231 && !f.Of(1).Threatened && f.Of(1).PerDay > 0 && f.Short.Builders == 0,
            "todo owner: an owner working alone finishes in time and nobody is short (" + f.Of(1).Finish + ")");
        // 80 points in the five working days to day 219: the owner's 8 a day and one more's usual 8 are just enough, a point more is not
        Forecast one = FirmForecast.Run(TodoAsk(TodoFirm(8, 0, 0, 0, 0, 8), 212, 0, 0, TodoWork(1, WorkKind.Integration, 80, 0, 190, 210)));
        Forecast two = FirmForecast.Run(TodoAsk(TodoFirm(8, 0, 0, 0, 0, 8), 212, 0, 0, TodoWork(1, WorkKind.Integration, 81, 0, 190, 210)));
        Check(one.Short.Builders == 1 && two.Short.Builders == 2, "todo owner: one more person adds the usual points to the owner's (" + one.Short.Builders + ", " + two.Short.Builders + ")");
        // only Saturdays worked: they come again each week
        var firm = new Firm { Place = "todo" };
        for (int d = 1; d <= 5; d++)
        {
            firm.Week.Saw(d, default(Crew), 0, 0);
        }
        firm.Week.Saw(6, new Crew { Engineering = 10 }, 0, 0, new Crew { Engineering = 10 });
        Forecast saturdays = FirmForecast.Run(TodoAsk(firm, 212, 0, 0, TodoWork(1, WorkKind.Integration, 20, 0, 190, 210)));
        Check(saturdays.Of(1).Finish == 224, "todo owner: 20 points at 10 each Saturday are done after the second, on Sunday 224 (" + saturdays.Of(1).Finish + ")");
        var loaded = new Firm { Place = "todo" };
        loaded.Week.Saw(6, new Crew { Engineering = 10 }, 0, 0, new Crew { Engineering = 10 });
        Forecast early = FirmForecast.Run(TodoAsk(loaded, 217, 0, 0, TodoWork(1, WorkKind.Integration, 85, 0, 190, 216)));
        Check(early.Known && early.Short.Builders == 1, "todo owner: with only a worked Saturday seen, one more person still adds the usual points (" + early.Short.Builders + ")");
    }

    // The owner at a desk beside the firm's people: a newcomer brings what one of the people does, and the owner's points stay when one leaves.
    private static void TodoOwnerBeside()
    {
        Forecast f = FirmForecast.Run(TodoAsk(TodoFirm(16, 0, 0, 1, 0, 8), 212, 1, 0, TodoWork(1, WorkKind.Integration, 240, 0, 190, 210)));
        Check(f.Short.Builders == 4, "todo owner: 240 points in five days beside an engineer at 8 and the owner at 8 need four more, 16 + 8 x 4 = 48 a day (" + f.Short.Builders + ")");
        Forecast left = FirmForecast.Run(TodoAsk(TodoFirm(16, 0, 0, 1, 0, 8), 212, 0, 0, TodoWork(1, WorkKind.Website, 60, 0, 211, 231)));
        Check(left.Of(1).Finish > 212 && !left.Of(1).Threatened && left.Short.Builders == 0, "todo owner: the engineer gone, the owner alone still finishes in time (" + left.Of(1).Finish + ")");
        Forecast idle = FirmForecast.Run(TodoAsk(TodoFirm(8, 0, 0, 1, 0, 8), 212, 1, 0, TodoWork(1, WorkKind.Integration, 80, 0, 190, 210)));
        Check(idle.Short.Builders == 1, "todo owner: beside an engineer who brought nothing all week a newcomer counts by the usual points (" + idle.Short.Builders + ")");
    }

    private static void TodoTwenty()
    {
        Forecast f = FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), 212, 1, 0, TodoWork(1, WorkKind.Integration, 50000, 0, 211, 220)));
        Check(f.Of(1).Threatened && f.Short.Builders == 21 && f.Short.Because == 1, "todo twenty: a hopeless project asks for 20 or more (" + f.Short.Builders + ")");
        Forecast never = FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), 212, 1, 0, TodoWork(1, WorkKind.Integration, 9000000, 0, 11, 300)));
        // its target is the last day looked at, 392, not its due day: 129 working days
        Check(never.Of(1).Finish == -1 && never.Short.Builders == 21 && never.Of(1).InTimePerDay == (9000000 + 128) / 129,
            "todo twenty: and so does one that no number of people ends in the days looked at (" + never.Short.Builders + ", " + never.Of(1).InTimePerDay + ")");
        // the border: five working days to catch up, 21 engineers at 9 points bring 945
        Forecast edge = FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), 212, 1, 0, TodoWork(1, WorkKind.Integration, 945, 0, 190, 210)));
        Forecast past = FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), 212, 1, 0, TodoWork(1, WorkKind.Integration, 946, 0, 190, 210)));
        Check(edge.Short.Builders == 20 && past.Short.Builders == 21,
            "todo twenty: what 21 engineers do in the five days is 20 short, a point more is past it (" + edge.Short.Builders + ", " + past.Short.Builders + ")");
        // past its last day over a weekend the client walks away, whoever is hired
        Forecast lost = FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), 216, 1, 0, TodoWork(1, WorkKind.Website, 90, 0, 196, 206)));
        Check(lost.Of(1).Finish == -1 && lost.Of(1).Late && lost.Short.Builders == 0, "todo twenty: nobody is asked for where no number of people helps");
    }

    private static void TodoDesignersApart()
    {
        Forecast f = FirmForecast.Run(TodoAsk(TodoFirm(90, 8, 8, 10, 1), 212, 10, 1, TodoWork(1, WorkKind.Branding, 90, 0, 211, 219), TodoWork(2, WorkKind.Integration, 90, 0, 211, 231)));
        Check(f.Short.Designers == 2 && f.Short.BecauseDesign == 1 && f.Short.Builders == 0 && f.Short.Because == 0 && f.Of(1).Threatened && !f.Of(2).Threatened,
            "todo designers: branding asks for designers only (" + f.Short.Designers + "), and the engineers' work is covered");
        Forecast web = FirmForecast.Run(TodoAsk(TodoFirm(9, 16, 16, 1, 2), 212, 1, 2, TodoWork(1, WorkKind.Website, 100, 0, 211, 219)));
        Forecast alone = FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), 212, 1, 0, TodoWork(1, WorkKind.Website, 100, 0, 211, 219)));
        Check(!web.Of(1).Threatened && web.Short.Builders == 0 && alone.Short.Builders > 0 && alone.Short.Designers == 0,
            "todo designers: web designers help on a website; without them engineers are short");
    }

    private static void TodoServiceAhead()
    {
        Contract m = TodoWork(1, WorkKind.Managed, 0, 0, 200, 0), other = TodoWork(3, WorkKind.Website, 500, 0, 200, 205), offer = TodoWork(4, WorkKind.Website, 500, 0, 200, 205);
        m.End = 565;
        other.Place = "elsewhere";
        offer.Stage = (int)WorkStage.Offered;
        Forecast f = FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), 212, 1, 0, m, TodoWork(2, WorkKind.Integration, 70, 0, 211, 224), other, offer));
        WorkAhead s = f.Of(1);
        Check(s.Finish == -1 && !s.Late && !s.Threatened && s.PerDay == FirmsCatalogue.ManagedPoints && s.InTimePerDay == FirmsCatalogue.ManagedPoints,
            "todo service: a managed service takes its points each day, never late nor threatened");
        Check(f.Work.Count == 2 && f.Of(2).Finish == 226, "todo service: the project gets what is left of the day, and other firms' work and offers take nothing (" + f.Of(2).Finish + ")");
    }

    // Two projects missed: the reason named is the one whose day comes first, wherever it stands in the list.
    private static void TodoReason()
    {
        Forecast f = FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), 212, 1, 0, TodoWork(1, WorkKind.Integration, 400, 0, 211, 235), TodoWork(2, WorkKind.Website, 90, 0, 211, 222)));
        Check(f.Of(1).Threatened && f.Of(2).Threatened && f.Short.Because == 2, "todo reason: the client named is the first whose day is missed (" + f.Short.Because + ")");
    }

    private static Product TodoProduct(int id, ProductKind kind, int share, int features, int progress) =>
        new Product { Id = id, Place = "todo", Name = "P" + id, Kind = (int)kind, Segment = 1, Share = share, Features = features, Progress = progress, Train = 2 };

    // The real day's products after the contracts (TechDirector.FirmsDay, then the cloud's training), run forward from the same start: when each gets its feature and can launch.
    private static string TodoRealProducts(ForecastAsk a, bool sector)
    {
        var next = new int[a.Firms.Products.Count];
        var launch = new int[next.Length];
        for (int i = 0; i < next.Length; i++)
        {
            next[i] = -1;
            launch[i] = FirmsRules.CanLaunch(a.Firms.Products[i]) ? a.Day : -1;
        }
        for (int d = a.Day + 1; d <= a.Day + 180; d++)
        {
            Crew c = a.File.Week.On(d - 1, a.Builders, a.Designers, 0, 0);
            c.Product = a.Crew.Product;
            c.SeniorShare = a.Crew.SeniorShare;
            c.Faults = a.Crew.Faults;
            int left = TodoRealDay(a, d, c), shares = 0;
            foreach (Product p in a.Firms.Products)
            {
                shares += p.Place == "todo" && p.Stage < 2 ? p.Share : 0;
            }
            for (int i = 0; i < next.Length; i++)
            {
                Product p = a.Firms.Products[i];
                if (p.Place != "todo" || p.Stage >= 2)
                {
                    continue;
                }
                int points = left * p.Share / shares, before = p.Features;
                if (sector)
                {
                    FirmsRules.Build(a.File, p, c, points, 0, SectorCatalogue.FeaturesMost, SectorRules.ProductBoost(c), -1);
                }
                else
                {
                    FirmsRules.Build(a.File, p, c, points, 0);
                }
                p.Compute += p.K == ProductKind.Model ? InfraRules.TrainLevels[p.Train] : 0;
                next[i] = next[i] < 0 && p.Features > before ? d : next[i];
                launch[i] = launch[i] < 0 && FirmsRules.CanLaunch(p) ? d : launch[i];
            }
        }
        return string.Join(",", next) + "/" + string.Join(",", launch);
    }

    private static string TodoProductDays(Forecast f) => string.Join(",", f.Products.ConvertAll(p => p.Next)) + "/" + string.Join(",", f.Products.ConvertAll(p => p.Launch));

    private static void TodoProductAhead()
    {
        Func<ForecastAsk> make = () =>
        {
            ForecastAsk a = TodoAsk(TodoFirm(40, 0, 0, 5, 0), 212, 5, 0, TodoWork(1, WorkKind.Website, 60, 0, 211, 222));
            a.File.Debt = 120;
            a.Crew.SeniorShare = 400;
            a.Crew.Faults = 150;
            a.Crew.Product = 8;
            a.Firms.Products.Add(TodoProduct(5, ProductKind.Saas, 60, 1, 10));
            a.Firms.Products.Add(TodoProduct(6, ProductKind.App, 40, 5, 0));
            return a;
        };
        Forecast f = FirmForecast.Run(make());
        string real = TodoRealProducts(make(), false);
        Check(f.Products.Count == 2 && f.Products[0].Id == 5 && f.Products[0].Next > 212 && f.Products[0].Launch > f.Products[0].Next && f.Products[1].Launch == 212 && TodoProductDays(f) == real,
            "todo product: at a 60 % share beside a contract the next feature and the launch come on the days the building rule gets there (" + TodoProductDays(f) + " for " + real + ")");
        Check(f.Products[0].PerDay > 0 && f.Products[0].PerDay <= 24 && Math.Abs(f.Products[0].PerDay * 2 - f.Products[1].PerDay * 3) <= 3,
            "todo product: its points a working day are its share of what the contracts leave");
        ForecastAsk model = make(), live = make(), busy = make();
        model.Firms.Products.Clear();
        model.Firms.Products.Add(TodoProduct(7, ProductKind.Model, 100, 1, 0));
        model.Firms.Products.Add(TodoProduct(8, ProductKind.Model, 100, 1, 0));
        model.Firms.Products[1].Train = 0;
        Forecast trained = FirmForecast.Run(model);
        string trainedReal = TodoRealProducts(model, false);
        Check(trained.Products[0].Next > 212 && trained.Products[1].Next == -1 && trained.Products[1].Launch == -1 && TodoProductDays(trained) == trainedReal,
            "todo product: a model waits for its training, and with training off there is no day (" + TodoProductDays(trained) + " for " + trainedReal + ")");
        live.Firms.Products[0].Stage = 1;
        live.Firms.Products[1].Stage = 2;
        Forecast sold = FirmForecast.Run(live);
        Check(sold.Products.Count == 1 && sold.Products[0].Launch == -1 && sold.Products[0].Next > 212, "todo product: one on sale has no launch to come, a withdrawn one is left out");
        busy.Firms.Contracts[0].Points = 100000;
        busy.Firms.Contracts[0].Due = 500;
        Forecast none = FirmForecast.Run(busy);
        Check(none.Products[0].Next == -1 && none.Products[0].PerDay == 0, "todo product: with every point in a contract it gets nothing and has no day");
    }

    // Under the sector a product has the sector's boost from its product people and no limit of 24 features.
    private static void TodoSectorProduct()
    {
        Func<int, ForecastAsk> make = features =>
        {
            ForecastAsk a = TodoAsk(TodoFirm(80, 0, 0, 10, 0), 212, 10, 0);
            a.Sector = true;
            a.Crew.Product = 16;
            a.Firms.Products.Add(TodoProduct(5, ProductKind.Saas, 100, features, 0));
            return a;
        };
        Forecast f = FirmForecast.Run(make(24));
        string real = TodoRealProducts(make(24), true), old = TodoRealProducts(make(24), false);
        Check(f.Products[0].Next > 0 && TodoProductDays(f) == real && old != real,
            "todo sector: the next feature comes by the sector's rules (" + TodoProductDays(f) + " for " + real + ", the firms' own " + old + ")");
        ForecastAsk without = make(24);
        without.Sector = false;
        Check(FirmForecast.Run(without).Products[0].Next == -1, "todo sector: without it a product with 24 features gets no more");
    }

    // Every field of an object of the save as text, lists and arrays by their items.
    private static void TodoFields(object o, StringBuilder into)
    {
        if (o == null || o is string || o.GetType().IsPrimitive)
        {
            into.Append(Convert.ToString(o, CultureInfo.InvariantCulture)).Append(';');
            return;
        }
        if (o is IEnumerable items)
        {
            foreach (object item in items)
            {
                TodoFields(item, into);
            }
            return;
        }
        foreach (FieldInfo field in o.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            into.Append(field.Name).Append('=');
            TodoFields(field.GetValue(o), into);
        }
    }

    private static void TodoUntouched()
    {
        ForecastAsk a = TodoBusy();
        a.Firms.Contracts[0].CreepMille = 1000;
        StringBuilder before = new StringBuilder(), after = new StringBuilder();
        TodoFields(a, before);
        Forecast f = FirmForecast.Run(a), again = FirmForecast.Run(a);
        TodoFields(a, after);
        StringBuilder one = new StringBuilder(), two = new StringBuilder();
        TodoFields(f, one);
        TodoFields(again, two);
        Check(before.Length > 2000 && before.ToString() == after.ToString() && f.Work.Count == 15, "todo untouched: the firm, its contracts and products are left as they were, field by field");
        Check(one.ToString() == two.ToString(), "todo untouched: asked twice it says the same");
    }

    // The order of the day and the products' shares stand in TechDirector.FirmsDay, not in a rule the forecast could call: a change there must be made in FirmForecast too.
    private static void TodoDaySource()
    {
        string day = ModSource(@"Tech\TechDirector.Firms.cs"), sector = ModSource(@"Tech\TechDirector.Sector.cs"), all = ModSource(@"Tech\TechDirector.cs");
        string[] lines =
        {
            "private void FirmsDay(int day)",
            "int engineering = c.Engineering, design = c.Design, web = c.Web;",
            "if (w.Place != file.Place || w.Stage != (int)WorkStage.Active)",
            "int need = FirmsRules.Need(w, day), give = FirmsRules.Give(w.K, need, ref engineering, ref design, ref web);",
            "FirmsRules.Work(w, file, give, day, _work);",
            "shares += p.Place == file.Place && p.Stage < 2 ? Math.Max(0, p.Share) : 0;",
            "int points = shares > 0 ? (int)((long)engineering * Math.Max(0, p.Share) / shares) : 0;",
            "int testing = shares > 0 ? (int)((long)c.Testing * Math.Max(0, p.Share) / shares) : 0;",
            "if (_sectorOn && SectorRules.MarketOf(p) >= 0)",
            "FirmsRules.Build(file, p, c, points, testing);"
        };
        int at = 0;
        string missing = "none";
        for (int i = 0; i < lines.Length && at >= 0; i++)
        {
            at = day.IndexOf(lines[i], at, StringComparison.Ordinal);
            missing = at < 0 ? lines[i] : missing;
        }
        Check(at > 0, "todo day source: the firms' day still gives contracts and products their points as the forecast does, in that order (first not found: " + missing + ")");
        Check(sector.Contains("FirmsRules.Build(file, p, building, give, testing, SectorCatalogue.FeaturesMost, SectorRules.ProductBoost(c) + p.Edge.Pace,")
              && ModSource(@"Tech\Todo\FirmForecast.cs").Contains("SectorRules.ProductBoost(c) + p.Edge.Pace)"), "todo day source: so does the sector's product day, with the lab's pace in the forecast too");
        int firms = all.IndexOf("FirmsDay(Save.Day);", StringComparison.Ordinal);
        Check(firms > 0 && all.IndexOf("InfraDay(Save.Day);", StringComparison.Ordinal) > firms, "todo day source: the models are trained after the firms' day");
    }

    // 15 contracts, far too much for the team, and 3 products: the whole search of twenty engineers and twenty designers.
    private static ForecastAsk TodoBusy()
    {
        var work = new Contract[15];
        for (int i = 0; i < work.Length; i++)
        {
            work[i] = TodoWork(i + 1, (WorkKind)(i % 7), i % 7 == (int)WorkKind.Managed ? 0 : 300 + i * 40, i * 3, 205, 225 + i * 3);
            work[i].End = 570;
            work[i].Deal = i % 4;
        }
        ForecastAsk a = TodoAsk(TodoFirm(27, 8, 4, 3, 1), 212, 3, 1, work);
        a.Sector = true;
        for (int i = 0; i < 3; i++)
        {
            a.Firms.Products.Add(TodoProduct(50 + i, i == 2 ? ProductKind.Model : ProductKind.Saas, 30 + i * 20, 4, 0));
        }
        return a;
    }

    private static void TodoForecastTime()
    {
        ForecastAsk a = TodoBusy();
        double least = double.MaxValue;
        Forecast f = null;
        for (int i = 0; i < 200; i++)
        {
            var watch = Stopwatch.StartNew();
            f = FirmForecast.Run(a);
            least = Math.Min(least, watch.Elapsed.TotalMilliseconds);
        }
        string time = least.ToString("0.00", CultureInfo.InvariantCulture);
        Console.WriteLine("  Tech forecast: 15 contracts and 3 products, " + f.Short.Builders + " engineers and " + f.Short.Designers + " designers short, in " + time + " ms.");
        Check(f.Work.Count == 15 && f.Products.Count == 3 && f.Short.Builders > 0 && f.Short.Designers > 0 && least < 3.0,
            "todo forecast time: 15 contracts and 3 products in under 3 ms (" + time + ")");
    }
}
