using System;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What one weekday last brought a firm: the points of its crew and the builders and designers there then.</summary>
    public struct WeekDay
    {
        public bool Seen;
        public int Engineering, Design, Web, Testing;
        public int Builders, Designers;
        public int OwnEngineering, OwnDesign, OwnWeb;   // of the points above, the owner's own at a desk there: the owner is none of the builders or designers
    }

    /// <summary>
    /// A firm's usual week: for each weekday the crew of the last such day, so the forecast can tell what a coming day brings
    /// (the crew of a day is what the people did the day before, so it is nothing after a day off). Game-free; it only records.
    /// </summary>
    public sealed class FirmWeek
    {
        public readonly WeekDay[] Days = new WeekDay[7];   // index = ((day % 7) + 7) % 7; day 1 is a Monday, 6 and 0 the weekend

        /// <summary>A Monday to Friday seen, or any day that brought something: an idle weekend alone (a save loaded on a Saturday) tells nothing of the week.</summary>
        public bool Known
        {
            get
            {
                for (int i = 0; i < Days.Length; i++)
                {
                    WeekDay d = Days[i];
                    if (d.Seen && (Working(i) || d.Engineering + d.Design + d.Web + d.Testing > 0))
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public static int Index(int day) => ((day % 7) + 7) % 7;

        public static bool Working(int index) => index >= 1 && index <= 5;

        /// <summary>Keeps what the crew did on a worked day, with the builders and designers the firm had, and the owner's own share of those points.</summary>
        public void Saw(int workedDay, in Crew c, int builders, int designers, in Crew own = default(Crew))
        {
            Days[Index(workedDay)] = new WeekDay
            {
                Seen = true, Engineering = Math.Max(0, c.Engineering), Design = Math.Max(0, c.Design), Web = Math.Max(0, c.Web), Testing = Math.Max(0, c.Testing),
                Builders = Math.Max(0, builders), Designers = Math.Max(0, designers),
                OwnEngineering = Math.Max(0, own.Engineering), OwnDesign = Math.Max(0, own.Design), OwnWeb = Math.Max(0, own.Web)
            };
        }

        /// <summary>What a day of that weekday brings, with the people there now and those still to start.</summary>
        public Crew On(int day, int buildersNow, int designersNow, int moreBuilders, int moreDesigners)
        {
            int index = Index(day);
            int builders = Math.Max(0, buildersNow) + Math.Max(0, moreBuilders), designers = Math.Max(0, designersNow) + Math.Max(0, moreDesigners);
            if (Days[index].Seen)
            {
                return Of(index, builders, designers);
            }
            if (!Working(index))
            {
                return default(Crew);
            }
            long engineering = 0, design = 0, web = 0, testing = 0;
            int n = 0;
            for (int i = 0; i < Days.Length; i++)
            {
                if (!Days[i].Seen)
                {
                    continue;
                }
                Crew c = Of(i, builders, designers);
                if (c.Engineering + c.Design + c.Web + c.Testing > 0)
                {
                    engineering += c.Engineering;
                    design += c.Design;
                    web += c.Web;
                    testing += c.Testing;
                    n++;
                }
            }
            return n == 0 ? default(Crew) : new Crew { Engineering = (int)(engineering / n), Design = (int)(design / n), Web = (int)(web / n), Testing = (int)(testing / n) };
        }

        // A seen day with the people now. Testing comes back whole: the testers are not counted.
        private Crew Of(int index, int builders, int designers)
        {
            WeekDay d = Days[index];
            bool working = Working(index);
            return new Crew
            {
                Engineering = Points(d.Engineering, d.OwnEngineering, builders, d.Builders, working ? TeamNeedRules.DefaultPoints : 0),
                Design = Points(d.Design, d.OwnDesign, designers, d.Designers, working ? TeamNeedRules.DefaultPoints : 0),
                Web = Points(d.Web, d.OwnWeb, designers, d.Designers, 0),
                Testing = d.Testing
            };
        }

        // The owner's own points stay; the people's go by those now over those then, or by what each usually brings if there were none then.
        private static int Points(long all, long own, int now, int then, long each) =>
            (int)Math.Min(int.MaxValue, own + (then > 0 ? Math.Max(0L, all - own) * now / then : each * now));

        /// <summary>
        /// The week as text for the firm's record: the seven days from Sunday by ':', each as "seen,engineering,design,web,testing,builders,designers"
        /// and the owner's own "engineering,design,web";
        /// empty while the week is not known.
        /// </summary>
        public string Write()
        {
            if (!Known)
            {
                return string.Empty;
            }
            var t = new StringBuilder(96);
            for (int i = 0; i < Days.Length; i++)
            {
                WeekDay d = Days[i];
                if (i > 0)
                {
                    t.Append(':');
                }
                if (d.Seen)
                {
                    t.Append("1,").Append(d.Engineering.ToString(CultureInfo.InvariantCulture)).Append(',').Append(d.Design.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(d.Web.ToString(CultureInfo.InvariantCulture)).Append(',').Append(d.Testing.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(d.Builders.ToString(CultureInfo.InvariantCulture)).Append(',').Append(d.Designers.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(d.OwnEngineering.ToString(CultureInfo.InvariantCulture)).Append(',').Append(d.OwnDesign.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(d.OwnWeb.ToString(CultureInfo.InvariantCulture));
                }
            }
            return t.ToString();
        }

        /// <summary>Reads a written week into <paramref name="into"/>; what cannot be read is left unseen, and none of it fails.</summary>
        public static void Read(string text, FirmWeek into)
        {
            Array.Clear(into.Days, 0, into.Days.Length);
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            string[] days = text.Split(':');
            for (int i = 0; i < into.Days.Length && i < days.Length; i++)
            {
                string[] v = days[i].Split(',');
                if (v.Length < 10 || Number(v[0]) != 1)
                {
                    continue;
                }
                into.Days[i] = new WeekDay
                {
                    Seen = true, Engineering = Number(v[1]), Design = Number(v[2]), Web = Number(v[3]), Testing = Number(v[4]), Builders = Number(v[5]), Designers = Number(v[6]),
                    OwnEngineering = Number(v[7]), OwnDesign = Number(v[8]), OwnWeb = Number(v[9])
                };
            }
        }

        private static int Number(string s) => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? Math.Max(0, v) : 0;
    }
}
