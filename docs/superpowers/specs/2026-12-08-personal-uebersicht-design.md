# Personal-Übersicht über alle Betriebe (F9): Kurzdesign

Stand 2026-12-08. Ausgangslage ist die Recherche `.superpowers/sdd/2026-12-07-ui-cards-compact/staff-overview-recon.md`.

## Warum
- Der Owner muss in vielen Betrieben Leute einstellen oder entlassen.
- BAScheduler (wird deinstalliert) zeigte das per F9 auf einen Blick. RLO rechnet es schon, zeigt es aber nur je Betrieb
  und versteckt.

## Entscheidungen des Owners
- **Ort:** der Reiter Rota der Company-App (Spieloptik). Die Liste wird zur Übersicht ausgebaut, es gibt keine neue App
  (Variante A, 2026-12-07).
- **F9** öffnet sie. Empire Motors ist nicht installiert.
- **„Einstellen“ in zwei Spalten** (2026-12-08, „beide anzeigen“):
  - **A, „Hire (worth it)“:** lohnende Einstellungen aus der Planer-Leiter. Höchstens 4, dann „4+“, mit Rolle.
  - **B, „Short“:** fehlende Köpfe für volle Abdeckung je Rolle. Das ist grob und ohne Deckel; Quelle siehe Planer-Fix.
- **Daneben „Surplus“:** wer überflüssig ist.
- **Bonus, neu gefasst (2026-12-08): „wen ersetzen und warum“.** Er kommt nach Übersicht und Planer-Fix.
  - **Rechnung:** Person X aus der Woche nehmen, eine wunschfreie Kraft derselben Gruppe dazunehmen (wie die Leiter
    Einstellungen rechnet: 40 h, Marktlohn), die beste Woche neu rechnen und mit der Woche mit X vergleichen.
  - **Anzeige:**
    - Übersicht: Spalte „Replace“, z. B. „Margaret Louis +$420/wk“, nach Gewinn sortiert.
    - Planer: je Person eine Zeile mit Gewinn und Grund, also mit den teuren Wünschen.
  - **Schwelle** wie bei Einstellungen: 5 % und 50,00 pro Woche.
  - **Kandidaten:** nur Leute mit einschränkenden Wünschen in Läden mit offenen Stunden oder mit zu wenig Arbeit.
  - **Rechnet im Tagescache mit.**
  - **Grenzen:** keine Einstellungskosten, kein Lernaufwand, nicht geprüft, ob der Arbeitsmarkt so jemanden hat.
- **Verworfen bzw. später (2026-12-08):**
  - Offene Stunden ohne besetzte Kasse automatisch schließen, wenn sich keine Einstellung lohnt (Vorschlag A). Der Owner
    entscheidet das später.
  - Wünsche automatisch übergehen (B): Das bleibt die Wahl „Lean“.
- **Planer-Fix** (2026-12-08, „Ja, mach das so“):
  - **Anlass:** GM Foods IV hatte 55 Kassenstunden pro Woche unbesetzt, und 1093 Kunden gingen ohne Kauf. Der Planer meldete
    trotzdem „No further hire is advised“.
  - **Ursache:** Die Kandidaten für Einstellungen kommen nur aus `RotaRole.Hire`. Diese grobe Kopfzählung rechnet mit den
    Höchststunden und ignoriert Tage- und Zeitwünsche. 4 × 30 h „decken“ 105 h, obwohl die Wünsche nur 50 h erlauben.
  - **Fix, Teil 1:** Bleiben in der besten Stufe Stunden mit Wert offen, probiert die Leiter auch für die Gruppe dieser
    Stunden eine Einstellung. Sie wird empfohlen, wenn sie die üblichen Schwellen erfüllt (5 % / 50,00 pro Woche). Sonst
    nennt die Leiter den Grund (`TooLittle`/`Stock`).
  - **Fix, Teil 2:** „Short“ zählt je Gruppe aus den tatsächlich offenen Stationsstunden mit Wert der besten Stufe, geteilt
    durch die Reichweite eines Kopfes (40 h). Bei GM Foods IV ergibt das etwa 2 Customer Service.

