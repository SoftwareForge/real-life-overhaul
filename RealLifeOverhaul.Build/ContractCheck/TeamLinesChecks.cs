using System;
using RealLifeOverhaul.GameUi;

// A line with its explanations indented under it in the apps' white card (Core/GameUi/LineGroupRules, InfoBox.Group), used by the
// Tech firm page's team. The rules on made-up words, then the sources; each source rule is also run on a broken copy, which it must reject.
internal static partial class Program
{
    private static void TeamLinesChecks(string scripts)
    {
        Section("a line with its explanations under it: the rules (Core/GameUi/LineGroupRules)");
        Check(LineGroupRules.Lead("Designers: 0. They lift") == "<b>Designers:</b> 0. They lift", "lines: the words before the colon are bold");
        Check(LineGroupRules.Lead("设计师：0。") == "<b>设计师：</b>0。", "lines: a Chinese label's full-width colon too");
        Check(LineGroupRules.Lead("No colon here.") == "No colon here." && LineGroupRules.Lead(null) == string.Empty && LineGroupRules.Lead(":x") == ":x",
            "lines: nothing bold without a label before a colon");
        Check(LineGroupRules.Lead("<color=#f00>A</color>: b") == "<color=#f00>A</color>: b", "lines: a line with its own marks before the colon is left alone");
        string far = new string('a', LineGroupRules.LongestLabel + 1) + ": b";
        Check(LineGroupRules.Lead(far) == far, "lines: a colon far into a sentence is no label");
        string under = LineGroupRules.Under("One.", "8A94A6");
        Check(under == "<indent=" + LineGroupRules.Indent + "><size=" + LineGroupRules.Size + "><color=#8A94A6>One.</color></size></indent>",
            "lines: an explanation is indented, smaller and muted, and every mark it opens is closed");
        string two = LineGroupRules.Compose("Testers: 1.", new[] { "One.", "Two.", "unused" }, new[] { "8A94A6", "E8A33D", "fff" }, 2);
        Check(two == "<b>Testers:</b> 1.\n" + under + "\n" + LineGroupRules.Under("Two.", "E8A33D"),
            "lines: the line, then its explanations each on a line of its own in its own colour (a warning stays orange), only as many as given");
        string[] white = { "fff", "fff", "fff" };
        Check(LineGroupRules.Compose("A: b", null, white, 2) == "<b>A:</b> b" && LineGroupRules.Compose("A: b", new[] { "x" }, white, 0) == "<b>A:</b> b"
              && LineGroupRules.Compose("A: b", new[] { null, "", "x" }, white, 3) == "<b>A:</b> b\n" + LineGroupRules.Under("x", "fff")
              && LineGroupRules.Compose("A: b", new[] { "x" }, null, 1) == "<b>A:</b> b\n" + LineGroupRules.Under("x", "808080"),
            "lines: no explanations, or empty ones, add nothing; one without a colour is grey");

        Section("a line with its explanations under it: the sources, in " + scripts);
        string group = Read(scripts, "Core/GameUi/InfoBox.Group.cs");
        string sector = Read(scripts, "Tech/Sector/TechApp.Sector.cs");
        if (group == null || sector == null)
        {
            Check(false, "the grouped lines' sources are not where they were (Core/GameUi/InfoBox.Group.cs, Tech/Sector/TechApp.Sector.cs)");
            return;
        }
        Check(BoxGroups(group), "the white card writes a line and its explanations as one text in the body's lettering, muted in the note's colour, in the line's tone");
        Check(!BoxGroups(group.Replace("LineGroupRules.Compose(", "string.Concat(")), "the card rule rejects explanations written as plain lines");
        Check(!BoxGroups(group.Replace("ColorUtility.ToHtmlStringRGB(", "Plain(")), "the card rule rejects explanations not in the note's colour");
        Check(!BoxGroups(group.Replace("Ink(tones[i])", "Ink(tone)")), "the card rule rejects a warning under a line that loses its own colour");
        Check(SectorGroups(sector), "the Tech firm page draws a line with the explanations under it together and each explanation once");
        Check(!SectorGroups(sector.Replace("i += under;", "")), "the firm page rule rejects explanations drawn twice");
        Check(!SectorGroups(sector.Replace("box.LineWith(", "box.Line(")), "the firm page rule rejects a team still written line by line");
        Check(!SectorGroups(sector.Replace("if (under == 0 && !grouped)", "if (under == 0)")), "the firm page rule rejects a role without explanations drawn without its bold label");
    }

    private static bool BoxGroups(string group)
    {
        string with = Body(group, "public TMP_Text LineWith(string head, CellTone tone, string[] under, CellTone[] tones, int count)");
        return with != null && with.Contains("LineGroupRules.Compose(") && with.Contains("Text(_bodyT,") && with.Contains("ColorUtility.ToHtmlStringRGB(")
               && with.Contains("_noteT") && with.Contains("text.color = Ink(tone);") && with.Contains("Ink(tones[i])");
    }

    private static bool SectorGroups(string sector)
    {
        string draw = Body(sector, "private void DrawSection(InfoBox box, ViewSection section)");
        return draw != null && draw.Contains("section.UnderAfter(i)") && draw.Contains("box.LineWith(") && draw.Contains("i += under;") && draw.Contains("if (under == 0 && !grouped)");
    }
}
