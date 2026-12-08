# Rota ohne unbesetzte Stunden: Kurzdesign

Stand 2026-12-08. Das Design schließt an den Planer-Fix in `2026-12-08-personal-uebersicht-design.md` an.

## Warum
- **Anlass:** GM Foods IV. Der Plan „Best with the people you have“ hielt den Laden 55 Stunden pro Woche offen, ohne dass
  jemand an der Kasse stand. In diesen Stunden verkauft das Spiel nichts, Löhne und Diebstahl laufen aber weiter.
- **Wunsch des Owners:** Der beste Plan lässt keine unbesetzten Stunden übrig. Das gilt mit dem vorhandenen Personal und
  auch mit Einstellungen.

## Entscheidungen des Owners (2026-12-08)
- **„Besetzt“ heißt:** In jeder offenen Stunde ist mindestens eine verkaufende Station besetzt, also Kasse, Theke oder Bar.
  Weitere Kassen besetzt der Planer wie bisher nach Kundenaufkommen.
- **Schließen hat Vorrang vor Mindeststunden.** Wer durch das Schließen nicht mehr auf seine Mindeststunden kommt, bekommt
  0 Stunden. Der Plan nennt ihn, und er erscheint in der Übersicht unter „Surplus“. Sein Stundenwunsch bleibt unerfüllt,
  bis der Owner ihn versetzt oder entlässt.
- **Gilt für jede Stufe der Leiter außer „As it is“:** also „Best with the people you have“ und alle Hire-Stufen.

## Ansätze
- **A, gewählt:** Eine harte Regel in der Leiter. Jede Stufe öffnet nur Stunden, in denen eine verkaufende Station besetzt
  ist. Eine Stunde, die der Dienstplan nicht besetzen kann, schließt die Stufe. Danach rechnet sie die Woche neu, damit
  Schichten und Mindeststunden wieder stimmen.
- **B, Strafe statt Regel:** Unbesetzte Stunden bekommen nur einen Bewertungsabzug. Verworfen, weil dann je nach Zahlen
  wieder Lücken bleiben können. Das widerspricht dem Wunsch.
- **C, nur anzeigen:** Der Plan bleibt, wie er ist, und warnt nur. Verworfen, das gibt es im Kern schon.

## Design
1. **Regel:**
   - Für jede Stufe außer „As it is“ ist eine offene Stunde ohne besetzte verkaufende Station nicht erlaubt.
   - Maßstab ist die Zählung, mit der die Leiter heute „Open hours with nobody at a till“ ausweist: Eine offene Stunde
     gilt als besetzt, wenn die kleinste verkaufsfähige Besetzung da ist (`RotaAdvisor.Crewed`, `RotaWeekSum.Manned`).
     Das ist dieselbe Bedingung, unter der das Spiel überhaupt verkauft (`RetailBusinessSimulator.ProcessCustomer`).
   - Eine Stufe erfüllt die Regel genau dann, wenn `Sum.Hours == Sum.Manned`.
   - Wo das Spiel keine verkaufende Station kennt, gilt die Regel nicht: Fabrik, Lager, Hauptsitz und Läden ohne Kunden.
2. **Mindeststunden:**
   - Die bisherige Ausnahme entfällt, nach der Stunden nur für Mindeststunden offen bleiben oder dazu geöffnet werden
     (`Extend`, Vorrang „keeps more people within the hours they ask for“). Das gilt nur, wenn dadurch eine Stunde ohne
     besetzte Kasse entstünde.
   - Korrektur (Review, Fix-Runde 1): Die Leiter plant Reinigung heute nur in offenen Stunden (`Grid`, `RotaShiftRules.Lanes`,
     `RotaFit.Room`), legt also keine Reinigungsschichten außerhalb der Öffnungszeiten. Ob sie das tun soll, damit Reiniger
     ihre Mindeststunden behalten, wenn Stunden schließen (das Spiel erlaubt es, `RotaGapShift.Cleaning`), war eine offene
     Frage an den Owner.
   - Entschieden (Owner, 2026-12-08): Ja. Das übernimmt der Auftrag „Reinigung außerhalb der Öffnungszeiten“
     (`docs/superpowers/specs/2026-12-08-reinigung-ausserhalb-design.md`): Die Leiter darf Reinigung in jeder Stunde
     eines Tages planen, an dem der Betrieb öffnet.
   - Wer trotzdem unter seine Mindeststunden fällt, wird wie heute aus der Woche genommen, bekommt also 0 Stunden, und
     mit Grund genannt.
3. **Einstellungen bleiben sichtbar:**
   - Stunden, die sich lohnen würden, aber mangels Personal geschlossen werden, zählen weiter als ungedeckt bezahlte
     Stunden.
   - Aus ihnen kommen weiterhin die Kandidaten für Einstellungen (Planer-Fix) und die Spalte „Short“.
   - Eine lohnende Einstellung öffnet diese Stunden in ihrer Hire-Stufe wieder.
4. **Seite und Dialog:**
   - Geschlossene Stunden stehen mit Grund in der Liste der Stunden, die der Plan öffnet oder schließt, etwa
     „closed: nobody to staff a till“.
   - Wer dadurch herausfällt, steht mit dem Grund „Hours“ bzw. dem neuen Grund in der Liste der Ausgelassenen.
5. **„Fill the rota“** schreibt wie bisher nur den Dienstplan in die heutigen Öffnungszeiten und ändert keine Stunden.
   Öffnungszeiten ändert nur „Use this plan“ samt Rückfrage. (Entscheidung des Planers, siehe unten.)

## Nicht-Ziele
- Keine automatische Einstellung oder Entlassung, kein Schreiben ohne Klick des Spielers.
- Keine Änderung an „As it is“ und am Solver selbst.
- Der Bonus „wen ersetzen und warum“ bleibt ein eigener Punkt.

## Entscheidungen des Planers (zum Prüfen)
- **„Fill the rota“ bleibt ohne Schließen.** Es hält die heutigen Stunden. Wer Lücken schließen will, nimmt „Use this
  plan“.
- **Maßstab ist `Manned` der Leiter**, weil der Planer genau diese Zahl schon zeigt („105 open, 50 with the crew
  there“) und weil sie der Verkaufsbedingung des Spiels folgt. In fast allen Läden heißt das: eine Kasse besetzt.

## Dem Umsetzer überlassen
- Wo in der Leiter die Regel greift: beim Auswählen der Kandidaten-Wochen, beim Nachschneiden nach dem Solver oder in
  beidem. Die Bedingung ist nur, dass jede gezeigte Stufe außer „As it is“ `Sum.Hours == Sum.Manned` hat und die Regeln
  der Mindeststunden einhält.
- Im Spielcode prüfen und dokumentieren, ob kürzere Öffnungszeiten Nebenwirkungen haben, etwa auf Ruf oder Kundenzahl.
  Findet sich eine, wird sie vor dem Bau gemeldet.
