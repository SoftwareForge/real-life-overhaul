# Backlog (Owner-Wünsche und gefundene Bugs)

Stand 2026-12-07. Reihenfolge = vom Owner gewünschte Priorität, soweit genannt.

## Erledigt
- Departures-Knopf zeigt nichts: behoben, im Spiel getestet.
- Zurück/Vor-Verlauf (Maus-Seitentasten): in main, im Spiel getestet.
- Preisstrategie auf der Pricing-Managers-Seite: in main, im Spiel getestet.
- Businesses-Liste in BizMan vergisst die Sortierung (FB3): in main, getestet; Spalte „Business Type“ nachgezogen.
- Tabellenbreite der RLO-Apps (21:9): in main, getestet („viel besser“).
- Obere Leiste im Vollmenü (Platz und Mausrad): in main, getestet.
- Fondsrendite in EconoView › Investments: in main, getestet.
- Verkaufszahlen am Lieferziel („In shop“, „Sold/day“ auf den Zielkarten der Logistics-Managers-Seite): in main, Test offen.
- Personal-Übersicht auf F9 (Company › Rota) mit Planer-Fix für Einstellungen: in main, Test offen.

## In Arbeit
- **Rota ohne unbesetzte Stunden** (jede Stufe außer „As it is“ schließt Stunden ohne Kasse; Schließen vor Mindeststunden),
  Spec `specs/2026-12-08-rota-ohne-luecken-design.md`.
- **Logistik-Spalten nachbessern:** Abstand im Kopf neben „Runs out in“, „In shop“ und „Sold/day“ sortieren selbst.
- **Recherche LLM-Nachrichten** (Flare u. a.: Antworten oberflächlich oder am Thema vorbei, auch mit 8B-Modellen):
  Kontext-Problem oder etwas anderes?
- **Recherche Apps neu anordnen** (Handy und obere Menüleiste, im Spiel per Menü oder Drag & Drop; häufige Apps mit
  weniger Klicks).

## Als Nächstes
- **Bonus „wen ersetzen und warum“** (Spalte „Replace“ in der Personal-Übersicht plus eine Zeile im Planer), Spec
  `specs/2026-12-08-personal-uebersicht-design.md`.

## Später
- **Abgeschnittene Texte** in den RLO-Tabellen: nach der Tabellenbreite (getestet 2026-12-07) ist es viel besser, aber
  noch viele Texte werden mit „…“ gekürzt. Owner: später eine Lösung suchen (z. B. Tooltip, Umbruch, kürzere Texte).

## Geparkt

- FB4: normale Zahlen-Eingabefelder im RLO-Kit.
- Karten-Umbau der RLO-Oberfläche (`feature/ui-cards`), Phase 2–3.
- Kit-only-Funktionen in die Spieloberfläche holen. Siehe `research/2026-12-07-spiel-ui-bestandsaufnahme.md`. Darunter:
  - Lieferanten-Link
  - „Spoils in“
  - Party- und Personal-Events
  - Designer-Extras
  - Overlay-Fakten
  - „Up next“
  - Optionen der Bedürfnisleiste
