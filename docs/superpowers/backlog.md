# Backlog (Owner-Wünsche und gefundene Bugs)

Stand 2026-12-08. Reihenfolge = vom Owner gewünschte Priorität, soweit genannt.

## Erledigt
- Departures-Knopf zeigt nichts: behoben, im Spiel getestet.
- Zurück/Vor-Verlauf (Maus-Seitentasten): in main, im Spiel getestet.
- Preisstrategie auf der Pricing-Managers-Seite: in main, im Spiel getestet.
- Businesses-Liste in BizMan vergisst die Sortierung (FB3): in main, getestet; Spalte „Business Type“ nachgezogen.
- Tabellenbreite der RLO-Apps (21:9): in main, getestet („viel besser“).
- Obere Leiste im Vollmenü (Platz und Mausrad): in main, getestet.
- Fondsrendite in EconoView › Investments: in main, getestet.
- Verkaufszahlen am Lieferziel („In shop“, „Sold/day“ auf den Zielkarten der Logistics-Managers-Seite): in main, getestet 2026-12-08.
- LLM-Texte Stufe 1 und 2 (Antworten sehen den sichtbaren Post; eigene KI: kein Denkmodus, angleichen statt verwerfen, eigener Prompt, Stunden-Logzeile): in main, getestet 2026-12-08.
- Apps anheften und anordnen (Rechtsklick: Pin/Move/Unpin, Spiel-Apps in Ordner, Back auf Seite 1; nur mit „App folders“): in main, getestet 2026-12-08.
- Rota-Übersicht (Liste mit farbigem Status Optimal/Better plan/Surplus/Hire/Uncovered; Seite mit Kurzfassung Missing/Not needed/Plan, anklickbare Personen mit Details und Link in MyEmployees, kurze Zellen): in main, getestet 2026-12-08.
- Rota-Seite meldete beim Öffnen/History back manchmal „planner switched off“ (kleines Geschäft war schon im ersten Schritt fertig, die Seite übersah es): behoben, getestet 2026-12-08.
- Rota-Kurzfassung: eigene Zeile „No hours“ für Leute, deren Wunschstunden in keine Öffnungszeit passen (z. B. Neil Bruno); Liste zählt sie als Surplus: in main, getestet 2026-12-08.
- Rota „Goods that run out“: wahrer Grund in kurzen Texten (Lager leer / Ziel zu niedrig / kein Platz / Vertrag), Lieferung zu den Abfahrtszeiten der Route (+Fahrzeit), Importe als Lagernachschub, Lager nach Zielen auf Geschäfte aufgeteilt, Waren aus eigenen Routen nie „leer“: in main, getestet 2026-12-08.
- Eigene KI: Satzanfänge großgeschrieben statt Ablehnung „Capital“: in main, getestet 2026-12-08 („sooo viel besser“).
- Rota-Kurzfassung ohne Warnfarbe, wenn nach Plan: Best-Plan zeigt bei Missing „Nobody“ (Hinweis, falls ein Einstellungsplan mehr bringt), Einstellungsplan zeigt „To hire“ neutral, nur „As it is“ warnt: in main, getestet 2026-12-08.
- Rota: ist „As it is“ der empfohlene Plan, warnt nichts mehr wegen Stunden, die kein Plan abdeckt (Missing neutral mit „No plan does better“, Kopf-Chip, Balken, Tabellenzelle, Kundenzeile neutral; Liste ohne rot; kein Wochenhinweis): in main, getestet 2026-12-09.
- Eigene KI: stoppt nach einer Zeile, Beispiele als Gesprächsrunden (kein „Squinting“ mehr), Herkunfts-Kürzel „AI/Pack/Written“ in Flare mit Developer diagnostics: in main, getestet 2026-12-08.
- Rota-Beruf je Geschäftsart (Büros: Hauptberuf zuerst, sonst jeder Skill, den das Geschäft beschäftigt; kein „Lawyer short“ mehr bei Design/Reisebüro; Lohn einer Einstellung nach diesem Beruf): in main, getestet 2026-12-08.
- Reinigung außerhalb der Öffnungszeiten (Rota legt Reinigung an offenen Tagen auch vor/nach die Öffnung; Hinweis auf HR-Auto-Fill): in main, getestet 2026-12-08.
- Rota ohne unbesetzte Stunden (jede Stufe außer „As it is“ schließt Stunden ohne Kasse): in main, getestet 2026-12-09.
- Logistik-Spalten nachgebessert (Abstand im Kopf, eigene Sortierung von „In shop“/„Sold/day“): getestet 2026-12-08.
- Personal-Übersicht auf F9 (Company › Rota) mit Planer-Fix für Einstellungen: in main, getestet 2026-12-08.
- LLM-Texte Stufe 3 (nur eigene KI, Pack-Karten unverändert): Persönlichkeit des Schreibers (passend zum Alter auf der Karte), echtes Wetter, Ereignis heute/morgen, Kandidat, Reaktion bei Antworten, DM-Verlauf (bis 3 frühere Nachrichten), Unfall/Börse/Gesetze/Brand/Besuch von der eigenen KI formuliert (feste Zeile bleibt Rückfall, nie verloren), Regeln und Beispiele im Prompt: in main, Test offen (Owner 2026-12-09: braucht längeres Spielen). Beim Test das Stundenlog beobachten (Number/Long/Repeat); die fünf neuen Post-Arten zählen neu im Anteil mit. Einzige Änderung für Pack-Spieler: „when“ eines Posts ist seine echte Erscheinungszeit.
- Auswahlfelder der Mod-Apps als Dropdown des Spiels (Pfeile wie bisher, Klick in die Mitte öffnet die Liste, Tippen filtert; Rückfall auf reine Pfeile mit Log-Zeile): in main, getestet 2026-12-09 („einwandfrei“). `FilterDrop` siehe „LLM Stufe 3 Kleinigkeiten“.
- Rota „wen ersetzen und warum“: Spalte „Replace“ in der Personal-Übersicht (bis 3 Personen, „Name +$/wk“, sortierbar) und Zeilen im Planer beim empfohlenen Plan plus eine Zeile in der Personen-Box (Grund: Wunschwörter + „a full-time <Rolle> in their place“). Rechnung: Person raus, wunschfreie 40-h-Kraft derselben Gruppe rein, Schwelle wie beim Einstellen; ohne Einstellkosten, Einarbeitung, Arbeitsmarkt-Prüfung; keine Vorschläge am Mitarbeiter-Limit: in main, Test offen (2026-12-09 noch kein Fall im Spiel, Owner beobachtet). Ungeprüft im Spiel: Breite der 9 Spalten, Layout der Planer-Zeilen.
- Wochenübersicht „Sales“ (Company-App, 8. Tab): verkauft pro Produkt über alle Geschäfte (letzte 7 volle Tage, inkl. Fabrik-Exporte), Bedarf/Woche mit Puffer (20 % Standard, pro Geschäftstyp einstellbar, 0–200 % in 5er-Schritten, im Spielstand), Rohstoffe über die eingestellten Maschinen-Rezepte zurückgerechnet, „Auf Lager“; im Purchasing-Agent-Fenster Spalte „Sold / Need“ („412 → 495“), in den Deliveries „Need/wk“: in main, getestet 2026-12-09 („genau was ich wollte“). Offen: Slider-Optik (siehe „Später“). Nur in der Handy-App, nicht in der Kit-Ansicht.
- Abgeschnittene Tabellentexte: jede mit „…“ gekürzte Zelle der RLO-Tabellen zeigt beim Drüberfahren (0,1 s) den ganzen Text als Tooltip des Spiels (Spaltentitel als Kopf); passende Zellen zeigen nichts: in main, getestet 2026-12-09 („perfekt“).
- Planer-Hinweis „Nachfrage über Kapazität“: Zeile „Demand“ in der Rota-Kurzfassung (empfohlener Plan, neutral), wenn in mindestens einem Viertel der offenen Stunden mehr Kunden wollen, als alle Plätze bedienen (Werbung bringt dann nichts); Büros zusätzlich mit dem Preis, der am meisten bringt, nach der Annahme-Regel des Spiels je Schicht (Float-Grenze, auf Cent abgerundet), plus Wochengewinn; Hinweis, wenn ein Pricing Manager den Preis zurücksetzt. Nur Büros und Läden (keine Kinos/Theater/Casinos): in main, getestet 2026-12-09.
- CatalogueCheck rot (Abschnitt „Keys“ 11 Zeilen): Phone-, Driver- und F9-Taste stehen jetzt im eigenen Abschnitt „Interface keys“ unter Controls (mit dem Hinweis zum Neubelegen); CatalogueCheck grün: in main, getestet 2026-12-09.
- Rota-Kleinigkeiten (Reinigung außerhalb): Tagestabelle nennt in geschlossenen Stunden, wer arbeitet („Closed: …“); Live-Tagesansicht zeigt die ganze Arbeit des Tages (Öffnungsband wie bisher); `lone`-Sperre nur noch bei 0 Stunden (Reiniger mit Stunden erreicht sein Minimum über eine Einzelstunde): in main, getestet 2026-12-09. Timing-Check nicht eingebaut (siehe „Planer beschleunigen“).
- Slider in den App-Boxen (Sales, Online-Gebühr, Eigene Bank, Tech-Studio): eigene schmale runde Spur und Füllung, runder Knopf in App-Farbe, Knopf bleibt an beiden Enden ganz in der Karte, ganze Zeile greifbar; der Slider des Spiels wird nur noch als Mechanik genutzt (Rückfall Pfeile, Aufbau einmal pro Sitzung im Log): in main, Test offen.
- Bedarf aus Sales auf der Purchasing-Agents-Seite des Spiels: fünfter Chip „Need/wk: 2.188“ neben „Sold“ in der aufgeklappten Zeile (Gesamtbedarf aus dem Sales-Blatt, „-“ für selbst gemachte/unbekannte Waren): in main, Test offen.
- HQ-Taste: **Entf** (F10 ist der Fotomodus der Mod, keine F-Taste mehr frei) öffnet BizMan direkt beim HQ auf dem zuletzt dort offenen Tab, auf dem HQ nochmal gedrückt schließt sie das Menü; in „Interface keys“ änderbar, B bleibt wie im Spiel: in main, Test offen.
- Pfeiltasten in allen Mod-Tabellen: ↑/↓ wählt die Zeile darüber/darunter wie ein Klick (Box folgt), hält man die Taste, läuft die Auswahl weiter; Summen- und Leerzeilen werden übersprungen, die Liste scrollt mit; still beim Tippen, in Hilfe/Optionen: in main, Test offen.
- Mehrfachauswahl in den Mod-Tabellen (Company › Staff und Cover): Kästchen ■ links in der Zeile, Strg-Klick, Shift-Klick (Bereich), Strg+A (alle gezeigten); die Box zeigt „N ausgewählt“, Staff: „Auf going rate anheben“ (nur anheben, wer die Einzelseite auch anbieten würde), Cover: Versicherer wählen, „Versicherung abschließen“ (schon Versicherte/abgelehnte übersprungen), Ergebnis „x abgeschlossen, y übersprungen“, eine Meldung statt 150; Filter entfernt Häkchen nicht, Tabwechsel schon. Andere Mod-Seiten: noch keine Sammelaktion: in main, Test offen.
- Anzahl gewählter Leute in MyEmployees des Spiels (Employees und Candidates): „17 picked · Mass actions“ vorne im Massenaktions-Dropdown, solange dort nichts gewählt ist; in den Mod-Tabellen zeigt die Box „N ausgewählt“. Purchasing-Agents-Massenaktionen noch ohne Zähler: in main, Test offen.

