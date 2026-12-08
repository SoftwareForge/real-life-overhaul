using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using RealLifeOverhaul.GameUi;

// The pinned apps (Core/GameUi/PhoneLayout.cs version 2, PhoneLayoutRules.View with pins): an ordered list of any
// buttons' names that leads the home screen of the HUD phone and the full menu's row alike, then the game's apps not in a
// folder, the folders, the mod's put on the home screen, other mods'. The game's apps may go in a folder. A version 1
// line's apps kept first become the pins in the order they stood; a name no button has is kept and skipped; a pinned app
// stands once and its number counts once; Move left and right stop at the ends; putting every app back is the defaults.
internal static partial class Program
{
    // The game's eight apps by their AppName, in the game's order.
    private static readonly string[] GameApps = { "Persona", "Contacts", "MyEmployees", "BizMan", "EconoView", "VoogleMaps", "MarketInsider", "Rivals" };

    private static void PhonePins()
    {
        PinDefaults();
        PinEdits();
        PinRoom();
        PinLines();
        PinUpgrades();
        PinViews();
        PinPages();
        PinTiming();
    }

    private static void PinDefaults()
    {
        var docked = PagerRules.ModOrder.Where(id => PhoneLayoutRules.DefaultOf(id) == PhoneLayoutRules.Dock).ToArray();
        var fresh = new PhoneLayout();
        Check(PhoneLayoutRules.DefaultPins.SequenceEqual(docked) && fresh.Pins.SequenceEqual(docked) && !fresh.OwnPins && fresh.Write() == PhoneLayout.Version,
            "the pins start as the two kept first, the Planner and Flare, in the mod's order, and are not written while they stay so");
        Check(PhoneLayoutRules.UsualPlace("RealLifePlanner") == PhoneLayoutRules.Home && PhoneLayoutRules.UsualPlace("RealLifeStocks") == PhoneLayoutRules.Money
              && PhoneLayoutRules.UsualPlace("Persona") == PhoneLayoutRules.Home && fresh.Place("RealLifeFlare") == PhoneLayoutRules.Home,
            "an app not pinned stands in its folder, the two pinned by default and the game's on the home screen (never Dock)");
        Check(PhoneLayoutRules.FolderOf(PhoneLayoutRules.GameItem, PhoneLayoutRules.Money) == PhoneLayoutRules.Money && PhoneLayoutRules.FolderOf(PhoneLayoutRules.OtherItem, PhoneLayoutRules.Money) == -1
              && PhoneLayoutRules.FolderOf(PhoneLayoutRules.GameItem, PhoneLayoutRules.Home) == -1,
            "a game's app put in a folder stands in it (the full menu's row opens that folder for it), another mod's never does");
    }

