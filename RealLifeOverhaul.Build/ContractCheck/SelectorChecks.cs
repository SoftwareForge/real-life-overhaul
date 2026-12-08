using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RealLifeOverhaul.GameUi;

// The white box's selector (InfoBox.Selector) is the game's own drop-down (UI.Elements.Dropdown): the arrows step as the
// mod's always did (no wrap, grey at either end), a click on the middle opens the list of every option, typing filters it.
// The rules (Core/GameUi/SelectorRules.cs) on made-up counts, and the sources: the live copy keeps the game's script, its
// search field and its list; the arrows are the mod's again after every time the game wires them; every call into the
// game's class is behind the guard; and the arrow-only selector is still there for a game whose drop-down is not as expected.
internal static partial class Program
{
    private static void SelectorChecks(string scripts)
    {
        Section("the apps' white box: the selector as the game's drop-down (Core/GameUi/SelectorRules)");
        SelectorRuleCases();
        Section("the apps' white box: the selector's sources, in " + scripts);
        SelectorSources(scripts);
    }

    private static void SelectorRuleCases()
    {
        var into = new List<string> { "left over" };
        SelectorRules.Options(0, i => "x" + i, into);
        Check(into.Count == 0, "no options are an empty list, and the list given is emptied first (" + into.Count + ")");
        SelectorRules.Options(1, i => "only", into);
        Check(into.Count == 1 && into[0] == "only", "one option is a list of one");
        int asked = 0;
        SelectorRules.Options(50, i => { asked++; return i == 7 ? null : "Business " + i; }, into);
        Check(into.Count == 50 && into[0] == "Business 0" && into[49] == "Business 49" && into[7] == string.Empty && asked == 50,
            "fifty options are fifty words in order, each asked once, none null (" + into.Count + ", asked " + asked + ")");
        SelectorRules.Options(-3, i => "x", into);
        Check(into.Count == 0, "a count under nothing is no options");
        SelectorRules.Options(3, null, into);
        Check(into.Count == 3 && into[2] == string.Empty, "no words given are empty words, one per option");

        Check(SelectorRules.Clamp(-1, 5) == 0 && SelectorRules.Clamp(0, 5) == 0 && SelectorRules.Clamp(4, 5) == 4 && SelectorRules.Clamp(9, 5) == 4,
            "the choice is kept between the first and the last option");
        Check(SelectorRules.Clamp(3, 1) == 0 && SelectorRules.Clamp(3, 0) == 0 && SelectorRules.Clamp(-2, -1) == 0, "one option or none: the choice is the first");

        Check(SelectorRules.Step(0, -1, 5) == 0 && SelectorRules.Step(4, 1, 5) == 4, "an arrow at either end does not wrap round");
        Check(SelectorRules.Step(0, 1, 5) == 1 && SelectorRules.Step(4, -1, 5) == 3 && SelectorRules.Step(2, 1, 5) == 3, "an arrow steps one option");
        Check(SelectorRules.Step(0, 1, 1) == 0 && SelectorRules.Step(0, -1, 1) == 0, "a selector of one option does not move");
        Check(!SelectorRules.CanBack(0) && SelectorRules.CanBack(1) && SelectorRules.CanOn(3, 5) && !SelectorRules.CanOn(4, 5),
            "the arrow at either end is grey, the others not");
        Check(!SelectorRules.CanBack(0) && !SelectorRules.CanOn(0, 1), "a selector of one option has both arrows grey");

        Check(SelectorRules.Changes(2, 3, 5) && !SelectorRules.Changes(2, 2, 5), "a pick of another option is a change, of the chosen one not");
        Check(!SelectorRules.Changes(2, -1, 5) && !SelectorRules.Changes(2, 5, 5), "a pick outside the options is no change");
    }

