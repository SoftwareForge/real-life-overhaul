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
        public readonly int[] Limit = new int[3];   // hundredths: the most each class pays, the game's float limit to a cent it accepts
        public readonly double[] Odds = new double[3];
        public bool Managed;    // the game's pricing manager sets the prices in the district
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
        public const int PriceMost = 1000000;   // BizMan's highest price, $10,000 (InventoryProductCellView clamps a typed price)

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

        /// <summary>
        /// The highest price in hundredths a class with this relative limit accepts: the game compares price &lt;= reference x rel in
        /// floats, so the cent is the last one whose float stays at or under that product (often a cent under the round figure).
        /// </summary>
        public static int LimitCents(float reference, float rel)
        {
            float limit = reference * rel;
            if (!(limit > 0f))
            {
                return 0;
            }
            // The floor's own float never lies above the limit; the next cent's may round down onto it, and the game takes that one too.
            double floor = Math.Floor((double)limit * 100.0);
            int cents = floor >= int.MaxValue - 1 ? int.MaxValue - 1 : (int)floor;
            while (cents < int.MaxValue - 1 && (cents + 1) / 100f <= limit)
            {
                cents++;
            }
            return cents;
        }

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
                if (price <= r.Limit[k])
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
                Add(cand, ref count, r.Limit[k]);
            }
            Add(cand, ref count, r.Price);
            if (count == 0)
            {
                return a;
            }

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
            if (price <= 0 || price > PriceMost)
            {
                return;   // none, or more than BizMan takes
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
