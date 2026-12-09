namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The shape of the box's slider on the white card: a thin round track and fill and a round knob, the track's ends
    /// inset by the knob's half so that the knob at either end stays inside the card (its scroll view clips what leaves it).
    /// Game-free; checked offline (ContractCheck SliderShapeChecks).
    /// </summary>
    public static class SliderShape
    {
        public const float Height = 36f;   // the slider's row: room to grab it
        public const float Knob = 28f;     // the knob's diameter
        public const float Track = 10f;    // the track's and the fill's height

        /// <summary>How far the track, the fill's area and the knob's area stand in from each end.</summary>
        public const float Inset = Knob * 0.5f;

        /// <summary>The knob's left and right edges in a slider of this width at this share (0 to 1, anything else held to it).</summary>
        public static void KnobEdges(float width, float share, out float left, out float right)
        {
            float s = share > 1f ? 1f : share > 0f ? share : 0f;
            float room = width - 2f * Inset;
            if (!(room > 0f))
            {
                room = 0f;
            }
            float centre = Inset + room * s;
            left = centre - Knob * 0.5f;
            right = centre + Knob * 0.5f;
        }
    }
}
