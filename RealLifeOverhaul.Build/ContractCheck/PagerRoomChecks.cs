using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RealLifeOverhaul.GameUi;

// The full menu row's room (Core/GameUi/PagerRules.cs, PhoneGridPager.Layout.cs and .Room.cs). The owner, 7 Dec 2026, at
// 3840 by 1600: the row paged seven tiles at a time with the width free beside it, and the wheel turned the page only on
// an icon. The rules: the row begins after the title's widest name (the bar's app name: its own text and every button's
// name, in the label's font) and a gap, ends at the money's box, and holds as many tiles as fit, no cap; one page when
// all fit. A clear target behind the row hands the wheel over its gaps to the pager.
internal static partial class Program
{
    // The game's app name on the full menu's bar (Topbar/AppName, level4): 100 from the bar's left edge, a box 850 wide,
    // Rubik Medium 68.57, left-aligned, wrapping in its box.
    private const float TitleLeft = 100f, TitleBox = 850f;

    // Widest names in English (Rubik Medium 68.57, from its advances): the game's MarketInsider, and the mod's The City Ledger.
    private const float GameWidest = 458f, EnglishWidest = 521f;

    // The most a title may be wide and 16:10 at 100% still holds the five tiles it held before (2006 - 1180 - 20 - 100).
    private const float FiveOnWide = 706f;

    private static void PagerRoomChecks()
    {
        Section("the full menu's row: from the title's widest name to the money's box, the wheel over all of it (Core/GameUi/PagerRules)");
        PagerTitle();
        PagerCount();
        PagerOnce();
        PagerCentre();
        PagerFallback();
    }

    // The row's start on the bar's canvas: after the title's widest name, where the game's own row begins without it.
    private static float RowBegin(float widest)
    {
        float gameStart = RowCentre - PagerRules.RowWidth(PagerRules.GameRowApps, RowPitch, RowSpacing) * 0.5f;
        return PagerRules.RowStart(PagerRules.TitleEnd(TitleLeft, widest, TitleBox), gameStart);
    }

    // Tiles at a screen shape and the interface's scale, for a title this wide.
    private static int RoomTiles(float aspect, float zoom, float widest, out float begin, out float data, out float canvas)
    {
        canvas = 2160f / zoom * aspect;
        data = canvas - DataRight - DataBox;
        begin = RowBegin(widest);
        return PagerRules.StripTiles(data - begin, RowPitch, RowSpacing);
    }

    private static void PagerTitle()
    {
        Check(PagerRules.TitleEnd(100f, 458f, 850f) == 558f && PagerRules.TitleEnd(100f, 2000f, 850f) == 950f && PagerRules.TitleEnd(100f, 0f, 850f) == 100f,
            "the title ends at its widest name, never past its box (the game's label wraps there)");
        Check(float.IsNaN(PagerRules.TitleEnd(float.NaN, 300f, 850f)) && float.IsNaN(PagerRules.TitleEnd(100f, float.NaN, 850f)) && float.IsNaN(PagerRules.TitleEnd(100f, -1f, 850f))
              && PagerRules.TitleEnd(100f, 900f, 0f) == 1000f,
            "no label or no measure is no title; a box not known does not cut the name");
        Check(PagerRules.RowStart(558f, 820f) == 558f + PagerRules.TitleGap && PagerRules.RowStart(float.NaN, 820f) == 820f && PagerRules.TitleGap == RowSpacing,
            "the row begins a gap (the row's own spacing) after the title, where the game's own row begins without one");
        float gameWidth = PagerRules.RowWidth(7, RowPitch, RowSpacing);
        Check(PagerRules.StripTiles(7) == 7 && PagerRules.StripTiles(0) == PagerRules.GameRowApps && gameWidth == 1660f && PagerRules.Fit(gameWidth, RowPitch, RowSpacing) == 7
              && PagerRules.Fit(gameWidth - 0.5f, RowPitch, RowSpacing) == 6,
            "the game's own row (where it begins without a title) is its seven, 1660 wide; half a pixel less holds six");
        Check(PagerRules.StripTiles(1e9f, RowPitch, RowSpacing) > 1000 && PagerRules.StripTiles(-500f, RowPitch, RowSpacing) == 2 && PagerRules.StripTiles(float.NaN, RowPitch, RowSpacing) == 2,
            "no cap: a room with no end holds a great many, no room the least page of two");
    }

