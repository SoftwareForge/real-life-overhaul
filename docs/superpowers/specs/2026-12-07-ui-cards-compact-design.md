# Design: Cards, kompakte Köpfe und sortierbare Tabellen im RLO-Kit

Stand: 7. Dezember 2026 · Fork von Real Life Overhaul (Upstream bei 1.0.42, `cc084d214`)

## Absicht und Warum

Die Screens der Mod verschenken Platz und haben kaum sichtbare Gliederung. Beispiel BizMan › Purchasing (HQ): Die
Produkttabelle mit den Einkaufsmengen ist der wichtigste Teil der Seite, bekommt aber nur etwa ein Drittel der Höhe.
Der Firmenkopf (96-px-Logo, ~150 px hoch) hat kaum Funktion. Über der Tabelle bleibt eine leere Fläche stehen, die für die
Felder eines gewählten Produkts freigehalten wird (`GoodFormHold()` in `BizManScreen.Managers.cs`). Alles steht auf einer
einzigen flachen Slate-Fläche, und Abschnitte trennen sich nur durch Überschriften.

Der Besitzer des Forks will:

1. ein **Card-Layout**: Inhalt und Hintergrund haben leicht unterschiedliche Farben, damit klar ist, was zusammengehört;
2. **vertikal kompakter**: Nebensachen (Kopf, Formularzeilen) schrumpfen, der eigentliche Inhalt (Tabelle) bekommt den Platz;
3. **jede Tabellenspalte sortierbar**.

Purchasing ist nur das Anschauungsbeispiel. Die Änderungen sollen ausdrücklich auch andere Screens treffen.

Der Besitzer hat im Browser-Mockup **Variante B** gewählt
(`.superpowers/brainstorm/60341-1796650244/content/purchasing-layout.html`). Die Merkmale von B:

- Fenster-Fläche dunkler, Blöcke als Cards in der bisherigen Slate-Farbe mit feiner Kante und eigener Kopfzeile.
- Firmenkopf als **eine Zeile** (kleines Logo, Name ⌄, Art, Adresse, rechts die Aktionen).
- Vertrag als **schmale Leiste**: der Name und das Manager-Dropdown in der Card-Kopfzeile, die Aktionen rechts daneben,
  darunter eine Zeile aus Info-Chips (Next delivery, Order by, Total) und kompakten Schaltern.
- Die Agentenliste ohne den Fließtext am Fuß: Der Hinweis wandert hinter ein ⓘ in der Card-Kopfzeile (als Tooltip).
- Alle Tabellenköpfe sortierbar, die aktive Sortierung in Cyan mit Pfeil.
- Die Felder des gewählten Produkts (Target-Stepper, Designated warehouse, Picked) **klappen direkt unter seiner Zeile auf**,
  statt Platz über der Tabelle zu belegen.

## Ziele

- G1: Ein Card-Baustein im Kit, den die Vorlagen nutzen. Die Fensterfläche wird dunkler, Cards behalten das Slate.
- G2: Alle BizMan-Seiten bekommen den einzeiligen Firmenkopf.
- G3: Die BizMan-Arbeitsseiten (Vorlage `BizManPages.Ops.cs`) zeigen Infozeilen und Schalter über einer Tabelle als
  Chip- und Schalterleiste; Aktionen stehen in der Card-Kopfzeile.
- G4: Felder, die das Spiel für eine gewählte Tabellenzeile zeigt, klappen unter dieser Zeile auf. Es wird kein Platz
  mehr vorgehalten.
- G5: Jede Spalte jeder gespiegelten Tabelle lässt sich sortieren.
- G6: Danach werden die übrigen Vorlagen (`UiInfoPanel`, `UiInfoView`, `UiAppWindow`, `UiDecision`, `UiPhone` und die
  älteren `UiListDetail`, `UiSessionSteps`, `UiForm`) auf Cards umgestellt, einzeln und nach Feedback des Besitzers.

## Nicht-Ziele

- Keine neue Schrift, keine neuen Icons (das bräuchte einen Bundle-Neubau mit Unity 2022.3.62f2).
- Kein Umbau einzelner Screens außerhalb der Vorlagen, solange eine Vorlagenänderung reicht.
- Keine Theme-Auswahl und keine Option „altes Layout“. Es gibt einen Look.
- Keine Änderung an der Spiellogik. Das Kit spiegelt weiter nur und drückt die Widgets des Spiels (RLO-UI-014).

