using System;
using System.Globalization;
using RealLifeOverhaul.Ui;

// The owner plays on the game's own interface, where EconoView's Investments page showed no fund's return; the kit showed it. Now FundReturnPage
// puts the kit's return (FundReturn, moved out of EconoViews) beside the shown fund's current value and on each fund's button. The maths runs
// game-free; the page is the game's own, so the checks read the sources, each with a variant that must fail.
internal static partial class Program
{
    private static void FundReturnChecks()
    {
        FundReturnMaths();
        FundReturnKitSame();
        FundReturnFit();
        FundReturnSources();
    }

    private static void FundReturnMaths()
    {
        Check(FundReturn.Words(10000f, 420f) == "+4.2%" && FundReturn.Words(1000f, -25f) == "-2.5%" && FundReturn.Words(0f, 50f) == "0.0%"
              && FundReturn.Words(1000f, 0.4f) == "0.0%" && FundReturn.Words(1000f, 0.6f) == "+0.1%" && FundReturn.Words(1000f, -0.6f) == "-0.1%",
            "fund return: the percent to one place with its sign, none within 0.05 and none with nothing put in");
        Check(FundReturn.Tone(1000f, 0.6f) == 1 && FundReturn.Tone(1000f, -0.6f) == -1 && FundReturn.Tone(1000f, 0.4f) == 0 && FundReturn.Tone(0f, 9f) == 0,
            "fund return: a gain, a loss and neither, as the percent is signed");
        Check(FundReturn.Grade(10000f, 420f) == 100 && FundReturn.Grade(0f, 0f) == 60 && FundReturn.Grade(100f, -4f) == 20, "fund return: the kit's grade");
        Func<float, string> money = v => "$" + v.ToString("N0", CultureInfo.InvariantCulture);
        Check(FundReturn.Change(12865.7f, money) == "+$12,865" && FundReturn.Change(-310.2f, money) == "-$310" && FundReturn.Change(0.4f, money) == "$0"
              && FundReturn.Change(-0.9f, money) == "$0", "fund return: the money with its sign, cut to whole dollars as the game's words are, no sign on nothing");
        Check(FundReturn.Line(180000f, 12865f, money) == "+$12,865 (+7.1%)" && FundReturn.Line(1000f, -25f, money) == "-$25 (-2.5%)",
            "fund return: the value row's line, the money and the percent");
    }

    // The kit's EconoView reads as it did before the maths moved: the old code, kept here, against the kit's over many funds.
    private static void FundReturnKitSame()
    {
        var random = new Random(11);
        bool same = true;
        for (int i = 0; i < 20000 && same; i++)
        {
            float invested = i % 50 == 0 ? 0f : (float)(random.NextDouble() * 2000000.0);
            float interest = (float)((random.NextDouble() - 0.4) * invested * 0.3);
            var f = new EconoFundView { Invested = invested, Interest = interest };
            same = EconoViews.Return(f) == OldReturn(invested, interest) && EconoViews.Grade(f) == OldGrade(invested, interest);
        }
        Check(same, "fund return: the kit's return and grade are the same as before the maths moved, over 20,000 funds");
    }

    private static string OldReturn(float invested, float interest)
    {
        float r = invested > 0f ? interest / invested * 100f : 0f;
        string figure = Math.Abs(r).ToString("0.0", CultureInfo.InvariantCulture) + "%";
        return r > 0.05f ? "+" + figure : r < -0.05f ? "-" + figure : figure;
    }

    private static int OldGrade(float invested, float interest)
    {
        float r = invested > 0f ? interest / invested * 100f : 0f;
        return Math.Max(0, Math.Min(100, (int)Math.Round(60f + r * 10f)));
    }

