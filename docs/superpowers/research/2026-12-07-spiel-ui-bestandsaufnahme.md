# Bestandsaufnahme: RLO im Spiel-UI-Modus vs. im Kit (RLO-Oberfläche)

Stand: 2026-12-07, Branch `feature/ui-cards` (Commit `1b4359d57`). Reine Code-/Doku-Lektüre, nichts im Spiel ausprobiert.

Kennzeichnung der Aussagen:
- **[V]** verifiziert: im Code gelesen
- **[D]** steht so in der Repo-Doku (`docs/…`, `RealLifeOverhaul.Build/docs/game-ui.md`) oder in einem Code-Kommentar, das Verhalten selbst habe ich aber nicht nachgeprüft
- **[I]** abgeleitet oder geschätzt

Pfade sind relativ zu `Assets/Mods/RealLifeOverhaul/Scripts/`, außer sie beginnen mit `docs/` oder `RealLifeOverhaul.Build/`.

---

## 1) Kurzfazit

Der Spiel-UI-Modus ist kein Notbehelf. Er ist eine vollständige zweite Ebene, und auf ihr steht schon jetzt fast alles. **[V]**
- Jede der 36 Mod-Apps wird immer zuerst in Spieloptik gebaut. Grundlage ist `PhoneAppDef.Build`: ein schlafender Klon der Spiel-App MyEmployees (`Core/GameUi/AppShell`) mit weißer Box links und Tabelle rechts.
- Das Kit legt sich nur darüber, wenn es eingeschaltet ist (`PhoneAppDef.Kit`, `UiShell.Face`).
- Die Spielbildschirme selbst (BizMan, My Employees, Contacts, HUD …) bleiben im Spiel-UI-Modus vanilla. RLO hängt dort gezielt Teile an: in BizMan die Tabs Interior und Loyalty sowie den Departures-Button, in My Employees die Massenaktion „Give a raise“, außerdem Bedürfnisbalken, Weltpanels und Listenfenster.

Wirklich nur im Kit gibt es eine überschaubare Reihe von Funktionen **[V/D]**:
- die Preisstrategie von Pricing-Manager-Plänen und „Reset to yesterday“
- den Supplier-Link und -Button auf BizMans Lieferseite
- die Verderb-Spalte „Spoils in“ der Lagerseite
- das Planen neuer Partys und Staff Events
- die Zusatzwerkzeuge in Designer und Build Mode
- die Zusatzfakten der Item-Overlays
- „Up next“ im Kit-Handy und die Größe und Lage der Bedürfnisbalken

Der vom Besitzer gemeldete Lieferungs-Button ist mit hoher Wahrscheinlichkeit der **Departures-Button** (`Economy/Logistics/TripsPage.cs`). Er öffnet sein Listenfenster auf dem HUD-Canvas, und den blendet das Spiel aus, solange das Vollmenü offen ist. Das Fenster geht also unsichtbar auf. Andere Features schließen deshalb vorher das Vollmenü; TripsPage tut das nicht.

Die Kit-Fenster wachsen bei 21:9 auf etwa 86 % der Bildschirmbreite (rund 3300 px bei 3840×1600). Die Obergrenze von 2240 Kit-px greift erst ab etwa 2,41:1. Die Seiten teilen sich in zwei Hälften und dehnen sich einfach. Das erklärt lange Mauswege, etwa zwischen den Stepper-Spalten ganz rechts und den Aktionsknöpfen links.

Für die Entscheidung heißt das [I]:
- **B** (Spiel-UI komplett machen) baut auf einer vorhandenen, umfangreichen Schicht auf (`Core/GameUi`). Die Lücken sind aufzählbar, etwa ein Dutzend.
- **C** ist strukturell schon da: Kit pro Bildschirm abschaltbar, Mod-Apps doppelt vorhanden.
- **A** behält die Breitbild- und Mausweg-Probleme des Kits und verschiebt die Arbeit nur.

---

## 2) Mechanismus

### 2.1 Die Option hinter dem Tip-Text
- `Locales/en.json:28026`: `"reallife_opt_tip_ui_interface"`; das Label ist `"reallife_ui_enabled": "RLO interface"` (:28025). **[V]**
- `Core/Settings.cs:278` legt `UiInterfaceId = "ui_interface"` fest, :741 den Standard `UiInterface = false`, :1271 liest den Wert. Der Toggle steht in `Core/RealLifeOverhaulMod.cs:1169`. **[V]**
- Einmalige Zwangsabschaltung in 1.0.3: `Core/UiOffRules.SwitchOffOnce`, aufgerufen aus `Settings.cs:1577`. **[V]**
- Optionsbaum: `Meta/OptionsTree.cs:450` sagt, dass `ui_interface` `living_population` braucht. `ui_motion`, `ui_needs_size` und `ui_needs_place` hängen an `ui_interface`. **[V]**

