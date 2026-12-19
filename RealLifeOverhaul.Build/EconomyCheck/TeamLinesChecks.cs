using System;
using RealLifeOverhaul.Tech;
using RealLifeOverhaul.Ui;

// The owner: a Tech firm's team read as a wall of text. Each role's line now carries its explanations indented under it: the white
// card writes them as one text (ContractCheck TeamLinesChecks), the kit's firm page as indented, smaller sentences. Run game-free.
internal static partial class Program
{
    private static void TeamLines()
    {
        var fmt = new SectorWords();
        SectorFile f = SectorFresh(3);
        var ff = new FirmsFile { Seed = 3 };
        bool marked = true, heads = true;
        int teams = 0, kinds = 0;
        for (int kind = 0; kind < (int)FirmKind.Count; kind++)
        {
            if (kind == (int)FirmKind.Games)
            {
                continue;
            }
            kinds++;
            var s = new SectorPlace { Place = "p", Name = "Firm", Kind = kind, Crew = Team(32), Customers = 5000, SupportNeeded = 4 };
            s.Team = new SectorTeam { People = 8, Builders = 4, Testers = 1, Designers = 1, Support = 1, Sellers = 1, Reliability = 1 };
            StudioScreen v = SectorViews.Firm(f, ff, s, 10, fmt);
            foreach (ViewSection sec in v.Sections)
            {
                if (sec.TitleKey != "reallife_tech_mkt_sec_team")
                {
                    continue;
                }
                teams++;
                for (int i = 0; i < sec.Lines.Count; i++)
                {
                    marked &= sec.Lines[i].Under == sec.Lines[i].Key.StartsWith("reallife_tech_mkt_need_", StringComparison.Ordinal);
                }
                for (int i = 0; i < sec.Lines.Count; i++)
                {
                    heads &= !sec.Lines[i].Under;
                    i += sec.UnderAfter(i);
                }
            }
        }
        Check(teams == kinds && marked, "team lines: on every firm's page each need line is an explanation under its role, each role's line is not (" + teams + " teams)");
        Check(heads, "team lines: the team starts with a role and every role's explanations follow it, so none is left without its role");

        var made = new ViewSection();
        bool[] under = { false, true, true, false, true, false };
        foreach (bool u in under)
        {
            made.Lines.Add(new ViewLine { Key = "k", Under = u });
        }
        Check(made.UnderAfter(0) == 2 && made.UnderAfter(3) == 1 && made.UnderAfter(5) == 0 && made.UnderAfter(1) == 1 && made.UnderAfter(-1) == 0 && made.UnderAfter(6) == 0,
            "team lines: a line's explanations are the explanations right after it, none past the section's end");

        UiFactLine note = UiFactLine.Note("<b>One</b> more.");
        Check(note.Kind == UiFactKind.Sentence && note.Under && note.Value == "One more." && !UiFactLine.Say("x").Under,
            "team lines: the kit's explanation is a sentence marked to stand under the one before, without the old apps' marks");
        UiFactCardModel card = new TechCard(null).Say("Role: 1.", UiRole.Text).Note("Why.").Build();
        Check(card.Lines.Length == 2 && !card.Lines[0].Under && card.Lines[0].Ink == UiRole.Text && card.Lines[1].Under, "team lines: a Tech card adds a role's line in the main text and an explanation under it");

        string kit = ModSource(@"Ui\UiFactCard.cs"), page = ModSource(@"Ui\Tech\TechLive.FirmPage.cs");
        Check(KitIndents(kit), "team lines: the kit draws an explanation indented, in its smaller lettering, and measures it so");
        Check(!KitIndents(kit.Replace("l.Under ? UiStyle.Small", "UiStyle.Body")), "team lines: an explanation drawn as a plain sentence is found");
        Check(PageGroups(page), "team lines: the kit's firm page writes a role in the main text and its explanations under it, each once");
        Check(!PageGroups(page.Replace("card.Note(", "card.Say(")), "team lines: explanations written as plain sentences on the kit's page are found");
        Check(!PageGroups(page.Replace("i += under;", "")), "team lines: explanations written twice on the kit's page are found");
    }

    private static bool KitIndents(string kit)
    {
        string height = MemberText(kit, "private static float LineHeight("), draw = MemberText(kit, "private static void Draw(UiScene s, UiAt at, UiFactLine l,");
        return height.Contains("l.Under ? UiStyle.Small") && height.Contains("l.Under ? UnderIndent") && draw.Contains("l.Under ? UiStyle.Small") && draw.Contains("l.Under ? UnderIndent");
    }

    private static bool PageGroups(string page)
    {
        string card = MemberText(page, "private UiFactCardModel SectionCard(");   // a member of a nested class: up to its next member
        int end = card.IndexOf("\n            private ", 1, StringComparison.Ordinal);
        card = end > 0 ? card.Substring(0, end) : card;
        return card.Contains("section.UnderAfter(i)") && card.Contains("card.Note(") && card.Contains("UiRole.Text") && card.Contains("i += under;");
    }
}