    private static void SelectorSources(string scripts)
    {
        string sel = Read(scripts, "Core/GameUi/InfoBox.Selector.cs");
        string drop = Read(scripts, "Core/GameUi/SelectorDrop.cs");
        string list = Read(scripts, "Core/GameUi/SelectorList.cs");
        string box = Read(scripts, "Core/GameUi/InfoBox.cs");
        string keep = Read(scripts, "Core/GameUi/InfoBox.Keep.cs");
        string shell = Read(scripts, "Core/GameUi/AppShell.cs");
        string interior = Read(scripts, "Interiors/InteriorTab.cs");
        string loyalty = Read(scripts, "Loyalty/LoyaltyTab.cs");
        if (sel == null || drop == null || list == null || box == null || keep == null || shell == null || interior == null || loyalty == null)
        {
            Check(false, "the selector's sources are not where they were (InfoBox.Selector.cs, SelectorDrop.cs, SelectorList.cs, InfoBox.cs, InfoBox.Keep.cs, AppShell.cs, InteriorTab.cs, LoyaltyTab.cs)");
            return;
        }

        // The live copy keeps the game's script, its search field and its list: only the arrow-only fallback takes them apart.
        string prep = Body(sel, "private void PrepareSelector()");
        string arrowsOnly = Body(sel, "private static bool ArrowsOnly(GameObject selector)");
        Check(prep != null && prep.Contains("SelectorDrop.Fits(_selector") && prep.Contains("SelectorDrop.Prepare(_selector)")
              && !Regex.IsMatch(prep, @"DestroyImmediate\((field|options|arrow|open|script)") && !prep.Contains("\"OptionsPanel\""),
            "the box's selector is prepared live when the game's drop-down fits: its script, search field and list are kept");
        Check(arrowsOnly != null && arrowsOnly.Contains("DestroyImmediate(field)") && arrowsOnly.Contains("\"OptionsPanel\"")
              && Regex.Matches(sel + box + drop, @"DestroyImmediate\(field\)").Count == 1 && !Regex.IsMatch(drop, @"\bDestroy(Immediate)?\("),
            "only the arrow-only fallback takes the search field and the list away; the live drop-down destroys nothing of the game's");
        foreach ((string name, string text) in new[] { ("AppShell", shell), ("InteriorTab", interior), ("LoyaltyTab", loyalty) })
        {
            Check(Regex.IsMatch(text, @"StripGameScripts\([^;]*InfoBox\.Keeps\(script, "),
                name + " keeps the scripts of the white box's selector when it takes the game's scripts off its copy");
        }
        Check(Regex.IsMatch(box, @"box\.PrepareSelector\(\);[^\n]*\n\s*UiClone\.KeepOnly\(whiteBox, ""Background""\);"),
            "the selector is checked before the rest of the white box is destroyed: a reference out of it is still seen as one");

        // The arrows are the mod's again after every time the game wires its own (wrapping) ones: after each SetOptions and on each pick.
        var feeds = Regex.Matches(drop, @"_dropdown\.SetOptions\(");
        bool rearmed = feeds.Count >= 2;
        foreach (Match m in feeds)
        {
            int end = drop.IndexOf("\n        }\n", m.Index, StringComparison.Ordinal);
            rearmed &= end > 0 && drop.Substring(m.Index, end - m.Index).Contains("Arrows();");
        }
        Check(rearmed, "every SetOptions of the selector is followed by the mod's arrows in the same method (" + feeds.Count + " calls)");
        string picked = Body(drop, "private void Picked(int i)");
        Check(picked != null && Regex.IsMatch(picked, @"^private void Picked\(int i\)\s*\{\s*Arrows\(\);"),
            "a pick from the list (the game's SelectOption, which wires its arrows again) gives the mod's arrows back first of all");
        string arrows = Body(drop, "private void Arrows()");
        string grey = Body(drop, "private void Grey()");
        Check(arrows != null && arrows.Contains("InfoBox.Hook(_leftArrow") && arrows.Contains("InfoBox.Hook(_rightArrow") && arrows.Contains("Grey();")
              && grey != null && grey.Contains("SelectorRules.CanBack(") && grey.Contains("SelectorRules.CanOn("),
            "the mod's arrows step without wrapping and go grey at either end (SelectorRules)");
        string step = Body(drop, "private void Step(int by)");
        Check(step != null && step.Contains("SelectorRules.Step(_at, by, _count)") && !step.Contains("SelectOption("),
            "an arrow steps by the mod's rule and feeds the game's drop-down, never through its wrapping SelectOption");
        Check(picked != null && picked.Contains("SelectorRules.Changes(_at, i, _count)") && picked.Contains("_closing"),
            "a pick calls the page only for another option, and never while the mod itself closes the list");

        // Every call into the game's class is behind the guard; the box itself never touches it.
        var safe = new List<(int From, int To)>();
        foreach (Match m in Regex.Matches(drop, @"UiClone\.Safe\(\(\) =>\s*\{"))
        {
            int open = m.Index + m.Length - 1, depth = 0, i = open;
            for (; i < drop.Length; i++)
            {
                depth += drop[i] == '{' ? 1 : drop[i] == '}' ? -1 : 0;
                if (depth == 0)
                {
                    break;
                }
            }
            safe.Add((open, i));
        }
        var outside = new List<string>();
        int calls = 0;
        foreach (Match m in Regex.Matches(drop, @"\b_?dropdown\.\w+|global::UI\.Elements\.\w+[.>]"))
        {
            calls++;
            bool inside = false;
            foreach ((int from, int to) in safe)
            {
                inside |= m.Index > from && m.Index < to;
            }
            if (!inside)
            {
                outside.Add(m.Value + " at line " + (drop.Substring(0, m.Index).Split('\n').Length));
            }
        }
        Check(calls >= 8 && outside.Count == 0, "every call of SelectorDrop into the game's drop-down is inside UiClone.Safe (" + calls + " calls"
                                                + (outside.Count > 0 ? "; not: " + string.Join(", ", outside) : string.Empty) + ")");
        Check(!sel.Contains("UI.Elements") && !box.Contains("UI.Elements.Dropdown"), "the box reaches the game's drop-down only through SelectorDrop");
        Check(Regex.IsMatch(drop, @"\.AddListener\(i => UiClone\.Safe\(\(\) => Picked\(i\)\)\)") && Regex.IsMatch(drop, @"\.AddListener\(\(\) => UiClone\.Safe\(Middle\)\)"),
            "the listeners the selector hands the game's drop-down run behind the guard");

        // The arrow-only selector stays, said once.
        string selector = Body(sel, "public bool Selector(int count, int index, Func<int, string> text, Action<int> changed, Transform parent)");
        Check(selector != null && selector.Contains("drop.Set(count, at, text, changed)") && selector.Contains("ArrowsOnly(row)") && selector.Contains("Arrows(row, count, at, text, changed)"),
            "a selector whose drop-down cannot be fed is the arrow-only selector, as before");
        Check(prep != null && prep.Contains("ArrowsOnly(_selector)") && prep.Contains("UiClone.Fallback(") && arrowsOnly != null && arrowsOnly.Contains("StripGameScripts("),
            "a game whose drop-down is not as expected keeps the arrow-only selector; without even its arrows, choices are buttons");
        Check(Regex.IsMatch(drop, @"if \(!Off\)\s*\{\s*Off = true;\s*UiClone\.Fallback\("), "a drop-down that does not fit or throws is said once in Player.log, and every selector after it has arrows only");

        // Built once a page, closed with its page, never left open behind the app, nothing a frame.
        string set = Body(drop, "internal bool Set(int count, int at, Func<int, string> text, Action<int> changed)") ?? string.Empty;
        Check(Regex.Matches(drop, @"SelectorRules\.Options\(").Count == 1 && set.Contains("SelectorRules.Options(count, text, _written)"),
            "the options are written once, when the page writes the selector");
        int written = set.IndexOf("SelectorRules.Options(count, text, _written)", StringComparison.Ordinal);
        int swapped = set.IndexOf("_options.AddRange(_written)", StringComparison.Ordinal);
        Check(written > 0 && swapped > written && set.IndexOf("_options.Clear()", StringComparison.Ordinal) > written && set.IndexOf("_at = at", StringComparison.Ordinal) > written
              && set.IndexOf("UiClone.Safe(", StringComparison.Ordinal) > swapped && !Regex.IsMatch(drop, @"SelectorRules\.Options\([^)]*_options\)"),
            "a page's words are written into a list of their own first: one that throws leaves the game's list and choice as they were");
        Check(Regex.IsMatch(keep, @"template == _selector\)[^}]*SelectorDrop\.Close\(part\)"), "a selector laid aside with its page closes its open list first, while still awake");
        string off = Body(drop, "private void OnDisable()");
        Check(off != null && off.Contains("currentDropdown = null") && !off.Contains("SetActive") && !off.Contains("HideOptions"),
            "a selector switched off with its app lets go of the game's current drop-down without switching objects while the engine does");
        Check(Regex.IsMatch(drop, @"StartCoroutine\(Guard\.Routine\(Shut\(\)\)\)"), "a list left open behind a closed app is closed the frame the app shows again, behind the guard");
        Check(list.Contains("overrideSorting = true") && drop.Contains("AddComponent<GraphicRaycaster>()") && drop.Contains("optionsPanelRect"),
            "the open list has a canvas of its own over the box's masks, which takes the pointer");
        Check(!Regex.IsMatch(drop + sel + list, @"\bvoid (Update|LateUpdate|FixedUpdate|OnGUI)\("), "the selector has nothing that runs every frame");

        // A search typed and left with a click elsewhere stays in the game's field; emptied by the next SetOptions, the game
        // shows the list again and takes the keys a frame later. It is emptied and that showing stopped before anything else.
        string close = Body(drop, "private void Close()");
        Check(close != null && close.Contains("!string.IsNullOrEmpty(_field.text)")
              && Regex.IsMatch(close, @"if \(typed\)\s*\{(\s*//[^\n]*)*\s*_dropdown\.ResetSearch\(\);\s*_dropdown\.StopAllCoroutines\(\);")
              && close.Contains("UiClone.Deselect(transform)") && Regex.IsMatch(close, @"_dropdown\.SelectedOptionIndex != _at\)\s*\{\s*_dropdown\.SetOptions\(_options, false, _at\)"),
            "a search left in the field is emptied when the selector closes, the list it would show again stopped, the keys let go, and the header kept on the page's choice");
        Check(step != null && Regex.IsMatch(step, @"return;\s*\}\s*Close\(\);[^\n]*\n\s*bool fed")
              && Regex.IsMatch(Body(drop, "internal bool Set(int count, int at, Func<int, string> text, Action<int> changed)") ?? string.Empty, @"\{\s*Close\(\);"),
            "an arrow and a new page close the list and any search left in it before the game's SetOptions empties it");
        Check(step != null && Regex.IsMatch(step, @"_at = to;\s*Arrows\(\);"), "an arrow's new choice is kept before its arrows are greyed");
        Check(drop.Contains("_scroll.onValueChanged.AddListener(_scrolled)") && drop.Contains("_scroll.onValueChanged.RemoveListener(_scrolled)") && drop.Contains("_scrolled = v => UiClone.Safe(Scrolled)")
              && Regex.IsMatch(list, @"Drop\.Watch\(\)") && Regex.IsMatch(list, @"private void OnDisable\(\)[^}]*Drop\.Unwatch\(\)") && (close ?? string.Empty).Contains("Unwatch();"),
            "an open list closes when the scroll it stands in moves, watched only while it is open, behind the guard");

        // The template is a copy of the live app: what was typed there, and its arrows as the game left them, come with it.
        string ready = Body(drop, "internal static bool Prepare(GameObject selector)");
        Check(ready != null && ready.Contains("field.SetTextWithoutNotify(string.Empty)") && !Regex.IsMatch(ready, @"field\.text\s*="),
            "the template's search field is emptied without telling the game: words typed in the live app never open a list on a new page");
        Check(ready != null && ready.Contains("header.Find(\"LeftButton\").gameObject.SetActive(true)") && ready.Contains("header.Find(\"RightButton\").gameObject.SetActive(true)"),
            "the live selector's arrows are switched on, as the arrow-only one's are");
        string fits = Body(drop, "internal static bool Fits(GameObject selector)");
        Check(fits != null && fits.Contains("Own<TMP_InputField>(dropdown, \"selectedOptionInputField\") != field"),
            "the search field the mod empties and reads is the very one the game's drop-down searches in");

        // Opened: scrolled to the choice, which the game leaves out with a controller in; watched only when really open.
        string middle = Body(drop, "private void Middle()");
        string chosen = Body(drop, "private IEnumerator Chosen()");
        Check(middle != null && Regex.IsMatch(middle, @"if \(_list != null && _list\.isActiveAndEnabled\)\s*\{\s*Watch\(\);\s*StartCoroutine\(Guard\.Routine\(Chosen\(\)\)\);"),
            "a click on the middle watches the scroll and scrolls to the choice only when the list came on, not when it closed it");
        Check(chosen != null && Regex.IsMatch(chosen, @"yield return null;[\s\S]*UiClone\.Safe\(\(\) =>\s*\{[^}]*_scroller\.ScrollToSelectedOption\(_at\)")
              && drop.Contains("_scroller = Own<global::UI.Elements.DropdownOptionScrollerController>(_dropdown, \"optionScrollerController\")"),
            "the opened list is scrolled to the choice once it is sized, behind the guard (the game leaves it out with a controller in)");

        // A nested canvas switched off leaves its graphics to the box's canvas: the list is faded out as well.
        Check(off != null && Regex.IsMatch(off, @"currentDropdown == _dropdown\)[\s\S]*_fade\.alpha = 0f;") && drop.Contains("_fade = Own<CanvasGroup>(_dropdown, \"optionsCanvasGroup\")"),
            "a selector switched off with its list open hides the list by the game's fade too, not by its canvas alone");
    }
}
