# Preisstrategie in der Spiel-Oberfläche: Kurzdesign

Stand 2026-12-07. Freigegeben vom Owner („Passt“ auf Variante A mit Plan-Kennzahlen).

## Ziel und Hintergrund
- Der Owner spielt mit der originalen Spiel-Oberfläche, nicht mit dem Kit von RLO.
- Die Preisstrategie von RLO arbeitet auch dort schon, nämlich im `CompanyDirector`, ganz ohne Kit. Es fehlt nur ein Ort, an dem man sie einstellen und sehen kann.
- Die Preisstrategie ist dem Owner wichtig. Leitlinie sind kurze Mauswege direkt dort, wo die Preise stehen.

## Ansätze
- **A, gewählt:** Ein Knopf „Strategy“ auf der Pricing-Managers-Seite des Spiels neben „Apply suggested prices“. Er öffnet ein `DeskList`-Fenster in Spieloptik.
- **B:** Ein Knopf in der linken Planliste. Verworfen, weil die Liste schmal ist und sich umsortieren lässt.
- **C:** Eine eigene Seite in der Company-App. Sie ist weit weg von den Preisen und bleibt Rückfallebene, falls A im Spiel keinen Platz findet.

## Design
- **Der Knopf** ist eine Kopie von `applySuggestedPricesButton` (`GameContract.PriceSuggest`), aufgebaut wie `Economy/Logistics/TripsPage.cs`:
  - Er wird einmal gebaut und dann jede Sekunde geprüft (`Keep`).
  - Er steht neben dem Apply-Knopf, notfalls darunter.
  - Er ist nur sichtbar, solange ein eigener Plan gewählt ist (`PlanMine`).
  - Die Seite selbst braucht keine Strategie-Logik.
- **Das Fenster** ist eine `DeskList` mit dem Titel des Plans (Nachbarschaft).
  1. **Plan-Kennzahlen oben:**
     - Läden
     - nächste Neubepreisung, oder „angehalten“
     - Ø-Marge
     - Stand zur Konkurrenz
     - Umsatz und Gewinn von gestern
  2. **Strategie-Zeilen**, jede mit ihrem aktuellen Wert:
     - Tägliche Neubepreisung (an/aus, ein Klick)
     - Gegen Konkurrenz (Auswahlseite mit 4 Werten)
     - Mindestmarge (Auswahlseite mit 7 Werten)
     - Auf ,90 enden (an/aus)
     - Nie unter Einkauf (an/aus)
     - Max. Änderung pro Tag (Auswahlseite mit 6 Werten)
     - Sind „angehalten“ oder der Plan fremd, werden die abhängigen Zeilen wie im Kit abgeblendet oder sind nicht wählbar.
  3. **Zeile „Auf gestern zurücksetzen“:** Sie fragt über `GameConfirm` nach und ist ohne „gestern“ nicht wählbar.
- **Spiellogik bleibt im Director:**
  - Strategie lesen und setzen: `PlanStrategy`, `SetPlanStrategy`.
  - Zurücksetzen: `PlanHasYesterday`, `ResetPlan`.
  - Die Plan-Kennzahlen werden heute im Kit-Screen berechnet (`BizManScreen.Managers.cs` `PlanFacts`). Sie wandern in eine gemeinsame, UI-freie Hilfe, die Kit und Fenster beide nutzen.
- **Texte:** Es werden die vorhandenen Locale-Keys benutzt (`reallife_ui_bizops_strategy*`, `_reset_*`, PlanFacts-Keys). Neue Keys gibt es nur, wo unvermeidlich, zum Beispiel für die Knopf-Beschriftung, und nur am Ende von en/pt/zh-cn per Skript.

## Nicht-Ziele
- Keine Änderung an der Strategie-Rechnung oder am Speicherformat.
- Keine Änderung am Kit-Verhalten. Das Kit nutzt danach nur die ausgelagerten Kennzahlen.

## Dem Umsetzer überlassen
- Wie genau der Knopf platziert wird. Gemessen wird gegen den Apply-Knopf und dessen Elternteil.
- Wie der gewählte Plan gelesen wird: über die Planliste (`PricingManagersPlanListEntry.Plan`, wie `ChosenPricePlan` im Kit) oder über ein Feld von `PricingManagerPlanUI`. Neue Reflection-Zugriffe kommen als `Optional`-Einträge in `GameContract`.
