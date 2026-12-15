using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>Where the points of a firm's working day go: to its contracts, to its products, or nowhere. The owner's own points are kept apart.</summary>
    public struct DayGoes
    {
        public bool Found;                       // a day of the coming week brings points of the roles asked about
        public int Worked;                       // the day the people work them: the forecast's day before the one they count on
        public int Engineering, Design;          // the people's points of that day
        public int OwnEngineering, OwnDesign;    // the owner's own, at a desk there
        public int Contracts, Products, Left;
        public int LeftDesign;                   // of Left, the designers'
        public int Contracted;                   // contracts under way, which the points went to

        public int Total => Engineering + Design + OwnEngineering + OwnDesign;

        public int LeftEngineering => Left - LeftDesign;
    }

    /// <summary>
    /// The first day of a firm's forecast that brings points, taken apart: the day the usual week says (FirmWeek.On, as the forecast's walk reads it), its contracts served
    /// first in list order by the real day's rules (FirmsRules.Need and Give, which change nothing of a contract), the builders' rest shared out to the products as the day does.
    /// Only the roles the firm's work uses are counted, so the three parts add up to the day. Game-free. COST: one pass over the contracts and products.
    /// </summary>
    public static class FirmToday
    {
        private const int Week = 7;

        /// <summary>
        /// The day, or nothing found while the usual week is unknown or brings no points of these roles. <paramref name="engineers"/> and <paramref name="designers"/>: the roles counted.
        /// </summary>
        public static DayGoes Of(ForecastAsk ask, bool engineers, bool designers)
        {
            var g = new DayGoes();
            if (ask == null || ask.File == null || ask.Firms == null || !ask.File.Week.Known)
            {
                return g;
            }
            for (int d = ask.Day + 1; d <= ask.Day + Week; d++)
            {
                Crew c = ask.File.Week.On(d - 1, ask.Builders, ask.Designers, 0, 0);   // what day d gets is what the people did the day before
                if ((engineers ? c.Engineering : 0) + (designers ? c.Design : 0) > 0)
                {
                    g.Found = true;
                    g.Worked = d - 1;
                    Split(ask, d, c, engineers, designers, ref g);
                    break;
                }
            }
            return g;
        }

        private static void Split(ForecastAsk ask, int day, Crew c, bool engineers, bool designers, ref DayGoes g)
        {
            string place = ask.File.Place;
            int engineering = c.Engineering, design = c.Design, web = c.Web;
            for (int i = 0; i < ask.Firms.Contracts.Count; i++)
            {
                Contract w = ask.Firms.Contracts[i];
                if (w.Place == place && w.Stage == (int)WorkStage.Active)
                {
                    FirmsRules.Give(w.K, FirmsRules.Need(w, day), ref engineering, ref design, ref web);
                    g.Contracted++;
                }
            }
            int shares = 0, products = 0;
            for (int i = 0; i < ask.Firms.Products.Count; i++)
            {
                Product p = ask.Firms.Products[i];
                shares += p.Place == place && p.Stage < 2 ? Math.Max(0, p.Share) : 0;
            }
            for (int i = 0; shares > 0 && i < ask.Firms.Products.Count; i++)
            {
                Product p = ask.Firms.Products[i];
                products += p.Place == place && p.Stage < 2 ? (int)((long)engineering * Math.Max(0, p.Share) / shares) : 0;
            }
            Own(ask.File.Week, day - 1, ask.Builders, ask.Designers, out int ownEngineering, out int ownDesign);
            if (engineers)
            {
                g.OwnEngineering = Math.Min(ownEngineering, c.Engineering);
                g.Engineering = c.Engineering - g.OwnEngineering;
                g.Contracts += c.Engineering - engineering;
                g.Products = products;
                g.Left += engineering - products;
            }
            if (designers)
            {
                g.OwnDesign = Math.Min(ownDesign, c.Design);
                g.Design = c.Design - g.OwnDesign;
                g.Contracts += c.Design - design;
                g.LeftDesign = design;
                g.Left += design;
            }
        }

        // The owner's share of a day as FirmWeek.On counts it: that weekday's own points if seen, else the average of the seen days that brought something, a weekend nothing.
        private static void Own(FirmWeek week, int day, int builders, int designers, out int engineering, out int design)
        {
            int index = FirmWeek.Index(day);
            WeekDay d = week.Days[index];
            engineering = design = 0;
            if (d.Seen)
            {
                engineering = d.OwnEngineering;
                design = d.OwnDesign;
                return;
            }
            if (!FirmWeek.Working(index))
            {
                return;
            }
            long e = 0, s = 0;
            int n = 0;
            for (int i = 0; i < week.Days.Length; i++)
            {
                Crew c = week.Days[i].Seen ? week.On(i, builders, designers, 0, 0) : default(Crew);
                if (c.Engineering + c.Design + c.Web + c.Testing > 0)
                {
                    e += week.Days[i].OwnEngineering;
                    s += week.Days[i].OwnDesign;
                    n++;
                }
            }
            engineering = n > 0 ? (int)(e / n) : 0;
            design = n > 0 ? (int)(s / n) : 0;
        }
    }
}