## Anti-Ziele (wäre ein Fehlschlag, auch wenn es technisch läuft)

- Eine Änderung, die sich über viele Screens verteilt und jedes Upstream-Update zur Konfliktschlacht macht.
- Ein Klick oder Tastendruck auf eine sortierte Zeile, der die falsche Zeile des Spiels trifft.
- Cards, die wie „Web-Dashboard“ wirken (Schatten, Verläufe, runde Riesenecken). Die Regeln RLO-UI-015 (flach, keine
  Effekte) und die 4-px-Ecken bleiben.
- Eine kompaktere Seite, die nicht mehr in allen elf Sprachen passt oder unter 13 px Schrift fällt.

## Rahmenbedingungen

- **Upstream-Updates werden weiter gemergt.** Die Änderungen gehören deshalb in die gemeinsamen Bausteine: `UiTokens`,
  `UiDraw.*`, die Vorlagen, `UiFirmHead`, `BizManPages*.cs` und die Tabellen-Komponente (`UiDataTable`, `UiDataSort`).
Dazu kommen kleine Eingriffe in die Screens, deren Tabellen für die Sortierung freigeschaltet werden. Konflikte
  beim Merge sind akzeptiert, sollen aber auf wenige Dateien begrenzt bleiben.
- Die Regeln in `docs/standards/ui.md` gelten weiter: RLO-UI-001 (alle Werte aus `UiTokens`), 003 (4-px-Raster),
  004 (Text passt in elf Sprachen, mindestens 13 px), 006 (Kontrast ≥ 4.5:1 bzw. 3:1), 010 (keine tote Fläche über 48 px),
  012, 015 und 018 (neue Bausteine als wiederverwendbare Kit-Teile mit Sample und Checks).
- Wo eine Regel dem Wunsch widerspricht, wird die Regel **bewusst** angepasst: im Standard mit Datum und Begründung, so
  wie Upstream das macht („Amended …“), nie durch Umgehen des Checkers.
- Die Checker in `RealLifeOverhaul.Build` (EconomyCheck mit `UiChecks*.cs`, StandardCheck) müssen grün bleiben. Neue
  Farbrollen brauchen Kontrastprüfungen, neue Bausteine ein Sample in der Galerie (`UiPartsGallery`).
- Build: `dotnet build RealLifeOverhaul.Build/RealLifeOverhaul.csproj -c Release "-p:GameManaged=G:\Steam\steamapps\common\Big Ambitions\Big Ambitions_Data\Managed"`
  muss mit 0 Warnungen und 0 Fehlern enden. Ob es im Spiel richtig aussieht, prüft der Besitzer selbst und schickt Screenshots.
- Codestil des Besitzers: Kommentare auf Englisch, Dateien möglichst nicht über ~500 Zeilen (viele bestehende Dateien sind
  schon größer; neue Teile in eigene Part-Dateien), Ordner nach Thema, README bei größeren Schritten nachziehen, Tests wo sinnvoll.

## Ansätze

| | Ansatz | Abwägung |
|---|---|---|
| **A (gewählt)** | Das Kit von unten umbauen: Card-Baustein und neue Rollen in Tokens und `UiDraw`, die Vorlagen nutzen sie; ein kompakter Firmenkopf; die Sortierung an der einen Stelle, wo Spieltabellen gespiegelt werden | Alle Screens auf den Vorlagen ziehen mit, die Änderungen liegen in ~10–20 Dateien. Screens mit eigenem Aufbau brauchen eventuell Nacharbeit. |
| B | Nur Token-Werte ändern (Töne, Abstände, Zeilenhöhen) | Fast konfliktfrei, aber keine echten Cards, keine Sortierung, die vorgehaltene Fläche bleibt. Erfüllt die Wünsche nur halb. |
| C | Jeden Screen einzeln neu gestalten | Pro Screen optimal, aber riesiger Aufwand und Konflikte bei jedem Update. Widerspricht dem Upstream-Ziel. |

Der Besitzer hat A gewählt, weil er Upstream-Updates weiter übernehmen will.

## Was entschieden ist

### 1. Cards und Farben (alle Vorlagen)

