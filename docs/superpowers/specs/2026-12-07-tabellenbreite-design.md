# Tabellenbreite in den RLO-Apps (Spieloptik): Kurzdesign

Stand 2026-12-07. Die Reihenfolge ist vom Owner freigegeben; das Problem hat er mit Screenshot gezeigt (Company › Rota bei 3840x1600).

## Warum
- Bei 21:9 schneiden die Tabellen der RLO-Apps Text mit „…“ ab, während rechts die halbe Breite leer bleibt.
- Ursache (Recherche `staff-overview-recon.md` §5):
  - Jede Spalte hat eine feste Breite (`TableSpec.Column(…, width, …, flexible)`), genau eine Spalte ist flexibel und bekommt
    den ganzen Zuwachs.
  - Die Breiten setzen zwei Stellen gemeinsam: `AppShell.Width` (AppShell.cs:441-448) für den Kopf und `DataTable.LayOut`
    (DataTable.cs:365-391) für die Zeilen.

## Ansätze
- **A:** Alle Spalten werden anteilig flexibel (Gewicht = `Width`). Das ist einfach, hilft aber nur, wenn der Platz reicht.
  Kurze Spalten bekommen dabei ebenso Zuwachs wie lange.
- **B:** Am Inhalt messen. Das ist genau, geht aber nur bei Tabellen, deren Zeilen beim `Show` vorliegen.
- **Gewählt: B mit A als Rückfall.**

## Design
1. **Messen:** Bei `DataTable.Show` mit Zeilen misst die Tabelle je Spalte die breiteste Zelle und den Kopf, mit der
   Zellschrift (`TMP_Text.GetPreferredValues`). Daraus wird der Bedarf je Spalte:
   `max(spec Width, gemessen + Polster)`, höchstens 4 × `Width` bzw. 900 Einheiten, damit eine einzelne lange Zelle nicht alles frisst.
2. **Platz verteilen:**
   - Reicht der Platz für alle Bedarfe, bekommt jede Spalte ihren Bedarf. Der Rest wird anteilig zum Bedarf verteilt.
   - Reicht er nicht, schrumpfen die Spalten anteilig, aber nie unter `Width`. Erst dann wird mit „…“ gekürzt, wie heute.
3. **Ein gemeinsames Ergebnis:** Kopf (`AppShell.Width`) und Zeilen (`DataTable.LayOut`) lesen dieselbe Breitentabelle der
   Tabelle, damit sie übereinander bleiben.
4. **Tabellen ohne Zeilen beim `Show`** (`ITableSource`, Zeilen erst beim Scrollen): Für sie gilt A, also anteilig zu `Width`.
5. **Neu gemessen** wird nur bei neuem `Show` mit neuen Zeilen oder einer neuen Fensterbreite, nicht pro Frame.
6. **Die Verteilungsrechnung** steht in einer reinen, Unity-freien Funktion
   (`TableWidths.Fit(needs, mins, available) → widths`). Sie wird in EconomyCheck geprüft: Platz reicht, Platz reicht nicht,
   eine sehr lange Zelle, null Spalten.

## Nicht-Ziele
- Keine Änderung am RLO-Kit (dunkle Oberfläche). Hier geht es nur um die Spieloptik-Tabellen (`GameUi`).
- Kein Umbruch in Zellen (bleibt einzeilig).

## Dem Umsetzer überlassen
- Wie hoch das Polster ist und wie genau der Deckel in Zahlen aussieht.
- Ob die von Hand gebauten Rota-Seiten (game-ui.md:1054-1055) über denselben Weg laufen oder eigens angepasst werden müssen.