    // Pin, unpin, move a pin, and their refusals.
    private static void PinEdits()
    {
        var l = new PhoneLayout();
        bool pinned = l.Pin("Persona") && l.Pin("RealLifeStocks") && l.Pin("BAMP_Chat") && l.Pin("GoneMod");
        Check(pinned && l.Pins.SequenceEqual(new[] { "RealLifePlanner", "RealLifeFlare", "Persona", "RealLifeStocks", "BAMP_Chat", "GoneMod" }) && l.OwnPins
              && l.PinIndex("Persona") == 2 && l.IsPinned("BAMP_Chat") && !l.IsPinned("Contacts") && l.PinIndex(null) == -1,
            "any app is pinned last: the game's, the mod's, another mod's, a name no button has");
        Check(!l.Pin("Persona") && !l.Pin(null) && !l.Pin(string.Empty) && !l.Pin("a|b") && !l.Pin("a=b") && !l.Pin("a,b") && !l.Pin(PhoneLayout.PinsKey) && l.Pins.Count == 6,
            "a second pin of one app, no name, or a name with the line's marks is refused, nothing changed");
        Check(!l.MovePin("RealLifePlanner", -1) && !l.MovePin("GoneMod", 1) && !l.MovePin("GoneMod", 5) && !l.MovePin("Contacts", 1) && !l.MovePin("Persona", 0)
              && l.Pins.First() == "RealLifePlanner" && l.Pins.Last() == "GoneMod",
            "Move left on the first pin and Move right on the last change nothing, nor an app not pinned");
        Check(l.MovePin("Persona", -1) && l.Pins.SequenceEqual(new[] { "RealLifePlanner", "Persona", "RealLifeFlare", "RealLifeStocks", "BAMP_Chat", "GoneMod" })
              && l.MovePin("RealLifePlanner", 1) && l.Pins.SequenceEqual(new[] { "Persona", "RealLifePlanner", "RealLifeFlare", "RealLifeStocks", "BAMP_Chat", "GoneMod" })
              && l.MovePin("Persona", 99) && l.Pins.Last() == "Persona" && l.MovePin("Persona", -99) && l.Pins.First() == "Persona",
            "Move left and right swap a pin with its neighbour; a long move stops at the end");
        // A pin of an app gone is stepped over: each step passes one the player sees.
        Predicate<string> shown = name => name != "GoneMod" && name != "BAMP_Chat";
        Check(!l.MovePin("RealLifeStocks", 1, shown) && l.MovePin("RealLifeStocks", -1, shown) && l.PinIndex("RealLifeStocks") == 2 && l.PinIndex("RealLifeFlare") == 3,
            "Move right on the last pin shown is the end though gone apps' pins follow it; Move left passes the shown neighbour (" + string.Join(",", l.Pins) + ")");
        Check(l.Unpin("GoneMod") && !l.Unpin("GoneMod") && !l.Unpin("Contacts") && l.Pins.Count == 5, "a pin taken off once; an app not pinned has none to take off");
        var back = new PhoneLayout();
        Check(back.Pin("Rivals") && back.OwnPins && back.Unpin("Rivals") && !back.OwnPins && back.Write() == PhoneLayout.Version,
            "pins back as they were by default are no change: the line is the version alone again");
        var full = new PhoneLayout();
        for (int i = 0; i < PhoneLayout.MostPins + 5; i++)
        {
            full.Pin("App" + i);
        }
        Check(full.Pins.Count == PhoneLayout.MostPins && PhoneLayout.Read(full.Write()).Pins.Count == PhoneLayout.MostPins,
            "the pins hold up to " + PhoneLayout.MostPins + " names, more than the phone has apps: no limit the player meets, and a line that never grows without end");
        var moved = new PhoneLayout();
        Check(moved.Pin("RealLifeStocks") && moved.Move("RealLifeStocks", PhoneLayoutRules.Business) && !moved.IsPinned("RealLifeStocks") && moved.Place("RealLifeStocks") == PhoneLayoutRules.Business
              && moved.Move("Persona", PhoneLayoutRules.Dock) && moved.IsPinned("Persona") && moved.Place("Persona") == PhoneLayoutRules.Home && moved.Move("Persona", PhoneLayoutRules.Dock)
              && moved.Pin("MarketInsider") && moved.Move("MarketInsider", PhoneLayoutRules.Home) && !moved.IsPinned("MarketInsider") && !moved.Moved("MarketInsider"),
            "a pinned app moved into a folder or onto the home screen loses its pin; first is a pin that keeps the app's place for when it is taken off");
        var reset = PhoneLayout.Read("2|pins=Persona,RealLifeStocks|Rivals=money|RealLifeCareer=home|later=part");
        reset.Reset();
        Check(reset.Moves == 0 && reset.Kept == 0 && !reset.OwnPins && reset.Pins.SequenceEqual(PhoneLayoutRules.DefaultPins) && reset.Place("Rivals") == PhoneLayoutRules.Home
              && reset.Write() == PhoneLayout.Version,
            "putting every app back takes the pins back to the defaults and the game's apps out of their folders");
    }

