# Backlog (Owner-Wünsche und gefundene Bugs)

Stand 2026-12-07. Reihenfolge = vom Owner gewünschte Priorität, soweit genannt.

## In Arbeit
- **Zurück/Vor-Verlauf** in der Spieloberfläche (Maus-Seitentasten). Spec `specs/2026-12-07-zurueck-verlauf-design.md`, Branch `feature/history-back`.
- **Preisstrategie** auf der Pricing-Managers-Seite des Spiels. Spec `specs/2026-12-07-preisstrategie-spiel-ui-design.md`, Branch `feature/pricing-gameui`.

## Erledigt
- Departures-Knopf zeigt nichts: behoben (`fix/departures-list`, 4c91a96bb), im Spiel getestet.

## Als Nächstes
- **Businesses-Liste in BizMan vergisst die Sortierung** (FB3, Bug auch im Grundspiel): Nach Schließen und Öffnen zeigt der
  Kopf noch den Pfeil, die Zeilen sind aber nicht mehr so sortiert. Fix gilt für die Spieloberfläche und das Kit. Beim Öffnen
  wird die Reihenfolge geprüft, und wenn sie nicht stimmt, wird der Kopf des Spiels gedrückt (höchstens zweimal).
  Brief-Vorlage: `fb-3-brief.md`. Owner: bald, parallel zur Tabellenbreite.
- **Personal-Übersicht über alle Betriebe**, mit eigener F-Taste:
  - Auslöser war BAScheduler (wird deinstalliert). Dem Owner gefiel dort:
    - der schnelle Zugriff per F9
    - die Anzeige, wen man einstellen sollte und wer überflüssig ist
  - RLO rechnet den Einstellbedarf schon (die „Hire“-Stufen des Rota-Planers), zeigt ihn aber nur je Betrieb und versteckt.
  - „Überflüssig“ gibt es noch nicht ausdrücklich.
  - Owner (2026-12-07): **F9**. Vorerst reichen „einstellen“ und „überflüssig“ je Betrieb, weil er viele einstellen oder
    entfernen muss.
  - Bonus: welche Mitarbeiterwünsche man streichen sollte, z. B. jemand mit 4-Tage-Wunsch, der fehlende Stunden nicht
    füllen kann. Ob die Daten das hergeben, wird geprüft (`staff-overview-recon.md`).
- **Verkaufszahlen am Lieferziel**: Auf der Logistics-Managers-Seite des Spiels soll bei gewähltem Ziel, sofern es ein
  eigener Betrieb ist, dessen Verkauf je Produkt zu sehen sein. Dann muss man beim Anpassen der Liefermengen nicht mehr
  mehrfach zwischen Betrieb und Logistik springen. Recherche: `stop-sales-recon.md`.
  Owner: es reichen **verkauft pro Tag** und **aktueller Bestand** je Produkt. Design freigegeben: `specs/2026-12-07-lieferziel-verkauf-design.md` (zwei Spalten „In shop“, „Sold/day“ rechts neben „Runs out in“).
- **RLO-Apps in Spieloptik nutzen die Breite nicht** (21:9, 3840x1600):
  - Spalten sind fest, Text wird mit „…“ abgeschnitten, die letzte Spalte bleibt halb leer.
  - Beispiel: Company › Rota (Screenshot vom 2026-12-07; Spalten „Hours a week“, Skills, „Asks …“ abgeschnitten).
  - Gilt vermutlich für alle `GameUi`-Tabellen (`TableSpec`/`DataTable`, game-ui.md §30).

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
