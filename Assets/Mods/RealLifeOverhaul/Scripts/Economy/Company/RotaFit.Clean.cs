using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>A cleaner brought up to their least: where the hours a colleague spares in the busy hours leave them short, beyond the opening hours first.</summary>
    public sealed partial class RotaFit
    {
        private short[] _reachFrom = new short[0], _reachFirst = new short[0];

        /// <summary>Brings one person up to the least hours they ask for, as far as the rules allow.</summary>
        public void Reach(int w)
        {
            int size = Cells * _s, frag = _frag[w];
            bool again = !CleanInHours && _hours[w] < _least[w] && Cleans(w);
            if (again)
            {
                if (_reachFrom.Length < size)
                {
                    _reachFrom = new short[size];
                    _reachFirst = new short[size];
                }
                Array.Copy(_at, _reachFrom, size);
            }
            ReachOnce(w, false);
            if (!again || _hours[w] >= _least[w])
            {
                return;
            }
            // Short: once more from the rota before, a cleaning hour beyond the opening hours before a colleague's; kept if it reaches further.
            int had = _hours[w], fragFirst = _frag[w];
            Array.Copy(_at, _reachFirst, size);
            Array.Copy(_reachFrom, _at, size);
            Count();
            _frag[w] = frag;
            ReachOnce(w, true);
            if (_hours[w] <= had)
            {
                Array.Copy(_reachFirst, _at, size);
                Count();
                _frag[w] = fragFirst;
            }
        }

        private bool Cleans(int w)
        {
            for (int s = 0; s < _s; s++)
            {
                if (_p.Main(w, s) && _shop.GroupKind[_shop.Group[s]] == RotaGroupKind.Cleaning)   // by their main skill, as May places them
                {
                    return true;
                }
            }
            return false;
        }
    }
}
