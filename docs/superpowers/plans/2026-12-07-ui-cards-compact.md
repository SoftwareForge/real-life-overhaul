# Cards, kompakte Köpfe und sortierbare Tabellen – Umsetzungsplan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Das RLO-Kit bekommt Cards auf einer dunkleren Fensterfläche, BizMan wird vertikal kompakt (einzeiliger Kopf,
Chip-Leiste, aufklappende Zeile), und jede BizMan-Tabelle lässt sich nach jeder Spalte sortieren.

**Architecture:** Alles entsteht als wiederverwendbarer Kit-Baustein (`UiTokens`, `UiDraw.*`, `UiDataTable`,
`UiDataSort`, `UiFirmHead`) und wird von den BizMan-Vorlagen (`BizManPages*.cs`) genutzt. Screens, die Spieldaten
drücken, bilden angezeigte Zeilen über einen Schlüssel auf Spielzeilen ab. Drei Phasen auf je einem Branch, jede am Ende
im Spiel vom Besitzer geprüft und nach `main` des Forks gemergt.

**Tech Stack:** C# (Unity 2022.3, .NET-Build gegen die DLLs des Spiels), Checker-Konsolenprogramme in
`RealLifeOverhaul.Build` (EconomyCheck, StandardCheck), optional die Offline-Vorschau `RealLifeOverhaul.Build/UiPreview`.

**Spec:** `docs/superpowers/specs/2026-12-07-ui-cards-compact-design.md`

## Global Constraints

- Jeder Wert (Farbe, Größe, Abstand, Radius, Dauer, Schriftstil) kommt aus `UiTokens` (RLO-UI-001). Kein Screen setzt eigene Werte.
- 4-px-Raster für jede Box (RLO-UI-003); Text ≥ 13 px und in allen elf Sprachen ganz (RLO-UI-004); Kontrast ≥ 4.5:1, große Schrift/Fokusring 3:1 (RLO-UI-006).
- Keine Schatten, Verläufe, Glows (RLO-UI-015); Ecken 4 px.
- Das Kit spiegelt und drückt die Widgets des Spiels; es rechnet keine Spiellogik nach (RLO-UI-014).
- Beschriftungen bleiben die bestehenden Texte; keine neuen Kurz-Labels (Entscheidung 2a). Neue Texte nur, wo ein neues Element Worte braucht, dann Key in `en.json`, `pt.json`, `zh-cn.json` (und `de.json`).
- Die dunkle Fläche nur für Fenster, die Cards nutzen (opt-in); nicht umgestellte Screens bleiben unverändert.
- Neue Enum-Werte in `UiRole` werden **hinter** `GradeChosen5` und vor `Count` angehängt (kleinste Merge-Fläche mit Upstream).
- Regeländerungen nur offen: im Text von `docs/standards/ui.md` mit „*Amended 7 December 2026: …*“ und Begründung, nie durch Umgehen eines Checks.
- Code-Kommentare englisch und kurz; neue Kit-Teile in eigenen Part-Dateien (Ziel ≤ ~500 Zeilen je neuer Datei).
- Build-Gate jedes Tasks: Mod-Build mit 0 Warnungen/0 Fehlern, `EconomyCheck --ui-screens` grün; am Ende jeder Phase alle Checker grün.

## Review Focus

1. **Sortierte Tabelle + Klick/Stepper/Tippen** – muss die Spielzeile treffen, die der Spieler sieht, nicht die an derselben Position. → Task 9 (`ModelIndex`-Tests) und Task 10 (Quell-Check auf jeden Handler).
2. **Lange Sprachen und schmale Frames (4:3, 1280×720)** – einzeiliger Kopf und Chip-Leiste müssen umbrechen statt abschneiden. → Task 6 und 7 (Checks bei schmaler Breite und längster Sprache).
3. **Tastatur/Pad** – Felder in der aufgeklappten Zeile und das ⓘ müssen per Steuerkreuz erreichbar sein (RLO-UI-007). → Task 7 und 8 (Fokusweg-Checks).
4. **Liste ändert sich unter einer Sortierung** (Spiel entfernt/fügt Zeilen hinzu, gewählte Zeile verschwindet) – keine Ausnahme, Auswahl auf -1 statt falscher Zeile. → Task 9 (Test mit kürzerer Liste und ungültigem `Selected`).
5. **Leere Zustände** (keine Pläne, keine Waren) – Card füllt ihren Platz mit dem Leerzustand, kein Platz für eine Aufklappzeile. → Task 4 und 8 (Check auf Zustand ohne Waren).

## Befehle (in allen Tasks gleich)

- **Mod bauen:** `dotnet build RealLifeOverhaul.Build/RealLifeOverhaul.csproj -c Release "-p:GameManaged=G:\Steam\steamapps\common\Big Ambitions\Big Ambitions_Data\Managed"` → Ausgabe enthält `0 Warnung(en)` und `0 Fehler`.
- **UI-Checks:** `dotnet build RealLifeOverhaul.Build/EconomyCheck -c Release` und `dotnet RealLifeOverhaul.Build/EconomyCheck/bin/Release/net10.0/EconomyCheck.dll --ui-screens` → letzte Zeile `ALL CHECKS PASSED (n)`.
- **Alle Checker (Phasenende):** wie `docs/contributing/checks.md`: EconomyCheck (ohne Argument), StandardCheck, NavCheck, PlannerCheck, CatalogueCheck, ContractCheck (`BA_MANAGED` = Pfad oben), `python RealLifeOverhaul.Build/Workshop/locales.py` → `LOCALES OK`.
- **Ins Spiel (nur bei geschlossenem Spiel):** Mod-Build mit `-p:InstallToGame=true` zusätzlich.
- **Fail-once (RLO-TST-005):** Jeder neue Check wird einmal absichtlich zum Scheitern gebracht (Erwartung umdrehen), Lauf zeigt `FAIL`, dann zurück. Im Commit-Text erwähnen.

