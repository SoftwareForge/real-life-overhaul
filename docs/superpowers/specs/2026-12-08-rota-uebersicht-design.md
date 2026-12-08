# Rota-Übersicht: Status, Kurzfassung, anklickbare Personen: Kurzdesign

Stand 2026-12-08. Aufbauend auf `2026-12-08-personal-uebersicht-design.md` und `2026-12-08-rota-ohne-luecken-design.md`.

## Warum
- **Die Liste** sagt nur „Covered“. Ob ein Geschäft optimal läuft, sieht man nicht. Es kann noch einen besseren Plan
  geben, und es können Leute zu viel oder zu wenig sein.
- **Die Detailseite** sagt nicht klar, wer fehlt oder überflüssig ist. Im Beispiel „Coffeehut“ wird Neil Bruno nicht
  gebraucht. Dass er keine Schicht mehr hat, sah der Owner erst in BizMan.
- **Lange Texte** werden mit „…“ abgeschnitten. Einen Sprung zum Angestellten gibt es nicht.
- **Vorbild ist die Übersichtlichkeit von BAScheduler** mit drei festen Zeilen: Staffing need, Not needed und Plan.
  Die Planer-Leiter der Mod bleibt dabei erhalten.

## Entscheidungen des Owners (2026-12-08)
- **Vorschlag angenommen:** Status-Spalte mit Farbe, Kurzfassung in der weißen Box, anklickbare Personen, kurze Zellen
  und der fehlende Punkt.
- **Link:** möglichst in die MyEmployees-App des Spiels, auf die Person. Geht das nicht, auf die Staff-Seite der Mod.
- **Schwelle für „Better plan“:** ab 2 % des Wochengewinns, mindestens aber 100 $.

## Design
1. **Liste (Rota-Tab vor der Wahl eines Geschäfts): Status statt „Covered“.**
   - Die Spalte „Rota“ zeigt das schlimmste offene Thema in seiner Farbe. Weitere Themen folgen mit „ · “.
   - Die Reihenfolge, vom schlimmsten zum harmlosesten:
     - **Rot:** „Uncovered hours: N“. Der heutige Dienstplan lässt Stunden unbesetzt.
     - **Orange:** „Hire N <Beruf>“. Eine Einstellung lohnt sich (wie „Hire (worth it)“).
     - **Orange:** „Surplus: N“. Leute, die der beste Plan nicht braucht (wie „Surplus“).
     - **Gelb:** „Better plan: +$X a week“. Der beste Plan mit den vorhandenen Leuten bringt mindestens
       max(2 % des Wochengewinns von „As it is“, 100 $) mehr als „As it is“.
     - **Grün:** „Optimal“, wenn nichts davon zutrifft.
     - **Grau:** „–“, wenn das Geschäft kein Personal hat oder noch nicht berechnet ist.
   - „Short“, also Stunden, für die sich eine Einstellung nicht lohnt, färbt nichts und bleibt in der eigenen Spalte.
2. **Detailseite, weiße Box: Kurzfassung oben.**
   - Sie steht vor „Customers“ und gilt für den gewählten Plan der Leiter, sonst für den empfohlenen.
   - **Missing:** fehlende Leute je Beruf mit Stunden, oder „Nobody“.
   - **Not needed:** Namen der Leute, die der Plan nicht braucht, mit ihren Stunden im Plan und ihrem Wunsch, etwa
     „Neil Bruno: 0 h, asks 10–30 h“. Sonst „Nobody“. Jeder Name ist anklickbar und führt zur Person.
   - **Plan:** gedeckte von gewollten Stunden und was ein Knopf damit tut, etwa „Fill the rota writes it“ oder „Use this
     plan changes opening hours“.
3. **Personen-Zeilen anklickbar.**
   - Ein Klick zeigt in der weißen Box die Details der Person statt der Kurzfassung: alle Texte ungekürzt, ihre Stunden
     je Tag im gewählten Plan, den Grund und einen Knopf zur Person.
   - „Back“ führt zurück zur Kurzfassung.
4. **Kurze Zellen.**
   - In den Personen-Zeilen und in der Spalte „What it needs“ stehen nur Kurzformen, etwa „6 of 10–30 h“,
     „Not needed“, „Every demand met“ oder „Not enough work“.
   - Der ganze Satz steht in der Box: bei Personen in ihren Details, bei Plänen in der Kurzfassung.
5. **Link zur Person.**
   - Möglichst die MyEmployees-App des Spiels, auf diese Person geöffnet.
   - Ist das nicht verlässlich möglich, die Staff-Seite der Mod (`CompanyApp.OpenStaff`, „emp:<id>“).
   - Die Entscheidung wird mit Begründung dokumentiert.
6. **Satzzeichen.**
   - „Nothing: it is the week you have Left without hours: 1.“ wird zu „…week you have. Left without hours: 1.“
   - Das gilt für beide Oberflächen (`CompanyApp.RotaPlans.cs:44`, `CompanyLive.Rota.cs:588`) und alle `needs_*`-Texte.

## Was sich nicht ändert
- Leiter, Bewertung, Solver, „Fill the rota“, „Use this plan“ und die Rückfragen.
- Die Spalten „Hire (worth it)“, „Short“, „Surplus“ und „As of“ der Liste.

## Dem Umsetzer überlassen
- **Wie die Liste den Gewinn der besten Stufe kennt.**
  - Sie bekommt ihn aus derselben Rechnung, die heute „Hire“, „Short“ und „Surplus“ liefert, oder im Hintergrund, Stück
    für Stück.
  - Grenzen: höchstens 2 ms pro Frame, keine Allokationen pro Frame.
- Wie die Kurzformen genau lauten, solange sie kurz, eindeutig und Locale-Keys sind.
- Ob die Kit-Oberfläche (`CompanyLive.Rota.cs`) dieselbe Kurzfassung bekommt. Den Punkt-Fix bekommt sie auf jeden
  Fall.
