namespace RealLifeOverhaul.Economy
{
    /// <summary>One worthwhile swap of a survey: whom to replace, what the stand-in's role is and what it adds a week.</summary>
    public struct SurveySwap
    {
        public string Name;     // the person, as the sheet names them
        public string Id;       // the person's id, empty when not known
        public string Role;     // the role of the stand-in's group
        public long Gain;       // hundredths a week
        public int StandInHours;    // what the stand-in works; 0: the person's hours are not needed at all
        public int BaseHours;       // what the person works in the baseline week
    }

    public sealed partial class StaffSurvey
    {
        private static readonly SurveySwap[] NoSwaps = new SurveySwap[0];

        public SurveySwap[] Swaps = NoSwaps;    // the ladder's swaps, the best gain first

        /// <summary>Sort key of the replace column: the best swap's gain in hundredths; 0 for a dash.</summary>
        public long ReplaceSort => Swaps.Length > 0 ? System.Math.Max(0, Swaps[0].Gain) : 0;

        // The ladder's swaps, copied (the ladder reuses its arrays) with names, ids and the role of each stand-in's group.
        private static SurveySwap[] SwapsOf(RotaLadderResult ladder, string[] groupNames, string[] workers, string[] ids)
        {
            int count = ladder != null ? System.Math.Min(ladder.SwapCount, ladder.Swaps.Length) : 0;
            if (count <= 0)
            {
                return NoSwaps;
            }
            var into = new SurveySwap[count];
            for (int i = 0; i < count; i++)
            {
                RotaSwap w = ladder.Swaps[i];
                bool known = workers != null && w.Worker >= 0 && w.Worker < workers.Length;
                into[i] = new SurveySwap
                {
                    Name = known ? workers[w.Worker] ?? "?" : "?",
                    Id = ids != null && w.Worker >= 0 && w.Worker < ids.Length ? ids[w.Worker] ?? string.Empty : string.Empty,
                    Role = Role(groupNames, w.Group),
                    Gain = w.Gain,
                    StandInHours = w.StandInHours,
                    BaseHours = w.BaseHours,
                };
            }
            return into;
        }
    }
}