    // All pins taken (names of apps gone pile up): the oldest gone one makes room; Move left and right as the list offers them.
    private static void PinRoom()
    {
        var l = new PhoneLayout();
        for (int i = 0; l.Pins.Count < PhoneLayout.MostPins; i++)
        {
            l.Pin("App" + i);
        }
        Predicate<string> shown = name => name != "App3" && name != "App9";
        Predicate<string> all = _ => true;
        Check(!l.Pin("Persona") && !l.CanPin("Persona", all) && !l.Pin("Persona", all) && !l.Pin("Persona", null) && l.Pins.Count == PhoneLayout.MostPins,
            "with every pin taken by apps on the phone, a new pin is refused (the list says so), nothing changed");
        Check(l.CanPin("Persona", shown) && l.Pin("Persona", shown) && l.Pins.Count == PhoneLayout.MostPins && l.Pins.Last() == "Persona" && !l.IsPinned("App3") && l.IsPinned("App9")
              && l.Pin("Contacts", shown) && !l.IsPinned("App9") && !l.CanPin("Rivals", shown),
            "with every pin taken, the oldest pin of an app not on the phone makes room for the new one, one each time");
        Check(!l.CanPin("Contacts", shown) && !l.CanPin("a,b", all) && !l.CanPin(null, all), "an app pinned already, or a name the line cannot hold, cannot be pinned");
        var m = PhoneLayout.Read("2|pins=Persona,GoneMod,RealLifeStocks");
        Predicate<string> here = name => name != "GoneMod";
        Check(!m.CanMovePin("Persona", -1, here) && m.CanMovePin("Persona", 1, here) && m.CanMovePin("RealLifeStocks", -1, here) && !m.CanMovePin("RealLifeStocks", 1, here)
              && !m.CanMovePin("Contacts", 1, here) && !m.CanMovePin("Persona", 0, here) && m.Pins.SequenceEqual(new[] { "Persona", "GoneMod", "RealLifeStocks" }),
            "Move left is offered on every pin shown but the first, Move right on every one but the last, asking changes nothing");
        Check(m.Pins is System.Collections.Generic.IList<string> list && list.IsReadOnly, "the pins are handed out read only: only the layout's own calls change them");
    }

    // Version 2's line: written, read back, and what this version cannot read kept.
    private static void PinLines()
    {
        const string line = "2|pins=Persona,GoneMod,RealLifeStocks|Rivals=money|RealLifeCareer=home|odd|RealLifeX=vault";
        PhoneLayout read = PhoneLayout.Read(line);
        Check(read.Pins.SequenceEqual(new[] { "Persona", "GoneMod", "RealLifeStocks" }) && read.Moves == 2 && read.Kept == 2 && read.Place("Rivals") == PhoneLayoutRules.Money
              && read.Write() == line && PhoneLayout.Read(read.Write()).Write() == line,
            "pins, a game's app in a folder, a part that is no move and a later version's folder are read and written back the same (" + read.Write() + ")");
        PhoneLayout none = PhoneLayout.Read("2|pins=");
        Check(none.Pins.Count == 0 && none.OwnPins && none.Write() == "2|pins=", "no pins at all is the player's own choice and is kept");
        PhoneLayout odd = PhoneLayout.Read("2|pins=Persona,,Persona,a=b|pins=Contacts|RealLifeStocks=dock|pins=home");
        Check(odd.Pins.SequenceEqual(new[] { "Persona", "RealLifeStocks" }) && odd.Kept == 2 && odd.Write() == "2|pins=Persona,RealLifeStocks|pins=Contacts|pins=home",
            "an empty or repeated name among the pins is dropped, a second pins part kept as it was, and \"dock\" pins the app (" + odd.Write() + ")");
        const string later = "3|pins=A|RealLifeStocks=vault|X=home";
        PhoneLayout once = PhoneLayout.Read(later);
        string written = once.Write();
        PhoneLayout twice = PhoneLayout.Read(written);
        Check(written == "2|" + later && twice.Write() == written && PhoneLayout.Read(twice.Write()).Write() == written && !twice.OwnPins && twice.Moves == 0 && twice.Place("X") == PhoneLayoutRules.Home,
            "a later version's line kept whole is never read again: its pins and moves stay its own, written back unchanged however often (" + twice.Write() + ")");
        PhoneLayout mixed = PhoneLayout.Read("2|pins=Persona|Rivals=money|3|pins=A|B=work");
        Check(mixed.Pins.Single() == "Persona" && mixed.Moves == 1 && mixed.Kept == 1 && mixed.Write() == "2|pins=Persona|Rivals=money|3|pins=A|B=work",
            "this version's parts before a later version's are read, the later version's kept from its version part on");
        PhoneLayout first = PhoneLayout.Read("2|pins=RealLifeStocks|RealLifeStocks=money");
        Check(first.Pins.Single() == "RealLifeStocks" && first.Moves == 0 && first.Place("RealLifeStocks") == PhoneLayoutRules.Money,
            "a pinned app's place is its own: it is where it goes when the pin comes off");
        // a version 1 build keeps our line whole, and on its next load reads our moves as its own and writes them first
        PhoneLayout back = PhoneLayout.Read("1|RealLifeStocks=home|2|pins=Persona|Rivals=money");
        PhoneLayout later1 = PhoneLayout.Read("1|RealLifeStocks=home|Rivals=money|RealLifeCareer=dock|2|pins=Persona");
        Check(back.Pins.SequenceEqual(new[] { "Persona" }) && back.OwnPins && back.Place("Rivals") == PhoneLayoutRules.Money && back.Place("RealLifeStocks") == PhoneLayoutRules.Home
              && back.Kept == 0 && back.Moves == 2 && back.Write() == "2|pins=Persona|RealLifeStocks=home|Rivals=money" && PhoneLayout.Read(back.Write()).Write() == back.Write()
              && later1.Pins.SequenceEqual(new[] { "Persona", "RealLifeCareer" }) && later1.Place("Rivals") == PhoneLayoutRules.Money && later1.Kept == 0,
            "our line kept by a version 1 build is read as ours again, its pins, its moves and that build's moves, and the line does not grow (" + back.Write() + ", " + later1.Write() + ")");
    }

