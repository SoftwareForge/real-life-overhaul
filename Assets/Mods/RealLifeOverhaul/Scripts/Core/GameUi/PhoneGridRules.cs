namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The HUD phone's grid of three columns by five rows (the owner, 20 Dec 2026: five rows of three, smaller icons are
    /// fine): the game's cells of 250 by 225 kept inside, the whole grid scaled so the columns and rows fit the box the game
    /// built. Game-free; checked offline (ContractCheck PhoneGridChecks).
    /// </summary>
    public static class PhoneGridRules
    {
        public const int Columns = 3, Rows = 5;
        public const float GrowthLeast = 100f;   // canvas pixels: under half a row (225) is no growth (Hotelier and Restaurateur adds 2 at four rows)

        /// <summary>True if a part of the phone stands taller than the game built it by <see cref="GrowthLeast"/> or more: another mod sizes the phone by its buttons.</summary>
        public static bool OtherGrew(float built, float now) => now - built >= GrowthLeast;

        /// <summary>
        /// The scale that fits <see cref="Columns"/> by <see cref="Rows"/> cells, with their spacing and the grid's padding
        /// (both sides added), into the box; at most 1, and 1 for a box or cell of no size.
        /// </summary>
        public static float Scale(float boxWidth, float boxHeight, float cellWidth, float cellHeight, float spacingX, float spacingY, float padX, float padY)
        {
            if (!(boxWidth > 0f) || !(boxHeight > 0f) || !(cellWidth > 0f) || !(cellHeight > 0f))
            {
                return 1f;
            }
            float width = boxWidth / (Columns * cellWidth + (Columns - 1) * spacingX + padX);
            float height = boxHeight / (Rows * cellHeight + (Rows - 1) * spacingY + padY);
            float scale = width < height ? width : height;
            return scale > 0f && scale < 1f ? scale : 1f;
        }
    }
}