    // Every screen the game allows (4:3 to 16:9 and the owner's 21:9 at 3840 by 1600, the interface at 50% to 200%:
    // Options.cs minUIZooming 0.5, maxUIZooming 2; UIs.SetUIZooming sets the reference to 3840 by 2160 over the zoom,
    // matched to the height, so the canvas is 2160 / zoom * aspect wide) and titles from none to wider than the label's box: a full page and its button stay on the screen, clear of the
    // money's box and of the title; at 100% 16:9 never below the 6 it held, and every shape keeps or raises its count
    // for titles that fit the room the old row left.
    private static void PagerCount()
    {
        float[] aspects = { 4f / 3f, 16f / 10f, 16f / 9f, 3840f / 1600f };
        string[] named = { "4:3", "16:10", "16:9", "21:9" };
        float[] zooms = { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 1.75f, 2f };
        float[] titles = { float.NaN, 0f, 197f, GameWidest, EnglishWidest, FiveOnWide, TitleBox, 2000f };
        int cases = 0, off = 0, under = 0, over = 0;
        string first = null;
        foreach (float widest in titles)
        {
            for (int a = 0; a < aspects.Length; a++)
            {
                foreach (float zoom in zooms)
                {
                    cases++;
                    int tiles = RoomTiles(aspects[a], zoom, widest, out float begin, out float data, out float canvas);
                    float start = PagerRules.PageStart(begin, data - begin, tiles, RowPitch, RowSpacing);
                    float end = start + PagerRules.RowWidth(tiles, RowPitch, RowSpacing);
                    bool fits = PagerRules.Fit(data - begin, RowPitch, RowSpacing) >= PagerRules.LeastTiles;
                    bool onScreen = end <= canvas, clear = end <= data || !fits && tiles == PagerRules.LeastTiles;
                    bool title = float.IsNaN(widest) || start >= PagerRules.TitleEnd(TitleLeft, widest, TitleBox) + PagerRules.TitleGap - 0.01f;
                    off += onScreen ? 0 : 1;
                    under += clear ? 0 : 1;
                    over += title ? 0 : 1;
                    if ((!onScreen || !clear || !title) && first == null)
                    {
                        first = named[a] + " at " + (zoom * 100f).ToString("0") + "%, a title " + widest.ToString("0") + " wide: " + tiles + " tiles from " + start.ToString("0")
                                + " to " + end.ToString("0") + ", the canvas " + canvas.ToString("0") + " wide, the money's box at " + data.ToString("0");
                    }
                }
            }
        }
        Check(off == 0 && under == 0 && over == 0,
            "every screen and title: a full page and its button on the screen, clear of the money's box and of the title (the least page where no room is left): "
            + off + " off the screen, " + under + " under the box, " + over + " over the title, of " + cases + (first != null ? " (first: " + first + ")" : string.Empty));

        // At 100%: the counts the old row had (6 on 16:9, 5 on 16:10, 2 on 4:3) kept or raised.
        var said = new List<string>();
        bool kept = true;
        foreach (float widest in titles)
        {
            int nine = RoomTiles(16f / 9f, 1f, widest, out _, out _, out _);
            int ten = RoomTiles(16f / 10f, 1f, widest, out _, out _, out _);
            int four = RoomTiles(4f / 3f, 1f, widest, out _, out _, out _);
            int wide = RoomTiles(3840f / 1600f, 1f, widest, out _, out _, out _);
            kept &= nine >= 6 && four >= 2 && (ten >= 5 || widest > FiveOnWide) && wide >= nine;
            said.Add((float.IsNaN(widest) ? "none" : widest.ToString("0")) + ": " + nine + "/" + ten + "/" + four + "/" + wide);
        }
        Check(kept, "at 100% 16:9 keeps 6 tiles or more whatever the title (the label's box ends where 6 still fit), 4:3 2 or more, 16:10 5 or more for titles up to "
                    + FiveOnWide + " wide, 21:9 at least 16:9's (title: 16:9/16:10/4:3/21:9 = " + string.Join("; ", said) + ")");
        int game = RoomTiles(16f / 9f, 1f, GameWidest, out _, out _, out _), english = RoomTiles(16f / 9f, 1f, EnglishWidest, out _, out _, out _);
        int owner = RoomTiles(3840f / 1600f, 1f, GameWidest, out _, out _, out _), ownerLedger = RoomTiles(3840f / 1600f, 1f, EnglishWidest, out _, out _, out _);
        Check(game == 7 && english == 7 && RoomTiles(16f / 10f, 1f, GameWidest, out _, out _, out _) == 6 && RoomTiles(4f / 3f, 1f, GameWidest, out _, out _, out _) == 3,
            "in English at 100% a page is 7 tiles on 16:9 (was 6), 6 on 16:10 (was 5) and 3 on 4:3 (was 2) with the game's names");
        Check(owner == 13 && ownerLedger == 12 && PagerRules.Pages(14, owner) == 2 && PagerRules.PageSize(0, 14, owner) == 12 && PagerRules.Pages(13, owner) == 1,
            "at 3840 by 1600 a page is 13 tiles with the game's names (12 with The City Ledger): the owner's 14 apps are 12 and the button, then 2 (were 6, 6 and 2); 13 apps are one page");
        Console.WriteLine("   " + cases + " screens and titles: " + off + " off the screen, " + under + " under the money's box, " + over + " over the title; at 100% (16:9/16:10/4:3/21:9) "
                          + string.Join("; ", said) + ".");
    }