    // Version 1's lines: the apps kept first become the pins in the order they stood, so the same apps lead.
    private static void PinUpgrades()
    {
        Check(PinsOf("1|RealLifeStocks=home").SequenceEqual(PhoneLayoutRules.DefaultPins) && PhoneLayout.Read("1|RealLifeStocks=home").Write() == "2|RealLifeStocks=home",
            "a version 1 line with no change to the dock keeps the default pins and its moves");
        Check(PinsOf("1|RealLifeStocks=dock|RealLifeBanks=dock|RealLifePlanner=life|RealLifeFlare=money").SequenceEqual(new[] { "RealLifeBanks", "RealLifeStocks" }),
            "two apps moved into the dock in place of the Planner and Flare become the pins in the order the phone showed them (the mod's)");
        PhoneLayout planner = PhoneLayout.Read("1|RealLifePlanner=home|RealLifeGuide=dock|broken|RealLifeCareer=garden");
        Check(planner.Pins.SequenceEqual(new[] { "RealLifeFlare", "RealLifeGuide" }) && planner.Moves == 0 && planner.Place("RealLifePlanner") == PhoneLayoutRules.Home
              && planner.Place("RealLifeGuide") == PhoneLayoutRules.Setup && planner.Write() == "2|pins=RealLifeFlare,RealLifeGuide|broken|RealLifeCareer=garden",
            "the Planner put on the home screen is no pin, the Guide put in the dock is, and the parts version 1 kept are kept (" + planner.Write() + ")");
        Check(PinsOf("1|RealLifePlanner=dock|RealLifeFlare=dock").SequenceEqual(PhoneLayoutRules.DefaultPins) && PinsOf("1|RealLifePlanner=life|RealLifeFlare=work").Count == 0,
            "the defaults written out are the defaults; both moved away leaves no pins");
        // As the phone showed version 1's line and as it shows version 2's: the same apps lead.
        string[] lines =
        {
            "1|RealLifeStocks=dock|RealLifeBanks=dock|RealLifePlanner=life|RealLifeFlare=money", "1|RealLifeGuide=dock|RealLifePlanner=work", "1", "1|RealLifeFlare=home|RealLifeCompany=dock",
            "1|RealLifeOwnBank=dock|RealLifeCamera=dock|RealLifePlanner=life|RealLifeFlare=life|RealLifeStocks=home"
        };
        int same = 0;
        string wrong = null;
        foreach (string v1 in lines)
        {
            string[] names = GameApps.Concat(PagerRules.ModOrder).ToArray();
            int count = names.Length;
            var kind = names.Select((n, i) => i < 8 ? PhoneLayoutRules.GameItem : PhoneLayoutRules.ModItem).ToArray();
            var oldPlace = names.Select((n, i) => i < 8 ? PhoneLayoutRules.Home : OldPlace(v1, n)).ToArray();
            var view = new int[count + PhoneLayoutRules.FolderCount];
            var members = new int[PhoneLayoutRules.FolderCount];
            int oldN = PhoneLayoutRules.View(kind, oldPlace, count, -1, true, view, members);
            int lead = Math.Min(PhoneLayoutRules.DockMost, oldPlace.Count(p => p == PhoneLayoutRules.Dock));
            string oldLead = string.Join(",", view.Take(lead).Select(i => names[i]));
            PhoneLayout upgraded = PhoneLayout.Read(v1);
            var pin = names.Select(upgraded.PinIndex).ToArray();
            var place = names.Select((n, i) => pin[i] >= 0 ? PhoneLayoutRules.Home : upgraded.Place(n)).ToArray();
            int newN = PhoneLayoutRules.View(kind, place, pin, count, -1, view, members);
            string newLead = string.Join(",", view.Take(lead).Select(i => names[i]));
            if (oldLead == newLead && oldN == newN && upgraded.Pins.Count == lead)
            {
                same++;
            }
            else
            {
                wrong ??= v1 + ": " + oldLead + " then " + newLead;
            }
        }
        Check(same == lines.Length, "the HUD phone leads with the same apps after the upgrade of " + lines.Length + " version 1 lines (" + (wrong ?? "all the same") + ")");
    }

