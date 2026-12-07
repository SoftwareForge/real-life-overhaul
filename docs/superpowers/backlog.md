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

## Als Nächstes
- **Verkaufszahlen am Lieferziel**: Auf der Logistics-Managers-Seite des Spiels soll bei gewähltem Ziel, sofern es ein
  eigener Betrieb ist, dessen Verkauf je Produkt zu sehen sein. Dann muss man beim Anpassen der Liefermengen nicht mehr
  mehrfach zwischen Betrieb und Logistik springen. Recherche: `stop-sales-recon.md`.
  Owner: es reichen **verkauft pro Tag** und **aktueller Bestand** je Produkt. Design freigegeben: `specs/2026-12-07-lieferziel-verkauf-design.md` (zwei Spalten „In shop“, „Sold/day“ rechts neben „Runs out in“).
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