## Dateien im Überblick

| Datei | Rolle | Task |
|---|---|---|
| `Assets/Mods/RealLifeOverhaul/Scripts/Ui/UiTokens.cs` | Rollen `Surface`, `CardEdge`; Konstanten `CardHead`, `CardPad`, `CardGap` | 1 |
| `Scripts/Ui/UiDraw.Card.cs` (neu) | Card-Baustein `UiDraw.Card`, `UiCardBox` | 2 |
| `Scripts/Ui/UiCardRules.cs` (neu) | game-free Prüfregel `BareOnSurface` | 2 |
| `Scripts/Ui/UiDraw.Chrome.cs` | `Window(..., bool cards)` | 3 |
| `Scripts/Ui/UiAppWindow.cs` | `Shell(..., bool cards)` | 3 |
| `Scripts/Ui/BizManPages.Ops.cs` | Ops-Seiten in Cards, Chip-Leiste, Aufklappzeile | 4, 7, 8 |
| `Scripts/Ui/BizManPages.cs`, `.Parts.cs`, `.Start.cs`, `.Lines.cs`, `.Logo.cs` | übrige BizMan-Seiten in Cards | 5 |
| `Scripts/Ui/UiFirmHead.cs` | einzeiliger Kopf, `Measure` | 6 |
| `Scripts/Ui/UiDraw.ChipBar.cs` (neu) | `FactChip`, `SwitchChip`, `ChoiceChip` | 7 |
| `Scripts/Ui/BizOpsModel.cs` | `HeadRow`, `Expand`, `PlansNoteOpen` | 7, 8 |
| `Scripts/Ui/UiDataTable.cs` + `UiDataTable.Expand.cs` (neu) | Aufklappbereich unter der gewählten Zeile | 8 |
| `Scripts/Ui/UiDataSort.cs` | `Apply`, `ModelIndex` | 9 |
| `Scripts/Ui/BizMan/**/*.cs` | Modelle füllen, Sortierung, Zeilen-Mapping | 7, 8, 10 |
| `RealLifeOverhaul.Build/EconomyCheck/UiChecks.cs` | Token-Checks erweitert | 1 |
| `RealLifeOverhaul.Build/EconomyCheck/UiChecks.Card.cs` (neu) | Card-, Surface-, Kopf-, Chip-, Expand-, Sort-Checks | 2–9 |
| `RealLifeOverhaul.Build/EconomyCheck/UiChecks.BizOps.cs`, `UiChecks.BizMan.cs` | BizMan-Layout-Checks | 4–8 |
| `RealLifeOverhaul.Build/EconomyCheck/UiSortSourceChecks.cs` (neu) | Quell-Check der Row-Handler | 10 |
| `RealLifeOverhaul.Build/UiPreview/UiSamples.BizOps.cs` | neue Zustände `purchasing_chosen`, `purchasing_empty` | 7, 8 |
| `RealLifeOverhaul.Build/EconomyCheck/EconomyCheck.csproj` | neue game-free Dateien verlinken | 2, 7, 8 |
| `docs/standards/ui.md`, `Scripts/Ui/README.md`, `README.md` | Regeln und Doku | 2, 4, 6, 8, 10 |

Neue game-free Dateien müssen im `EconomyCheck.csproj` stehen (`<Compile Include="..\..\Assets\...\UiDraw.Card.cs" Link="Mod\Ui\UiDraw.Card.cs" />`, Muster der vorhandenen Einträge) und, falls die Vorschau sie braucht, von `preview.ps1` mitkopiert werden (sie kopiert `Scripts/Ui` ohnehin, Ausnahmen prüfen).

---

## Phase 0 – Ausgangslage

### Task 0: Grundmessung und (optional) Offline-Vorschau

**Files:** keine Code-Änderung.

- [ ] **Step 1:** Mod bauen und alle Checker laufen lassen (Befehle oben). Ergebnis (Anzahl Checks, eventuelle bekannte Fehlschläge) in `docs/superpowers/plans/2026-12-07-ui-cards-compact.baseline.txt` festhalten. Bekannte Fehlschläge vor der Arbeit sind nicht unsere; sie werden dort notiert und später nicht als Regression gezählt.
- [ ] **Step 2 (nur mit Zustimmung des Besitzers):** Unity 2022.3.62f2 über den Unity Hub installieren, `pip install fonttools`, dann `UiAssets\build.ps1` und `RealLifeOverhaul.Build\UiPreview\preview.ps1 -Only bizops -Shots 1080`. Erwartet: PNGs unter `not-in-repo\previews\ui`. Ab dann wird jede Layout-Task zusätzlich mit einer Vorschau der betroffenen Zustände belegt.
- [ ] **Step 3:** Commit der Baseline-Datei.

---

## Phase 1 – Cards und Farben (Branch `feature/ui-cards`)

### Task 1: Neue Farbrollen und Card-Maße