    private static IReadOnlyList<string> PinsOf(string line) => PhoneLayout.Read(line).Pins;

    // The list on a right click, the hooks and Back.
    private static void PinSources(string scripts)
    {
        string move = Read(scripts, "Core/GameUi/PhoneMove.cs");
        string view = Read(scripts, "Core/GameUi/PhoneGridPager.View.cs");
        string items = Read(scripts, "Core/GameUi/PhoneGridPager.Items.cs");
        string keys = Read(scripts, "Core/GameUi/PhoneFolderKeys.cs");
        if (move == null || view == null || items == null || keys == null)
        {
            Check(false, "the pins' sources are not where they were");
            return;
        }
        string fill = Body(move, "private static void Fill(TravelList list)");
        Check(fill != null && fill.Contains("layout.CanMovePin(_app, -1, OnPhone)") && fill.Contains("layout.CanMovePin(_app, 1, OnPhone)") && fill.Contains("layout.CanPin(_app, OnPhone)")
              && fill.Contains("bool can = pinned || PhoneLayoutRules.CanMove(_kind, now, place);") && fill.Contains("T(\"reallife_phone_move_unpins\")") && !fill.Contains("PhoneLayoutRules.Dock"),
            "the list offers Pin, or Move left, Move right and Unpin on a pinned app; every place on a pinned app says it unpins it; no \"first\" place any more");
        string picked = Body(move, "private static void Picked(int k)");
        Check(picked != null && picked.Contains("PhoneLayoutPrefs.MovePin(app, deed == Left ? -1 : 1, OnPhone)") && picked.Contains("Again();") && picked.Contains("PhoneLayoutPrefs.Pin(app, OnPhone)")
              && picked.Contains("PhoneLayoutPrefs.Unpin(app)") && picked.Contains("\"reallife_phone_pin_cannot\"") && move.Contains("private static readonly Predicate<string> OnPhone = Shown;"),
            "a step left or right keeps the list open for the next; a pin that cannot be made says so; the buttons on the phone are asked through one delegate made once");
        Check(Body(items, "internal bool Holds(string name)") != null && Body(items, "internal int KindOf(Transform button)") != null && move.Contains("_kind = pager.KindOf(button);"),
            "the list knows what the app is (the game's, the mod's, another mod's), and which pinned names have a button on either phone");
        string first = Body(view, "private void GameFirst()");
        Check(first != null && first.Contains("if (!_strip && !_aside)") && first.Contains("AddComponent<PhoneAppPress>()") && !first.Contains("_kind[i] == PhoneLayoutRules.ModItem && !_strip"),
            "every app button of the HUD phone, the game's and other mods' too, answers a right click; the full menu's row has none (its window would be hidden)");
        Check(keys.Contains("eventData.button != PointerEventData.InputButton.Right") && keys.Contains("PhoneMove.Open(transform, Pager)"),
            "only a right click opens the list; the left click stays the button's own, so the game's apps open as before");
    }

    // Where version 1 put an app: its part, else the table.
    private static int OldPlace(string line, string id)
    {
        foreach (string part in line.Split('|').Skip(1))
        {
            if (part.StartsWith(id + "=", StringComparison.Ordinal) && PhoneLayoutRules.FromToken(part.Substring(id.Length + 1), out int place))
            {
                return place;
            }
        }
        return PhoneLayoutRules.DefaultOf(id);
    }

