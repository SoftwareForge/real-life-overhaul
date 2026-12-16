using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What a forecast is asked: the firm with the file it is in, the crew of its day, and the builders and designers there now.</summary>
    public sealed class ForecastAsk
    {
        public Firm File;
        public FirmsFile Firms;
        public Crew Crew;                      // only what the usual week does not hold is read: product people, seniors and faults
        public int Day;                        // the last day worked through, so the forecast starts with the next
        public int Builders, Designers;        // counted as TechDirector.KeepWeeks does for the usual week: SectorTeam.Builders + Ml, and Designers; never the owner
        public bool Sector;                    // the sector's rules run (its product boost and feature limit)
    }

    /// <summary>What lies ahead of a contract under way.</summary>
    public struct WorkAhead
    {
        public int Id;
        public int Finish;                     // the day it is done; -1 not within the days looked at, or given up by the client before
        public int Fail;                       // the day the client gives it up; -1 not within the days looked at
        public int PerDay, InTimePerDay;       // points a working day it gets in the next two weeks while it runs, and those that would be in time
        public bool Late, Threatened;          // past its day; not past it yet, but not done by its target
    }

    /// <summary>What lies ahead of a product. A game has no features, only its launch; one of a running studio goes by the studio's own rules, not by this.</summary>
    public struct ProductAhead
    {
        public int Id;
        public int Next, Launch;               // the day of its next feature, and the first it can be launched (today if it can already); -1 as a contract's, or on sale
        public int PerDay;                     // points a working day it gets in the next two weeks
        public bool Finished;                  // nothing is left to build: a game on sale or fully built, or a product at its feature limit
    }

    /// <summary>How many more people every project needs to be in time: 0 none, 21 "20 or more".</summary>
    public struct Shortage
    {
        public int Builders, Designers;
        public int Because;                    // the contract whose missed day comes first, 0 none
        public int BecauseDesign;              // ...for the designers
    }

    /// <summary>A firm's coming days as <see cref="FirmForecast"/> sees them.</summary>
    public sealed class Forecast
    {
        public bool Known;                     // the firm's usual week is known; if not, nothing is called threatened or short
        public bool Brings;                    // some day of that week brings points with the people there now, the owner's own hours included
        public readonly List<WorkAhead> Work = new List<WorkAhead>(8);
        public readonly List<ProductAhead> Products = new List<ProductAhead>(4);
        public Shortage Short;

        /// <summary>A contract's entry; one it does not hold has no finish day.</summary>
        public WorkAhead Of(int contract)
        {
            for (int i = 0; i < Work.Count; i++)
            {
                if (Work[i].Id == contract)
                {
                    return Work[i];
                }
            }
            return new WorkAhead { Id = contract, Finish = -1, Fail = -1 };
        }
    }

    /// <summary>
    /// The coming days of a firm: the real day's rules (TechDirector.FirmsDay) run forward on copies, each day bringing what the usual week says
    /// (<see cref="FirmWeek"/>). Contracts first in list order, products share the rest. Chance is left out: scope changes, sickness, outages.
    /// COST: up to 42 walks over the firm's contracts, so it is asked when a page or the list is built, never per frame.
    /// </summary>
    public static class FirmForecast
    {
        public const int Horizon = 180, CatchUp = 7, MostPeople = 20;
        private const int Plenty = 1000;   // people more: what no number of them can make faster
        private const int Ahead = 14;      // the days the points a working day are the average of

        public static Forecast Run(ForecastAsk ask) => new Walk(ask).Run();

        /// <summary>
        /// The same days if the firm took an offer or won a tender today: its entry has the offer's id, <paramref name="due"/> is the day it would be due
        /// (a managed service has none, 0). The offer itself is left as it is.
        /// </summary>
        public static Forecast With(ForecastAsk ask, Contract offer, out int due)
        {
            var taken = new Contract();
            Walk.Copy(offer, taken);
            FirmsRules.Take(taken, ask.File.Place, ask.Day);
            SectorRules.Urgent(taken, ask.Day);
            due = taken.Due;
            var firms = new FirmsFile { Seed = ask.Firms.Seed };
            firms.Products.AddRange(ask.Firms.Products);
            for (int i = 0; i < ask.Firms.Contracts.Count; i++)
            {
                firms.Contracts.Add(ReferenceEquals(ask.Firms.Contracts[i], offer) ? taken : ask.Firms.Contracts[i]);   // it keeps its turn in the list
            }
            return Run(new ForecastAsk { File = ask.File, Firms = firms, Crew = ask.Crew, Day = ask.Day, Builders = ask.Builders, Designers = ask.Designers, Sector = ask.Sector });
        }

        private sealed class Walk
        {
            private readonly ForecastAsk _ask;
            private readonly Firm _firm;                                          // a copy of what the rules read of the firm
            private readonly List<Contract> _given = new List<Contract>(8), _work = new List<Contract>(8);   // the save's contracts, only read, and their copies
            private readonly List<Product> _products = new List<Product>(4);      // copies
            private readonly Crew[] _week = new Crew[7];                          // what each weekday brings with the people of this walk
            private readonly bool[] _works = new bool[7];                         // weekdays on which somebody works
            private readonly bool _newBuilders, _newDesigners;                    // the week says nothing of what one more brings: the usual points
            private readonly int[] _finish, _fail, _target, _gave;
            private readonly bool[] _lost;                                        // no number of people can finish it before the client gives up

            public Walk(ForecastAsk ask)
            {
                _ask = ask;
                _firm = new Firm { Place = ask.File.Place, Kind = ask.File.Kind, Focus = ask.File.Focus, Debt = ask.File.Debt, Reputation = ask.File.Reputation };
                for (int i = 0; i < ask.Firms.Contracts.Count; i++)
                {
                    Contract w = ask.Firms.Contracts[i];
                    if (w.Place == _firm.Place && w.Stage == (int)WorkStage.Active)
                    {
                        _given.Add(w);
                        _work.Add(new Contract());
                    }
                }
                for (int i = 0; i < ask.Firms.Products.Count; i++)
                {
                    Product p = ask.Firms.Products[i];
                    if (p.Place == _firm.Place && p.Stage < 2)
                    {
                        _products.Add(Copy(p));
                    }
                }
                _finish = new int[_work.Count];
                _fail = new int[_work.Count];
                _target = new int[_work.Count];
                _gave = new int[_work.Count];
                _lost = new bool[_work.Count];
                _newBuilders = _newDesigners = true;
                for (int i = 0; i < _week.Length; i++)
                {
                    Crew now = ask.File.Week.On(i, ask.Builders, ask.Designers, 0, 0), more = ask.File.Week.On(i, ask.Builders, ask.Designers, 1, 1);
                    _newBuilders &= more.Engineering <= now.Engineering;
                    _newDesigners &= more.Design <= now.Design;
                }
                Start(1, 1);
                for (int i = 0; i < _week.Length; i++)
                {
                    _works[i] = _week[i].Engineering > 0 || _week[i].Design > 0;
                }
            }

            public Forecast Run()
            {
                var f = new Forecast { Known = _ask.File.Week.Known };
                Targets();
                Start(0, 0);
                for (int i = 0; i < _week.Length; i++)
                {
                    f.Brings |= _week[i].Engineering + _week[i].Design + _week[i].Web + _week[i].Testing > 0;
                }
                Expected(f);
                if (f.Known)
                {
                    f.Short.Builders = Short(f, false, out f.Short.Because);
                    f.Short.Designers = Short(f, true, out f.Short.BecauseDesign);
                }
                return f;
            }

            // Each project's target: its day (a week from now once that is past), or the day it would be done with any number of people if that is later.
            private void Targets()
            {
                Start(Plenty, Plenty);
                int last = _ask.Day + Horizon;
                for (int d = _ask.Day + 1; d <= last && Open(); d++)
                {
                    Contracts(d);
                }
                for (int i = 0; i < _work.Count; i++)
                {
                    _lost[i] = _work[i].Stage == (int)WorkStage.Failed;
                    _target[i] = Math.Max(Late(i) ? _ask.Day + CatchUp : _given[i].Due, _finish[i] >= 0 ? _finish[i] : _lost[i] ? 0 : last);
                }
            }

            // The days as they will go with the people there now.
            private void Expected(Forecast f)
            {
                int[] gave = new int[_work.Count], days = new int[_work.Count], put = new int[_products.Count];
                var ahead = new ProductAhead[_products.Count];
                for (int i = 0; i < ahead.Length; i++)
                {
                    ahead[i] = new ProductAhead { Id = _products[i].Id, Next = -1, Launch = FirmsRules.CanLaunch(_products[i]) ? _ask.Day : -1, Finished = Finished(_products[i]) };
                }
                int working = 0;
                bool more = true;
                for (int d = _ask.Day + 1; d <= _ask.Day + Horizon && more; d++)
                {
                    bool near = d <= _ask.Day + Ahead, works = _works[FirmWeek.Index(d - 1)];
                    for (int i = 0; near && works && i < _work.Count; i++)
                    {
                        days[i] += _work[i].Stage == (int)WorkStage.Active ? 1 : 0;
                    }
                    working += near && works ? 1 : 0;
                    int left = Contracts(d);
                    for (int i = 0; near && i < _work.Count; i++)
                    {
                        gave[i] += _gave[i];
                    }
                    more = Products(d, left, ahead, put, near) || Open() || near && _products.Count > 0;
                }
                for (int i = 0; i < _work.Count; i++)
                {
                    bool late = Late(i);
                    f.Work.Add(new WorkAhead
                    {
                        Id = _given[i].Id, Finish = _finish[i], Fail = _fail[i], PerDay = Average(gave[i], days[i]), InTimePerDay = InTime(i), Late = late,
                        Threatened = f.Known && !late && !_given[i].Monthly && Missed(i)
                    });
                }
                for (int i = 0; i < ahead.Length; i++)
                {
                    ahead[i].PerDay = Average(put[i], working);
                    f.Products.Add(ahead[i]);
                }
            }

            // The fewest more builders (or designers) with whom every project of theirs is in time, and the project whose missed day comes first without them.
            private int Short(Forecast f, bool design, out int because)
            {
                because = 0;
                int first = int.MaxValue;
                for (int i = 0; i < _work.Count; i++)
                {
                    int finish = f.Work[i].Finish;
                    if (Helps(i, design) && (finish < 0 || finish > _target[i]) && _target[i] < first)
                    {
                        first = _target[i];
                        because = _given[i].Id;
                    }
                }
                if (first == int.MaxValue)
                {
                    return 0;
                }
                for (int n = 1; n <= MostPeople; n++)
                {
                    if (AllInTime(design, n))
                    {
                        return n;
                    }
                }
                return MostPeople + 1;
            }

            private bool AllInTime(bool design, int people)
            {
                Start(design ? 0 : people, design ? people : 0);
                for (int d = _ask.Day + 1; d <= _ask.Day + Horizon; d++)
                {
                    Contracts(d);
                    bool all = true;
                    for (int i = 0; i < _work.Count; i++)
                    {
                        if (Helps(i, design) && _finish[i] < 0)
                        {
                            if (d >= _target[i])
                            {
                                return false;
                            }
                            all = false;
                        }
                    }
                    if (all)
                    {
                        return true;
                    }
                }
                return false;
            }

            // Branding is the designers' work, every other project the engineers'.
            private bool Helps(int i, bool design) => !_lost[i] && !_given[i].Monthly && _given[i].K == WorkKind.Branding == design;

            private bool Late(int i) => !_given[i].Monthly && _ask.Day > _given[i].Due;

            private bool Missed(int i) => _finish[i] < 0 || _finish[i] > _target[i];

            private bool Open()
            {
                for (int i = 0; i < _work.Count; i++)
                {
                    if (_work[i].Stage == (int)WorkStage.Active)
                    {
                        return true;
                    }
                }
                return false;
            }

            // What is left of a project over the working days up to its target; a managed service asks for the same each day.
            private int InTime(int i)
            {
                Contract w = _given[i];
                if (w.Monthly)
                {
                    return FirmsRules.Need(w, _ask.Day + 1);
                }
                int left = Math.Max(0, w.Points - w.Done), days = 0;
                for (int d = _ask.Day + 1; d <= _target[i]; d++)
                {
                    days += _works[FirmWeek.Index(d - 1)] ? 1 : 0;
                }
                return days > 1 ? (int)(((long)left + days - 1) / days) : left;
            }

            // The limit Products() builds to: the sector's, or the firms' own 24 features.
            private bool Finished(Product p) => p.K == ProductKind.Game ? p.Stage != 0 || FirmsRules.GameReady(p)
                : p.Features >= (_ask.Sector && SectorRules.MarketOf(p) >= 0 ? SectorCatalogue.FeaturesMost : FirmsCatalogue.FeaturesMost);

            private static int Average(int points, int days) => days > 0 ? (points + days / 2) / days : 0;

            // The contracts as the save has them, and the week with so many more people.
            private void Start(int builders, int designers)
            {
                for (int i = 0; i < _work.Count; i++)
                {
                    Copy(_given[i], _work[i]);
                    _finish[i] = _fail[i] = -1;
                }
                for (int i = 0; i < _week.Length; i++)
                {
                    Crew c = _ask.File.Week.On(i, _ask.Builders, _ask.Designers, builders, designers);
                    if (FirmWeek.Working(i))
                    {
                        c.Engineering += _newBuilders ? builders * (int)TeamNeedRules.BuilderEach(0, 0) : 0;
                        c.Design += _newDesigners ? designers * (int)TeamNeedRules.BuilderEach(0, 0) : 0;
                    }
                    c.Product = _ask.Crew.Product;
                    c.SeniorShare = _ask.Crew.SeniorShare;
                    c.Faults = _ask.Crew.Faults;
                    _week[i] = c;
                }
            }

            // A day of the contracts, as TechDirector.FirmsDay gives them the crew of the day before. Returns the builders' points left for the products.
            private int Contracts(int day)
            {
                Crew c = _week[FirmWeek.Index(day - 1)];
                int engineering = c.Engineering, design = c.Design, web = c.Web;
                for (int i = 0; i < _work.Count; i++)
                {
                    Contract w = _work[i];
                    _gave[i] = 0;
                    if (w.Stage != (int)WorkStage.Active)
                    {
                        continue;
                    }
                    _gave[i] = FirmsRules.Give(w.K, FirmsRules.Need(w, day), ref engineering, ref design, ref web);
                    FirmsRules.Work(w, _firm, _gave[i], day, null);
                    if (w.Stage == (int)WorkStage.Done)
                    {
                        _finish[i] = day;
                    }
                    else if (w.Stage == (int)WorkStage.Failed)
                    {
                        _fail[i] = day;
                    }
                }
                return engineering;
            }

            // A day of the products, then the cloud's training of the models at their level, as the pages count it. True while one still waits for its feature or launch.
            private bool Products(int day, int engineering, ProductAhead[] ahead, int[] put, bool near)
            {
                Crew c = _week[FirmWeek.Index(day - 1)];
                int shares = 0;
                for (int i = 0; i < _products.Count; i++)
                {
                    shares += Math.Max(0, _products[i].Share);
                }
                bool waits = false;
                for (int i = 0; i < _products.Count; i++)
                {
                    Product p = _products[i];
                    int points = shares > 0 ? (int)((long)engineering * Math.Max(0, p.Share) / shares) : 0;
                    int testing = shares > 0 ? (int)((long)c.Testing * Math.Max(0, p.Share) / shares) : 0;
                    bool built = (_ask.Sector && SectorRules.MarketOf(p) >= 0
                        ? FirmsRules.Build(_firm, p, c, points, testing, SectorCatalogue.FeaturesMost, SectorRules.ProductBoost(c) + p.Edge.Pace)
                        : FirmsRules.Build(_firm, p, c, points, testing)) > 0;
                    if (InfraRules.Trains(p))
                    {
                        p.Compute += InfraRules.TrainLevels[InfraRules.TrainLevel(p.Train)];
                    }
                    put[i] += near ? points : 0;
                    if (built && ahead[i].Next < 0)
                    {
                        ahead[i].Next = day;
                    }
                    if (ahead[i].Launch < 0 && FirmsRules.CanLaunch(p))
                    {
                        ahead[i].Launch = day;
                    }
                    waits |= p.K != ProductKind.Game && ahead[i].Next < 0 || !p.Live && ahead[i].Launch < 0;
                }
                return waits;
            }

            // What the rules of a contract's day read. CreepMille stays 0: whether the client asks for a change is chance.
            public static void Copy(Contract from, Contract to)
            {
                to.Id = from.Id;
                to.Kind = from.Kind;
                to.Points = from.Points;
                to.Done = from.Done;
                to.Value = from.Value;
                to.Paid = from.Paid;
                to.Start = from.Start;
                to.Due = from.Due;
                to.End = from.End;
                to.Satisfaction = from.Satisfaction;
                to.Stage = from.Stage;
                to.LastBilled = from.LastBilled;
                to.Deal = from.Deal;
                to.Lag = from.Lag;
            }

            // What the rules of a product's day read.
            private static Product Copy(Product p) => new Product
            {
                Id = p.Id, Kind = p.Kind, Segment = p.Segment, Stage = p.Stage, Scope = p.Scope, Features = p.Features, Progress = p.Progress, Bugs = p.Bugs, Share = p.Share,
                Compute = p.Compute, Train = p.Train, Owe = p.Owe
            };
        }
    }
}