**Files:**
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Ui/UiTokens.cs` (enum `UiRole`, Tabelle `Colours`, Abschnitt „sizes“)
- Test: `RealLifeOverhaul.Build/EconomyCheck/UiChecks.cs` (`UiTokenChecks`, `UiContrast`)

**Interfaces:**
- Produces: `UiRole.Surface` (Fensterfläche unter Cards), `UiRole.CardEdge` (Kante einer Card); `UiTokens.CardHead = 40f`, `UiTokens.CardPad = 12f` (`S3`), `UiTokens.CardGap = 8f` (`S2`).

- [ ] **Step 1: Failing checks schreiben** in `UiTokenChecks`:
  - `Check(UiTokens.Colour(UiRole.Surface) >> 8 == 0x1C2733 && (UiTokens.Colour(UiRole.Surface) & 0xFF) == 0xFF, "ui tokens: the window's surface under cards is a solid slate darker than a card")`
  - Lichtheit: `UiLightness(Surface) < UiLightness(Panel) - 4f`, Meldung „…a card stands a visible step lighter than the surface“.
  - `Surface` in die „cool“-Liste aufnehmen.
  - Für `Text`, `Text2`, `AccentText`, `Muted` auf `Surface`: Kontrast ≥ `UiCheckRules.NormalContrast`. Dazu `UiContrast` erweitern: `surface == UiRole.Surface` → `UiColour.Of(Surface).Over(world)` (opak über der Welt, wie `Panel`).
  - Kante: `float edge = UiColour.Contrast(UiColour.Of(UiRole.CardEdge).Over(panel), surfaceOverWorld)`; Check `edge > 1.1f && edge < 2.5f`, Meldung „ui tokens: a card's edge is a dim line between card and surface“.
- [ ] **Step 2:** EconomyCheck bauen → Build-Fehler (`UiRole.Surface` fehlt). Erwartet.
- [ ] **Step 3: Implementieren:** `Surface`, `CardEdge` hinter `GradeChosen5` anhängen; `Colours` um `0x1C2733FF` (Surface) und `0xE6EDF317` (CardEdge, ~9 %) ergänzen, mit kurzem englischem Kommentar; Konstanten `CardHead`, `CardPad`, `CardGap` im Abschnitt „sizes“. Werte darf der Builder justieren, solange alle Checks grün sind und Surface sichtbar dunkler bleibt.
- [ ] **Step 4:** `EconomyCheck --ui-screens` → `ALL CHECKS PASSED`. Fail-once der neuen Checks.
- [ ] **Step 5: Commit** `UI tokens: a surface and a card edge for carded windows`.

### Task 2: Card-Baustein und die Prüfregel „nichts nackt auf der Fläche“

**Files:**
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Ui/UiDraw.Card.cs`
- Create: `Assets/Mods/RealLifeOverhaul/Scripts/Ui/UiCardRules.cs`
- Modify: `Assets/Mods/RealLifeOverhaul/Scripts/Ui/UiPartsGallery.cs` (Sample, wie die vorhandenen Kit-Teile)
- Modify: `RealLifeOverhaul.Build/EconomyCheck/EconomyCheck.csproj`
- Create: `RealLifeOverhaul.Build/EconomyCheck/UiChecks.Card.cs`
- Modify: `docs/standards/ui.md` (RLO-UI-002, RLO-UI-010, RLO-UI-018)

**Interfaces:**
- Consumes: Task 1.
- Produces:
  ```csharp
  public struct UiCardBox { public int Item; public float X, Y, W, Bottom; public float HeadY; public float HeadRight; }
  // UiDraw (partial, UiDraw.Card.cs)
  public static UiCardBox Card(UiScene s, UiAt at, float x, float y, float w, float h, string title, float headTools = 0f, bool stretched = true);
  public static float CardChrome(bool head);   // height a card adds around its body: (head ? CardHead : 0) + 2 * CardPad
  // UiCardRules (game-free)
  public static int BareOnSurface(UiScene s, Action<string> say);   // text/icon items whose nearest filled box ancestor is UiRole.Surface, chrome excluded
  ```
  `Card` zeichnet Box (Fill `Panel`, Edge `CardEdge`, Radius `RadiusPanel`), bei Titel eine Kopfzeile (Höhe `CardHead`, Titel `UiStyle.SectionHeader` in `Text`, Haarlinie `Rule` darunter); `HeadRight` = rechte Kante, bis zu der Steuerelemente in der Kopfzeile liegen dürfen (`x + w - CardPad`), `headTools` reserviert Breite für sie (Titel wird davor abgeschnitten). Body: `X = x + CardPad`, `Y = (Titel ? y + CardHead : y) + CardPad`, `W = w - 2*CardPad`, `Bottom = y + h - CardPad`. `stretched = true` setzt `UiFlags.Chrome` auf die Box (füllt seinen Platz wie der Fensterkörper; RLO-UI-010 prüft dann die Listen darin), `false` → normaler Frame.

- [ ] **Step 1: Failing checks** in neuer Datei `UiChecks.Card.cs` (partial `Program`, aus dem UI-Lauf aufrufen wie `UiTokenChecks`):
  - `card: body inset`: Card bei (100,100,400,300) mit Titel → `Y == 100 + 40 + 12`, `X == 112`, `W == 376`, `Bottom == 388`.
  - `card: no title, no head`: ohne Titel → `Y == 112`, keine Box mit Fill `Rule`.
  - `card: fill and edge roles`: Box-Item hat `Fill == Panel`, `Edge == CardEdge`, `Radius == RadiusPanel`.
  - `card: on the grid`: alle Box-Kanten Vielfache von 4 bei Eingaben auf dem Raster.
  - `card rules: bare text on the surface is found`: Szene mit Surface-Box und Text direkt darin → `BareOnSurface == 1`; Text in einer Card darauf → `0`; Titelleiste (Chrome) → `0`.