## In Arbeit
- (nichts)

## Als Nächstes
- (nichts; die Owner-Vorschläge vom 2026-12-09 sind erledigt, siehe oben)

## Später
- Übersetzungen nachziehen: neue/geänderte Rota-Texte (Waren-Gründe, Guide-Satz zu Lieferzeiten) stehen in de/es/fr/ko/nl/pl/ru/tr noch englisch bzw. alt; locales.py meldet geänderte englische Texte nicht.
- Volle EconomyCheck ohne Argumente lief über 10 Min ohne Ausgabe (Ursache unklar, ggf. alt).
- **Planer beschleunigen (große Geschäfte):** Gemessen 2026-12-09 offline (40 Stationen, 60 Leute): der einzelne Rechenschritt liegt über 2 ms, wenn Reinigungskräfte den zweiten Reach-Versuch brauchen (2,2-4,1 ms, auch im Spielrahmen bis 50 h), und der Staff-first-„Sum“-Schritt bei kurzen Öffnungszeiten 2,8-8,7 ms, auch ganz ohne Reiniger. Im Spiel mehrfach langsamer, also ein kurzes Ruckeln beim Öffnen des Planers für sehr große Geschäfte. Danach den Timing-Check mit Reinigern außerhalb nachziehen (2,0-ms-Grenze).
- **LLM Stufe 3 Kleinigkeiten:** `FilterDrop` (Tabellenfilter) hat dasselbe Muster einer verlassenen Suche wie die Auswahlfelder; NoCard-Grund im Stundenlog, wenn der Dienst ruht; Größen-Check zählt die Karteninhalte nicht nach.
- **Tasten für angeheftete Apps** (optional, z. B. Strg+1…5).

## Geparkt

- **Eigenes Pack trainieren** (Owner 2026-12-08: eigenes, größeres Projekt, auch um den Trainingsprozess kennenzulernen): Trainingsdaten per KI erzeugen (Vertrag v7, ohne Platzhalter), kleines Modell auf GPU nachtrainieren, als Pack verteilen. Trainingsseite des Upstreams (AdultCudi) ist nicht öffentlich.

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
