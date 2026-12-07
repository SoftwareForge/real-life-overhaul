# „Zurück“ und „Vor“ in der Spiel-Oberfläche (Browser-Verlauf): Design

Stand 2026-12-07. Weg A und fünf Detailpunkte sind vom Owner freigegeben. Die technische Grundlage ist die Recherche
`.superpowers/sdd/2026-12-07-ui-cards-compact/back-recon.md` (Reflection und IL des Spiels; im Spiel nicht getestet).
Ihr Inhalt ist hier zusammengefasst, soweit er die Entscheidungen trägt.

## Warum
Der Owner spielt mit der originalen Spiel-Oberfläche. Viele Knöpfe des Spiels führen auf eine andere Seite, ohne Weg zurück.
Zurück kommt man nur mit mehreren Klicks. Zwei Fälle sind ihm am wichtigsten:
1. **My Employees:** Person wählen, einem Betrieb zuweisen, auf „Manage Schedule“ klicken. Man landet in BizMan auf dem
   Schedule-Tab dieses Betriebs, und es gibt keinen direkten Weg zurück.
2. **Anwerben:** Bewerberliste, „Verhandeln“, zurück zur Liste. Das wiederholt sich bei zehn Bewerbern zehnmal, jedes Mal
   mit mehreren Klicks.

Ziel ist ein Verlauf wie im Browser. „Zurück“ und „Vor“ liegen auf den Seitentasten der Maus und auf frei zuweisbaren Tasten.

## Ziele
- Jeder Wechsel von App, BizMan-Betrieb, BizMan-Seite/Tab oder My-Employees-Tab ist ein Schritt im Verlauf.
- „Zurück“ bringt mit einem Druck auf den vorigen Schritt, „Vor“ wieder vorwärts. Wie im Browser verwirft ein neuer
  Schritt nach einem „Zurück“ die Vorwärts-Einträge.
- **My Employees** (Tabs Employees und Candidates): Beim Zurückkehren werden die gewählte Person und die Scrollposition
  wiederhergestellt.
- **Kontakte:** Der Chat, der offen war, wird wieder geöffnet. Das ist der Verhandlungs-Chat aus Fall 2.

## Nicht-Ziele
- Keine feinere Auswahl in anderen Listen, zum Beispiel Preisplan, Route oder Tag im Schedule.
- Kein Wiederherstellen von Filtern, Sortierung und Mehrfachauswahl in My Employees.
- „Zurück“ in der Spielwelt, also bei geschlossenem Menü, öffnet das Menü nicht wieder.
- Die Hilfe des Spiels hat ihren eigenen Verlauf auf denselben Maustasten. Der bleibt unangetastet.
- Das RLO-Kit (die eigene RLO-Oberfläche) wird nicht angepasst.

## Anti-Ziele (wäre ein Fehlschlag, auch wenn es technisch läuft)
- „Zurück“ verliert ungespeicherte BizMan-Einstellungen, ohne dass das Spiel fragt.
- „Zurück“ löst eine Spielaktion ein zweites Mal aus, etwa eine zweite Verhandlungs-SMS oder eine Einstellung.
- „Zurück“ setzt die Seite zurück, auf der man gerade ist, weil die aktive App erneut gewählt wird.
- Ein Spiel-Update, das ein Feld umbenennt, legt mehr lahm als die Zurück-Funktion. Es kommt dann ein einziger Logeintrag,
  danach ist die Funktion still aus.

## Gewählter Ansatz (A): mitschreiben und wiederherstellen
- **Alternativen:**
  - B: Die Öffnen-Aufrufe des Spiels per Patch abfangen. Abgelehnt, weil die Mod Spielpatches vermeidet und das bei
    Updates eher bricht.
  - C: Nur gezielte Zurück-Knöpfe. Abgelehnt, weil das nicht „überall“ abdeckt und ohne Maustaste läuft.
- **Erkennen:** Ein Tick pro Frame, nur solange `FullMenu.IsOpen`. Er liest den Zustand:
  - die aktive App, als aktives Kind von `fullMenu.appsContainer`; dazu zählen auch die RLO-Apps in Spieloptik
  - in BizMan: Liste oder Betrieb (`business.address`) und Tab (`_selectedTab`)
  - in My Employees: Tab (`CurrentTab`), gewählte Person (Id) und Scrollposition
  - in Kontakte: den gewählten Kontakt
- **Was ein Schritt ist:** Ein neuer Schritt entsteht, wenn sich die Schlüssel ändern: App, BizMan-Betrieb, BizMan-Tab
  oder My-Employees-Tab. Person, Scrollposition und Kontakt sind **Nutzlast** des aktuellen Schritts. Sie werden jeden Frame
  nachgeführt, weil das Spiel sie beim Verlassen einer App noch im selben Frame löscht.
- **Wiederherstellen:** nur über öffentliche Öffnen-Funktionen des Spiels und der Mod, nie über Aktionsknöpfe:

  | Schritt | Aufruf |
  | --- | --- |
  | Spiel-App | `fullMenu.ShowApp(AppName)`, aber nur, wenn die App nicht schon aktiv ist |
  | RLO-App | `PhoneApp.OpenById(id)` |
  | BizMan-Liste | `bizMan.Open(null, null)` |
  | BizMan-Betrieb und Tab | `bizMan.Open(address, tab)`; ist der Tab beim Betrieb nicht (mehr) vorhanden, die Standardseite des Spiels |
  | My Employees | bei Candidates `initialTab = "Candidates"`, dann `ShowApp(MyEmployees)`, danach `DelayShowEmployee(person)` und, sobald die Liste geladen ist, die Scrollposition |
  | Kontakte | `ShowApp(Contacts)` und `contactsApp.OpenAppWithContact(contact)` |

