using System;
using RealLifeOverhaul.Ui;

// The card (UiDraw.Card) and the rule that finds words left bare on a window's surface (UiCardRules).
internal static partial class Program
{
    private static void UiCardChecks()
    {
        Check(UiTokens.CardHead % UiTokens.Grid == 0f && UiTokens.CardPad % UiTokens.Grid == 0f && UiTokens.CardGap % UiTokens.Grid == 0f,
            "card: its head, padding and gap lie on the grid");
        Check(UiDraw.CardChrome(true) == UiTokens.CardHead + 2f * UiTokens.CardPad && UiDraw.CardChrome(false) == 2f * UiTokens.CardPad,
            "card: the height it adds round a body is its head (when titled) and its padding twice");

        var s = new UiScene();
        s.Begin("card", 1920f, 1080f, true);
        UiCardBox c = UiDraw.Card(s, UiAt.Screen, 100f, 100f, 400f, 300f, "Opening hours");
        Check(c.Y == 100f + UiTokens.CardHead + UiTokens.CardPad && c.X == 100f + UiTokens.CardPad && c.W == 400f - 2f * UiTokens.CardPad && c.Bottom == 400f - UiTokens.CardPad
              && c.X == 112f && c.W == 376f && c.Bottom == 388f && c.Y == 152f && c.HeadRight == 488f,
            "card: body inset (" + c.X + ", " + c.Y + ", " + c.W + ", " + c.Bottom + ")");
        ref UiItem box = ref s.Items[c.Item];
        Check(box.Kind == UiKind.Box && box.Fill == UiRole.Panel && box.Edge == UiRole.CardEdge && box.Radius == UiTokens.RadiusPanel,
            "card: fill and edge roles are the panel's and the card edge's, its corners the panel's");
        Check((box.Flags & UiFlags.Chrome) != 0, "card: stretched, it is chrome like the window's body");
        int rules = 0, titles = 0;
        bool grid = true;
        for (int i = 0; i < s.ItemCount; i++)
        {
            ref UiItem it = ref s.Items[i];
            rules += it.Kind == UiKind.Box && it.Fill == UiRole.Rule ? 1 : 0;
            titles += it.Kind == UiKind.Text && it.Style == UiStyle.SectionHeader && it.Ink == UiRole.Text && it.Text == "Opening hours" ? 1 : 0;
            if (it.Kind == UiKind.Box && (it.Flags & UiFlags.Decor) == 0)
            {
                grid &= it.X % UiTokens.Grid == 0f && it.Y % UiTokens.Grid == 0f && it.W % UiTokens.Grid == 0f && it.H % UiTokens.Grid == 0f;
            }
        }
        Check(rules == 1 && titles == 1, "card: a title gives one head: its words in capitals and one hairline under them");
        Check(grid, "card: on the grid, every box edge of a card at grid inputs is a multiple of the grid");

        s.Begin("card", 1920f, 1080f, true);
        UiCardBox bare = UiDraw.Card(s, UiAt.Screen, 100f, 100f, 400f, 300f, null, 0f, false);
        int hairlines = 0;
        for (int i = 0; i < s.ItemCount; i++)
        {
            hairlines += s.Items[i].Kind == UiKind.Box && s.Items[i].Fill == UiRole.Rule ? 1 : 0;
        }
        Check(bare.Y == 112f && hairlines == 0 && s.ItemCount == 1 && (s.Items[bare.Item].Flags & UiFlags.Chrome) == 0,
            "card: no title, no head: the body starts at the padding, no rule, and an unstretched card is a plain frame");

        // A tool in the head takes its width from the title, which ends before it; the controls may reach the head's right edge.
        s.Begin("card", 1920f, 1080f, true);
        UiCardBox tools = UiDraw.Card(s, UiAt.Screen, 100f, 100f, 400f, 300f, "Opening hours", 120f);
        int title = -1;
        for (int i = 0; i < s.ItemCount; i++)
        {
            title = s.Items[i].Kind == UiKind.Text ? i : title;
        }
        Check(title >= 0 && s.Items[title].X + s.Items[title].W <= tools.HeadRight - 120f && tools.HeadRight == 488f,
            "card: the head's tools keep their room: the title ends before them");

        UiCardRuleChecks();
    }