- [ ] **Step 2:** Lauf → Build-Fehler bzw. FAIL.
- [ ] **Step 3: Implementieren** `UiDraw.Card`, `CardChrome`, `UiCardRules.BareOnSurface` (Item-Elternkette über `UiItem.Parent` hoch bis zur ersten Box mit `Fill != None`; zählt `Text`/`Icon` mit Ziel `Surface`, ohne `UiFlags.Chrome`). Sample in `UiPartsGallery` (Card mit Titel und Steuerelement rechts, Card ohne Titel). Dateien ins csproj.
- [ ] **Step 4: Regeln anpassen** in `docs/standards/ui.md`, je mit „*Amended 7 December 2026*“:
  - RLO-UI-002: „On a carded window a section is a card on the darker surface, its label in the card's head; there are no bands inside a card.“
  - RLO-UI-010: „A card stretched to the foot of the page is chrome like the window's body; the lists and frames inside it are checked.“
  - RLO-UI-018: Card als Kit-Teil nennen.
- [ ] **Step 5:** `--ui-screens` grün; Fail-once.
- [ ] **Step 6: Commit** `UI kit: the card, and a rule that finds words left bare on the surface`.

### Task 3: Opt-in-Fläche für Fenster mit Cards

**Files:**
- Modify: `Scripts/Ui/UiDraw.Chrome.cs` (`Window`)
- Modify: `Scripts/Ui/UiAppWindow.cs` (`Shell`), `UiAppWindow.Footed.cs` (`ShellFooted`, gleiche Erweiterung)
- Test: `UiChecks.Card.cs`

**Interfaces:**
- Produces: `UiDraw.Window(UiScene s, UiFrame frame, string place, IUiKeys keys, bool cards = false)`; `UiAppWindow.Shell(..., out float bottom, bool cards = false)` (zusätzlicher optionaler Parameter am Ende). Mit `cards`: Fenster-Fill `Surface`; Seitenraum `x = wx + Sidebar(falls Nav) + CardGap`, `w = wx + ww - CardGap - x`, `y = top + CardGap`, `bottom = wy + wh - CardGap`. Ohne `cards`: exakt wie heute.

- [ ] **Step 1: Failing checks:** `window: carded fill` (Fenster-Box `Fill == Surface` mit `cards: true`, `Panel` ohne); `window: carded room` (x/y/w/bottom wie oben, auf dem Raster); `window: plain unchanged` (Werte ohne `cards` identisch zu vorher, gegen die Formel `+ S5`/`+ S4`).
- [ ] **Step 2:** FAIL.
- [ ] **Step 3: Implementieren.** Die Seitenleiste (`Nav`) bleibt `Band`; auf `Surface` darf sie so bleiben, solange `--ui-screens` (Kontrast der Nav-Texte) grün ist.
- [ ] **Step 4:** `--ui-screens` grün (kein Screen nutzt `cards` bisher → keine Änderung sichtbar).
- [ ] **Step 5: Commit** `UI kit: a window may stand on the darker surface for cards`.

### Task 4: BizMan-Arbeitsseiten in Cards

**Files:**
- Modify: `Scripts/Ui/BizManPages.cs` (`Lay`: `Shell(..., cards: true)`; `Business`: Kopf in Card ohne Titel)
- Modify: `Scripts/Ui/BizManPages.Ops.cs` (`ManagersPage`, `PlanList`, `Form`, `TableBlock`, `SchedulePage`, `FactoryPage`, `DriversPage`, `StockPage`, `Facts`)
- Test: `RealLifeOverhaul.Build/EconomyCheck/UiChecks.BizOps.cs` (`BizOpsLayoutChecks`)

**Interfaces:**
- Consumes: `UiDraw.Card`, `UiCardBox`, `UiDraw.CardChrome`, `UiCardRules.BareOnSurface`, `Shell(..., cards)`.
- Produces: Aufteilung der Managers-Seite in drei Cards: **Pläne** (Titel `o.PlansTitle`, Breite `PlansW`), **Formular** (Titel `o.FormTitle`, Aktionen in der Kopfzeile über `HeadRight`, wenn `ActionsOnTitle`), **Tabelle** (Titel `o.TableTitle`, füllt bis `bottom`). Abstand zwischen Cards `CardGap`. Bisherige Abschnittstitel (`Title(...)`) entfallen dort, wo die Card-Kopfzeile sie trägt.

- [ ] **Step 1: Failing check** in `BizOpsLayoutChecks`: für jeden Zustand aus `UiSamples.BizOpsStates` in Englisch bei 1920×1080: `UiCardRules.BareOnSurface(s, say) == 0`, Meldung „bizops (state): every block stands in a card“. Zusätzlich für `purchasing`: genau drei Items mit `Edge == CardEdge` unterhalb des Firmenkopfs.
- [ ] **Step 2:** FAIL (heute liegt alles direkt auf dem Fenster).
- [ ] **Step 3: Implementieren.** Die Formular-Logik (Scrollbereich in `Form`, wenn zu hoch) bleibt; sie arbeitet jetzt im Body-Rechteck der Formular-Card. Leerzustände (`o.Plans.Length == 0`, `EmptyState`) liegen in einer Card, die den Raum füllt. `Behind()` (Scrim unter offenen Listen) deckt weiter die ganze Seite.
- [ ] **Step 4:** `--ui-screens` grün in allen Sprachen/Frames (Dead-Space-, Raster-, Kontrast-, Fokus-Checks). Wenn ein Dead-Space-Check auf einer gestreckten Card anschlägt: `stretched` prüfen, nicht die Regel lockern.
- [ ] **Step 5 (wenn Vorschau da):** `preview.ps1 -Only bizops -Shots 1080`, PNGs von `purchasing`, `pricing`, `schedule_full`, `factory` ansehen.
- [ ] **Step 6: Commit** `BizMan: the operations pages in cards on the darker surface`.