    // The count is worked out for a bar's width and a row start and kept: every opening and every app opened on the same
    // screen keeps it while the title's widest name stays; a wider name (a bank's) or another width works it out again.
    private static void PagerOnce()
    {
        Check(PagerRules.Remeasure(3840f, float.NaN) && !PagerRules.Remeasure(3840f, 3840f) && !PagerRules.Remeasure(3840.3f, 3840f) && PagerRules.Remeasure(3456f, 3840f),
            "the row's tiles are worked out at the first opening and again only when the bar's width or the row's start changes");
        float[] widths = { 3840f, 3840f, 5184f, 3456f, 3456f, 2880f, 3840f };
        float[] names = { 272f, 304f, 455f, 239f, 366f, 458f, 197f };   // the game's own names, opened in turn: the widest of them is the reserve
        float measuredFor = float.NaN, startFor = float.NaN;
        int tiles = 0, measured = 0, changed = 0, screens = 0;
        var random = new Random(20261207);
        float last = float.NaN;
        foreach (float width in widths)
        {
            screens += width != last ? 1 : 0;
            last = width;
            for (int opening = 0; opening < 50; opening++)
            {
                float shown = names[random.Next(names.Length)];
                float widest = Math.Max(GameWidest, shown);
                float begin = RowBegin(widest), box = width - DataRight - DataBox;
                int before = tiles;
                if (PagerRules.Remeasure(width, measuredFor) || PagerRules.Remeasure(begin, startFor))
                {
                    tiles = PagerRules.StripTiles(box - begin, RowPitch, RowSpacing);
                    measuredFor = width;
                    startFor = begin;
                    measured++;
                }
                changed += opening > 0 && tiles != before ? 1 : 0;
            }
        }
        Check(measured == screens && changed == 0,
            "350 openings, each app's name in turn, on " + screens + " changes of screen: the count is worked out once a screen and never changes between openings ("
                                                    + measured + " times, " + changed + " changes)");
        float bank = RowBegin(780f), plain = RowBegin(GameWidest);
        Check(PagerRules.Remeasure(bank, plain) && PagerRules.Remeasure(plain, bank)
              && PagerRules.StripTiles(3734f - bank, RowPitch, RowSpacing) < PagerRules.StripTiles(3734f - plain, RowPitch, RowSpacing),
            "a title wider than every name (a bank's long name) moves the row once and gives a tile back when it goes");
    }