- Die **Fensterfläche** eines App-Fensters wird dunkler als heute. Im Mockup war das `#1C2733`, gegenüber dem Panel `#2B3A4A`.
- **Cards** liegen auf dieser Fläche in der bisherigen Panel-Farbe, mit 1-px-Kante (im Mockup ~9 % Weiß) und 4-px-Ecken,
  ohne Schatten.
- Eine Card hat eine **Kopfzeile**: Titel in Großbuchstaben links, rechts optional Steuerelemente (Dropdown, Aktionen, ⓘ),
  darunter eine Haarlinie.
- Dafür kommen neue Farbrollen in `UiRole` und `UiTokens.Colours` (z. B. Fensterfläche und Card-Kante; Namen und genaue
  Werte legt der Builder fest, siehe unten). Dazu kommt ein Baustein in `UiDraw` (z. B. `UiDraw.Card`), der Fläche, Kante,
  Kopfzeile und Innenabstand zeichnet und den Platz für den Inhalt zurückgibt.
- Die Navigation links im Fenster bleibt wie sie ist (dunkler Streifen). Sie wird keine Card.
- **Die dunklere Fläche gibt es nur für umgestellte Fenster** (Entscheidung des Planers): Eine Vorlage oder ein Fenster
  schaltet sie zusammen mit ihren Cards ein. Nicht umgestellte Screens behalten vorerst ihr Panel-Slate. Grund: `Field`,
  `Row` und `Band` sind halbtransparente Abdunklungen, die auf `#2B3A4A` abgestimmt sind. Auf der dunklen Fläche würden
  Eingabefelder und Buttons ohne Card fast verschwinden.
- **Abschnitte werden Cards** (Entscheidung des Besitzers, 1a): Was heute als dunkleres Band mit Großbuchstaben-Label
  gegliedert ist (`UiRole.Band`, z. B. die Gruppen in `UiAppWindow`), wird auf umgestellten Seiten eine eigene Card mit
  dem Label in der Kopfzeile. Innerhalb einer Card gibt es keine Bänder mehr. RLO-UI-002 („a section stands on a darker
  band“) wird entsprechend geändert, mit Datum und Begründung.

### 2. Firmenkopf in einer Zeile (alle BizMan-Seiten)

- `UiFirmHead` bekommt eine einzeilige Form, etwa 48 px hoch: Logo-Kachel klein (im Mockup 32 px), Name in der
  Titelgröße mit ⌄, wenn er zu anderen Firmen wechselt, · Art mit Glyphe · Adresse als Cyan-Link, dann die Status-Chips,
  der „to do“-Link, der Öffnen-Schalter und rechts die Aktionen (z. B. EconoView mit Tastenkappe).
- Die Klapplisten (Firmenwahl, Anforderungen) öffnen weiter darunter wie heute.
- Der Kopf steht selbst als schmale Card über dem Seiteninhalt.

### 3. Info- und Schalterleiste über einer Tabelle (BizMan-Arbeitsseiten)

- Wo die Ops-Vorlage heute Infozeilen (Label links, Wert rechts) und Schalterzeilen untereinander zeigt und darunter
  eine Tabelle folgt, zeigt sie:
  - in der **Card-Kopfzeile**: den Titel (z. B. den Namen des Vertragspartners), ein Hauptdropdown (z. B. Manager), wenn
    es eines gibt, und die Aktionen rechts;
  - im **Card-Körper**: eine Zeile aus **Info-Chips** (Label grau, Wert weiß) und rechts kompakte Schalter (Label neben
    dem Toggle) sowie Dropdowns. Bei Platzmangel bricht die Zeile um.
- **Beschriftungen bleiben wie heute** (Entscheidung des Besitzers, 2a): Die gekürzten Labels aus dem Mockup („Order by“,
  „Total“, „Repeating“, „Delete“ …) werden nicht übernommen. Es gelten die bestehenden Texte des Spiels und der Mod. Die
  Chip-Zeile darf dafür auf eine zweite Zeile umbrechen.
- Hinweistexte am Fuß einer Liste (wie „Each purchasing agent runs one plan…“) wandern hinter ein ⓘ in der Card-Kopfzeile,
  als Tooltip mit dem vorhandenen Tooltip-Baustein.

### 4. Gewählte Zeile klappt auf

- Felder, die das Spiel für eine gewählte Tabellenzeile zeigt, stehen in einem **Aufklappbereich direkt unter dieser
  Zeile**, in einer Zeile nebeneinander (Stepper, Dropdown, Schalter).