### Task 5: Übrige BizMan-Seiten und Portfolio in Cards

**Files:**
- Modify: `Scripts/Ui/BizManPages.cs` (`Portfolio`, `Summary`), `BizManPages.Parts.cs`, `BizManPages.Start.cs`, `BizManPages.Lines.cs`, `BizManPages.Logo.cs`
- Modify: `Scripts/Ui/README.md` (Abschnitt Kit-Bausteine: Card, Surface, opt-in)
- Test: `RealLifeOverhaul.Build/EconomyCheck/UiChecks.BizMan.cs`

**Interfaces:**
- Consumes: wie Task 4.
- Produces: jede Seite (`StartPage`, `InsightPage`, `PricingPage`, `DeliveriesPage`, `MarketingPage`, `SettingsPage`, `LogoPage`, `EstatePage`, `ClassicPage`, `InteriorPage`, `BuildingPage`, `Portfolio`) legt ihre Blöcke in Cards; jedes heutige `UiDraw.Band`/`UiRole.Band` auf diesen Seiten wird zur eigenen Card mit dem Abschnittslabel als Titel (Entscheidung 1a).

- [ ] **Step 1: Failing check** in `UiChecks.BizMan.cs`: für jeden BizMan-Zustand (die Fälle, die die Datei schon aufbaut) `BareOnSurface == 0` und „no band inside a card“ (kein Item mit `Fill == Band`, dessen Vorfahr eine Box mit `Edge == CardEdge` ist).
- [ ] **Step 2:** FAIL.
- [ ] **Step 3: Implementieren**, Seite für Seite; nach jeder Seite `--ui-screens` laufen lassen.
- [ ] **Step 4:** `--ui-screens` grün; README nachgezogen.
- [ ] **Step 5: Commit** `BizMan: every page and the portfolio in cards; sections are cards`.

### Phasenende 1

- [ ] Alle Checker grün (Befehle oben), Ergebnis gegen die Baseline.
- [ ] Mod mit `-p:InstallToGame=true` bauen; Besitzer prüft im Spiel BizMan (Purchasing, Pricing, Schedule, ein Laden, Portfolio) und schickt Screenshots. Feedback einarbeiten, bevor gemergt wird.
- [ ] `feature/ui-cards` nach `main` mergen (nur nach Freigabe des Besitzers).

---

## Phase 2 – BizMan kompakt (Branch `feature/ui-compact` von `main`)

### Task 6: Einzeiliger Firmenkopf

**Files:**
- Modify: `Scripts/Ui/UiFirmHead.cs` (`Lay`, `Height` → `Measure`)
- Modify: `Scripts/Ui/BizManPages.cs:198`, `Scripts/Ui/BizManPages.Ops.cs:76,150` (Aufrufer von `Height`)
- Test: `UiChecks.Card.cs` (Abschnitt firm head)

**Interfaces:**
- Produces: `public static float Measure(UiFirmHeadModel m, float w, IUiKeys keys)` → Höhe der Kopf-Card: `CompactRow + 2*S2` = 48 px bei einer Zeile, + `Badge + S2` je umgebrochener Zeile. `public const float CompactRow = 32f; public const float CompactLogo = 32f;` (`AvatarSmall`). `Lay` behält Signatur und Kommandos (`Name`, `Option`, `Place`, `Switch`, `Todo`, `Action`, `Help`).
- Reihenfolge in der Zeile: Logo-Kachel 32 · Name (`UiStyle.Hero`, ⌄ wenn wechselbar) · Art mit Glyphe (`Body`, `Text2`) · Adresse (Link) · Chips · „to do“-Link · [Lücke] · Öffnen-Schalter · Aktionen. Was nicht passt, bricht als Ganzes (Chips, dann to do) in eine zweite Zeile unter Art/Adresse; Name, Adresse und Aktionen bleiben in Zeile 1.

- [ ] **Step 1: Failing checks:**
  - `firm head: one line`: Muster-Firma (2 Chips, to do, 1 Aktion) bei `w = 1520` → `Measure == 48`.
  - `firm head: wraps when narrow`: gleiche Firma bei `w = 720` → `Measure == 76`; alle Ziele (Name, Place, Todo, Action) als Nodes vorhanden, keine Text-Überlappung (`UiCheckRules` Overlap-Prüfung, die `--ui-screens` schon nutzt).
  - `firm head: longest language`: mit der längsten Sprache der Samples, `w = 1520` → alle Labels ganz (`UiCheckRules`-Fit-Prüfung).
  - `firm head: lists open under it`: `ListOpen = true` → `ChoiceList`-Items beginnen unter der Namenszeile.
- [ ] **Step 2:** FAIL.
- [ ] **Step 3: Implementieren**; Aufrufer auf `Measure(m.Head, w, keys) + CardGap` umstellen.
- [ ] **Step 4:** `--ui-screens` grün (alle BizMan-/BizOps-Zustände, alle Sprachen/Frames).
- [ ] **Step 5: Commit** `BizMan: the firm's head on one line`.

### Task 7: Chip-Leiste über Tabellen und ⓘ statt Fußnotiz