- Während der eigenen Wiederherstellung zählt nichts als neuer Schritt. Erst wenn der gemessene Zustand dem Ziel
  entspricht (oder nach kurzer Zeit), schreibt der Verlauf wieder mit.

## Vom Owner festgelegt
1. „Zurück“ und „Vor“ wirken nur bei offenem großen Menü.
2. Escape bleibt wie im Spiel. Zurück und Vor liegen standardmäßig auf den Maus-Seitentasten (Mouse3 = Zurück,
   Mouse4 = Vor). In den RLO-Tasteneinstellungen lassen sich Tasten frei zuweisen; eine Tastaturtaste gibt es standardmäßig
   nicht. Am Anfang des Verlaufs schließt „Zurück“ das Menü, so wie Escape.
3. Ein Wechsel zwischen den Tabs Employees und Candidates ist ein eigener Schritt.
4. Gibt es ein Ziel nicht mehr (Bewerber eingestellt, Betrieb verkauft, Kontakt weg), landet „Zurück“ auf der Seite
   ohne Auswahl.
5. Fragt BizMan wegen ungespeicherter Einstellungen nach, gilt die Frage des Spiels. „Zurück“ überspringt sie nie.

## Entscheidungen des Planers (korrigierbar)
- **Wann nichts passiert:**
  - bei offener Hilfe (`HelpSystem.IsVisible`), damit es nicht doppelt wirkt
  - bei offener Spielfrage (`HudConfirm`) oder offenem Dialog (`DialogController.current`), etwa beim Gegenangebot in der
    Verhandlung, weil ein Wechsel den Dialog verwerfen würde
  - während einer Texteingabe
  - bei offener Karte oder in den Optionen
  - während RLO-Tasten gesperrt sind
- **Ungespeicherte BizMan-Einstellungen** (`HasUnsavedChanges`): Die Spielwege fragen nicht in jedem Fall.
  `bizMan.Open` bei schon aktivem BizMan oder `SetTab` verwerfen die Änderungen stillschweigend. Deshalb stellt „Zurück“
  bzw. „Vor“ die Frage **immer selbst**, bevor es irgendetwas wiederherstellt, so wie es die Mod für ihre Apps schon tut
  (`PhoneApps.HeldByBizMan`, `Core/GameUi/PhoneApps.cs:902`):
  - Hat der Betrieb keinen Namen, kommt der Hinweis des Spiels, und es passiert nichts weiter.
  - Sonst erscheint die Frage des Spiels (`change_character_clothes_unsaved_changes_warning`) über `GameConfirm`. Nur bei
    „Ja“ wird wiederhergestellt; bei „Nein“ bleibt alles, wie es ist, auch der Verlauf.
  - Den Betrieb und Tab setzt der Wiederhersteller erst, wenn ein nötiger App-Wechsel tatsächlich stattgefunden hat,
    nicht synchron dahinter.
- **Verlaufsregeln beim Wiederherstellen:**
  - Der Zeiger im Verlauf rückt erst weiter, wenn die Wiederherstellung gelandet ist. Während eine Frage offen ist,
    entsteht kein neuer Schritt, und die Vorwärts-Einträge bleiben erhalten.
  - Landet sie anders als geplant (Ziel weg, Tab fehlt, Standardseite), ersetzt das Gelandete den Eintrag des Ziels.
    Es ist kein neuer Schritt und kürzt nichts.
  - Ein Ziel, das gar nicht mehr erreichbar ist (der Betrieb gehört dir nicht mehr), wird übersprungen, und „Zurück“
    nimmt den nächsten gültigen Eintrag.
  - Kommt die Landung nicht innerhalb von 2 s (ohne offene Frage), gilt der dann gemessene Zustand als gelandet.
- **Am Anfang des Verlaufs:** „Zurück“ ruft `fullMenu.CloseFullMenu()`. Das stellt dieselbe Unsaved-Frage wie Escape.
- **Größe und Speicher:** Der Verlauf fasst höchstens 50 Schritte, ältere fallen weg. Er hält nur Ids und Adressen, keine
  Spielobjekte, und wird beim Laden eines Spielstands sowie beim Verlassen der Stadt geleert. Über das Schließen des Menüs
  hinweg bleibt er erhalten: Menü zu und wieder auf, dann führt „Zurück“ dorthin, wo man vorher war.
- **Öffnet das Menü neu** (aus der Spielwelt), ist die Startseite ein neuer Schritt, wenn sie sich vom letzten Eintrag
  unterscheidet.
- **Die Karte** (VoogleMaps) ist keine Menü-App und wird ausgelassen.
- Ein Bildschirm, der keinen Schlüssel liefert, ist ein Schritt nur auf App-Ebene.
- **Mod-Option:** „Zurück/Vor-Verlauf“ an oder aus, Standard an. Ein Fehler beim Lesen eines Spielfelds schaltet die
  Funktion für die Sitzung aus, mit einem einzigen Logeintrag.

## Dem Umsetzer überlassen
- Datei- und Klassenschnitt. Gedacht ist ein Ordner `Core/GameUi/History/` mit drei Teilen:
  - einem Zustandsmodell und den reinen Verlaufsregeln, ohne Unity, damit sie testbar sind
  - einem Leser und Wiederhersteller für jede Schrittart
  - dem Tick
- Wie genau die Ausnahme für die Maustasten in `KeyClashChecks` aussieht (das Spiel nutzt sie nur für die Hilfe-History).
- Wie viele Frames bis zur Scroll-Wiederherstellung gewartet wird.