### 2.2 Globaler Schalter plus ein Schalter pro Bildschirm
Es ist **beides**: ein globaler Schalter und darunter ein Schalter für jeden Bildschirm. **[V]**
- **Global:** `Ui/UiDirector.cs:66`: `Wanted => Settings.LivingPopulation && Settings.UiInterface`, und :78: `On => Wanted && !Stopped`. `Stopped` ist wahr, wenn der Guard das Kit nach Fehlern abgeschaltet hat oder Spielmember fehlen. Wer eine Kit-Seite zeichnet, fragt `UiDirector.On`.
- **Pro Bildschirm:** `Ui/UiScreenSwitches.cs`. Die Option heißt `ui_screen_<id>`, ist standardmäßig an und braucht `ui_interface`. Die Schalter stehen in 22 Optionsabschnitten (`Sections`; `OptionsTree.cs:592-606` hängt sie unter „RLO interface: …“ ein). `On(screenId)` (:68) ist falsch, wenn der Schalter aus ist **oder** der `UiBreaker` des Bildschirms ausgelöst hat (Fehler an einem fremden Mod-Teil; dann bleibt für die Sitzung der Spielbildschirm).
- **Pro Kit-Stück:** `UiDirector` führt 27 Kit-Teile (`Kit`-Konstanten, `MakePieces`). Ein Fehler nimmt nur dieses eine Teil zurück, und es gibt den Hinweis „… shows as the game's own for now“.
- **„Classic“-Notausgang pro Bildschirm**, der bis zum Schließen gilt:
  - BizMan: `BizManKit.Classic()` aus `BizManScreen.Press.cs:363 ToClassic`. Er greift für Seiten, die das Kit nicht zeichnet, mit den Keys `reallife_ui_bizman_classic_title/_body/_open/_hint`.
  - `Ui/Buy/ItemPanelKit.cs` mit `_classic` (:181, :215: „the game's own view lasts until the panel closes“).
  - Contacts: „Answer in the game's view“ (`reallife_ui_contacts_classic`).
  - Phone: `Ui/Phone/PhoneKit.cs:321-333`. Steht ein anderer Pager oder Mod auf dem Handy oder tritt ein Fehler auf, gibt es das klassische Handy.

### 2.3 Drei Arten von Bildschirmen
1. **Spielbildschirme, die das Kit nachzeichnet** (`UiGameHost` + `IUiGameScreen`, `Ui/Host/README.md`). Das Spielobjekt bleibt lebendig. Nur seine Blätter werden versteckt, das Kit spiegelt sie und drückt die Spiel-Widgets. **Kit aus heißt Vanilla-Bildschirm plus das, was RLO spielseitig einhängt.** [V]
   Hosts: Activity, BizMan (+ Ops, Uniforms), Blueprints/Help, Checkout, Cargo, VehicleBuy, Wardrobe, Contacts, Designer, Dialog/Scenes, EconoView, Employees (My Employees, Rival Staff), MapFilters/Subway, Market Insider, Options, Pause, Persona, Rivals, Boxen/Notices, World (ItemsList, JobOffer, PreviewTerminal, PrivateDriver, SignAppearance, BuildingPreview, ColourPicker) sowie HUD (`HudHost`) und Phone (`PhoneKit`).
2. **Mod-Apps** (`Core/GameUi/PhoneAppDef`). Jede der 38 `new PhoneAppDef`-Stellen hat ein `Build` (Spieloptik über `AppShell` und `InfoBox`), fast jede zusätzlich ein `Kit` und `KitScreen`. `UiShell.Face` (`Ui/Shell/UiShell.cs:77`) legt das Kit nur bei `UiDirector.On && UiScreenSwitches.On(KitScreen)` über das Panel. **Kit aus heißt, die App erscheint in Spieloptik mit eigener Logik.** [V]
3. **Reine Kit-Seiten** (`Ui/Shell/ShellPages.cs`: `population` und `studio`). Der Kommentar dort sagt: „with the RLO interface off they are not there at all“. Die Doku nennt Spiel-UI-Gegenstücke: den People-Tab der Economy-App und die Firmenseite in der Tech-App (`docs/features/rlo-interface.md:113`). **[V/D]**

### 2.4 Die Spiel-UI-Schicht
`Core/GameUi/*` (80 Dateien) bildet die Bausteine: `AppShell`, `InfoBox` (+ Toggle, Slider, Frame), `TableView`/`DataTable`/`TableSpec`, `TravelList`/`DeskList` (Listenfenster als Kopie der U-Bahn-Liste), `WorldPanel`, `MapPicker`, `GuideMark`, `PhoneGridPager`/`PhoneFolders`, `NoticeLook`/`NoticeMute`, `TaskGroup`, `GameBar`. Die Regel in `docs/reference/game-interface.md`: „The mod draws no canvas, panel, control or prompt of its own.“ Ausnahmen gibt es [D]:
- die Economy-App (Outlook) hat bewusst einen eigenen dunklen Look (Wunsch des RLO-Autors vom 27.10.2026, nicht unseres Besitzers; `docs/features/economy-app.md:89`);
- Flares „classic face“ hat einen eigenen Light/Dark-Look (`reallife_opt_tip_flare_theme`).

---

## 3) Feature-Tabelle

Legende zur Spalte „Spiel-UI-Modus“:
- **(a)** in einen Spielbildschirm eingebaut
- **(a\*)** eigene App in Spieloptik (AppShell)
- **(b)** nur im Kit vorhanden
- **(c)** teilweise vorhanden

| Feature / Bildschirm | Kit-Modus | Spiel-UI-Modus | Belege | Notizen |
|---|---|---|---|---|
| **BizMan: Portfolio und Platzseite** (Gebäude, Insight, Preise, Marketing, Settings, Estate, Start) | `BizManScreen` zeichnet das Spiel-BizMan in Karten nach (`BizManPages*.cs`): Sidebar mit Portfolio-Arten, Firmenkopf (`UiFirmHead`), Seiten in zwei Spalten | (a) Vanilla-BizMan, Logik identisch, weil das Kit nur Spiel-Widgets drückt | `Ui/BizMan/BizManKit.cs:8-16`, `Ui/BizManPages.Parts.cs:5-13` | Schalter `ui_screen_bizman` |
| **BizMan: Lieferungen (Deliveries-Tab)** | Links oben Vertragsliste, darunter Karte mit Konditionen, Repeat-Schalter und Buttons (End, Pause, Urgent, Order); rechts Produkt-Tabelle mit Steppern (`DeliveriesPage`) | (c) Vanilla-Deliveries. **RLO hängt dort nichts ein:** kein Supplier-Fakt, kein Supplier-Button, kein Link | Kit: `Ui/BizManPages.Parts.cs:243-283`, `Ui/BizMan/BizManScreen.Parts.cs:606-692`. Kein Nicht-Kit-Code nutzt `BizManDeliveries` (grep) [V] | `docs/features/suppliers.md:203` bestätigt: Supplier-Fakt, Button und Link gibt es nur im Kit; ohne Kit erreicht man die Suppliers-App nur übers Handy [D] |
| **Suppliers and contracts** (eigene App) | `VentScreen` + `SupplyLive` | (a\*) `Suppliers/SupplierApp.cs` (AppShell) mit allen drei Tabs, Sign/Order, Pay owed, Regeln, End | `Suppliers/SupplierDirector.App.cs:21-50` | `SupplierDirector.WantPlace` (App direkt beim Geschäft öffnen) liest nur `SupplyLive.Want`, also der Kit-Pfad [V]; im Spiel-UI gibt es keinen Aufrufer |
| **Logistics Managers (Routen) und Delivery trips** | Ops-Seite: Pläne links (360 px), Formular in zwei Spalten. Rechte Spalte: Departures (erste Fahrt, Fahrten pro Tag, Abstand), Send now, Fahrzeuge mit Fahrer und Ladung, Fahrten heute. Darunter Stopps als Karten mit Pfeilen und die Waren des gewählten Stopps als Tabelle | (c) Vanilla-Seite **plus Departures-Button** (Kopie von „Show warehouse“), der ein Listenfenster mit den drei Einstellungen und Send now öffnen soll. **Funktioniert sehr wahrscheinlich nicht sichtbar (Kap. 6).** Keine Fahrzeug- oder Fahrtenanzeige | `Ui/BizMan/Ops/BizManScreen.Trips.cs:48-76, 110-140`, `Ui/BizManPages.Ops.cs:5-13, 1152-1260`, `Economy/Logistics/TripsPage.cs` | `docs/features/delivery-trips.md:38` |
| **Lager / Food spoilage** | Kit-Lagerseite mit „Spoils in“ und der Zahl gekühlter Einheiten | (c) Vanilla-Lagerseite **ohne** Spoils-Spalte; nur Notice, Guide und Option erklären die Regel | — | `docs/features/delivery-trips.md:112` [D] |
| **Pricing Managers (Preispläne)** | Formular mit Spielzeilen plus RLO-Strategie: täglich folgen, Haltung zu Rivalen, Mindestmarge, .90-Endungen, nie unter Einstand, max. Schritt; dazu „Reset to yesterday“ und Kennzahlen „plan today“ | (c) Vanilla-Pricing-Manager. **Die Plan-Strategie und Reset gibt es nur im Kit**; `SetPlanStrategy` und `ResetPrices` ruft nur `BizManScreen.Managers.cs` [V] | `Ui/BizMan/Ops/BizManScreen.Managers.cs:324, 458-488, 555-582, 638-644` | Die Company-App hat Strategie-Limits **pro Platz** für RLO-Manager (`Economy/Company/CompanyApp.Managers.cs:403-414`), das ist nicht dasselbe wie die Strategie eines Spiel-Preisplans [V] |
| **HR Managers, Headhunters, Purchasing Agents, Factory, Warehouse** | Ops-Seiten als Formulare, die Spiel-Widgets spiegeln (`OpsWidget`) | (a) Vanilla-Seiten | `Ui/BizMan/Ops/BizManScreen.Ops.cs:12-45`, `BizManScreen.Plant.cs` | Schalter `ui_screen_bizops`; ist er aus oder fehlen Spielmember, öffnet „Classic“ |
| **Schedule (Dienstplan)** | Board im Stil von Two Point Hospital mit Drag, Personal-Spalte und Stundenblatt | (a) Vanilla-Schedule; der Auto-Plan der Company-App (Rota) steht in der Spieloptik der Company-App bereit | `Ui/BizManPages.Ops.cs:48-80`; `docs/features/economy-rota.md:129` („the old interface's rota box“) | — |
| **Interior-Tab, Loyalty-Tab** | Kit zeichnet die Tabs (`BizManScreen.Interior.cs`) | (a) eigene Tabs im Spiel-BizMan (Kopie des Tab-Buttons, zwei Scrollviews) | `Interiors/InteriorTab.cs:3-10`, `Loyalty/LoyaltyTab.cs`, `docs/features/loyalty.md:23` | Doku: „Not seen in play“ (`loyalty.md:83`) [D] |
| **Uniform-Presets** | `UniformsScreen` neben der 3D-Vorschau des Spiels | (a) Spiel-Editor | `Ui/BizMan/Ops/UniformsKit.cs` | — |
| **My Employees / Rival Staff** | Große Tabelle (Football-Manager-Stil) mit Vorschau rechts; Personenseite ersetzt die Tabelle; Picking für Massenaktionen; Prüfblatt für Batches | (a) Vanilla-App plus „Give a raise“ als Massenaktion (`PickedRaiseGame`) und umgeschriebene Lohnlabels (`WageShown`) | `Ui/Employees/*`, `Economy/Company/PickedRaiseGame.cs:3-14`, `Core/WageShownWatch.cs` | Zuweisen: Kap. 4 |
| **Company** (Firma: Manager, Rota, Personal …) | `CompanyScreen` (7 Tabs) | (a\*) `Economy/Company/CompanyApp*.cs` | `Economy/Company/CompanyDirector.cs:452-461` | — |
| **Finance, Banks, Your bank, Utilities** | Kit-Screens | (a\*) AppShell-Apps | `EconomyDirector.App.cs`, `BanksDirector.cs:173`, `OwnBankDirector.cs:240`, `UtilitiesDirector.cs:826` | — |
| **Stocks** | `StocksScreen` | (a\*) `Markets/MarketDirector.App.cs` | — | — |
| **Economy (Outlook)** | `EconomyScreen` | (a\*) eigene App, **aber im eigenen dunklen Look**, nicht in Spieloptik | `Outlook/OutlookDirector.App.cs`, `docs/features/economy-app.md:89` | Für die Präferenz des Besitzers relevant (der dunkle Look ist eine Upstream-Entscheidung des RLO-Autors) |
| **City's people (Population)** | Kit-Seite (`ShellPages`) | (c) als People-Tab der Economy-App | `Ui/Shell/ShellPages.cs:9-16`; `docs/features/rlo-interface.md:113`, `economy-app.md:76` | — |
| **Tech, Studio-Seite, Open Roles** | `TechScreen`, `StudioPageScreen`, `WorkScreen` | (a\*) Tech-App, eigene Firmenseiten-App, Roles-App | `Tech/TechDirector.FirmsApp.cs`, `Tech/Studio/StudioPageApp.cs`, `Tech/TechDirector.Roles.cs` | — |
| **Career, Campus, Marketplace (Hustles)** | `WorkScreen` | (a\*) AppShell | `Careers/CareersDirector.Work.cs:636`, `.Study.cs:409`, `Hustles/HustleDirector.cs:246` | — |
| **Property (Estate), Car Showroom (Dealer), Construction** | `EstateScreen`, `ConstructionScreen` | (a\*) AppShell | `Economy/Estate/EstateDirector.cs:454`, `Economy/Dealer/DealerDirector.cs:288`, `Construction/ConstructionDirector.App.cs:52` | — |
| **Ventures, Brands, Web shop, Services, Giving, Health, Insurance, Dynasty** | `VentScreen` u. a. | (a\*) AppShell | `Economy/*/…Director.cs`, `Giving/`, `Health/`, `Insurance/`, `Dynasty/` | — |
| **Parties** | `VentScreen`: Party ausrichten, Staff Events, Diary | (c) AppShell zeigt Kommendes mit Antwort und Ausweg; **neue Party oder neues Staff Event planen geht nur im Kit** | `Parties/PartyApp.cs:9-13, 200` (`reallife_party_classic_note`: „…is planned on the RLO interface. Switch it on in Mod settings.“) | Eine echte Lücke im Spiel-UI-Modus [V] |
| **Planner, Calendar, Camera, Gallery** | Kit-Screens | (a\*) ältere Seiten (`…App.cs`), laut Tip-Texten „older page“ | `Planner/PlannerDirector.cs:208`, `Calendar/CalendarDirector.cs:152`, `Photos/*App.cs` | — |
| **Flare** | `FlareScreen` („new social face“, immer dunkel) | (a\*) „classic face“, eigener Light/Dark-Look | `Social/Flare/FlareDirector.cs:280`; `reallife_opt_tip_flare_theme` | Auch das ist keine Spieloptik |
| **Newsstand, City Ledger** | Kit-Screens | (a\*) AppShell | `Ledger/NewsstandApp.cs`, `Ledger/LedgerPage.cs` | — |
| **Guide, Mod settings, Staff & roles** | Kit-Screens | (a\*) AppShell (`SettingsApp`, `GuideApp`, `StaffApp`) | `Meta/*App.cs` | — |
| **Contacts, EconoView, Persona, Rivals, Market Insider** | Kit zeichnet die Spiel-Apps nach | (a) Vanilla | `Ui/Contacts`, `Ui/EconoView`, `Ui/Persona`, `Ui/Rivals`, `Ui/Market` | Nicht einzeln geprüft, welche RLO-Zusätze darin im Spiel-UI hängen |
| **Phone** | Kit-Handy (Kacheln, „Up next“ aus Planner und Calendar, Seitenpfeile) | (c) Spielhandy plus Ordner, Pager und Rechtsklick-Verschieben (`PhoneGridPager`, `PhoneFolders`, `PhoneMove`); **ohne „Up next“** | `Ui/Phone/PhoneKit.cs`, `Core/GameUi/PhoneGridPager*.cs`, `docs/features/phone.md:42` | — |
| **HUD / Status** | Kit-HUD: Pills, Bedürfnis-Meter (Größe und Ort einstellbar), Seitenpanels, Objectives, Notice-Karten | (c) Spiel-HUD plus zusätzliche Bedürfnisbalken (`HomeNeedsBar`), Fahrer-Button in der oberen Leiste, NavHud. **`ui_needs_size` und `ui_needs_place` wirken nur im Kit** | `Ui/Hud/HudHost.cs`, `docs/features/home.md:120, 244`, `rlo-interface.md:28-33, 223` | — |
| **Notifications** | Notice-Karten und -Liste im Kit | (a) Spiel-Toast und -Liste mit RLO-Bildmarke (`NoticeLook`) und Stummschaltung pro Art (`NoticeMute`) | `docs/reference/game-interface.md` | — |
| **Item-Overlays** (Regal, Maschine, Kasse, Person) | Hover-Karte und Klick-Karte mit Zusatzfakten: Bestand zu Platz, eigener Preis zu Einstand, **nächste Lieferung**, Plätze, Schlange, Schicht, Rezept | (c) Vanilla-Overlays des Spiels; die Zusatzfakten fehlen | `Ui/Overlays/OverlayFactsLive.cs:3-10`, `docs/features/suppliers.md:203` („shown only where the mod draws overlays“) | — |
| **Designer (Innenausbau)** | Zusatzwerkzeuge: „Lay the whole floor“, Farbtonwahl, Tab „RLO fit-out“, Katalog nach Bedarf filtern, Kostenzeilen nach Ursache, Kapazität und Score gegen Start | (b) für alle diese Werkzeuge | `docs/features/rlo-interface.md:116-121` [D] | — |
| **Build Mode („Choose a building“), Blueprints** | Nutzungs-Tabs, Suche, Favoriten, WANTED-Badge, Miete, Planung und Bauzeit auf den Karten, Nutzung wechseln | (c) Fits here, Corner buildings und City designs gibt es in beiden Modi; „With the interface off the design window cannot change the use“ | `docs/features/rlo-interface.md:116-121` [D], `Ui/BuildMode/BuildKits.cs` | — |
| **Map** (Filter, U-Bahn, Bezirksansicht, Picker) | Dock-Panels im Kit | (a) Spielfenster; die Bezirksansicht hat ein „old window“; `MapPicker` und `MapPlaces` arbeiten spielseitig | `Ui/MapDock/MapKits.cs:3-9` | — |
| **Desk sessions** | `SessionKit` über dem Aktivitätspanel des Spiels | (a) Aktivitätspanel des Spiels | `docs/features/desk-sessions.md:44` | — |
| **Welt-Panels und Listen** (Fahrer, Items-Liste, Schilder, Ämter …) | World-Kits, Picker im Kit | (a) `WorldPanel` und `TravelList` des Spiels | `Ui/World/*`, `Core/GameUi/WorldPanel*.cs`, `TravelList.cs` | — |
| **Kaufen** (Checkout, Fahrzeug, Item-Panel, Cargo, Kleidung, Garage) | Kit-Hosts | (a) Vanilla | `Ui/Buy/*` | Genau diese Kit-Bildschirme waren der Grund für die Abschaltung in 1.0.3 (`UiOffRules`) |
| **Options, Pause, Tooltips, Help** | Kit-Hosts | (a) Vanilla, Mod-Optionen auf der Optionsseite (`Meta/MetaUi`) | `Ui/Options`, `Ui/Pause`, `Ui/Tooltips`, `Ui/Help` | — |
| **Apps anderer Mods** | `KitForOtherMods` | (a\*) deren Panel | `Ui/Compat/KitForOtherMods.cs:188` | — |

Nicht geprüft: welche RLO-Erweiterungen in Contacts, Persona, Rivals und EconoView spielseitig hängen. Für Garage und Home sagt die Doku, alles laufe über das Spiel-UI (`docs/reference/game-interface.md`).

---

## 4) Beispiel: Mitarbeiter einem Geschäft zuweisen

**Was das Spiel bietet** ([V] aus Contract und Kommentaren; die Optik selbst nicht gesehen)
- Die Spiel-App `UI.Smartphone.Apps.MyEmployees.MyEmployees` hat das Layout „Layout 30-70“: links die weiße Mitarbeiterbox, rechts die Tabelle mit Tabs, Filtern und Massenaktionen (`Core/GameUi/AppShell.cs:13-17`, `Ui/Employees/EmployeesKit.cs:6-13`).
- Die Box enthält das Dropdown `assignedAddressDropdown` (`Core/GameContract.Employees.cs:22`). Ablauf: Zeile anklicken, Dropdown in der Box daneben, Geschäft wählen. Die Tabelle bleibt dabei stehen.
- Bei Kandidaten steckt die Wahl laut Kommentar direkt in der Zeile: „the game's row holds this choice on a candidate“ (`Ui/StaffViews.cs:399`).
- Dazu kommen die Massenaktionen des Spiels `AssignBusinessMassAction` und `AssignToBusinessAndHireMassAction` (Typnamen in `BigAmbitions.dll` gefunden [V]).

**Das Kit** [V]
- Die Tabelle nimmt die Seitenbreite ein. Daneben steht eine **Vorschau** der Zeile unter dem Cursor (24 % der Seitenbreite, ab 1360 px Seitenbreite; `Ui/UiStaff.cs:137-138, 218`). Der Cursor auf einer Zeile ändert nur die Vorschau (`EmployeesScreen.cs:176-184`).
- **Für eingestellte Mitarbeiter zeigt die Vorschau das Geschäft nur als Text** („Current Business“). Es gibt dort keine Wahl, nur „Open their page“ (`Ui/StaffViews.cs:409-415`). `AssignLabel` wird nur bei Kandidaten gesetzt (:392-400).
- Ein Klick auf die Zeile öffnet die **Personenseite, die die Tabelle ersetzt** (`EmployeesScreen.cs:152`: `UiDataTable.Row → OpenPerson`). Dort steht die Zuweisung (`UiStaffPerson.AssignLabel/AssignValue`; `StaffViews.cs:570-572`). Der Druck öffnet die Liste (`AssignCommand → Open(ListAssign)`, :127-128), die Wahl drückt das Dropdown des Spiels (`assign.SelectOption(option)`, :579-587). Danach muss man zurück zur Tabelle.
- Klickzahl: Zeile, Zuweisung, Geschäft, Zurück. Das sind 4 Klicks statt 3, und die Liste ist zwischendurch weg.
- Kandidaten: Die Vorschau bietet die Wahl (`PreviewAssign`). Sie öffnet aber auch erst die Personenseite und darüber die Liste (`EmployeesScreen.cs:138-141`).
- Mehrere Personen auf einmal gehen auch im Kit: Picking-Modus, Häkchen setzen, Massenaktion des Spiels wählen (`UiDataTable.Pick/Mass/MassChoice`, `EmployeesScreen.cs:160-171`).

**Spiel-UI-Modus** [V]
- RLO ändert die direkte Zuweisung des Spiels **nicht**. `assignedAddressDropdown` bzw. `GameContract.StaffAssign` kommt nur in `Ui/Employees/*` vor, und im ganzen Mod gibt es keine Harmony-Patches (grep: 0 Treffer).
- Spielseitig ergänzt RLO in My Employees nur zwei Dinge: die Massenaktion „Give a raise“ (`PickedRaiseGame`) und die umgeschriebenen Lohnlabels (`WageShown`). Dazu kommt Seat-Planung beim Einstellen, die nichts an der Oberfläche ändert.

---

## 5) Beispiel: Lieferungen anpassen

**Kit-Layout der Lieferseite** [V] (`Ui/BizManPages.Parts.cs:243-283`)
- Die Seite hat zwei Hälften, `CardHalf` = (Breite − 8 px) / 2.
- Links oben steht die Vertragsliste (Zeilen 56 px; scrollt, wenn der Platz nicht reicht).
- Links darunter steht die Karte des gewählten Vertrags: Fakten (nächste Lieferung, Summe, Supplier-Link), die Sperrzeit, der Schalter „Repeating order“ und die Buttons End, Pause, Urgent und Order. `ButtonRows` bekommt die rechte Kartenkante, die Buttons stehen also rechtsbündig in der **linken** Hälfte.
- Rechts über die volle Höhe steht die Produkt-Tabelle mit den Spalten Produkt (Kachel, wächst), Bestand 96, Preis 104, Kisten 72 und **Menge als Stepper 176 px ganz rechts** (`BizManScreen.Parts.cs:660-692`).
- Ein laufender Vertrag sperrt die Stepper (`g.isContractActive ? 0 : …`, :686). Man muss erst pausieren (`cancelContractButton`), dann ändern, dann neu bestellen. Diese Regel kommt vom Spiel, das Kit spiegelt sie nur.

**Mauswege bei 3840×1600** [I] (aus `UiFrame` berechnet, siehe Kap. 7)
- Das Fenster reicht von etwa x = 267 bis 3573 px.
- Die Stepper liegen bei etwa x ≈ 3300–3560 px, die Buttons Pause und Order bei etwa x ≈ 1600–1880 px und unterhalb der Vertragsliste.
- Ein Anpassungsvorgang heißt: Vertrag links oben wählen, Pause in der Mitte unten, Mengen ganz rechts, Order wieder in der Mitte unten. Das sind mehrere Sprünge über rund 1500–1900 px, dazu ein senkrechter Wechsel.
- Das deckt sich mit „nicht mehr Klicks, aber lange Wege und unintuitive Richtungen“.

**Kit-Layout der Logistik-Seite** [V] (`Ui/BizManPages.Ops.cs:5-13`, :36 `PlansW = 360`, :528-640, :1152-1260)
- Links stehen die Pläne bzw. Routen in einer Spalte von 360 px.
- Daneben steht das Formular des Plans in zwei Spalten. Departures, Send now und die Fahrzeuge stehen rechts (`_right = true`, `BizManScreen.Trips.cs:48-76`).
- Darunter liegen die Stopps als Karten von links nach rechts mit Pfeilen.
- **Darunter** folgt die Waren-Tabelle des gewählten Stopps mit den Mindestbeständen.
- Für eine Änderung wählt man also eine Route links, einen Stopp in der Mitte und dann Ziele ganz unten. Abfahrtszeiten stehen rechts oben.

**Das Spiel** [I]
- Belegt sind die Bauteile: `BizManDeliveries` mit `DeliveryContractEntry`-Liste und `BizManContractSettings` (`contractTitleLabel`, `nextDeliveryDayLabel`, `totalCostLabel`, `lockTimeLabel`, `repeatingOrderToggle`, `endContractButton`, `cancelContractButton`, `urgentOrderButton`, `orderButton`, Produkt-Scroller). Siehe `Core/GameContract.BizMan.cs:82-90`, `BizManScreen.Parts.cs:637-658`.
- **Wo** diese Teile im Spiel liegen, steht nicht im Code, sondern in der Szene. Ich habe es nicht verifiziert.
- Die Logistik-Seite des Spiels hat die Buttons „Show warehouse“ und „Add new destination“ nebeneinander (`TripsPage.cs:117-145`). Das Spielfenster ist für 16:9 ausgelegt und dehnt sich nicht wie das Kit (Kap. 7).

---

## 6) Bug: Lieferungs-Button macht nichts

### Kandidat 1 (Hauptverdacht): Departures-Button auf der Logistics-Managers-Seite. Konfidenz: hoch (≈ 85 %)

**Was er tun soll** [V/D]
- Er soll das Listenfenster des Spiels öffnen. Darin stehen erste Fahrt, Fahrten pro Tag, Abstand (jeweils mit eigener Auswahlliste) und Send now. Siehe `TripsPage.cs:239-290` und `docs/features/delivery-trips.md:38`.

**Wie er verdrahtet ist** [V]
- `Make()` (:117) klont „Show warehouse“ und setzt den Text auf `reallife_trips_departures`.
- `UiClone.Rewire(copy, Clicked)` (:140) ersetzt `onClick` vollständig.
- `Keep(trips)` (:72) zeigt den Button, solange Trips laufen und die gewählte Route dem Spieler gehört. Der Aufruf kommt jede Sekunde aus `LogisticsDirector.cs:157`.
- `Clicked()` (:227) ruft `Fill(PageMenu)` auf. `Fill` holt in :248 `Window.Take(Owner)`, also `DeskList` und damit `TravelList`, füllt das Fenster und öffnet es in :289 mit `list.Open(...)`.

**Warum nichts zu sehen ist**
1. `TravelList.Make` hängt das Fenster an **`uis.playerHUD`** (`Core/GameUi/TravelList.cs:185-196`). [V]
2. Laut Projektdoku blendet das Vollmenü des Spiels den HUD-Canvas aus: „**A list window from an app.** The list (section 10) stands on the HUD's canvas, which `FullMenu.Toggle(true)` hides. So the menu is closed first …“ (`RealLifeOverhaul.Build/docs/game-ui.md:890-894`). [D]
3. Andere Features halten sich daran: `Civic/OfficePanel.cs:52` und `Fame/FamePanel.cs:51` mit dem Kommentar „the game's list stands on the HUD, which the phone's full screen hides“, außerdem `Economy/Ventures/PitchMeeting.cs:67`. [V]
4. **`TripsPage.Clicked`/`Fill` schließt das Vollmenü nicht.** Die Logistics-Managers-Seite liegt aber im Vollmenü (`uis.fullMenu.bizMan.business.logisticsLogisticsManagersPlanList`, :120-121). Das Fenster öffnet also unsichtbar. [V]
5. Schließt der Spieler BizMan, wird die Seite inaktiv. Dann gibt `Placed()` false zurück, `Keep` blendet den Button aus und ruft `Window.Close()` (:94-101). Das Fenster wird also nie sichtbar. [V]
6. Nebenwirkung [I]: Solange das unsichtbare Fenster offen ist, schaut `TravelList` jeden Frame auf die Abbruchtaste und könnte Esc abfangen.
7. Der Kit-Picker (`TravelList.Face`) übernimmt Listen nur bei eingeschaltetem Kit (`Ui/World/WorldKits.cs:66`, `WorldPicker.cs:95`). Im Spiel-UI-Modus springt er also nicht ein. [V]

**Möglicher Fix** (nur Hinweis, nicht umgesetzt)
- Vor `Fill` das Vollmenü schließen, wie bei `OfficePanel` bzw. `PitchMeeting`.
- Oder das Fenster per `TravelList.MoveTo(...)` auf einen Canvas über dem Vollmenü setzen. Die Methode gibt es (`TravelList.cs:283`), sie wird bisher nur für den Zeitsprung-Bildschirm benutzt.

### Kandidat 2: stilles `return` in `Clicked`. Konfidenz: niedrig
`Clicked` bricht still ab, wenn `Chosen()` null ist oder `TripsOn` falsch (:229-233). Das passiert, wenn der Spieler zwischen zwei Sekundenticks auf eine Route wechselt, die nicht als Trip läuft, solange der Button noch sichtbar ist. Das wäre ein seltener Randfall, kein „funktioniert gar nicht“.

### Kandidat 3: Guard aus. Konfidenz: niedrig
`UiClone.Safe` führt den Klick nicht aus, wenn der Feature-Guard der Klasse abgeschaltet ist (`Core/GameUi/UiClone.cs:173-182`). Dann stünde aber ein Guard-Hinweis im Log bzw. als Notice.

### Kandidat 4: Erweiterung auf dem Deliveries-Tab. Konfidenz: als Ursache ausgeschlossen
RLO hängt im Spiel-UI-Modus **keinen** Button in den Deliveries-Tab (kein Nicht-Kit-Code nutzt `BizManDeliveries`). Meint der Besitzer den Supplier-Button: den gibt es nur im Kit (`docs/features/suppliers.md:203`). Er wäre im Spiel-UI also gar nicht da.

### Kandidat 5: Buttons der Suppliers-App. Konfidenz: niedrig
Sign und Order rufen `SupplyLive.Sign` auf. Bei einer Ablehnung kommt nur eine Warn-Notification und kein Text auf der Seite (`Ui/Ventures/SupplyLive.cs:70-81`). Wer die Notification übersieht, könnte „macht nichts“ wahrnehmen. Die Seite zeigt den Ablehnungsgrund aber schon vorab als gelbe Zeile, und dann gibt es gar keinen Button (`SupplierApp.cs:231-252`).

**Vermutung:** Der gemeldete Fehler ist Kandidat 1. Die Ursache ist durch Code und Projektdoku gestützt; im Spiel nachgestellt habe ich ihn nicht.

---

## 7) Breitbild 21:9 (3840×1600)

**Kit-Fenster** [V] (`Ui/UiFrame.cs:24-26, 54-58, 75-84`)
- Der Canvas skaliert mit der Referenz 3840×2160 im Modus *Expand* (`UiTokens.CanvasPerPx = 2`, :171).
- Bei 3840×1600 (Seitenverhältnis 2,4) ergibt das eine Kit-Fläche von 2592×1080 px. Ein Kit-px sind ≈ 1,48 physische px. [I]
- Fensterbreite: `min(MostWindow = 2240, 0,86 × Breite)`, hier 0,86 × 2592 = 2229, gerundet 2232 Kit-px ≈ **3306 px physisch**. Die Obergrenze 2240 greift erst ab einem Seitenverhältnis von etwa 2,41 (also bei 32:9, nicht bei 21:9). [I, gerechnet]
- Fensterhöhe: 0,84 × 1080 = 908 Kit-px ≈ 1345 px. `Room()` begrenzt die Seitenhöhe auf die von 16:9; bei 1600 Höhe ändert das nichts.

**Inhalt** [V]
- Nichts passt sich an zusätzliche Breite an. Es gibt keine dritte Spalte und keine Höchstbreite für Seiten oder Tabellen.
- BizMan-Seiten teilen fest in zwei Hälften (`Half`, `CardHalf`), hier je ≈ 1100 Kit-px ≈ 1630 px.
- Tabellen (`UiDataTable`): eine Spalte wächst (`UiColumn.Grow`), die anderen haben feste Breiten am rechten Rand. Name und Stepper bzw. Zahl liegen dadurch weit auseinander.
- Ausnahmen mit Mindestbreiten: die Personal-Vorschau ab 1360 px Seitenbreite (24 %), die Crew-Spalte des Dienstplans, Stopps als Karten ab 232 px.
- HUD: `UiHudRules.LeastWidth = 1280`. Die Teile sitzen an den Bildschirmrändern: links die Spalte, rechts oben die Seitenpanels, unten die Leiste über die volle Breite. Die Bedürfniszeile „as wide as the screen“ (`docs/features/rlo-interface.md:31`). Bei 21:9 liegen sie weit auseinander. [V/I]
- Fenster lassen sich an der Titelleiste verschieben (`UiWindowDrag`, Position in PlayerPrefs). Größer oder kleiner stellen kann man sie nicht. [V]

**Spiel-UI** [I]
- AppShell-Apps sind Klone des MyEmployees-Layouts und skalieren wie das Spiel.
- Laut Navigationsdoku sind die HUD-Canvases für 3840×2160 ausgelegt, „scaled by height“ und mit Spiel-Zoom (`docs/features/navigation.md:63`).
- Das Vollmenü des Spiels habe ich bei 21:9 nicht untersucht (es steht in der Szene, nicht im Code).

---

## 8) Offene Fragen an den Besitzer

1. **Welcher Button?** Ist es „Departures“ auf der Seite der Logistikmanager (HQ, Logistik, Route gewählt, neben „Show warehouse“)? Oder etwas auf dem Lieferungen-Tab eines Geschäfts? Wenn Departures: Geht nach dem Schließen von BizMan kurz eine Liste auf, oder passiert gar nichts?
2. **Welche Funktionen fehlen oder sind halb kaputt** im Spiel-UI-Modus? Hilfreich wäre eine kurze Liste. Abgleich mit Tabelle 3: Supplier-Link in BizMan, Preisstrategie, Spoils-Spalte, Party-Planung, Designer- und Build-Mode-Extras, Overlay-Fakten, „Up next“ im Handy, Größe und Ort der Bedürfnisbalken.
3. **Mitarbeiter zuweisen:** Soll es genügen, wenn die Vanilla-Box (Zeile wählen, Dropdown daneben) bleibt, also Spiel-UI für My Employees? Oder soll das Kit die Zuweisung direkt in der Vorschau oder Zeile bekommen?
4. **Variante C:** Sind RLO-eigene Apps in der heutigen AppShell-Optik (Spieloptik) für ihn „Original-UI“? Oder sollen sie im Kit bleiben und nur farblich und im Layout an das Spiel angeglichen werden?
5. **Economy-App (dunkler Eigenlook) und Flare (classic face):** Beide sind auch im Spiel-UI-Modus nicht in Spieloptik. Sollen sie auf Spieloptik umgestellt werden? Den eigenen dunklen Economy-Look hat der RLO-Autor am 27.10.2026 so festgelegt (Upstream-Doku `docs/features/economy-app.md:89`), nicht unser Besitzer.
6. **21:9:** Sollen Kit-Fenster auf eine feste Höchstbreite (etwa wie bei 16:9) begrenzt werden? Oder soll die zusätzliche Breite genutzt werden, etwa für Liste, Detail und Aktionen nebeneinander, mit Aktionen direkt an den Steppern?
7. **Kit-only-Funktionen:** Welche davon nutzt er wirklich, also welche müssten bei Variante B zuerst ins Spiel-UI? Pricing-Strategie und Reset, Party-Planung, Designer-Werkzeuge, Build-Mode-Nutzung, Overlay-Fakten.
8. **Ist Living population an?** Ohne diese Option gibt es kein Kit. Viele der genannten Features (Trips, Suppliers) hängen außerdem an eigenen Optionen. „Fehlt“ kann also auch „Option aus“ heißen.