**Files:**
- Create: `Scripts/Ui/UiDraw.ChipBar.cs`
- Modify: `Scripts/Ui/BizOpsModel.cs` (Felder), `Scripts/Ui/BizManPages.Ops.cs` (`Form`, `FormBody`, `PlanList`), `Scripts/Ui/BizMan/Ops/BizManScreen.Managers.cs` (`Purchasing`, `ManagerRows`, Press für `OpsNote`)
- Modify: `RealLifeOverhaul.Build/UiPreview/UiSamples.BizOps.cs` (`OpsPurchasing` setzt `HeadRow`)
- Test: `UiChecks.Card.cs`, `UiChecks.BizOps.cs`

**Interfaces:**
- Produces (`UiDraw`, game-free):
  ```csharp
  public static float FactChip(UiScene s, UiAt at, float x, float y, string label, string value, float most);      // label Muted + value Text on Field, height Chip; returns width
  public static float SwitchChip(UiScene s, UiAt at, float x, float y, string label, bool on, bool off, int command, int arg);   // label + small toggle; returns width
  public static float ChoiceChip(UiScene s, UiAt at, float x, float y, float w, string value, int command, int arg);   // field with chevron, height Chip
  // BizManPages (partial, BizManPages.Ops.cs), private:
  private static float ChipBar(UiScene s, UiAt at, BizOpsRow[] rows, float x, float y, float w, IUiKeys keys);       // lays Info/Switch/Choice/Stepper rows left to right, wraps at w; returns y under it
  ```
  `ChipBar` liegt in `BizManPages.Ops.cs` (braucht `BizOpsRow` und die Ops-Kommandos); die drei Chip-Teile in `UiDraw.ChipBar.cs`. Zeilenhöhe `Chip`, Abstand `S2`, Info-Chips links, Schalter/Dropdowns rechtsbündig in derselben Zeile, solange Platz ist.
- `BizOpsModel`: `public int HeadRow = -1;` (Index einer Choice-Zeile, die in der Card-Kopfzeile neben dem Titel steht), `public bool PlansNoteOpen;`.
- Neues Kommando `BizManPages.OpsNote` (in `Commands`-Array aufnehmen): Druck auf ⓘ schaltet `PlansNoteOpen`.
- Gilt für jede Seite, auf der `o.Table != null` und die Formularzeilen nur aus `Info`, `Switch`, `Choice`, `Stepper` bestehen; sonst bleibt das zweispaltige Formular (in seiner Card).

- [ ] **Step 1: Failing checks:**
  - `chip bar: wraps`: 6 Info-Chips + 3 Schalter bei `w = 600` → zwei oder mehr Zeilen, jede Zeile `Chip + S2` hoch, keine Überlappung, alles auf dem Raster.
  - `bizops (purchasing): the form is a bar`: Formular-Card-Höhe ≤ `CardHead + 2 * (Chip + S2) + 2 * CardPad` bei 1920×1080 Englisch.
  - `bizops (purchasing): table room`: Anzahl ganz sichtbarer Tabellenzeilen bei 1920×1080 Englisch ≥ 9 (vorher im Commit-Text den heutigen Wert notieren, laut Screenshot 5).
  - `bizops (purchasing): the note is behind ⓘ`: kein Text-Item mit `o.PlansNote` im Plan-Card-Body; ein Node mit Kommando `OpsNote` in der Plan-Card-Kopfzeile; mit `PlansNoteOpen = true` liegt ein `UiTooltipCard` mit dem Text vor.
  - Fokusweg: im Zustand `purchasing` mit Tasten erreicht der Fokus vom ersten Plan aus das ⓘ, das Manager-Dropdown, jeden Schalter und die erste Tabellenzeile (vorhandene Fokusweg-Hilfen von `--ui-screens` nutzen).
- [ ] **Step 2:** FAIL.
- [ ] **Step 3: Implementieren.** Purchasing setzt `o.HeadRow` auf die Manager-Zeile aus `ManagerRows`; dasselbe überall, wo `ManagerRows` eine Manager-Choice liefert. Hinweis-Tooltip mit `UiTooltipCard.Lay` (Modell: `UiTooltipModel` mit einem `Text`-Block) unter dem ⓘ, sichtbar bei `PlansNoteOpen` oder während Zeiger/Fokus auf dem ⓘ ruhen.
- [ ] **Step 4:** `--ui-screens` grün.
- [ ] **Step 5: Commit** `BizMan: the form over a table as a bar of chips, the plans' note behind an info mark`.

### Task 8: Die gewählte Zeile klappt auf

**Files:**
- Create: `Scripts/Ui/UiDataTable.Expand.cs` (partial)
- Modify: `Scripts/Ui/UiDataTable.cs` (Modellfelder, Zeilen-Layout verschiebt nach der gewählten Zeile)
- Modify: `Scripts/Ui/BizOpsModel.cs` (`Expand`), `Scripts/Ui/BizManPages.Ops.cs` (`TableBlock`, `FormBody`: `RowsHold` entfällt), `Scripts/Ui/BizMan/Ops/BizManScreen.Managers.cs` (`BuyTable`, `GoodFormHold` löschen)
- Modify: `RealLifeOverhaul.Build/UiPreview/UiSamples.BizOps.cs` (Zustände `purchasing_chosen`, `purchasing_empty` in `BizOpsStates` und im Switch)
- Modify: `docs/standards/ui.md` (Notiz bei RLO-UI-012/018: ein Aufklappbereich unter der gewählten Zeile ist der Ort für ihre Felder)
- Test: `UiChecks.Card.cs`, `UiChecks.BizOps.cs`

