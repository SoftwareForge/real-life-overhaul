# Apps anheften und anordnen (Handy und Vollmenü-Leiste): Kurzdesign

Stand 2026-12-08. Die Recherche dazu steht in `.superpowers/research/2026-12-08-app-order.md`.

## Warum
- Häufig genutzte Apps liegen hinter Ordnern und Seiten und brauchen deshalb 3 bis 4 Klicks. Der Rückweg kostet
  genauso viele.
- Der Owner spielt mit der Spieloberfläche, das RLO-Kit ist aus. Seine Auflösung ist 3840x1600.

## Entscheidung des Owners (2026-12-08)
- Der Vorschlag passt: anheften mit Reihenfolge, „Back“ führt auf Seite 1. Drag & Drop ist nicht nötig, solange sich die
  Apps irgendwie anordnen lassen.

## Ansätze
- **Gewählt: (c) Anheften mit Reihenfolge.** Das erweitert das vorhandene „Moving an app“ (`PhoneLayout`,
  `PhoneLayoutRules.View`, `PhoneMove`), ohne Harmony.
- **Verworfen:**
  - (a) Ein Menü in den Mod-Optionen: Dort gibt es nur feste Dropdowns.
  - (b) Drag & Drop: Das ist mehr Aufwand und unnötig.
  - (d) Eine eigene Schnellzugriff-Reihe: Sie ist fragil.

## Design
1. **Angeheftete Apps (Pins):**
   - Eine geordnete Liste beliebiger Apps: Spiel-Apps, Mod-Apps und Apps anderer Mods, erkannt am Namen des Buttons.
   - Die Pins stehen auf dem HUD-Handy **und** in der Leiste des Vollmenüs vorne, in genau dieser Reihenfolge.
   - Danach folgen die nicht angehefteten Spiel-Apps, die Ordner, lose Mod-Apps und fremde Apps, wie heute.
   - Das bisherige Dock („zuerst“, höchstens 2) geht in den Pins auf. Vorhandene Dock-Einträge werden zu Pins.
2. **Spiel-Apps sind beweglich:**
   - Jede Spiel-App lässt sich anheften, auf die Startseite legen oder in einen der Ordner schieben, etwa selten genutzte
     wie VoogleMaps, Rivals oder MarketInsider.
   - Ordner-Badges zählen auch Spiel-Apps.
3. **Bedienung:**
   - Ein Rechtsklick auf **jede** App auf dem HUD-Handy öffnet das Listenfenster wie heute.
   - Neue Einträge: „Pin“, „Move left“, „Move right“, „Unpin“.
   - Die vorhandenen Einträge bleiben: Ordner, Startseite.
   - Die Leiste übernimmt automatisch dieselbe Ordnung. Einen Rechtsklick auf der Leiste gibt es weiterhin nicht, weil das
     Fenster dort unsichtbar wäre.
4. **„Back“ führt immer auf Seite 1** der Startseite. Das gilt für das Handy und die Leiste. Heute führt es auf die
   zuletzt gesehene Seite.
5. **Speicher:**
   - `PlayerPrefs["reallife.phone.layout"]` in Version 2 mit Pin-Liste und Orten.
   - Eine Zeile der Version 1 wird übernommen. Unbekannte Teile und unbekannte Apps bleiben erhalten und werden
     übersprungen.
   - Der Knopf „Put every app back in its folder“ setzt alles zurück, auch die Pins und die Orte der Spiel-Apps.
6. **Kit:** Das Kit behält seinen eigenen Speicher (`reallife.apps.deck`). Das ist eine Entscheidung des Planers, siehe
   unten.

## Nicht-Ziele
- Kein Drag & Drop.
- Keine Tasten für Apps. Sie sind optional möglich, bleiben aber im Backlog.
- Keine Änderung am Kit.

## Entscheidungen des Planers (zum Prüfen)
- **Getrennter Speicher von Kit-Leiste und Pins.** Sonst verändern sich beide gegenseitig. Das Modell von `UiAppDeck`
  darf wiederverwendet werden.
- **Keine Höchstzahl für Pins.** Mehr Pins, als auf Seite 1 passen, laufen auf die nächste Seite weiter.
- **Neue Locale-Keys** kommen nur ans Ende von en/pt/zh-cn, per Skript.

## Dem Umsetzer überlassen
- Ob die Pin-Logik `UiAppDeck` wiederverwendet oder in `PhoneLayout` eigenständig wird.
- Der genaue Wortlaut der Menüeinträge.