    // The views with pins: hand-made cases, then many grids, layouts and pins at random.
    private static void PinViews()
    {
        int g = PhoneLayoutRules.GameItem, m = PhoneLayoutRules.ModItem, o = PhoneLayoutRules.OtherItem;
        var view = new int[16];
        var members = new int[PhoneLayoutRules.FolderCount];
        // Persona, Rivals (in Money), Stocks (Money, pinned 1), Guide (Setup), Chat (another mod's, pinned 0), Career (home).
        int[] kind = { g, g, m, m, o, m };
        int[] place = { -1, PhoneLayoutRules.Money, PhoneLayoutRules.Money, PhoneLayoutRules.Setup, -1, -1 };
        int[] pin = { -1, -1, 1, -1, 0, -1 };
        int n = PhoneLayoutRules.View(kind, place, pin, 6, -1, view, members);
        Check(n == 6 && view.Take(n).SequenceEqual(new[] { 4, 2, 0, -1 - PhoneLayoutRules.Money, -1 - PhoneLayoutRules.Setup, 5 }) && members[PhoneLayoutRules.Money] == 1 && members[PhoneLayoutRules.Setup] == 1,
            "the pins lead in their order (another mod's first here), then the game's apps on the home screen, the folders, the mod's put on the home screen (" + string.Join(",", view.Take(n)) + ")");
        int inMoney = PhoneLayoutRules.View(kind, place, pin, 6, PhoneLayoutRules.Money, view, members);
        Check(inMoney == 1 && view[0] == 1, "a game's app put in a folder is on its page, not on the home screen; the pinned app of that folder is not on its page twice");
        Check(PhoneLayoutRules.View(new[] { m }, new[] { PhoneLayoutRules.Money }, new[] { 0 }, 1, -1, view, members) == 1 && view[0] == 0 && members[PhoneLayoutRules.Money] == 0,
            "a folder whose one app is pinned has no tile: the app stands once, as a pin");
        Check(PhoneLayoutRules.View(new[] { m, m }, new[] { PhoneLayoutRules.Dock, PhoneLayoutRules.Dock }, new[] { -1, -1 }, 2, -1, view, members) == 2 && view[0] == 0 && view[1] == 1,
            "with pins, an app left in version 1's dock and not pinned stands on the home screen");
        Check(PhoneLayoutRules.View(new[] { g, m }, new[] { -1, -1 }, new[] { 0 }, 2, -1, view, members) == 1 && view[0] == 0
              && PhoneLayoutRules.View(new[] { g, m }, new[] { -1, -1 }, null, 2, -1, view, members) == 2 && view[0] == 0,
            "a pins array too short holds the view to it; none is a view without pins");
        Check(PhoneLayoutRules.View(new[] { m, m, g }, new[] { -1, -1, -1 }, new[] { 3, 3, 9 }, 3, -1, view, members) == 3 && view[0] == 0 && view[1] == 1 && view[2] == 2,
            "two buttons of one name (a copy) pinned stand together in the grid's order, gaps among the pins' places closed up");
        // A pin whose button is not there: skipped, no tile left for it.
        var layout = PhoneLayout.Read("2|pins=GoneMod,RealLifeStocks,Persona");
        string[] names = { "Persona", "Contacts", "RealLifeStocks", "RealLifeGuide" };
        int[] k2 = { g, g, m, m };
        var p2 = names.Select(layout.PinIndex).ToArray();
        var pl2 = names.Select((x, i) => p2[i] >= 0 ? PhoneLayoutRules.Home : layout.Place(x)).ToArray();
        n = PhoneLayoutRules.View(k2, pl2, p2, 4, -1, view, members);
        Check(n == 4 && view[0] == 2 && view[1] == 0 && view[2] == 1 && view[3] == -1 - PhoneLayoutRules.Setup && layout.Pins.Contains("GoneMod"),
            "a pinned name no button has is skipped and kept: no tile, no gap (" + string.Join(",", view.Take(n)) + ")");
        PinRandom();
    }