**Interfaces:**
- Produces:
  ```csharp
  public delegate void UiDataExpand(UiScene s, UiAt at, float x, float y, float w);
  // UiDataTableModel
  public float ExpandHeight;      // px under the Selected row; 0: none
  public UiDataExpand Expand;     // lays the chosen row's fields; called once, inside the rows' clip
  ```
  Tabelle: Zeilen nach `Selected` rücken um `ExpandHeight` nach unten; Bereich mit Fill `Row` und Haarlinie `Rule` darunter; `ContentHeight` wächst um `ExpandHeight`; Expand-Nodes liegen in der Liste zwischen gewählter und nächster Zeile (Steuerkreuz: Zeile → Felder → nächste Zeile).
- `BizOpsModel`: `public BizOpsRow[] Expand = new BizOpsRow[0];` (die Felder der gewählten Zeile). `BizManPages.Ops` setzt bei `o.Expand.Length > 0`: `t.ExpandHeight = Chip + 2 * S2` (bei Umbruch: Höhe aus `ChipBar` gemessen) und `t.Expand = (s, at, x, y, w) => ChipBar(s, at, o.Expand, x + S4, y + S2, w - S8, keys)`.
- `RowsHold` wird nicht mehr gelesen; das Feld bleibt vorerst im Modell (kleinere Merge-Fläche) und ist leer.

- [ ] **Step 1: Failing checks:**
  - `table: expand shifts rows`: 5 Zeilen, `Selected = 2`, `ExpandHeight = 48` → Oberkante Zeile 3 = Unterkante Zeile 2 + 48; `Expand` genau einmal mit `y` = Unterkante Zeile 2 aufgerufen.
  - `table: nothing chosen, no room`: `Selected = -1` → `Expand` nicht aufgerufen, Zeilen lückenlos.
  - `table: expand scrolls`: 40 Zeilen, `Selected = 39` → `ContentHeight` = 40 Zeilen + 48.
  - `bizops (purchasing vs purchasing_chosen): the table does not jump`: Oberkante der Tabellen-Card in beiden Zuständen gleich.
  - `bizops (purchasing_chosen): fields under the row`: Stepper-, Choice- und Switch-Nodes liegen vertikal zwischen Zeile 0 und Zeile 1; per Steuerkreuz von Zeile 0 nach unten erreichbar, dann weiter zu Zeile 1.
  - `bizops (purchasing_empty)`: keine Waren → Leerzustand füllt die Tabellen-Card, kein Expand.
- [ ] **Step 2:** FAIL.
- [ ] **Step 3: Implementieren.** In `BuyTable`: statt `_right = true; Heading(...); TextLine/ChoiceLine/SwitchLine` werden die drei Zeilen in `o.Expand` gesammelt (gleiche Zeilen-Arten und Kommandos wie bisher, damit `PressRow` unverändert greift; den Mechanismus, mit dem `TextLine`/`ChoiceLine`/`SwitchLine` in `o.Rows` schreiben, auf ein Ziel-Array umstellbar machen, z. B. ein Feld `_into`). `GoodFormHold` und die `RowsHold`-Zuweisung löschen. Die `Heading`-Zeile mit dem Produktnamen entfällt (die Zeile selbst nennt das Produkt).
- [ ] **Step 4:** `--ui-screens` grün.
- [ ] **Step 5: Commit** `UI kit: the chosen row opens under itself; purchasing keeps no room for it`.

### Phasenende 2

- [ ] Alle Checker grün; `Scripts/Ui/README.md` (Chip-Leiste, Aufklappzeile) und Haupt-`README.md` (Abschnitt zum Fork: „UI: Cards, kompakte BizMan-Seiten“) nachgezogen.
- [ ] Besitzer prüft im Spiel: Purchasing (Produkt wählen, Target ändern, Warehouse wählen, Picked), Pricing, Logistics, HR, ein Laden mit Öffnen-Schalter und fehlenden Anforderungen. Feedback einarbeiten.
- [ ] Merge nach `main` nach Freigabe.

---

## Phase 3 – Sortierung (Branch `feature/ui-sort` von `main`)

### Task 9: Sortierung mit Zuordnung zur Spielzeile im Kit

**Files:**
- Modify: `Scripts/Ui/UiDataSort.cs`
- Test: `UiChecks.Card.cs` (Abschnitt sort) oder neue `UiChecks.DataSort.cs`

**Interfaces:**
- Produces:
  ```csharp
  // UiDataSort
  public static void Apply(UiDataTableModel m, int column, bool down);   // every column Sortable; Key = i + 1 where 0; SortColumn/SortDown set; Sort(m); column < 0: game order, keys still set
  public static int ModelIndex(UiDataTableModel m, int shown);          // Rows[shown].Key - 1, or shown when Key == 0; -1 when shown is out of range
  public static int ShownIndex(UiDataTableModel m, int model);          // inverse, -1 when not shown
  ```
  `Selected` ist vor `Apply` ein **Modellindex** (Spielzeile) und danach der Anzeigeindex (`Sort` macht das schon); ein `Selected` außerhalb von `RowCount` wird zu -1.