    // A full page and its button stand centred in the room; the button in the same place on every page, a short last page
    // from the same left edge; the row never reaches the money, the date and the time at their widest.
    private static void PagerCentre()
    {
        float[] aspects = { 16f / 9f, 16f / 10f, 4f / 3f, 3840f / 1600f };
        string[] named = { "16:9", "16:10", "4:3", "21:9" };
        var said = new List<string>();
        bool centred = true;
        for (int a = 0; a < aspects.Length; a++)
        {
            int tiles = RoomTiles(aspects[a], 1f, GameWidest, out float begin, out float data, out _);
            float room = data - begin;
            float start = PagerRules.PageStart(begin, room, tiles, RowPitch, RowSpacing);
            float left = start - begin, right = begin + room - (start + PagerRules.RowWidth(tiles, RowPitch, RowSpacing));
            centred &= Math.Abs(left - right) <= 2f && left >= 0f && right >= 0f;
            said.Add(named[a] + " " + tiles + " tiles, " + left.ToString("0") + " left and " + right.ToString("0") + " right");
        }
        Check(centred, "at 100% a full page and its button stand centred in the room between the title and the money's box (" + string.Join("; ", said) + ")");
        Console.WriteLine("   centred at 100%: " + string.Join("; ", said) + ".");
        Check(PagerRules.PageStart(820f, 300f, 2, RowPitch, RowSpacing) == 820f && PagerRules.PageStart(820f, float.NaN, 6, RowPitch, RowSpacing) == 820f
              && PagerRules.PageStart(820f, 1420f, 6, RowPitch, RowSpacing) == 820f,
            "a page as wide as its room or wider, or a room not measured yet, starts where the row starts");

        // The button in one place on every page of 21 apps, the apps from the page's left edge, at each screen's count.
        bool still = true;
        foreach (float aspect in aspects)
        {
            int tiles = RoomTiles(aspect, 1f, EnglishWidest, out float begin, out float data, out _);
            float start = PagerRules.PageStart(begin, data - begin, tiles, RowPitch, RowSpacing);
            float button = float.NaN;
            for (int page = 0; page < PagerRules.Pages(21, tiles); page++)
            {
                float here = start + PagerRules.ButtonTile(tiles) * RowPitch;
                float firstApp = float.NaN, lastApp = float.NaN;
                for (int i = 0; i < 21; i++)
                {
                    if (PagerRules.PageOf(i, 21, tiles) == page)
                    {
                        float x = start + PagerRules.TileOf(i, 21, tiles) * RowPitch;
                        firstApp = float.IsNaN(firstApp) ? x : firstApp;
                        lastApp = x;
                    }
                }
                still &= (float.IsNaN(button) || here == button) && firstApp == start && lastApp < here;
                button = here;
            }
        }
        Check(still, "the More apps button stands in the same place on every page, and every page, the short last one too, begins at the full page's left edge");

        float widest = WidestData(out string widestDate);
        if (float.IsNaN(widest))
        {
            Check(false, "the game's own words for the date are not in its StreamingAssets/locale");
            return;
        }
        Check(widest <= DataBox, "the money, the date and the time at their widest (" + widest.ToString("0") + ", the date \"" + widestDate
                                 + "\") fit the box the game keeps for them (" + DataBox + ")");
        int screens = 0, over = 0;
        string first = null;
        foreach (float title in new[] { float.NaN, GameWidest, TitleBox })
        {
            foreach (float aspect in aspects)
            {
                foreach (float zoom in new[] { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 1.75f, 2f })
                {
                    int tiles = RoomTiles(aspect, zoom, title, out float begin, out float data, out float canvas);
                    if (PagerRules.Fit(data - begin, RowPitch, RowSpacing) < PagerRules.LeastTiles)
                    {
                        continue;   // (no room for the least page)
                    }
                    screens++;
                    float end = PagerRules.PageStart(begin, data - begin, tiles, RowPitch, RowSpacing) + PagerRules.RowWidth(tiles, RowPitch, RowSpacing);
                    float money = canvas - DataRight - widest;
                    if (end > money)
                    {
                        over++;
                        first = first ?? aspect.ToString("0.00") + " at " + zoom + "x: the row ends at " + end.ToString("0") + ", the money begins at " + money.ToString("0");
                    }
                }
            }
        }
        Check(over == 0, "on every screen with room for a page the row ends before the money, the date and the time at their widest: " + over + " of " + screens + " over"
                         + (first != null ? " (first: " + first + ")" : string.Empty));
    }

    // After a fault in measuring or the wheel: the row as before this change (the game's own start, at most its seven).
    private static void PagerFallback()
    {
        float gameStart = RowBegin(float.NaN);
        Check(gameStart == 820f && PagerRules.StripTiles(1e9f, RowPitch, RowSpacing, 7) == 7 && PagerRules.StripTiles(-50f, RowPitch, RowSpacing, 7) == 2
              && PagerRules.StripTiles(1420f, RowPitch, RowSpacing, 7) == 6 && PagerRules.StripTiles(1420f, RowPitch, RowSpacing) == 6,
            "the fallback: where the game's own row begins (820), at most the game's seven, at least two; under the cap it is the same count");
        float[] aspects = { 16f / 9f, 16f / 10f, 4f / 3f, 3840f / 1600f };
        int[] before = { 6, 5, 2, 7 };
        var said = new List<string>();
        bool same = true;
        for (int a = 0; a < aspects.Length; a++)
        {
            float data = 2160f * aspects[a] - DataRight - DataBox;
            int tiles = PagerRules.StripTiles(data - gameStart, RowPitch, RowSpacing, PagerRules.StripTiles(7));
            same &= tiles == before[a];
            said.Add(tiles.ToString());
        }
        Check(same, "after a fault the row pages as before: 6 on 16:9, 5 on 16:10, 2 on 4:3, 7 at 3840 by 1600 at 100% (" + string.Join("/", said) + ")");
    }