    private static void PinRandom()
    {
        var random = new Random(8122026);
        string[] mods = PagerRules.ModOrder;
        string[] games = GameApps;
        int cases = 0, faults = 0;
        string first = null;
        for (int round = 0; round < 4000; round++)
        {
            var names = games.Take(random.Next(0, 9)).ToList();
            names.AddRange(mods.Where(_ => random.Next(4) > 0));
            int others = random.Next(0, 4);
            for (int i = 0; i < others; i++)
            {
                names.Add("OtherMod" + i);
            }
            var layout = new PhoneLayout();
            string[] all = games.Concat(mods).Concat(new[] { "OtherMod0", "OtherMod1", "GoneMod" }).ToArray();
            for (int step = random.Next(0, 12); step > 0; step--)
            {
                string who = all[random.Next(all.Length)];
                switch (random.Next(5))
                {
                    case 0: layout.Pin(who); break;
                    case 1: layout.Unpin(who); break;
                    case 2: layout.MovePin(who, random.Next(-3, 4)); break;
                    default: layout.Move(who, random.Next(-2, PhoneLayoutRules.FolderCount)); break;
                }
            }
            layout = PhoneLayout.Read(layout.Write());   // as the phone reads it after a restart
            int count = names.Count;
            var kind = names.Select(x => games.Contains(x) ? PhoneLayoutRules.GameItem : x.StartsWith("OtherMod", StringComparison.Ordinal) ? PhoneLayoutRules.OtherItem : PhoneLayoutRules.ModItem).ToArray();
            var pin = names.Select(layout.PinIndex).ToArray();
            bool raw = round % 2 == 0;   // half as the pager has it (a pinned app on the home screen), half with a pinned app's own place
            var place = names.Select((x, i) => (pin[i] < 0 || raw) && kind[i] != PhoneLayoutRules.OtherItem ? layout.Place(x) : PhoneLayoutRules.Home).ToArray();
            cases++;
            string fault = PinViewFault(kind, place, pin, names.ToArray());
            if (fault != null)
            {
                faults++;
                first ??= fault + " (" + string.Join(",", names) + "; " + layout.Write() + ")";
            }
        }
        Check(faults == 0, cases + " grids of the game's, the mod's and other mods' apps after up to 11 pins, moves and pin moves: every button in exactly one place, the pins first in "
                           + "their order, the game's not in a folder next in theirs, a folder's tile exactly while it has an app, other mods' last: " + faults + " wrong"
                           + (first != null ? " (first: " + first + ")" : string.Empty));
    }

    private static string PinViewFault(int[] kind, int[] place, int[] pin, string[] names)
    {
        int count = kind.Length;
        var view = new int[count + PhoneLayoutRules.FolderCount];
        var members = new int[PhoneLayoutRules.FolderCount];
        var seen = new int[count];
        int n = PhoneLayoutRules.View(kind, place, pin, count, -1, view, members);
        var pinned = Enumerable.Range(0, count).Where(i => pin[i] >= 0).OrderBy(i => pin[i]).ThenBy(i => i).ToArray();
        for (int j = 0; j < pinned.Length; j++)
        {
            if (j >= n || view[j] != pinned[j])
            {
                return names[pinned[j]] + " (pinned " + pin[pinned[j]] + ") not at " + j;
            }
        }
        // After the pins: the game's at home in order, the folders' tiles, the mod's at home, other mods'.
        int stage = 0, lastGame = -1;
        for (int j = pinned.Length; j < n; j++)
        {
            int e = view[j];
            int at = e < 0 ? 1 : kind[e] == PhoneLayoutRules.GameItem ? 0 : kind[e] == PhoneLayoutRules.ModItem ? 2 : 3;
            if (at < stage)
            {
                return (e < 0 ? "folder tile " + (-1 - e) : names[e]) + " out of its group";
            }
            stage = at;
            if (e < 0)
            {
                if (members[-1 - e] == 0)
                {
                    return "an empty folder's tile";
                }
                continue;
            }
            if (pin[e] >= 0 || PhoneLayoutRules.FolderOf(kind[e], place[e]) >= 0)
            {
                return names[e] + " on the home screen though pinned or in a folder";
            }
            if (kind[e] == PhoneLayoutRules.GameItem && e <= lastGame)
            {
                return "the game's " + names[e] + " out of order";
            }
            lastGame = kind[e] == PhoneLayoutRules.GameItem ? e : lastGame;
        }
        for (int j = 0; j < n; j++)
        {
            if (view[j] >= 0)
            {
                seen[view[j]]++;
            }
        }
        int[] home = view.Take(n).ToArray();
        for (int f = 0; f < PhoneLayoutRules.FolderCount; f++)
        {
            bool tile = home.Contains(-1 - f);
            if (tile != members[f] > 0)
            {
                return "folder " + f + " has " + members[f] + " apps and " + (tile ? "a" : "no") + " tile";
            }
            int fm = PhoneLayoutRules.View(kind, place, pin, count, f, view, new int[PhoneLayoutRules.FolderCount]);
            if (fm != members[f])
            {
                return "folder " + f + "'s page holds " + fm + " of " + members[f];
            }
            for (int j = 0; j < fm; j++)
            {
                if (pin[view[j]] >= 0 || PhoneLayoutRules.FolderOf(kind[view[j]], place[view[j]]) != f)
                {
                    return "folder " + f + "'s page has " + names[view[j]];
                }
                seen[view[j]]++;
            }
        }
        for (int i = 0; i < count; i++)
        {
            if (seen[i] != 1)
            {
                return names[i] + " is in " + seen[i] + " places";
            }
        }
        return null;
    }