- Ist nichts gewählt, wird **kein** Platz dafür freigehalten. `RowsHold`/`GoodFormHold` entfällt für diesen Fall.
- Der Aufklappbereich scrollt mit der Tabelle. Tastatur und Pad erreichen seine Felder in der Reihenfolge Zeile → Felder → nächste Zeile.

### 5. Sortierung (alle gespiegelten Tabellen)

- Jede Spalte jeder Tabelle, die Daten des Spiels zeigt, wird sortierbar.
- **Umsetzung als allgemeiner Mechanismus in `UiDataTable`/`UiDataSort`** (Entscheidung des Planers): eine
  Anzeigereihenfolge über den Zeilen des Modells, die jede Tabelle einzeln einschaltet. Das ist nötig, weil der in
  `Heads()` (`BizManScreen.Parts.cs`) liegende Spiegel nur Pricing und Portfolio bedient. Die meisten Tabellen (Purchasing,
  Deliveries, HR, Logistik; außerhalb von BizMan Employees, Construction, Company, Market, Estate …) bauen ihr Modell selbst.
- **Freischaltung Tabelle für Tabelle**, jeweils mit Prüfung aller Handler für Auswahl, Drücken und Stepper dieses Screens:
  in Schritt 3 alle BizMan-Tabellen, die übrigen zusammen mit der Umstellung ihres Screens in Schritt 4. Stocks und
  RivalStaff sortieren schon im Kit und bleiben, wie sie sind.
- Wo das Spiel selbst sortiert (sein Spaltenkopf ist ein Button, siehe `Heads()`), drückt das Kit weiter den Button des Spiels.
- Sonst sortiert das **Kit selbst** mit dem bestehenden `UiDataSort` (Zahlen über `UiDataRow.Sorts`, Text über die Worte).
  Dabei gilt:
  - Jede Kit-Zeile trägt den Index ihrer Spielzeile. Auswahl, Drücken, Aufklappen und Felder gehen **immer** an die
    Spielzeile, nie an die Anzeigeposition.
  - Erster Klick: Zahlen absteigend, Text aufsteigend (`UiDataSort.StartsDown`). Zweiter Klick dreht die Reihenfolge.
  - Die Sortierung bleibt bestehen, solange der Screen offen ist (Wechsel zwischen Plänen oder Tabs eingeschlossen).
    Beim Schließen fällt sie auf die Reihenfolge des Spiels zurück.
### Reihenfolge

1. **Cards und Farben:** Rollen, Baustein, opt-in-Fläche, BizMan-Fenster und -Seiten in Cards (Bänder werden Cards).
   Danach testet der Besitzer im Spiel.
2. **BizMan kompakt:** einzeiliger Kopf, Info-/Schalterleiste, aufklappende Zeile. Test.
3. **Sortierung:** Mechanismus in `UiDataTable`, freigeschaltet für alle BizMan-Tabellen. Test.
4. **Übrige Vorlagen und Screens auf Cards**, eine nach der anderen, jeweils mit Sortierung der Tabellen und Screenshot-Feedback.

Jeder Schritt ist ein eigener Branch mit Merge in `main` (dem Fork), README und `docs/standards/ui.md` werden mitgezogen.

## Was beim Builder liegt

- Namen und genaue Werte der neuen Farbrollen, solange der Kontrast-Check grün ist und die Fläche sichtbar dunkler als die
  Cards ist. Der Mockup-Wert `#1C2733` ist der Ausgangspunkt.
- Abstände zwischen Cards und innerhalb (aus den bestehenden Schritten `S1`–`S16`; im Mockup ~8 px zwischen Cards,
  ~12 px innen).
- Die API des Card-Bausteins und wie die Vorlagen ihn aufrufen.
- Welche BizMan-Seiten neben Purchasing die Leiste aus Schritt 3 bekommen. Gemeint ist jede Seite mit dem Muster
  „Infozeilen/Schalter über Tabelle“. Seiten mit anderem Aufbau (Schedule-Board, Factory, Drivers, Stock) behalten
  ihren Aufbau und bekommen nur Cards.
- Wie die Checker erweitert werden (Kontrast der neuen Rollen, Galerie-Samples, ggf. angepasste Regeln mit dokumentierter
  Begründung).
- `.superpowers/` in die `.gitignore` aufnehmen.