    // The sources: the room from the measured title, the label never measured itself, the wheel's target behind the row,
    // each fault there the row as before with one warning, never the pages lost.
    private static void PagerRoomSources(string pager, string scripts)
    {
        string room = Body(pager, "private void StripRoom(RectTransform strip)");
        Check(room != null && room.Contains("float rowStart = shows ? RoomStart(strip) : _startFor;") && room.Contains("PagerRules.Remeasure(rowStart, _startFor)")
              && room.Contains("_tiles = PagerRules.StripTiles(_room, pitch, layout.spacing, _roomOff ? PagerRules.StripTiles(_gameApps) : int.MaxValue);"),
            "the row's tiles run from after the title's widest name to the money's box, no cap (the old cap only after a fault), again when the width or the start changes");
        string start = Body(pager, "private float RoomStart(RectTransform strip)");
        string failed = Body(pager, "private void RoomFailed(string what, Exception e)");
        string wheelAt = Body(pager, "private void PlaceWheel(RectTransform strip, float left, float right, bool on)");
        Check(start != null
              && Regex.IsMatch(start, @"if \(_roomOff\)\s*\{\s*return _gameStart;\s*\}\s*try\s*\{\s*"
                                  + @"return PagerRules\.RowStart\(TitleEnd\(strip\), _gameStart\);\s*\}\s*catch \(Exception e\)\s*\{\s*RoomFailed\(")
              && wheelAt != null && Regex.IsMatch(wheelAt, @"if \(_roomOff\)\s*\{\s*return;\s*\}\s*try\s*\{\s*Catch\(strip, left, right, on\);\s*\}\s*catch \(Exception e\)\s*\{\s*RoomFailed\(")
              && failed != null && failed.Contains("_roomOff = true;") && failed.Contains("_measuredFor = float.NaN;") && failed.Contains("_wheel.enabled = false;")
              && Regex.Matches(failed, @"Logger\?\.Warn\(""Game UI: ").Count == 1 && !failed.Contains("StepAside")
              && Body(pager, "private void StripPages()")?.Contains("PlaceWheel(strip, start, start + _room, Pages > 1 && !_own);") == true
              && Regex.Matches(pager, @"\bCatch\(strip").Count == 1 && Regex.Matches(pager, @"\bTitleEnd\(strip\)").Count == 1
              && pager.Contains("private static bool _roomOff;"),
            "a fault in measuring the names or placing the wheel says one Game UI warning and keeps the pages as before for the session (game's start, old cap); the pager never steps aside for it");
        string hear = Body(pager, "private void HearTitle(TMP_Text title)");
        string forget = Body(pager, "private void ForgetTitle()");
        string titleOf = Body(pager, "internal static TMP_Text TitleOf(FullMenu menu)");
        Check(hear != null && Regex.IsMatch(hear, @"try\s*\{\s*Hear\(\);\s*\}\s*catch \(Exception e\)\s*\{\s*_titleDeaf = true;\s*Logger\?\.Warn\(""Game UI: ")
              && forget != null && Regex.IsMatch(forget, @"try\s*\{\s*Unhear\(\);\s*\}\s*catch \(Exception e\)")
              && Isolated(pager, "private void Hear()") && Isolated(pager, "private void Unhear()") && Isolated(pager, "private static TMP_Text Label(FullMenu menu)")
              && Isolated(pager, "private float TitleEnd(RectTransform strip)") && Isolated(pager, "private void Catch(RectTransform strip, float left, float right, bool on)")
              && titleOf != null && Regex.IsMatch(titleOf, @"try\s*\{\s*return Label\(menu\);\s*\}\s*catch \(Exception e\)") && titleOf.Contains("return null;")
              && Regex.Matches(pager, @"\.OnPreRenderText [+-]=").Count == 2 && Regex.Matches(pager, @"menu\.appNameLabel").Count == 2
              && Body(pager, "private static TMP_Text Label(FullMenu menu)")?.Contains("menu.appNameLabel.GetComponent<TMP_Text>()") == true,
            "the label's event and the label itself are read in methods of their own behind a catch: a TextMeshPro or game without them only loses the title's tracking, with one warning");
        string end = Body(pager, "private float TitleEnd(RectTransform strip)");
        string width = Body(pager, "private float Width(string words)");
        Check(end != null && end.Contains("Width(_titleSeen)") && end.Contains("_apps[i].Find(\"Title\")") && end.Contains("PagerRules.TitleEnd(")
              && width != null && width.Contains("_measure.GetPreferredValues(words") && width.Contains("_widths.TryGetValue(words, out float width)")
              && !Regex.IsMatch(pager, @"_title\.(GetPreferredValues|text\s*=|SetText|ForceMeshUpdate)"),
            "the title's widest name is the label's own text and every button's name, measured once each with a text of the mod's in the label's font, never with the label");
        string drawn = Body(pager, "private void TitleDrawn(TMP_TextInfo info)");
        Check(pager.Contains("_title.OnPreRenderText += way;") && pager.Contains("_title.OnPreRenderText -= _onTitle;") && drawn != null
              && drawn.Contains("string.Equals(_title.text, _titleSeen, StringComparison.Ordinal)")
              && Regex.IsMatch(drawn, @"if \(PagerRules\.Remeasure\(RoomStart\(\(RectTransform\)transform\), _startFor\)\)\s*\{\s*Changed\(\);"),
            "a change of the title's text asks a pass only when the row's start would move (a name no wider costs nothing), never a look a frame");
        string place = Body(pager, "private void Catch(RectTransform strip, float left, float right, bool on)");
        Check(place != null && place.Contains("_wheel.color = Color.clear;") && place.Contains("AddComponent<RowWheel>().Pager = this;") && place.Contains("row - 1")
              && place.Contains("made.layer = strip.gameObject.layer;") && place.Contains("RealLifeOverhaul.Ui.UiShell.Conceal(made.transform);")
              && Body(pager, "private bool Measurer()")?.Contains("made.layer = _title.gameObject.layer;") == true
              && pager.Contains("public sealed class RowWheel : MonoBehaviour, IScrollHandler") && Regex.IsMatch(Between(pager, "public sealed class RowWheel", "\n    }\n") ?? string.Empty,
                  @"if \(FrameGuard\.Off\)[^}]*\}\s*try\s*\{\s*if \(Pager != null\)\s*\{\s*Pager\.Wheel\(eventData\);[^}]*\}\s*\}\s*"
                  + @"catch \(System\.Exception fault\)\s*\{\s*Guard\.Fail\(FrameGuard, fault\);")
              && Body(pager, "private void DropRoom()")?.Contains("Destroy(_wheel.gameObject);") == true,
            "the wheel turns the page anywhere over the row's room: a clear target just behind the row on its layer (the buttons keep their clicks), on only while there are pages,"
            + " hidden with the bar when made under the RLO frame, its turn behind the guard as over the buttons");
        string shell = Read(scripts, "Ui/Shell/UiShell.cs") ?? string.Empty;
        Check(Regex.IsMatch(Body(shell, "public static void Conceal(Transform piece)") ?? string.Empty, @"if \(_taken && piece != null\)\s*\{\s*Chrome\.Add\(piece\);"),
            "the RLO frame hides a piece of the bar made after it took the bar, only while it has it");
        string apps = Read(scripts, "Core/GameUi/PhoneApps.cs") ?? string.Empty;
        Check(apps.Contains("TMP_Text title = PhoneGridPager.TitleOf(menu);") && !apps.Contains("appNameLabel.GetComponent") && Regex.IsMatch(apps, @"PhoneGridPager\.OnStrip\([^;]*, title\);"),
            "the row is given the bar's app name (FullMenu.appNameLabel) through the pager's guarded read, never read in the app's install");
    }

    // A method of its own, never inlined into its caller's try: what it reads is looked up when it is first called.
    private static bool Isolated(string source, string signature)
    {
        int at = source.IndexOf(signature, StringComparison.Ordinal);
        return at > 0 && source.LastIndexOf("[MethodImpl(MethodImplOptions.NoInlining)]", at, StringComparison.Ordinal) is int mark && mark >= 0
               && source.Substring(mark, at - mark).Trim() == "[MethodImpl(MethodImplOptions.NoInlining)]";
    }
}