- [ ] **Step 1: Failing checks:**
  - `sort: figures down first`: Zahlen-Spalte, `Apply(m, 1, true)` → `ModelIndex(m, 0)` = Index des größten Werts.
  - `sort: words up first`: `UiDataSort.StartsDown(Text) == false`; nach `Press` auf Text-Spalte aufsteigend.
  - `sort: selected follows`: `Selected = 3` (Modell) → nach `Apply` gilt `ModelIndex(m, m.Selected) == 3`.
  - `sort: stale selection`: `Selected = 7` bei `RowCount = 5` → nach `Apply` `Selected == -1`, keine Ausnahme.
  - `sort: no figure last`: Zeilen mit `Sorts[c] = None` stehen in beiden Richtungen am Ende.
  - `sort: stable and deterministic`: gleiche Werte behalten die Spielreihenfolge; zweimal `Apply` → identische Reihenfolge.
  - `sort: keys filled`: nach `Apply` hat jede Zeile `Key == ModelIndex + 1`; `ShownIndex(ModelIndex(x)) == x`.
  - `sort: game order`: `Apply(m, -1, false)` → Reihenfolge unverändert, Keys gesetzt.
- [ ] **Step 2:** FAIL.
- [ ] **Step 3: Implementieren.**
- [ ] **Step 4:** EconomyCheck grün (auch Stocks/RivalStaff unverändert).
- [ ] **Step 5: Commit** `UI kit: a table sorted in the kit keeps each row's own index`.

### Task 10: Alle BizMan-Tabellen sortierbar

**Files:**
- Modify: `Scripts/Ui/BizMan/BizManScreen.cs` (Sortier-Zustand, Reset beim Schließen), `BizMan/BizManScreen.Press.cs`, `BizMan/BizManScreen.Parts.cs` (`Heads`, Deliveries), `BizMan/BizManScreen.Portfolio.cs`, `BizMan/Ops/BizManScreen.Managers.cs`, `BizMan/Ops/BizManScreen.Ops.cs`, `BizMan/Ops/BizManScreen.Plant.cs`, `BizMan/Ops/BizManScreen.Schedule.cs`
- Create: `RealLifeOverhaul.Build/EconomyCheck/UiSortSourceChecks.cs`
- Modify: `docs/standards/ui.md` (neue Regel oder Ergänzung zu RLO-UI-014: „A table sorted in the kit presses the game's row by its key, never by its place“), `Scripts/Ui/README.md`
- Test: `UiSortSourceChecks.cs`

**Interfaces:**
- Consumes: `UiDataSort.Apply`, `ModelIndex`, `ShownIndex`, `Press`.
- Produces (BizManScreen, privat): `Dictionary<int, (int column, bool down)> _sorts` je Tabelle, Schlüssel `command base + _shown` (Tabelle und Seite); `private int Row(int shown)` → `UiDataSort.ModelIndex(<die Tabelle des Kommandos>, shown)`. Zurücksetzen, wenn BizMan schließt; erhalten beim Wechsel von Plan, Tab oder Seite.
- Verhalten: Spalten, die das Spiel sortiert (`Heads()` findet einen Button), drücken weiter den Button des Spiels und löschen die Kit-Sortierung der Tabelle; jede andere Spalte sortiert im Kit (`UiDataSort.Press`, danach `Apply` bei jedem Modellaufbau). `_good`, `_crew`-Index u. Ä. bleiben **Modellindizes**; vor `Apply` wird `t.Selected` als Modellindex gesetzt.

- [ ] **Step 1: Failing source check** `UiSortSourceChecks.cs` (liest `Scripts/Ui/BizMan/**/*.cs` als Text, wie `UiPressChecks`): jede `case`-Zeile mit `UiDataTable.Row`, `.Less`, `.More`, `.Type`, `.Pick`, `.Act`, `.Mass`, `.Done` reicht `Row(arg)` weiter, nicht `arg`; Ausnahme nur mit Kommentar `// game-sorted` in derselben Zeile. Meldung: „bizman sort: <Datei>:<Zeile> passes a shown row as the game's row“. In `Main` registrieren (Flag `--ui-press` mitlaufen lassen).
- [ ] **Step 2:** Lauf → FAIL an allen heutigen Stellen.
- [ ] **Step 3: Implementieren:** alle Tabellen-Modelle bekommen `Sorts` (Zahlen aus den Modellen des Spiels, z. B. `p.Target`, `p.Price`, `p.WarehouseStock`; Text-Spalten ohne `Sorts`), danach `UiDataSort.Apply(t, column, down)`; Head-Handler wie oben; jede Handler-Stelle über `Row(arg)`.
- [ ] **Step 4:** Source-Check und `--ui-screens` grün; Mod-Build 0/0.
- [ ] **Step 5: Commit** `BizMan: every table sorts by every column; presses reach the game's own row`.

### Phasenende 3

- [ ] Alle Checker grün, README/ui.md nachgezogen.
- [ ] Besitzer prüft im Spiel je Tabelle: nach einer Zahlen- und einer Text-Spalte sortieren, dann eine Zeile wählen, Target ändern, tippen, Warehouse setzen – es muss die angezeigte Ware sein. Tabellen: Purchasing, Pricing, Logistics, Deliveries, HR (inkl. Zuweisen), Headhunters, Factory, Drivers, Stock, Schedule-Crew, Portfolio.
- [ ] Merge nach `main` nach Freigabe.

---

## Danach

Schritt 4 der Spec (übrige Vorlagen und Screens auf Cards, ihre Tabellen sortierbar) bekommt einen eigenen Plan, sobald
Phase 1–3 im Spiel abgenommen sind, mit der Reihenfolge der Screens nach Wunsch des Besitzers. Die Bausteine aus Task 1–3, 8
und 9 (`Card`, `BareOnSurface`, `Shell(..., cards)`, `Expand`, `Apply`/`ModelIndex`) sind dafür die Grundlage.
