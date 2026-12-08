# Reinigung außerhalb der Öffnungszeiten: Kurzdesign

Stand 2026-12-08. Die Recherche dazu steht in `.superpowers/research/2026-12-08-cleaning-closed-hours.md`.

## Warum
- Die Rota-Regel „keine offene Stunde ohne Kasse“ (`2026-12-08-rota-ohne-luecken-design.md`) schließt Stunden.
- Dadurch verlieren Reinigungskräfte oft ihre Stunden, und der Laden wird schmutziger. Im Testladen kostet das rund
  616 pro Woche.
- Der Planer legt Reinigung heute nur in die Öffnungsstunden. Das Spiel putzt aber zu jeder Stunde eines offenen
  Tages.

## Entscheidung des Owners (2026-12-08)
- „Ja, als eigenen Schritt nach der Prüfung“.
- Nach der Prüfung: „Passt so, ohne Putztag.“

## Ansätze
- **Gewählt:** Reinigung an offenen Tagen auch vor der Öffnung und nach dem Schließen.
- **Verworfen für jetzt:** der „Putztag“, also ein offener Tag ohne Öffnungsstunden. Er ist riskanter, weil andere Teile
  der Mod annehmen könnten, dass ein offener Tag immer Öffnungsstunden hat.
- **Verworfen:** Reinigung an ganz geschlossenen Tagen. Das Spiel putzt dort nicht und zahlt nicht.

## Design
1. **Maske für Reinigungsstationen:**
   - Eine Reinigungsstation darf in jeder Stunde eines offenen Tages besetzt werden, von 0 bis 24 Uhr.
   - Für alle anderen Stationen gilt weiter die Öffnungsstunde.
   - Betroffen sind die Stellen, die Reinigungsstunden anbieten: `RotaLadder.Week` (`_cleanFree`, `CleanMove`,
     Auffüllen auf die Mindeststunden, `CleanBlocks`), `RotaShiftRules.Lanes` (für Reinigung ohne das Auffüllen durch
     „No gaps“) und `RotaFit` (die erreichbaren Stunden).
2. **Grenzen:**
   - Eine Schicht dauert höchstens 12 Stunden und geht nicht über Mitternacht.
   - Pro Tag höchstens eine Schicht je Person, wie heute.
   - Wünsche der Mitarbeiter gelten weiter, etwa „keine Schicht 22–6 Uhr“ oder feste Zeiten.
   - Ab 14 Stunden Arbeit am Tag droht im Spiel Krankheit. Der Planer bleibt darunter.
3. **Bewertung:**
   - Das Schmutzmodell (`CleanSales`) rechnet schon heute mit jeder Stunde eines offenen Tages. Das bleibt.
   - Lohn wird für jede Stunde gerechnet, auch für Stunden außerhalb der Öffnung.
   - Die Stunden zählen für die Mindest- und Höchststunden der Reinigungskraft.
4. **Was sich nicht ändert:**
   - Ob eine Stunde offen bleiben darf. Eine Reinigungskraft zählt dafür weiterhin nicht.
   - „As it is“ und der Solver.
   - Läden mit dem Reinigungsdienst der Mod.
5. **Hinweis an den Spieler:** Hat der Plan Reinigungsschichten außerhalb der Öffnungszeit, sagt die Rückfrage vor dem
   Schreiben: Der automatische Plan des HR-Managers würde diese Schichten löschen.
6. **„Fill the gaps“** (`RotaLedger.GapRuns`) nimmt solche Schichten schon an. Das wird nur geprüft, nicht geändert.

## Nicht-Ziele
- Kein Putztag und keine Reinigung an geschlossenen Tagen.
- Keine Änderung an der Regel „keine offene Stunde ohne Kasse“.

## Dem Umsetzer überlassen
- Wo die neue Maske berechnet wird und wie sie zu den heutigen Masken passt.
- Wie die Reinigungsstunden über die Öffnungszeit hinaus gelegt werden: zuerst direkt vor oder nach den Öffnungsstunden
  oder dort, wo sie am meisten bringen. Die Wahl soll begründet sein.
