using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>What an office's customers were read as: its price, the reference price R, each class's price limit and share.</summary>
    public sealed class RotaPriceRead
    {
        public bool Known;
        public int Price;       // hundredths
        public int Reference;   // R, hundredths
        // Classes 0 Working, 1 Middle, 2 Upper.
        public readonly int[] RelPerMille = new int[3];
        public readonly double[] Odds = new double[3];
    }

    /// <summary>The best price of an office at this demand and what it earns over the current one (hundredths a week).</summary>
    public struct RotaPriceAdvice
    {
        public bool Known;
        public int Best, Now, SharePercent;
        public long Gain, TakingsNow;
        public bool Better;
    }

    /// <summary>
    /// The "demand over capacity" hint of the Rota page: hours where more customers want in than the stations serve, and the price an
    /// office would earn most at. Game-free; the page reads the game and fills the inputs (RotaGame).
    /// </summary>
    public static class RotaOverCapacity
    {
        public const int GainFloor = 1000, GainPercent = 2;

        /// <summary>Class odds from the neighbourhood's percentages: biggest class first (ties Working, Middle, Upper), the remainder to the first.</summary>
        public static void ClassOdds(int working, int middle, int upper, double[] into)
        {
            int[] pct = { working, middle, upper };
            int[] order = { 0, 1, 2 };
            for (int i = 1; i < 3; i++)
            {
                int c = order[i], j = i - 1;
                while (j >= 0 && pct[order[j]] < pct[c])
                {
                    order[j + 1] = order[j];
                    j--;
                }
                order[j + 1] = c;
            }
            double left = 1, sum = 0;
            for (int i = 0; i < 3; i++)
            {
                double q = Math.Max(0, Math.Min(100, pct[order[i]] + 1)) / 100.0;
                double p = left * q;
                into[order[i]] = p;
                sum += p;
                left *= 1 - q;
            }
            into[order[0]] += 1 - sum;
        }

        public static int RelPerMille(int classIndexPerMille, int averagePerMille, bool monopoly)
            => Math.Max(classIndexPerMille, averagePerMille) + (monopoly ? 300 : 0);

        public static int Threshold(int reference, int relPerMille) => (int)((long)reference * relPerMille / 1000);

        /// <summary>The share of customers who pay the price: all at or below R, else the classes whose limit holds it.</summary>
        public static double Share(RotaPriceRead r, int price)
        {
            if (price <= 0 || price <= r.Reference)
            {
                return 1;
            }
            double s = 0;
            for (int k = 0; k < 3; k++)
            {
                if (price <= Threshold(r.Reference, r.RelPerMille[k]))
                {
                    s += r.Odds[k];
                }
            }
            return s;
        }

        /// <summary>The open hours with more wanting than the cap; 0 without a cap.</summary>
        public static int Over(bool[] open, int[] wanting, int cap, out int openHours)
        {
            openHours = 0;
            int over = 0;
            if (open == null || wanting == null)
            {
                return 0;
            }
            int n = Math.Min(open.Length, wanting.Length);
            for (int h = 0; h < n; h++)
            {
                if (!open[h])
                {
                    continue;
                }
                openHours++;
                if (cap > 0 && wanting[h] > cap)
                {
                    over++;
                }
            }
            return over;
        }

        /// <summary>Shown from one hour, and from a quarter of the open hours (rounded up).</summary>
        public static bool Shows(int over, int openHours) => openHours > 0 && over >= Math.Max(1, (openHours + 3) / 4);

        public static RotaPriceAdvice Advise(RotaPriceRead r, int content, bool[] open, int[] served, int[] wanting)
        {
            var a = new RotaPriceAdvice();
            content = Math.Max(0, Math.Min(100, content));   // so the current price counts at k = 1
            if (r == null || !r.Known || r.Reference <= 0 || r.Price <= 0 || open == null || served == null || wanting == null)
            {
                return a;
            }
            int n = Math.Min(open.Length, Math.Min(served.Length, wanting.Length));
            bool any = false;
            for (int h = 0; h < n && !any; h++)
            {
                any = open[h];
            }
            if (!any)
            {
                return a;
            }
            double shareNow = Share(r, r.Price);
            double multNow = Mult(content);
            int[] cand = new int[5];
            int count = 0;
            Add(cand, ref count, r.Reference);
            for (int k = 0; k < 3; k++)
            {
                Add(cand, ref count, Threshold(r.Reference, r.RelPerMille[k]));
            }
            Add(cand, ref count, r.Price);

            int best = 0;
            long bestTakings = long.MinValue;
            double bestShare = 0;
            for (int i = 0; i < count; i++)
            {
                double share = Share(r, cand[i]);
                double overall = Math.Max(0, Math.Min(100, content + (share - shareNow) * 100 / 4));
                double kk = multNow > 0 ? Mult(overall) / multNow : 1;
                long takings = Takings(open, served, wanting, n, kk, share, cand[i]);
                if (takings > bestTakings || (takings == bestTakings && cand[i] < best))
                {
                    best = cand[i];
                    bestTakings = takings;
                    bestShare = share;
                }
            }
            long now = Takings(open, served, wanting, n, 1, shareNow, r.Price);
            a.Known = true;
            a.Best = best;
            a.Now = r.Price;
            a.SharePercent = (int)Math.Round(bestShare * 100);
            a.TakingsNow = now;
            a.Gain = bestTakings - now;
            a.Better = a.Gain >= Math.Max(GainFloor, now * GainPercent / 100);
            return a;
        }

        private static double Mult(double overall) => (overall - 50) / 100 + 1;

        private static void Add(int[] cand, ref int count, int price)
        {
            if (price <= 0)
            {
                return;
            }
            for (int i = 0; i < count; i++)
            {
                if (cand[i] == price)
                {
                    return;
                }
            }
            cand[count++] = price;
        }

        // The week's takings at one price: what each open hour serves (the stations' limit or the customers left) x share x price.
        private static long Takings(bool[] open, int[] served, int[] wanting, int n, double k, double share, int price)
        {
            double units = 0;
            for (int h = 0; h < n; h++)
            {
                if (open[h])
                {
                    units += Math.Min(served[h], wanting[h] * k);
                }
            }
            return (long)Math.Round(units * share * price);
        }
    }
}
