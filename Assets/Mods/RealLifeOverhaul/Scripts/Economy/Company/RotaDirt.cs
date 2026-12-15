using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The floor of a business as the game dirties and cleans it (BuildingCleanliness), game-free: its spots in a few kinds, each
    /// with what one customer adds to it on average. Every cleaned hour takes the cleaner's power off every spot; dirt that shows
    /// counts twice. So a shop whose customers all pass the same few spots is dirty long before its mean dirt says so, and an
    /// hour of cleaning on a clean floor is wasted. Allocates nothing after it is made. Points are in thousandths.
    /// </summary>
    public sealed class RotaDirt
    {
        public const int KindsMost = 12;
        public const int Least = 90;        // the cleanliness every open hour is to keep (owner 2026-12-13); a health inspection passes at 75 (BusinessCatalogue.HealthPass)
        public const int Aim = 94;          // what a plan is laid for: customers come by chance, so some room above the least
        public const int Full = 100000;     // as clean, or as dirty, as a spot gets
        private const int Shows = 5000;     // dirt from here on is seen (BuildingCleanliness.DirtinessNeededToShowVisualDirt)
        private const float Step = 0.7f;    // a kind's most against the kind before
        private const int Settling = 6;     // weeks run at most until a week ends as dirty as it began

        public int Kinds;                   // 0: not known; the rota then reckons with the mean dirt alone
        public int Force = 1;               // the cleaners the floor needs at once: their power is divided by it
        public readonly int[] Spots = new int[KindsMost], Rate = new int[KindsMost];
        private readonly int[] _level = new int[KindsMost], _before = new int[KindsMost];
        private readonly double[] _sums = new double[KindsMost];
        private readonly int[] _live = new int[KindsMost];   // the kinds customers dirty: the others stay clean, so the hours skip them
        private int _all, _lives;

        public bool Known => Kinds > 0;

        public void Clear()
        {
            Kinds = _all = _lives = 0;
            Force = 1;
        }

        /// <summary>
        /// Takes the floor spot by spot: what a customer adds to each of the first <paramref name="count"/> spots, in points.
        /// Spots of a like rate become one kind: those no customer dirties, then each kind seven tenths of the one before at most.
        /// </summary>
        public void Read(float[] perSpot, int count, int force)
        {
            Clear();
            Force = Math.Max(1, force);
            float most = 0f;
            for (int i = 0; i < count; i++)
            {
                most = Math.Max(most, perSpot[i]);
            }
            if (count <= 0 || most <= 0f)
            {
                return;
            }
            Array.Clear(_sums, 0, KindsMost);
            Array.Clear(Spots, 0, KindsMost);
            for (int i = 0; i < count; i++)
            {
                int k = 0;
                if (perSpot[i] > 0f)
                {
                    float top = most * Step;
                    for (k = 1; k < KindsMost - 1 && perSpot[i] < top; k++)
                    {
                        top *= Step;
                    }
                }
                Spots[k]++;
                _sums[k] += perSpot[i];
            }
            for (int k = 0; k < KindsMost; k++)
            {
                Rate[k] = Spots[k] > 0 ? (int)Math.Round(_sums[k] * 1000.0 / Spots[k]) : 0;
            }
            Kinds = KindsMost;
            _all = count;
            for (int k = 0; k < KindsMost; k++)
            {
                if (Spots[k] > 0 && Rate[k] > 0)
                {
                    _live[_lives++] = k;
                }
            }
        }

        /// <summary>What a customer adds to the mean dirt of the floor.</summary>
        public int Mean()
        {
            long sum = 0;
            for (int k = 0; k < Kinds; k++)
            {
                sum += (long)Spots[k] * Rate[k];
            }
            return _all > 0 ? (int)((sum + _all / 2) / _all) : 0;
        }

        /// <summary>What an hour of somebody takes off every spot: the cleaning skill by the satisfaction, both out of a hundred, over the cleaners needed.</summary>
        public int Power(int skill, int mood) => skill <= 0 || mood <= 0 ? 0 : skill * Math.Min(100, mood) * 10 / Force;

        public void Spotless() => Array.Clear(_level, 0, KindsMost);

        public void Serve(int customers)
        {
            for (int i = 0; i < _lives; i++)
            {
                int k = _live[i];
                _level[k] = (int)Math.Min(Full, _level[k] + (long)customers * Rate[k]);
            }
        }

        public void Clean(int power)
        {
            for (int i = 0; i < _lives; i++)
            {
                int k = _live[i];
                _level[k] = Math.Max(0, _level[k] - power);
            }
        }

        /// <summary>The cleanliness now, as the game works it out before it rounds down.</summary>
        public int Cleanliness()
        {
            long dirt = 0;
            for (int i = 0; i < _lives; i++)
            {
                int k = _live[i];
                dirt += (long)Spots[k] * _level[k] * (_level[k] >= Shows ? 2 : 1);
            }
            return _all > 0 ? (int)Math.Max(0L, Full - dirt / _all) : Full;
        }

        /// <summary>
        /// One week hour by hour from the floor as it is: an open hour's cleanliness is what its customers find, then they dirty
        /// it, then it is cleaned (the order of the game's hour). <paramref name="clean"/> may be null.
        /// </summary>
        public void Week(int[] served, int[] power, int[] clean)
        {
            for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
            {
                if (clean != null)
                {
                    clean[cell] = Cleanliness();
                }
                if (served[cell] > 0)
                {
                    Serve(served[cell]);
                }
                if (power[cell] > 0)
                {
                    Clean(power[cell]);
                }
            }
        }

        /// <summary>
        /// The same week, keeping the floor at the start of each hour in <paramref name="states"/> (Cells x <see cref="KindsMost"/>),
        /// so that a week changed from one hour on can be run from there (<see cref="WeekFrom"/>).
        /// </summary>
        public void Week(int[] served, int[] power, int[] clean, int[] states)
        {
            for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
            {
                Array.Copy(_level, 0, states, cell * KindsMost, KindsMost);
                Hour(cell, served, power, clean);
            }
        }

        /// <summary>
        /// The rest of a week from the floor kept at the start of hour <paramref name="from"/>, where nothing before it changed
        /// and nothing after hour <paramref name="last"/>: what Week gives. Once the floor is again as kept, the rest of the week
        /// is too, and the hour that happens at is returned (the week's length where it does not).
        /// </summary>
        public int WeekFrom(int from, int last, int[] served, int[] power, int[] clean, int[] states)
        {
            Array.Copy(states, from * KindsMost, _level, 0, KindsMost);
            for (int cell = from; cell < RotaCatalogue.Cells; cell++)
            {
                if (cell > last && AsKept(states, cell))
                {
                    return cell;
                }
                Hour(cell, served, power, clean);
            }
            return RotaCatalogue.Cells;
        }

        private bool AsKept(int[] states, int cell)
        {
            int at = cell * KindsMost;
            for (int i = 0; i < _lives; i++)
            {
                if (_level[_live[i]] != states[at + _live[i]])
                {
                    return false;
                }
            }
            return true;
        }

        private void Hour(int cell, int[] served, int[] power, int[] clean)
        {
            if (clean != null)
            {
                clean[cell] = Cleanliness();
            }
            if (served[cell] > 0)
            {
                Serve(served[cell]);
            }
            if (power[cell] > 0)
            {
                Clean(power[cell]);
            }
        }

        /// <summary>Runs the same week from a spotless floor until it ends as dirty as it began: the floor as that rota keeps it.</summary>
        public void Settle(int[] served, int[] power)
        {
            Spotless();
            for (int week = 0; week < Settling; week++)
            {
                Array.Copy(_level, _before, KindsMost);
                Week(served, power, null);
                bool same = true;
                for (int i = 0; i < _lives; i++)
                {
                    same &= _level[_live[i]] == _before[_live[i]];
                }
                if (same)
                {
                    return;
                }
            }
        }

        /// <summary>Keeps the floor as it is in <paramref name="into"/>, <see cref="KindsMost"/> long.</summary>
        public void Keep(int[] into) => Array.Copy(_level, into, KindsMost);

        public void PutBack(int[] from) => Array.Copy(from, _level, KindsMost);
    }
}
