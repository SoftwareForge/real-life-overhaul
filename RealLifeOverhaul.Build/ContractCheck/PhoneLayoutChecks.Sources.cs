using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using RealLifeOverhaul.GameUi;

// The phone layout's sources and texts (PhoneLayoutChecks.cs): the pager lays out its folders on its events only, the
// option off is the plain pages, the cancel key is taken only while a folder is open, the Banks app is one app, and the
// texts are in the three languages.
internal static partial class Program
{
    private static void PhoneSources(string scripts)
    {
        string pager = PagerSource(scripts);
        string folders = Read(scripts, "Core/GameUi/PhoneFolders.cs");
        string keys = Read(scripts, "Core/GameUi/PhoneFolderKeys.cs");
        string move = Read(scripts, "Core/GameUi/PhoneMove.cs");
        string store = Read(scripts, "Core/GameUi/PhoneLayoutPrefs.cs");
        string banks = Read(scripts, "Economy/Banking/BankApps/BanksDirector.cs");
        string bankApp = Read(scripts, "Economy/Banking/BankApps/BankApp.cs");
        string mod = Read(scripts, "Core/RealLifeOverhaulMod.cs");
        string settings = Read(scripts, "Core/Settings.cs");
        if (pager == null || folders == null || keys == null || move == null || store == null || banks == null || bankApp == null || mod == null || settings == null)
        {
            Check(false, "the phone's folders' sources are not where they were");
            return;
        }
        string view = Body(pager, "private void View()");
        Check(view != null && view.Contains("_foldered = FoldersWanted && !_noFolders") && view.Contains("if (!_foldered)") && view.Contains("_folders.Destroy();")
              && view.Contains("_items.Add(_apps[i]);") && view.Contains("PhoneLayoutRules.View(_kind, _place, _pin, count, _open, _view, _members)")
              && view.Contains("_pin[i] = layout.PinIndex(name);") && view.Contains("_place[i] = _pin[i] < 0 && moves ? layout.Place(name) : PhoneLayoutRules.Home;"),
            "the pages are the rules' view, the pins first on both phones and the game's apps where the layout puts them: with the option off (or no room) every button as before "
            + "and nothing of the folders left on the grid");
        Check(pager.Contains("private bool FoldersWanted => PhoneLayoutPrefs.On && PhoneLayoutRules.FoldersFit(_strip, Tiles);"), "folders only with the option on and room for them");
        string apply = Body(pager, "private void Apply()");
        Check(Body(pager, "public void Refresh()")?.Contains("Pages = PagerRules.Pages(_items.Count, ItemTiles)") == true && apply != null
              && apply.Contains("PhoneLayoutRules.Gaps(onPage, ItemTiles, Pages)") && apply.Contains("ShowGaps(gaps, hiding == 1);") && apply.Contains("Order(gaps);"),
            "the pages come from the view and its tiles, a short page is filled with empty tiles on every view");
        string order = Body(pager, "private void Order(int gaps)");
        Check(order != null && order.Contains("if (inOrder)") && order.Contains("SetAsLastSibling()") && order.IndexOf("_folders.BackTile", StringComparison.Ordinal) < order.IndexOf("_items[j]", StringComparison.Ordinal)
              && order.IndexOf("_items[j]", StringComparison.Ordinal) < order.IndexOf("Gap(g)", StringComparison.Ordinal) && order.IndexOf("Gap(g)", StringComparison.Ordinal) < order.IndexOf("_sorted.Add(_more)", StringComparison.Ordinal),
            "the grid's children are put in the view's order (the Back tile, the items, the empty tiles, then the More apps button) and moved only when not in it");
        string collect = Body(pager, "private void Collect()");
        Check(collect != null && collect.Contains("child.GetComponent<PhoneTile>() != null"), "the pager's own tiles are never counted as apps");
        Check(Body(pager, "private void StepAside()")?.Contains("DropFolders();") == true && Body(pager, "private void StepAside()")?.Contains("DropTiles();") == true
              && Body(pager, "private void OnDestroy()")?.Contains("PhoneLayoutPrefs.Changed -= _onLayout;") == true
              && Body(pager, "private void HearLayout()")?.Contains("PhoneLayoutPrefs.Changed += _onLayout;") == true,
            "stepping aside or going takes every tile of the folders away, and the layout's word is heard once and let go");
        Check(Body(pager, "private void Keys()")?.Contains("bool want = !_strip && _open >= 0 && !_aside;") == true, "the cancel key is heard only on the HUD phone, only while a folder is open");
        Check(Body(pager, "private void PaintFolders()")?.Contains("PhoneLayoutRules.FolderBadges(_kind, _place, _pin, _badge, count, _sums)") == true
              && Body(pager, "private void PaintFolders()")?.Contains("_kind[i] == PhoneLayoutRules.ModItem || _kind[i] == PhoneLayoutRules.GameItem ? BadgeCount(_apps[i]) : 0") == true
              && Body(pager, "private void Paint()")?.Contains("BadgeUp(_items[i])") == true,
            "each folder's badge is its apps' numbers added up, and the More apps button counts the items on other pages, folders too");
        Check(!Regex.IsMatch(folders + move + store, @"\bvoid (Update|LateUpdate|FixedUpdate)\("), "the folders' tiles, the move list and the layout run nothing per frame");
        Check(folders.Contains("UiClone.StripGameScripts(copy, PhoneGridPager.KeptOnMore)") && folders.Contains("copy.AddComponent<PhoneTile>()") && folders.Contains("AppIconPainter.Paint(")
              && folders.Contains("image.raycastTarget = false;") && folders.Contains("PhoneLayoutRules.MiniMost"),
            "a folder's tile is a copy of the game's app button without what makes it an app, with a painted tile and the small pictures of its apps");
        Check(keys.Contains("[DefaultExecutionOrder(-31000)]") && keys.Contains("PlayerAction.Cancel.Reset();") && keys.Contains("Guard.Fail(FrameGuard, e, this)")
              && keys.Contains("using var hotSpot = HotSpots.Time(HotUpdate);") && keys.Contains("TravelList.AnyOpen") && keys.Contains("HudConfirm.isOpen")
              && keys.Contains("eventData.button != PointerEventData.InputButton.Right"),
            "the cancel key is taken before the game's own handling, only when nothing else would take it, behind the guard; the move list opens on a right click only");
        Check(move.Contains("new DeskList(") && move.Contains("PhoneLayoutRules.CanMove(_kind, now, place)") && move.Contains("PhoneLayoutPrefs.Move(app, deed)"),
            "the move list is the game's own list window, and offers only the moves the rules allow");
        Check(store.Contains("\"reallife.phone.layout\"") && store.Contains("PlayerPrefs.GetString(Pref") && store.Contains("PlayerPrefs.SetString(Pref") && !store.Contains("SaveGameManager") && !store.Contains("modData"),
            "the layout is kept on this computer with the game's settings, never in the save and never sent to anyone (Going Public: each player's own)");
        Check(settings.Contains("public const string PhoneFoldersId = \"phone_folders\";") && settings.Contains("public static bool PhoneFolders = true;")
              && settings.Contains("PhoneFolders = Bool(modId, PhoneFoldersId, PhoneFolders);") && mod.Contains("GameUi.PhoneLayoutPrefs.Tell();"),
            "the option App folders on the phone is on by default, read with the others, and lays the phones out again at once when switched");
        Check(banks.Contains("public const string AppId = \"RealLifeBanks\";") && !banks.Contains("AppIdPrefix") && Regex.Matches(banks, @"PhoneApp\.Install\(").Count == 1
              && banks.Contains("_view?.Offer(_banks);") && bankApp.Contains("private void Which(InfoBox box)") && bankApp.Contains("box.Selector(_banks.Count, _at,"),
            "the three banks are one Banks app, the bank picked with the game's own selector on its page");
    }

