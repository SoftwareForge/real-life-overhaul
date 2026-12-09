using System;
using System.Text.RegularExpressions;
using RealLifeOverhaul.GameUi;

// The box's slider on the white card (Core/GameUi/SliderShape, InfoBox.Slider): a thin round track and fill and a round
// knob that stays inside the card at both ends. The rule on every width and share, and the sources: the game's pictures
// cleared, the box's own track, the areas inset, the knob square and round. Each source rule is also run on a broken copy.
internal static partial class Program
{
    private static void SliderShapeChecks(string scripts)
    {
        Section("the box's slider: its shape (Core/GameUi/SliderShape)");
        SliderShapeRules();
        Section("the box's slider: its sources, in " + scripts);
        SliderShapeSources(scripts);
    }

    private static void SliderShapeRules()
    {
        Check(SliderShape.Knob <= SliderShape.Height && SliderShape.Track < SliderShape.Knob && SliderShape.Track > 0f,
            "the knob fits the slider's row and is taller than its track");
        Check(SliderShape.Inset == SliderShape.Knob / 2f, "the track and the knob's travel stand in by the knob's half");

        bool inside = true;
        for (float width = 200f; width <= 1000f; width += 37f)
        {
            for (int i = 0; i <= 20; i++)
            {
                SliderShape.KnobEdges(width, i / 20f, out float left, out float right);
                inside &= left >= 0f && right <= width && Math.Abs(right - left - SliderShape.Knob) < 0.001f;
            }
        }
        Check(inside, "for any slider from 200 to 1000 wide and any share, the whole knob stays inside it (the card clips what leaves)");

        SliderShape.KnobEdges(500f, 0f, out float l0, out _);
        SliderShape.KnobEdges(500f, 1f, out _, out float r1);
        Check(l0 == 0f && r1 == 500f, "at the ends the knob touches the slider's edges, so the whole width is used");
        SliderShape.KnobEdges(500f, -1f, out float lLow, out _);
        SliderShape.KnobEdges(500f, 2f, out _, out float rHigh);
        SliderShape.KnobEdges(500f, float.NaN, out float lNaN, out _);
        Check(lLow == 0f && rHigh == 500f && lNaN == 0f, "a share below 0, above 1 or not a number is held to the ends");
        SliderShape.KnobEdges(10f, 0.5f, out float lTiny, out float rTiny);
        Check(lTiny == 0f && rTiny == SliderShape.Knob, "a slider narrower than its knob keeps the knob at its start, whole");
    }

    private static void SliderShapeSources(string scripts)
    {
        string box = Read(scripts, "Core/GameUi/InfoBox.Slider.cs");
        if (box == null)
        {
            Check(false, "the box's slider's source is not where it was (Core/GameUi/InfoBox.Slider.cs)");
            return;
        }
        string shape = Body(box, "private bool ShapeSlider(Slider slider)");
        string made = Body(box, "private bool SliderMade()");
        string paint = Body(box, "private void PaintSlider(Slider slider)");

        Check(Reshaped(shape), "ShapeSlider clears the game's pictures, draws the box's track first and rounds the fill and the knob");
        Check(!Reshaped(shape?.Replace("picture.color = Color.clear;", "picture.color = picture.color;")), "the reshape rule rejects a slider whose game pictures stay painted");
        Check(!Reshaped(shape?.Replace("SetAsFirstSibling()", "SetAsLastSibling()")), "the reshape rule rejects a track drawn over the fill and the knob");
        Check(!Reshaped(shape?.Replace("knobImage.sprite = _round;", "")), "the reshape rule rejects a knob of the game's sprite");

        Check(Inset(shape), "the track, the fill's area and the knob's area stand in by the knob's half, the knob is square");
        Check(!Inset(shape?.Replace("knobArea.offsetMin = new Vector2(SliderShape.Inset, 0f);", "knobArea.offsetMin = Vector2.zero;")),
            "the inset rule rejects a knob that travels to the slider's edge (the card would clip its half)");
        Check(!Inset(shape?.Replace("knob.sizeDelta = new Vector2(SliderShape.Knob, SliderShape.Knob);", "knob.sizeDelta = new Vector2(SliderShape.Knob, 0f);")),
            "the inset rule rejects a knob stretched to the row's height (an oval)");

        Check(SizedAndShaped(made), "the copy is reshaped before it is kept, falls back to arrows if it cannot be, and asks for the shape's height");
        Check(!SizedAndShaped(made?.Replace("SliderShape.Height", "Mathf.Max(36f, rect.rect.height)")), "the size rule rejects a slider stretched to the game's height");
        Check(!SizedAndShaped(made?.Replace("UiClone.Fallback(\"the game's settings slider has no fill", "Nothing(\"")),
            "the size rule rejects a copy that cannot be reshaped without falling back to arrows");

        Check(paint != null && paint.Contains("Find(SliderTrackName)") && Regex.Matches(paint, @"Paint\(CellTone\.Plain\)").Count == 2,
            "each slider paints the box's track as a meter's and its fill and knob in the app's colour");
    }

    // Every game picture cleared, the box's track made and put under the rest, the fill and the knob on the round sprite.
    private static bool Reshaped(string shape)
    {
        if (shape == null)
        {
            return false;
        }
        int clear = shape.IndexOf("picture.color = Color.clear;", StringComparison.Ordinal);
        int track = shape.IndexOf("Picture(slider.transform, SliderTrackName, _round", StringComparison.Ordinal);
        return clear >= 0 && track > clear && shape.Contains("track.transform.SetAsFirstSibling()")
               && shape.Contains("fillImage.sprite = _round;") && shape.Contains("knobImage.sprite = _round;")
               && shape.Contains("Round(fillImage, SliderShape.Track)") && shape.Contains("Round(knobImage, SliderShape.Knob)");
    }

    // The bands inset by the knob's half (Band does it), the knob's area inset at both ends, the knob a square of its size.
    private static bool Inset(string shape)
    {
        return shape != null && Regex.Matches(shape, @"\bBand\(").Count == 2
               && shape.Contains("knobArea.offsetMin = new Vector2(SliderShape.Inset, 0f);")
               && shape.Contains("knobArea.offsetMax = new Vector2(-SliderShape.Inset, 0f);")
               && shape.Contains("knob.sizeDelta = new Vector2(SliderShape.Knob, SliderShape.Knob);");
    }

    private static bool SizedAndShaped(string made)
    {
        if (made == null)
        {
            return false;
        }
        int shaped = made.IndexOf("if (!ShapeSlider(", StringComparison.Ordinal);
        int kept = made.IndexOf("_sliderT = copy;", StringComparison.Ordinal);
        return shaped >= 0 && kept > shaped && made.Contains("UiClone.Fallback(\"the game's settings slider has no fill")
               && made.Contains("element.minHeight = element.preferredHeight = SliderShape.Height;");
    }
}
