namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// A cleaning move judged from the hour it begins: the floor of the week before it is kept hour by hour, so only the hours
    /// from the move on are run again. Gives what running the whole week gives.
    /// </summary>
    public sealed partial class RotaLadder
    {
        private readonly int[] _cleanStates = new int[Cells * RotaDirt.KindsMost];
        private readonly long[] _missBefore = new long[Cells + 1];   // what the open hours before each lack of the aim, in the week kept

        // What the week kept lacks, with the sums before each hour kept beside it.
        private long MissingKept()
        {
            long missing = 0;
            for (int cell = 0; cell < Cells; cell++)
            {
                _missBefore[cell] = missing;
                missing += _open[cell] ? System.Math.Max(0, RotaDirt.Aim * 1000 - _cleanAt[cell]) : 0;
            }
            _missBefore[Cells] = missing;
            return missing;
        }

        // What the week lacks with the cleaning now laid, which differs from the week kept in hours first to last.
        private long MissingFrom(int first, int last)
        {
            int same = _shop.Dirt.WeekFrom(first, last, _servedEst, _powerAt, _judged, _cleanStates);
            long missing = _missBefore[first] + _missBefore[Cells] - _missBefore[same];
            for (int cell = first; cell < same; cell++)
            {
                missing += _open[cell] ? System.Math.Max(0, RotaDirt.Aim * 1000 - _judged[cell]) : 0;
            }
            return missing;
        }
    }
}