    // The game's row: "CURRENT VALUE" from 20, the value's right edge at 582 (before the (i) at 595).
    private static void FundReturnFit()
    {
        Check(FundReturn.RowForm(200f, 582f, 120f, 190f, 70f, 12f) == FundReturn.Full, "fund return: with room the row has the money and the percent");
        Check(FundReturn.RowForm(200f, 582f, 180f, 190f, 70f, 12f) == FundReturn.Short, "fund return: a long value leaves the percent alone");
        Check(FundReturn.RowForm(300f, 582f, 240f, 190f, 70f, 12f) == FundReturn.None, "fund return: no room, no return over the label");
        Check(FundReturn.RowForm(200f, 582f, 120f, 238f, 70f, 12f) == FundReturn.Full && FundReturn.RowForm(200f, 582f, 120f, 239f, 70f, 12f) == FundReturn.Short,
            "fund return: the full line fits up to a gap from the label's words and from the value");
        Check(FundReturn.TabsInline(2159f, 1200f, 300f) && !FundReturn.TabsInline(2159f, 2030f, 430f) && !FundReturn.TabsInline(0f, 100f, 10f),
            "fund return: the percents beside the names while the row has room, else under them; a row with no size takes none beside");
    }

    private static void FundReturnSources()
    {
        string page = ModSource(@"Ui\EconoView\FundReturnPage.cs") + ModSource(@"Ui\EconoView\FundReturnPage.Buttons.cs");
        string views = ModSource(@"Ui\EconoViews.cs"), read = ModSource(@"Ui\EconoView\EconoViewScreen.Read.cs");
        string director = ModSource(@"Ui\UiDirector.cs"), contract = ModSource(@"Core\GameContract.EconoView.cs");
        Check(KitUsesHelper(views, read), "fund return: the kit's return and grade are FundReturn's, from the fund's interest over its deposit and additions");
        Check(!KitUsesHelper(views.Replace("=> FundReturn.Words(f.Invested, f.Interest);", "=> \"\";"), read), "fund return: a kit return of its own is found");
        Check(PageReadsAsKit(page, read), "fund return: the game's page works the return out as the kit does, in the game's money words");
        Check(!PageReadsAsKit(page.Replace("fund.RoundedInterestPayment;", "fund.interestPayment;"), read), "fund return: a page reading another interest is found");
        Check(!PageReadsAsKit(page.Replace("amount.ToShortCurrencyFormat()", "amount.ToString()"), read), "fund return: a page with money words of its own is found");
        Check(contract.Contains("EconoValueLabel = Optional(Field(UiEconoView, Game, \"EconoViewInvestments\", \"currentValueLabel\", \"TMP_Text\"))")
              && contract.Contains("EconoFundLabel = Optional(Field(UiEconoView, Game, \"UI.Smartphone.Apps.EconoView.Investments.InvestmentFundButton\", \"text\", \"TMP_Text\"))"),
            "fund return: the value's words and a button's name are optional lines of the game contract");
        Check(PageBuiltOnce(page, director), "fund return: made once from the interface director's slow tick, gone with the city, off for the session with one line where the game differs");
        Check(!PageBuiltOnce(page.Replace("if (_failed || _return != null)", "if (_failed)"), director), "fund return: a page made again every second is found");
        Check(!PageBuiltOnce(page.Replace("|| GameContract.EconoValueLabel.Field == null", ""), director), "fund return: a page read without the value's words is found");
        Check(!PageBuiltOnce(page, director.Replace("FundReturnPage.Remove();", "")), "fund return: copies left behind by a city going are found");
        Check(!PageBuiltOnce(page.Replace("_failed = true;\r\n            UiClone.Fallback", "UiClone.Fallback").Replace("_failed = true;\n            UiClone.Fallback", "UiClone.Fallback"),
            director), "fund return: a page that tries again after a game member was missing is found");
        Check(FrameCheap(page), "fund return: a frame of the page is a few field reads; it writes only on a change or once a second, and stands down while the kit draws EconoView");
        Check(!FrameCheap(page.Replace("if (sig == _sig && now < _next && !_hidden)", "if (false)")), "fund return: a page written every frame is found");
        Check(!FrameCheap(page.Replace("if (EconoViewKit.Showing)", "if (false)")), "fund return: a page kept while the kit draws EconoView is found");
        Check(!FrameCheap(page.Replace("Guard.Fail(FrameGuard, e, this);", "")), "fund return: a watch outside the guard is found");
        Check(TabsKeepRow(page), "fund return: a button's percent beside its name while the row fits, else under it with the button taller, and the button put back as it was");
        Check(!TabsKeepRow(page.Replace("mode = FundReturn.TabsInline(space, width, full) ? Beside", "mode = true ? Beside")),
            "fund return: percents put beside the names whatever the room are found");
        Check(!TabsKeepRow(page.Replace("t.Rect.sizeDelta = new Vector2(t.Rect.sizeDelta.x, t.Height);", "")), "fund return: a button left taller is found");
        Check(!TabsKeepRow(page.Replace("r.anchorMin = t.AnchorMin;", "")), "fund return: a copy left in its under-the-name rect when it goes back beside the name is found");
        Check(!TabsKeepRow(page.Replace("+ spacing;\r\n                    small", ";\r\n                    small").Replace("+ spacing;\n                    small", ";\n                    small")),
            "fund return: a row's room reckoned without the button's own spacing is found");
        // Fix round 1: the review's findings.
        Check(GrowsOnlyWhereFree(page), "fund return: a button grows only where neither the row nor a layout element sets its height, and the row has room; else smaller beside, else none");
        Check(!GrowsOnlyWhereFree(page.Replace("if (group != null && group.childControlHeight)", "if (false)")), "fund return: a button grown in a row that sets its height is found");
        Check(!GrowsOnlyWhereFree(page.Replace("(fixedBy.preferredHeight >= 0f || fixedBy.minHeight >= 0f)", "false")), "fund return: a button grown against a fixed height is found");
        Check(!GrowsOnlyWhereFree(page.Replace("? BesideSmall : Hidden", "? Hidden : Hidden")), "fund return: no smaller percent beside the name before none is found");
        string sync = MemberText(page, "private static void Sync(");
        Check(sync.Contains("buttons != null && buttons.Contains(t.Button)") && sync.Contains("Tabs.RemoveAt(i);"), "fund return: tabs of buttons the game made anew are dropped at once");
        string show = MemberText(page, "private static void Show(");
        Check(show.Contains("if (t.Text != text)") && show.Contains("if (t.Words.fontSize != size)") && !show.Contains("r.sizeDelta"),
            "fund return: a button's text, size and rect are written only when they change");
        string watch = page.Substring(Math.Max(0, page.IndexOf("class FundReturnWatch", StringComparison.Ordinal)));
        Check(watch.Contains("enabled = false;\r\n                FundReturnPage.Stop();") || watch.Contains("enabled = false;\n                FundReturnPage.Stop();"),
            "fund return: the guard switching the watch off puts the page back as the game built it");
        Check(MemberText(page, "internal static void Stop()").Contains("Remove();") && MemberText(page, "internal static void Stop()").Contains("_failed = true;"),
            "fund return: and keeps it off for the session");
        Check(MemberText(page, "private static void Value(").Contains("float fullWidth = _label != null ? Width(_return, full) : float.MaxValue;"),
            "fund return: with the label not found the row has the percent alone");
        string fail = MemberText(page, "private static void Fail(");
        Check(fail.Contains("FaultWords.Of(e)") && !fail.Contains("Logger"), "fund return: a fault is one line in Player.log");
        Check(SaidOnce(page), "fund return: with Developer diagnostics, once a session, the row's height, the buttons' heights before and after and the mode");
        Check(!SaidOnce(page.Replace("if (!_said && _sayAt == 0 && Meta.Dev.Verbose)", "if (!_said && _sayAt == 0)")), "fund return: the line written without Developer diagnostics is found");
        Check(!SaidOnce(page.Replace("_said = true;", "")), "fund return: the line written again and again is found");
    }