    private static void PhoneTexts(string scripts, string locales)
    {
        var used = new List<string>();
        foreach (string name in new[] { "Core/GameUi/PhoneLayoutRules.cs", "Core/GameUi/PhoneFolders.cs", "Core/GameUi/PhoneMove.cs", "Core/GameUi/PhoneMove.Tests.cs", "Economy/Banking/BankApps/BanksDirector.cs" })
        {
            string text = Read(scripts, name) ?? string.Empty;
            used.AddRange(Regex.Matches(text, @"""(reallife_(?:phone|banks)_[a-z_]+)""").Select(m => m.Groups[1].Value));
        }
        used = used.Distinct().ToList();
        Check(used.Count >= 20, "the folders' texts are named in the code (" + used.Count + ")");
        var notices = new[] { "reallife_phone_move_cannot", "reallife_phone_moved", "reallife_phone_layout_reset_done", "reallife_phone_test_pass", "reallife_phone_test_fail",
                              "reallife_phone_test_none", "reallife_phone_test_off", "reallife_phone_test_opened", "reallife_phone_test_empty", "reallife_phone_pinned",
                              "reallife_phone_unpinned", "reallife_phone_pin_cannot", "reallife_phone_unpinned_other" };
        foreach (string lang in new[] { "en", "pt", "zh-cn" })
        {
            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(locales, lang + ".json"))))
            {
                var missing = used.Concat(new[] { "reallife_phone_folders", "reallife_opt_tip_phone_folders", "reallife_phone_layout_reset", "reallife_phone_test_check",
                                                  "reallife_phone_test_folder", "reallife_meta_title_phonefolders", "reallife_guide_phonefolders_about", "reallife_guide_phonefolders" })
                    .Where(k => !doc.RootElement.TryGetProperty(k, out JsonElement v) || string.IsNullOrWhiteSpace(v.GetString())).Distinct().ToList();
                Check(missing.Count == 0, "every text of the folders is in " + lang + ".json (missing: " + string.Join(", ", missing) + ")");
                if (lang == "en")
                {
                    var tooLong = notices.Where(k => doc.RootElement.TryGetProperty(k, out JsonElement v) && v.GetString().Length > 240).ToList();
                    Check(tooLong.Count == 0, "every notice of the folders is at most 240 characters (" + string.Join(", ", tooLong) + ")");
                }
                bool guide = doc.RootElement.TryGetProperty("reallife_guide_phonefolders", out JsonElement page) && page.GetString().Contains("{phone_dock}");
                Check(guide, "the Guide's page in " + lang + ".json fills the number pinned at first from the code ({phone_dock})");
                string folderWord = lang == "en" ? "folders" : lang == "pt" ? "pastas" : "文件夹";
                bool told = false;
                foreach (JsonProperty row in doc.RootElement.EnumerateObject())
                {
                    if (row.Name.StartsWith("reallife_changes_", StringComparison.Ordinal) && !row.Name.EndsWith("_title", StringComparison.Ordinal) && row.Value.ValueKind == JsonValueKind.String)
                    {
                        string said = row.Value.GetString();
                        told |= said.Contains(folderWord) && (said.Contains("Banks") || said.Contains("Bancos") || said.Contains("银行应用"));
                    }
                }
                Check(told, "What's new in " + lang + ".json tells of the folders and the one Banks app");
            }
        }
        string features = Read(scripts, "Meta/FeatureList.cs") ?? string.Empty;
        Check(features.Contains(".Fact(\"phone_dock\", () => Whole(GameUi.PhoneLayoutRules.DefaultPins.Length))") && features.Contains(".Owns(Settings.PhoneFoldersId)"),
            "the folders are a feature of the options page with its Guide page, the number pinned at first filled from the code");
    }
}