## Ansätze
- **Rechnen beim Öffnen:** verworfen. Bei rund 45 Betrieben bräuchte das Sekunden bis etwa eine Minute (Recherche §2.3).
- **Gewählt:** ein Tagescache mit Nachrechnen im Hintergrund. Beim Öffnen steht sofort da, was schon gerechnet ist, und
  der Rest füllt sich nach und nach.

## Design
1. **Tabelle** (`CompanyTables.Rota`, je Betrieb eine Zeile):

   | Spalte | Inhalt |
   |---|---|
   | Business | wie heute |
   | Type | wie heute |
   | Staff | wie heute |
   | Open hours | offene Stunden ohne Schicht, wie heute (`GapHours`) |
   | Hire (worth it) | Zahl und Rollen, z. B. „2 · Cashier, Stocker“. „4+“, wenn die Leiter am Deckel endet. „–“, wenn keine lohnt. |
   | Short | Köpfe je Rolle aus den offenen Stunden mit Wert (Planer-Fix), z. B. „3 Cashier, 1 Stocker“. „–“, wenn nichts fehlt. |
   | Surplus | Zahl und Namen, z. B. „2: Anna, Ben“ |
   | As of | Tag der Rechnung, oder „…“, solange sie noch läuft |

   Sortieren ist wie in den anderen Tabellen möglich. Ein Klick auf eine Zeile öffnet wie heute die Seiten dieses Betriebs.
2. **Wer als überflüssig gilt:**
   - wer mit Grund `Shared` oder `Service` aus der Woche fällt;
   - wer in der besten Woche 0 Stunden bekommt, ohne `sheet.Fixed`.

   Nicht überflüssig ist, wer mit Grund `Hours` herausfällt, weil ihn seine eigenen Wünsche blockieren. Das gehört zum
   Bonus.
3. **Cache:**
   - Eine eigene Job-Art „Survey“ im vorhandenen Rota-Job-Ablauf, mit 2 ms pro Frame.
   - Direkt nach der Leiter wird je Betrieb eine kleine Zusammenfassung gesichert (Hire-Liste, Short je Rolle, Surplus,
     Tag und Stempel). Die vollen Blätter werden nicht vorgehalten.
   - Der Cache wird neu gerechnet:
     - nach dem Tageswechsel, verteilt im Leerlauf;
     - sofort bei Personaländerungen (Einstellen, Entlassen, Versetzen) für den betroffenen Betrieb;
     - beim Öffnen der Übersicht für alles Veraltete.
   - Ein Klick des Spielers auf einen Betrieb darf sich vordrängen.
   - Gespeichert wird nichts im Spielstand. Nach dem Laden wird neu gerechnet.
4. **F9:**
   - Eine neue Tastenbelegung „staff_overview“ mit Standard F9. Sie öffnet Company › Rota
     (`CompanyDirector.Open(TabRota, null)`).
   - Die Diagnosetaste `character_report` zieht auf Shift+F9 um.
   - KeyClashChecks prüfen F9 als frei für die neue Belegung.
5. **Kit:** Ist die RLO-Oberfläche an, öffnet F9 die Kit-Seite Company › Rota. Neue Spalten gibt es dort nicht. Es geht
   nur um die Spieloptik.
6. **Texte:** neue Locale-Keys für die Spaltenköpfe und das Tastenlabel. Sie kommen nur ans Ende von en/pt/zh-cn, per
   Skript.

## Nicht-Ziele
- Keine Änderung am Solver. Die Leiter ändert sich nur durch den Planer-Fix (Kandidaten für Einstellungen).
- Keine automatische Einstellung oder Entlassung.
- Kein achter Reiter.

## Dem Umsetzer überlassen
- Die Spaltenbreiten (Tabellenbreite misst inzwischen am Inhalt) und wie Namen und Rollen gekürzt werden.
- Die genaue Leerlauf-Taktung nach dem Tageswechsel. Sie darf nicht spürbar ruckeln, Messung über HotSpots/BizPace.