    private static bool GrowsOnlyWhereFree(string page)
    {
        string grow = MemberText(page, "private static bool Growable("), buttons = MemberText(page, "private static void Buttons(");
        return grow.Contains("if (group != null && group.childControlHeight)") && grow.Contains("fitter.verticalFit != ContentSizeFitter.FitMode.Unconstrained")
            && grow.Contains("(fixedBy.preferredHeight >= 0f || fixedBy.minHeight >= 0f)") && grow.Contains("+ Line(t) > rowHeight")
            && buttons.Contains(": Growable(row, out why) ? Under") && buttons.Contains("? BesideSmall : Hidden");
    }

    private static bool SaidOnce(string page)
    {
        string say = MemberText(page, "private static void Say()"), before = MemberText(page, "private static void Before(");
        return page.Contains("if (!_said && _sayAt == 0 && Meta.Dev.Verbose)") && say.Contains("_said = true;") && say.Contains("\", after \"")
            && before.Contains("row height ") && before.Contains("heights before ") && before.Contains("ModeNames[mode]")
            && page.Contains("if (_sayAt > 0 && Time.frameCount >= _sayAt)") && !MemberText(page, "public static void Remove()").Contains("_said = false");
    }

    private static bool KitUsesHelper(string views, string read)
    {
        return views.Contains("public static string Return(EconoFundView f) => FundReturn.Words(f.Invested, f.Interest);")
            && views.Contains("public static int Grade(EconoFundView f) => FundReturn.Grade(f.Invested, f.Interest);")
            && read.Contains("Invested = f.initialDeposit + f.additionalInvestment, Interest = f.RoundedInterestPayment");
    }

