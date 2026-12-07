# Verkaufszahlen am Lieferziel: Kurzdesign

Stand 2026-12-07, vom Owner freigegeben („Passt so“).

## Warum
- Auf der Logistics-Managers-Seite des Spiels stellt der Owner je Ziel die Mindestmengen ein.
- Dafür braucht er Verkauf und Bestand des Zielbetriebs und springt heute mehrfach zwischen Betrieb und Logistik hin und her.

## Ansätze
- **A, gewählt:** Zwei Spalten in jeder Produktzeile jeder Zielkarte.
- **B:** Ein Knopf „Sales“ mit Fenster. Verworfen, weil das Fenster die Seite verdeckt und wieder Klicks kostet.

## Design
- **Neue Spalten:** Im Kopf und in jeder Zeile der Zielkarte, rechts neben „Runs out in“, kommen zwei Spalten:
  - **In shop:** der Bestand dieses Produkts im Zielbetrieb (`BuildingHelper.CountTotalResourcesInStock`).
  - **Sold/day:** der Schnitt der letzten 7 Tage aus `BuildingRegistration.orderHistory[].itemSales[].amountSold`
    (oder `FinancialSummaryHelper.ProductsSoldLastWeekInRegistration` ÷ 7).
- **Ziel ohne Verkäufe:** Ist das Ziel kein eigener Laden mit Verkäufen (Fabrik, fremd), steht dort „–“.
- **Berechnung:** Sie liegt in einem UI-freien, getesteten Helfer `StopSales`, den auch das Kit nutzen kann.
- **Zeilen und Takt:**
  - Die Zeilen baut das Spiel bei jedem Neuaufbau neu. Die Mod hängt ihre Labels nach dem Muster der TripsPage wieder an
    (Klon eines Spiel-Labels, Takt einmal pro Sekunde).
  - Die Werte werden höchstens einmal pro Sekunde neu gelesen.
- **Texte:** Neue Locale-Keys für die zwei Spaltenköpfe, nur am Ende von en/pt/zh-cn, per Skript.

## Nicht-Ziele
- Keine Änderung an „Runs out in“ des Spiels. Es bezieht sich aufs Warehouse.
- Keine Reichweite „Tage im Laden“. Der Owner braucht nur die zwei Zahlen.

## Dem Umsetzer überlassen
- Ausrichtung und Breite der Spalten anhand der Prefab-Zeile, im Spiel zu prüfen.
- Was passiert, wenn die Zeile zu schmal ist: Rückfall auf ein kombiniertes Label „312 · 41/d“, als Letztes ausblenden mit einem Logeintrag.
