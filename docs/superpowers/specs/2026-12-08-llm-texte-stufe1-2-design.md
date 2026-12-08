# LLM-Texte, Stufe 1 und 2: Kurzdesign

Stand 2026-12-08. Die Recherche dazu steht in `.superpowers/research/2026-12-08-llm-messages.md`.

## Warum
Der Owner empfindet die LLM-Texte (Flare-Posts, Antworten, Kommentare) als oberflächlich. Manche Antworten gehen ganz an
der Nachricht vorbei, egal ob das eingebaute Modell (Qwen 3.5 2B) läuft oder ein Modell in LM Studio (bis 8B).

Die Recherche nennt drei Ursachen, keine davon ist zu wenig Kontext:
- **Antworten sehen nicht den sichtbaren Post.** Dafür sind zwei Bugs verantwortlich.
- **LM-Studio-Antworten werden oft still verworfen.** Grund sind der Denkmodus, ein enges Zeitlimit und eine strenge
  Prüfung.
- **Die Prompt-Karten sind dünn.**

## Entscheidung des Owners (2026-12-08)
„Ja, mach Stufe 1 und 2 so.“ Stufe 3 bleibt im Backlog: Karten mit mehr Inhalt und ein neu trainiertes Pack.

## Ansätze
- **Gewählt:** zuerst die Bugs, dann die LM-Studio-Route. Das eingebaute Pack und sein Trainings-Contract bleiben
  unberührt.
- **Verworfen für jetzt:** Pack neu trainieren (Contract v7). Das ist großer Aufwand, und erst Stufe 1 und 2 zeigen, ob
  er sich lohnt.

## Design

### Stufe 1: Antworten bekommen den sichtbaren Text (alle Modelle)
1. **Account-Antworten** (Business dankt für eine Review, Behörde oder Tycoon antwortet) nehmen den Text des Posts, den der
   Spieler sieht. Das sind die Modellworte, wo es welche gibt, sonst die geschriebene Zeile (`WordsFor`, wie bei
   `FlareDirector.Answers`).
2. **Kommentare zu einem Post** werden erst angefragt, wenn dessen Worte feststehen.
   - Ein Kommentar, der schon gespeichert ist, wird verworfen und neu angefragt, wenn er zu einem anderen Posttext
     gehört als dem heute sichtbaren.
   - Die Zeit auf der Karte (`when`) ist die Zeit, zu der der Kommentar erscheint.
3. **Wo eine Kommentar-Art den Post gar nicht auf der Karte hat**, kommt der sichtbare Posttext als `history` dazu. Das
   gilt für die Arten `citizen.comment.<news kind>`, `citizen.react.*` und `citizen.comment.mine_*`, aber **nur für die
   LM-Studio-Route**. Das Pack bekommt weiter die Karte, auf die es trainiert ist.

### Stufe 2: Die LM-Studio-Route (eigene KI) kommt durch und schreibt besser
1. **Denkmodus aus** für lokale Dienste (LM Studio, Ollama): `reasoning_effort`, `chat_template_kwargs.enable_thinking=false`
   oder `/no_think`, je nachdem, was der Dienst annimmt.
   - Ohne Denken reicht ein `max_tokens` von etwa 120.
   - Für Hintergrund-Anfragen gilt ein längeres Zeitlimit von etwa 20 s.
2. **Angleichen statt ablehnen:** In Antworten der eigenen KI werden „!“ zu „.“ und Gedankenstriche zu Kommas. Eine zu
   lange Antwort wird am Satzende gekürzt. Erst danach greift die Prüfung. Zahlen, Filterwörter und Wiederholungen werden
   weiter abgelehnt.
3. **Eigener Prompt für die eigene KI:**
   - Er erklärt die Felder der Karte.
   - Er verlangt, auf die letzte Zeile von `history` zu antworten und ein konkretes Detail daraus aufzugreifen.
   - Er erlaubt eine eigene Meinung, ein Gefühl oder eine Alltagsbeobachtung. Neue Beträge, Zeiten, Termine oder
     Ereignisse bleiben verboten.
   - Je Form (Post, Kommentar oder Antwort, Direktnachricht) gibt es ein bis zwei kurze Beispiele.
4. **Sichtbar machen, woher die Texte kommen:**
   - Einmal pro Spielstunde schreibt die Mod eine Logzeile mit den Anteilen von eigener KI, Pack und geschriebenen
     Zeilen und mit den Gründen der Ablehnungen. Diese Zeile kommt immer, auch ohne Entwickler-Diagnose.
   - Mit Entwickler-Diagnose gibt es zusätzlich je Anfrage eine Zeile: Quelle, Ergebnis der Prüfung, Grund.

## Nicht-Ziele
- Keine Änderung am eingebauten Pack, an dessen Karte oder am Trainings-Contract.
- Keine reicheren Karten (Persona, Wetter, Ereignis) und kein Verlauf der Direktnachrichten. Das ist Stufe 3.

## Dem Umsetzer überlassen
- Wie das Warten auf die Worte des Posts gebaut wird: überspringen, solange der Post wartet, oder nachfragen, sobald er
  fertig ist.
- Wie sich ein gespeicherter Kommentar seinem Posttext zuordnen lässt, etwa über einen Hash im Schlüssel. Ältere
  Spielstände müssen dabei lesbar bleiben.
- Die genauen Grenzwerte (Tokens, Zeitlimit) innerhalb der genannten Größenordnung und der Wortlaut des Prompts.
