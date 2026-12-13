using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The workstation the owner keeps for themselves, by the name they give it on the Schedule page (the game's own "rename workstation"): the planner
    /// puts nobody there and a fill takes out whoever is (RotaGame.Read), and the desk sessions take it as the owner's desk first (SessionGame.OwnDesk).
    /// Game-free (EconomyCheck, RotaSeatChecks.cs). COST: a look at a station's name.
    /// </summary>
    public static class RotaSeatRules
    {
        private const string Seat = "seat", Kept = "reserv";   // "Reserved", "Reserviert", "Reservado"

        /// <summary>
        /// True for a name that keeps the station free: one whose last word is Seat ("Michls Seat"), or with a word that begins with "reserv"; any case.
        /// "Seat 2" is a numbered station like any other, and a station never renamed has no name of its own (null).
        /// </summary>
        public static bool Mine(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }
            string last = null;
            for (int i = 0; i < name.Length;)
            {
                if (!char.IsLetterOrDigit(name[i]))
                {
                    i++;
                    continue;
                }
                int from = i;
                while (i < name.Length && char.IsLetterOrDigit(name[i]))
                {
                    i++;
                }
                last = name.Substring(from, i - from);
                if (last.StartsWith(Kept, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return string.Equals(last, Seat, StringComparison.OrdinalIgnoreCase);
        }
    }
}
