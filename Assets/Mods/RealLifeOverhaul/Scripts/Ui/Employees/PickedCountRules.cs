namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The count of people picked in the game's My Employees, put before the words of its mass actions' drop-down
    /// ("17 picked · Mass actions"; PickedCount): what the label is to read, and what the game's own words are after it
    /// may have written them again. Game-free; checked offline (ContractCheck PickedCountChecks).
    /// </summary>
    public static class PickedCountRules
    {
        public const string Between = " · ";

        /// <summary>The game's own words: what the label shows if the game wrote it since we did, else the words kept.</summary>
        public static string Basis(string shown, string written, string basis)
        {
            return shown == written ? basis : shown;
        }

        /// <summary>The label with the count first (it stays when the end is cut), or the game's words alone with none picked.</summary>
        public static string Wanted(string basis, int count, string words)
        {
            if (count <= 0 || string.IsNullOrEmpty(words))
            {
                return basis;
            }
            return string.IsNullOrEmpty(basis) ? words : words + Between + basis;
        }
    }
}
