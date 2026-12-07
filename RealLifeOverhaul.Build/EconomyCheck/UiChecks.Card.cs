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
        Check(tools.ToolY == tools.HeadY + (UiTokens.CardHead - UiTokens.ControlSmall) / 2f && tools.ToolY == 104f && tools.ToolY % UiTokens.Grid == 0f
              && tools.ToolY + UiTokens.ControlSmall == tools.HeadY + UiTokens.CardHead - 4f,
            "card: a head tool's top is the middle of the head for a ControlSmall, on the grid (" + tools.ToolY + ")");

        UiCardHeadToolChecks();
        UiCardDeadSpaceChecks();
        UiCardRuleChecks();
        UiCardWindowChecks();
    }

    // The targets that stand in a titled card's head and are too tall for it or too near its edges: a head tool is at most ControlSmall tall
    // and S1 inside the head's top and its foot. Targets in a scroll region or on a layer above are laid in other coordinates and left out.
    private static int HeadToolsOff(UiScene s, Action<string> say)
    {
        int off = 0;
        for (int i = 0; i < s.ItemCount; i++)
        {
            ref UiItem card = ref s.Items[i];
            if (card.Kind != UiKind.Box || card.Edge != UiRole.CardEdge)
            {
                continue;
            }
            bool titled = false;
            for (int k = i + 1; k < s.ItemCount && !titled; k++)
            {
                titled = s.Items[k].Parent == i && s.Items[k].Fill == UiRole.Rule && Math.Abs(s.Items[k].Y - (card.Y + UiTokens.CardHead - UiTokens.Hairline)) < 0.5f;
            }
            for (int n = 0; titled && n < s.NodeCount; n++)
            {
                ref UiNode node = ref s.Nodes[n];
                if (node.Clip >= 0 || node.Layer != 0 || node.X < card.X - 0.5f || node.X + node.W > card.X + card.W + 0.5f
                    || node.Y < card.Y - 0.5f || node.Y >= card.Y + UiTokens.CardHead - 0.5f)
                {
                    continue;
                }
                if (node.H > UiTokens.ControlSmall + 0.01f || node.Y < card.Y + UiTokens.S1 - 0.01f || node.Y + node.H > card.Y + UiTokens.CardHead - UiTokens.S1 + 0.01f)
                {
                    off++;
                    say?.Invoke("(" + node.X + ", " + node.Y + ", " + node.W + ", " + node.H + ") in the head at " + card.Y);
                }
            }
        }
        return off;
    }

    // A card's head tools are small and stand in the middle of the head, in every state of BizMan and its operations pages and in the kit's cards.
    private static void UiCardHeadToolChecks()
    {
        UiWords t = UiWords("en");
        UiFrame frame = UiFrame.FullMenu(16f / 9f, "BizMan");
        var said = new System.Collections.Generic.List<string>();
        int off = 0, states = 0;
        foreach (string state in UiSamples.BizOpsStates)
        {
            var s = new UiScene();
            BizManPages.Lay(s, UiSamples.BizOps(t, state), frame, true, UiDefaultKeys.Keyboard);
            off += HeadToolsOff(s, said.Add);
            states++;
        }
        foreach (string state in UiSamples.BizManStates)
        {
            var s = new UiScene();
            BizManPages.Lay(s, UiSamples.BizMan(t, state), frame, true, UiDefaultKeys.Keyboard);
            off += HeadToolsOff(s, said.Add);
            states++;
        }
        var gallery = new UiScene();
        UiPartsGallery.Lay(gallery, UiSamples.Parts(t, "cards"), frame, true, UiDefaultKeys.Keyboard);
        off += HeadToolsOff(gallery, said.Add);
        Check(off == 0, "card: head tools are at most " + UiTokens.ControlSmall + " px and " + UiTokens.S1 + " px inside the head in " + states + " BizMan states and the gallery's cards ("
              + off + " off" + (off > 0 ? ", first " + said[0] : "") + ")");

        // The rule sees a head tool as tall as the head, and passes one made for it.
        var c = new UiScene();
        c.Begin("card head", 1920f, 1080f, true);
        UiCardBox card = UiDraw.Card(c, UiAt.Screen, 100f, 100f, 400f, 200f, "Head", 120f);
        UiDraw.Button(c, UiAt.Screen.In(card.Item), card.HeadRight - 120f, card.HeadY, 120f, UiTokens.Control, UiButtonKind.Secondary, "Tall", UiIcon.None, UiAction.Count, UiDefaultKeys.Keyboard, 1, 0);
        int tall = HeadToolsOff(c, null);
        c.Begin("card head", 1920f, 1080f, true);
        card = UiDraw.Card(c, UiAt.Screen, 100f, 100f, 400f, 200f, "Head", 120f);
        UiDraw.Button(c, UiAt.Screen.In(card.Item), card.HeadRight - 120f, card.HeadY + 4f, 120f, UiTokens.ControlSmall, UiButtonKind.Secondary, "Small", UiIcon.None, UiAction.Count, UiDefaultKeys.Keyboard, 1, 0);
        Check(tall == 1 && HeadToolsOff(c, null) == 0, "card: a head tool as tall as the head is found, a small one in the middle of it passes");
    }

    // A window opts in to cards: the surface under them, and the page's room a card gap from each edge. Without, as before.
    private static void UiCardWindowChecks()
    {
        var frame = new UiFrame { Width = 1920f, Height = 1080f, Band = UiFrame.BandHeight };
        frame.Window(out float wx, out float wy, out float ww, out float wh);
        IUiKeys keys = UiDefaultKeys.Keyboard;
        var nav = new[] { new UiNavEntry { Icon = UiIcon.Grid, Label = "One" }, new UiNavEntry { Icon = UiIcon.Grid, Label = "Two" } };
        var s = new UiScene();

        s.Begin("window", 1920f, 1080f, true);
        int carded = UiDraw.Window(s, frame, "Title", keys, true);
        Check(s.Items[carded].Fill == UiRole.Surface && s.Items[carded].Kind == UiKind.Box && (s.Items[carded].Flags & UiFlags.Chrome) != 0,
            "window: carded fill is the surface, the window's body still chrome");
        s.Begin("window", 1920f, 1080f, true);
        int plain = UiDraw.Window(s, frame, "Title", keys);
        Check(s.Items[plain].Fill == UiRole.Panel, "window: plain fill is the panel");

        float gap = UiTokens.CardGap;
        float side = wx + UiAppWindow.Sidebar + gap;
        var rooms = new[]
        {
            new { Name = "sidebar", Nav = nav, Across = false, Left = side, Top = wy + UiFrame.Strip },
            new { Name = "no sections", Nav = new UiNavEntry[0], Across = false, Left = wx + gap, Top = wy + UiFrame.Strip },
        };
        foreach (var r in rooms)
        {
            s.Begin("shell", 1920f, 1080f, true);
            UiAppWindow.Shell(s, frame, "Title", UiIcon.Grid, r.Nav, 0, r.Across, keys, out float x, out float y, out float w, out float bottom, true);
            Check(x == r.Left && w == wx + ww - gap - r.Left && y == r.Top + gap && bottom == wy + wh - gap
                  && x % UiTokens.Grid == 0f && y % UiTokens.Grid == 0f && w % UiTokens.Grid == 0f && bottom % UiTokens.Grid == 0f,
                "window: carded room, " + r.Name + " (" + x + ", " + y + ", " + w + ", " + bottom + ")");

            s.Begin("shell", 1920f, 1080f, true);
            UiAppWindow.Shell(s, frame, "Title", UiIcon.Grid, r.Nav, 0, r.Across, keys, out x, out y, out w, out bottom);
            float left = r.Left - gap + UiTokens.S5;
            Check(x == left && w == wx + ww - UiTokens.S5 - left && y == r.Top + UiTokens.S4 && bottom == wy + wh - UiTokens.S4,
                "window: plain unchanged, " + r.Name + " (" + x + ", " + y + ", " + w + ", " + bottom + ")");
        }

        s.Begin("shell", 1920f, 1080f, true);
        UiAppWindow.Shell(s, frame, "Title", UiIcon.Grid, nav, 0, true, keys, out float tx, out float ty, out float tw, out float tb, true);
        Check(tx == wx + gap && tw == ww - 2f * gap && ty > wy + UiFrame.Strip + gap && tb == wy + wh - gap,
            "window: carded room, tabs across take the full width and a gap under the tabs (" + tx + ", " + ty + ", " + tw + ", " + tb + ")");

        float offset = 0f;
        s.Begin("footed", 1920f, 1080f, true);
        UiAt cardedAt = UiAppWindow.ShellFooted(s, frame, "Title", UiIcon.Grid, nav, 0, ref offset, null, 0, keys, out float fx, out float fy, out float fw, out float fb, true);
        Check(fx == wx + UiAppWindow.FootedSidebar + gap && fw == wx + ww - gap - fx && fy == wy + UiFrame.Strip + gap && fb == wy + wh - gap
              && s.Items[cardedAt.Parent].Fill == UiRole.Surface,
            "window: carded room and surface, footed sidebar (" + fx + ", " + fy + ", " + fw + ", " + fb + ")");
        s.Begin("footed", 1920f, 1080f, true);
        UiAt plainAt = UiAppWindow.ShellFooted(s, frame, "Title", UiIcon.Grid, nav, 0, ref offset, null, 0, keys, out fx, out fy, out fw, out fb);
        Check(fx == wx + UiAppWindow.FootedSidebar + UiTokens.S5 && fw == wx + ww - UiTokens.S5 - fx && fy == wy + UiFrame.Strip + UiTokens.S4
              && fb == wy + wh - UiTokens.S4 && s.Items[plainAt.Parent].Fill == UiRole.Panel,
            "window: plain unchanged, footed sidebar (" + fx + ", " + fy + ", " + fw + ", " + fb + ")");
    }

    // RLO-UI-010: a card that does not stretch is a frame and may not hold a hole over 48 px; one stretched to its room is chrome.
    private static void UiCardDeadSpaceChecks()
    {
        var s = new UiScene();
        var said = new System.Collections.Generic.List<string>();
        int[] found = new int[3];
        for (int variant = 0; variant < 3; variant++)
        {
            s.Begin("card dead", 1920f, 1080f, true);
            bool stretched = variant == 1;
            float h = variant == 2 ? UiDraw.CardChrome(false) + 24f : 300f;   // variant 2 is fitted to its one line
            UiCardBox c = UiDraw.Card(s, UiAt.Screen, 100f, 100f, 400f, h, null, 0f, stretched);
            UiDraw.Text(s, UiAt.Screen.In(c.Item), c.X, c.Y, c.W, UiStyle.Body, UiRole.Text, "One line");
            found[variant] = UiCheckRules.DeadSpace(s, variant == 0 ? said.Add : (Action<string>)null);
        }
        Check(found[0] > 0 && said.Count == 1, "card dead space: an unstretched card with a hole over 48 px is found as a frame");
        Check(found[1] == 0, "card dead space: a card stretched to its room is chrome and is not a frame");
        Check(found[2] == 0, "card dead space: an unstretched card fitted to its words passes");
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

        // A stretched card is as tall as its room for a reason: a list that scrolls in it or an empty state; any other is found.
        var stretch = new System.Collections.Generic.List<string>();
        s.Begin("stretched", 1920f, 1080f, true);
        UiCardBox plain = UiDraw.Card(s, UiAt.Screen, 8f, 8f, 400f, 400f, "Plain");
        UiDraw.Text(s, UiAt.Screen.In(plain.Item), plain.X, plain.Y, plain.W, UiStyle.Body, UiRole.Text, "One line");
        Check(UiCardRules.StretchedWithoutReason(s, stretch.Add) == 1 && stretch.Count == 1, "card rules: a stretched card with a line in it and nothing that scrolls is found");
        s.Begin("stretched", 1920f, 1080f, true);
        UiCardBox listed = UiDraw.Card(s, UiAt.Screen, 8f, 8f, 400f, 400f, "Listed");
        short clip = s.AddClip(listed.X, listed.Y, listed.W, 200f, 0f);
        s.Clips[clip].ContentHeight = 600f;
        Check(UiCardRules.StretchedWithoutReason(s, null) == 0, "card rules: a stretched card whose list runs past it and scrolls is not found");
        s.Clips[clip].ContentHeight = 100f;
        Check(UiCardRules.StretchedWithoutReason(s, null) == 1, "card rules: a stretched card whose list fits its viewport is found");
        // A scrolling list in the card beside it excuses nothing: the clip must lie inside the card on both sides.
        s.Begin("stretched", 1920f, 1080f, true);
        UiDraw.Card(s, UiAt.Screen, 8f, 8f, 400f, 400f, "Left");
        UiCardBox right = UiDraw.Card(s, UiAt.Screen, 416f, 8f, 400f, 400f, "Right");
        short beside = s.AddClip(right.X, right.Y, right.W, 200f, 0f);
        s.Clips[beside].ContentHeight = 600f;
        Check(UiCardRules.StretchedWithoutReason(s, null) == 1, "card rules: a scrolling list in the card at the right does not excuse the stretched card at the left");
        s.Begin("stretched", 1920f, 1080f, true);
        UiCardBox none = UiDraw.Card(s, UiAt.Screen, 8f, 8f, 400f, 400f, null);
        UiDraw.EmptyState(s, UiAt.Screen.In(none.Item), none.X, none.Y, none.W, none.Bottom - none.Y, UiIcon.Receipt, "Nothing yet", "Add one.", null, -1, UiDefaultKeys.Keyboard);
        Check(UiCardRules.StretchedWithoutReason(s, null) == 0, "card rules: a stretched card that holds an empty state is not found");
        s.Begin("stretched", 1920f, 1080f, true);
        UiCardBox short1 = UiDraw.Card(s, UiAt.Screen, 8f, 8f, 400f, 60f, null, 0f, false);
        UiDraw.Text(s, UiAt.Screen.In(short1.Item), short1.X, short1.Y, short1.W, UiStyle.Body, UiRole.Text, "One line");
        Check(UiCardRules.StretchedWithoutReason(s, null) == 0, "card rules: a card as tall as what it holds is not found");

        // A scene with no surface (a window that has not opted in) has nothing bare.
        s.Begin("plain", 1920f, 1080f, true);
        int panel = UiDraw.Box(s, UiAt.Screen, 0f, 0f, 800f, 600f, UiRole.Panel, UiRole.None, 0f);
        UiDraw.Text(s, UiAt.Screen.In(panel), 16f, 16f, 200f, UiStyle.Body, UiRole.Text, "On the panel");
        Check(UiCardRules.BareOnSurface(s, say) == 0, "card rules: words on a plain panel are not bare");
    }
}