    private static void UiCardRuleChecks()
    {
        var s = new UiScene();
        var said = new System.Collections.Generic.List<string>();
        Action<string> say = said.Add;

        // Words straight on the surface are found.
        s.Begin("bare", 1920f, 1080f, true);
        int surface = UiDraw.Box(s, UiAt.Screen, 0f, 0f, 800f, 600f, UiRole.Surface, UiRole.None, 0f);
        UiDraw.Text(s, UiAt.Screen.In(surface), 16f, 16f, 200f, UiStyle.Body, UiRole.Text, "Bare words");
        Check(UiCardRules.BareOnSurface(s, say) == 1 && said.Count == 1, "card rules: bare text on the surface is found");

        // Words inside a card on the surface are not; neither is an icon in a card.
        s.Begin("carded", 1920f, 1080f, true);
        surface = UiDraw.Box(s, UiAt.Screen, 0f, 0f, 800f, 600f, UiRole.Surface, UiRole.None, 0f);
        UiCardBox card = UiDraw.Card(s, UiAt.Screen.In(surface), 8f, 8f, 400f, 200f, "Head");
        UiDraw.Text(s, UiAt.Screen.In(card.Item), card.X, card.Y, card.W, UiStyle.Body, UiRole.Text, "In the card");
        UiDraw.Icon(s, UiAt.Screen.In(card.Item), card.X, card.Y + 24f, 16f, UiIcon.Gear, UiRole.None);
        said.Clear();
        Check(UiCardRules.BareOnSurface(s, say) == 0 && said.Count == 0, "card rules: text and icons in a card on the surface are not bare");

        // A box without a fill between the text and the card does not hide it: the nearest filled box counts.
        s.Begin("nested", 1920f, 1080f, true);
        surface = UiDraw.Box(s, UiAt.Screen, 0f, 0f, 800f, 600f, UiRole.Surface, UiRole.None, 0f);
        int frame = UiDraw.Box(s, UiAt.Screen.In(surface), 8f, 8f, 400f, 40f, UiRole.None, UiRole.None, 0f);
        UiDraw.Text(s, UiAt.Screen.In(frame), 16f, 16f, 200f, UiStyle.Body, UiRole.Text, "Bare in a frame");
        Check(UiCardRules.BareOnSurface(s, say) == 1, "card rules: a frame with no fill does not shelter words from the surface");

        // The window's title strip is chrome: not the page's words.
        s.Begin("strip", 1920f, 1080f, true);
        surface = UiDraw.Box(s, UiAt.Screen, 0f, 0f, 800f, 600f, UiRole.Surface, UiRole.None, 0f);
        UiDraw.Text(s, UiAt.Screen.In(surface), 16f, 8f, 200f, UiStyle.AppTitle, UiRole.AccentText, "Title", UiFlags.Chrome);
        UiDraw.Icon(s, UiAt.Screen.In(surface), 400f, 8f, 16f, UiIcon.Gear, UiRole.None, UiFlags.Chrome);
        Check(UiCardRules.BareOnSurface(s, say) == 0, "card rules: the title strip (chrome) is not counted");

        // A scene with no surface (a window that has not opted in) has nothing bare.
        s.Begin("plain", 1920f, 1080f, true);
        int panel = UiDraw.Box(s, UiAt.Screen, 0f, 0f, 800f, 600f, UiRole.Panel, UiRole.None, 0f);
        UiDraw.Text(s, UiAt.Screen.In(panel), 16f, 16f, 200f, UiStyle.Body, UiRole.Text, "On the panel");
        Check(UiCardRules.BareOnSurface(s, say) == 0, "card rules: words on a plain panel are not bare");
    }
}