    // Pins past the first page: page 1 still ends with the More apps button and nothing is lost.
    private static void PinPages()
    {
        int faults = 0;
        string first = null;
        foreach (int tiles in new[] { PagerRules.PhoneTiles, 13 })
        {
            foreach (int pins in new[] { tiles - 1, tiles, tiles + 1, 2 * tiles })
            {
                int count = pins + 10;
                var kind = Enumerable.Range(0, count).Select(i => i < 8 ? PhoneLayoutRules.GameItem : PhoneLayoutRules.ModItem).ToArray();
                var place = Enumerable.Range(0, count).Select(i => i < 8 ? PhoneLayoutRules.Home : PhoneLayoutRules.Money).ToArray();
                var pin = Enumerable.Range(0, count).Select(i => i < pins ? pins - 1 - i : -1).ToArray();
                var view = new int[count + PhoneLayoutRules.FolderCount];
                int n = PhoneLayoutRules.View(kind, place, pin, count, -1, view, new int[PhoneLayoutRules.FolderCount]);
                int held = PhoneLayoutRules.ItemTiles(tiles != PagerRules.PhoneTiles, tiles, false);
                int pages = PagerRules.Pages(n, held), sum = 0;
                for (int p = 0; p < pages; p++)
                {
                    sum += PagerRules.PageSize(p, n, held);
                }
                bool ok = sum == n && (pages == 1 || PagerRules.PageSize(0, n, held) == held - 1 && PhoneLayoutRules.MoreTile(tiles != PagerRules.PhoneTiles, tiles) == tiles - 1)
                          && view.Take(Math.Min(pins, n)).SequenceEqual(Enumerable.Range(0, pins).Select(i => pins - 1 - i).Take(Math.Min(pins, n)));
                if (!ok)
                {
                    faults++;
                    first ??= pins + " pins on " + tiles + " tiles: " + n + " items on " + pages + " pages, " + sum + " placed";
                }
            }
        }
        Check(faults == 0, "with as many pins as page 1 holds and more, on the HUD phone and a row of 13: page 1 ends with the More apps button, the pins run on to page 2, "
                           + "nothing is lost (" + (first ?? "all held") + ")");
    }

    private static void PinTiming()
    {
        int count = 40;
        var kind = new int[count];
        var place = new int[count];
        var pin = new int[count];
        var badge = new int[count];
        for (int i = 0; i < count; i++)
        {
            badge[i] = i % 3;
            kind[i] = i < 8 ? PhoneLayoutRules.GameItem : i < 37 ? PhoneLayoutRules.ModItem : PhoneLayoutRules.OtherItem;
            place[i] = kind[i] == PhoneLayoutRules.ModItem ? PhoneLayoutRules.UsualPlace(PagerRules.ModOrder[(i - 8) % PagerRules.ModOrder.Length]) : PhoneLayoutRules.Home;
            pin[i] = i % 4 == 0 ? count - i : -1;   // ten pinned, in an order of their own
        }
        var view = new int[count + PhoneLayoutRules.FolderCount];
        var members = new int[PhoneLayoutRules.FolderCount];
        var sums = new int[PhoneLayoutRules.FolderCount];
        PinPass(kind, place, pin, badge, view, members, sums, 1000);   // warmed
        var clock = new Stopwatch();
        long before = GC.GetAllocatedBytesForCurrentThread();
        clock.Start();
        int sum = PinPass(kind, place, pin, badge, view, members, sums, 20000);
        clock.Stop();
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        double each = clock.Elapsed.TotalMilliseconds / 20000.0;
        Check(sum > 0 && each < 0.03 && bytes == 0, "the home screen with ten pins, a folder and the badges of 40 buttons in " + each.ToString("0.00000") + " ms (wanted under 0.03), "
                                                    + bytes + " bytes over 20,000 passes (wanted none)");
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static int PinPass(int[] kind, int[] place, int[] pin, int[] badge, int[] view, int[] members, int[] sums, int times)
    {
        int sum = 0;
        for (int t = 0; t < times; t++)
        {
            sum += PhoneLayoutRules.View(kind, place, pin, kind.Length, -1, view, members);
            sum += PhoneLayoutRules.View(kind, place, pin, kind.Length, t % PhoneLayoutRules.FolderCount, view, members);
            PhoneLayoutRules.FolderBadges(kind, place, pin, badge, kind.Length, sums);
        }
        return sum;
    }
}
