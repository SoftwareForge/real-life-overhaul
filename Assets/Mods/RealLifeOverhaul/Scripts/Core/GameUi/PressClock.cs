using System.Diagnostics;
using System.Globalization;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>Times one press of an app in its parts (writing the rows, the card, the table). A Stopwatch: it runs while the game is paused.</summary>
    public sealed class PressClock
    {
        public const double GoodMs = 100;
        public const int Write = 0, Card = 1, Table = 2;

        private readonly Stopwatch _watch = new Stopwatch();
        private readonly double[] _parts = new double[3];
        private double _lapAt;

        public double Total => _parts[Write] + _parts[Card] + _parts[Table];

        public void Start()
        {
            _parts[Write] = _parts[Card] = _parts[Table] = 0;
            _lapAt = 0;
            _watch.Restart();
        }

        public void Lap(int part)
        {
            double now = _watch.Elapsed.TotalMilliseconds;
            _parts[part] += now - _lapAt;
            _lapAt = now;
        }

        // for the offline checks
        internal void Feed(double write, double card, double table)
        {
            _parts[Write] = write;
            _parts[Card] = card;
            _parts[Table] = table;
        }

        public string Line(string app, int rows)
        {
            double total = Total;
            return app + " check: a press took " + Ms(total) + " ms (writing " + Ms(_parts[Write]) + ", card " + Ms(_parts[Card]) + ", table " + Ms(_parts[Table])
                   + ") for " + rows.ToString(CultureInfo.InvariantCulture) + " rows, wanted under 100 ms: " + (total <= GoodMs ? "PASS." : "FAIL.");
        }

        private static string Ms(double ms) => ms.ToString("0.0", CultureInfo.InvariantCulture);
    }
}