    private static bool PageReadsAsKit(string page, string read)
    {
        string value = MemberText(page, "private static void Value("), percent = MemberText(page, "private static string Percent(");
        return value.Contains("float invested = fund.initialDeposit + fund.additionalInvestment, interest = fund.RoundedInterestPayment;")
            && value.Contains("FundReturn.Line(invested, interest, Money)") && value.Contains("FundReturn.Tone(invested, interest)")
            && value.Contains("colors.darkGreen : tone < 0 ? colors.red")
            && percent.Contains("FundReturn.Words(f.initialDeposit + f.additionalInvestment, f.RoundedInterestPayment)")
            && page.Contains("private static readonly Func<float, string> Money = amount => amount.ToShortCurrencyFormat();")
            && read.Contains("Interest = f.RoundedInterestPayment");
    }

    private static bool PageBuiltOnce(string page, string director)
    {
        string tick = MemberText(page, "public static void Tick()"), build = MemberText(page, "private static void Build()"), off = MemberText(page, "private static void Off(");
        return tick.Contains("if (_failed || _return != null)") && tick.Contains("Build();")
            && build.Contains("|| GameContract.EconoValueLabel.Field == null || GameContract.EconoFundLabel.Field == null")
            && build.Contains("Off(\"the game's EconoView Investments page is not built as expected\");") && build.Contains("AddComponent<FundReturnWatch>()")
            && off.Contains("_failed = true;") && off.Contains("UiClone.Fallback(") && !MemberText(page, "public static void Remove()").Contains("_failed = false")
            && director.Contains("FundReturnPage.Tick();") && director.Contains("FundReturnPage.Remove();");
    }

    private static bool FrameCheap(string page)
    {
        string frame = MemberText(page, "internal static void Frame()");
        int kit = frame.IndexOf("if (EconoViewKit.Showing)", StringComparison.Ordinal), look = frame.IndexOf("if (sig == _sig && now < _next && !_hidden)", StringComparison.Ordinal);
        int write = frame.IndexOf("Value(fund);", StringComparison.Ordinal);
        return kit >= 0 && look > kit && write > look && frame.Contains("Hide();") && frame.Contains("_next = now + 1f;")
            && page.Contains("private void LateUpdate()") && page.Contains("using var hotSpot = HotSpots.Time(Hot);") && page.Contains("Guard.Fail(FrameGuard, e, this);");
    }

    private static bool TabsKeepRow(string page)
    {
        string buttons = MemberText(page, "private static void Buttons("), show = MemberText(page, "private static void Show("), unstack = MemberText(page, "private static void Unstack(");
        string stack = MemberText(page, "private static void Stack(");
        return buttons.Contains("mode = FundReturn.TabsInline(space, width, full) ? Beside") && buttons.Contains("full += AtSize(t, \" \" + t.Percent, t.Name.fontSize) + spacing;")
            && show.Contains("Stack(t);") && stack.Contains("t.Layout.ignoreLayout = true;") && stack.Contains("t.Group.padding.bottom = t.Pad + (int)line;")
            && unstack.Contains("t.Rect.sizeDelta = new Vector2(t.Rect.sizeDelta.x, t.Height);") && unstack.Contains("t.Group.padding.bottom = t.Pad;")
            && unstack.Contains("r.anchorMin = t.AnchorMin;") && unstack.Contains("r.sizeDelta = t.Size;") && unstack.Contains("t.Words.horizontalAlignment = t.Across;")
            && MemberText(page, "private static void Hide()").Contains("Unstack(t);") && MemberText(page, "public static void Remove()").Contains("Unstack(t);");
    }
}
