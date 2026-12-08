# Eigene KI: nach einer Zeile stoppen, Beispiele als Gesprächsrunden, Herkunfts-Kürzel: Kurzdesign

Stand 2026-12-08. Folgt auf `2026-12-08-llm-texte-stufe1-2-design.md`.

## Warum
Der Test des Owners mit LM Studio (Player.log, „Developer diagnostics“ an) ergab in 4 Spielstunden 41 Anfragen. Alle
wurden in 0,2–1,2 s beantwortet, aber nur 20 kamen durch. Abgelehnt wurden 21: „Lines“ 13, „Cut“ 7, „Must“ 1.

- **Das Modell hört nicht auf.** Die erste Zeile ist meist brauchbar. Danach schreibt das Modell die Karte weiter
  („history:“, „Message: …“, „Thursday 13:01, cityneon28 comments …“). Ursache sind die Beispiele im Systemprompt aus
  Stufe 2 im Format „Card: … Message: …“: Das Modell setzt das Muster fort. Mit Zeilenumbruch wird so eine Antwort als
  „Lines“ abgelehnt, bricht sie bei der Höchstzahl der Tokens ab, als „Cut“.
- **Kopierter Anfang.** Fast jede Antwort beginnt mit „Squinting …“. Der Grund ist der Beispielsatz „Squinting in
  solidarity …“ in `TextServicePrompt.ReplyExamples`.
- Der Owner weiß im Spiel nie, ob ein Text von der eigenen KI, vom Pack oder als festgeschriebene Zeile kommt.

## Entscheidung des Owners (2026-12-08)
„Ja, mach alle drei, mit Kürzel.“

## Design
1. **Nach der ersten Zeile stoppen:**
   - Lokale Dienste (LM Studio, Ollama) bekommen ein Stoppzeichen beim Zeilenumbruch, in der Form, die ihre API
     erwartet.
   - Unabhängig davon nimmt das Angleichen (`TextServiceNormal`) bei jeder Antwort eines Dienstes nur die erste nicht
     leere Zeile.
   - Kommt nach dieser Zeile weiterer Text, gilt die Antwort nicht als abgeschnitten („Cut“ entfällt), sofern die erste
     Zeile ein ganzer Satz ist oder auf einen ganzen Satz gekürzt werden kann.
   - Eine erste Zeile, die selbst nur ein Feld der Karte ist („history:“, „Message:“, „who:“ …), wird verworfen.
     Beginnt die Zeile mit „Message:“, wird nur dieses Präfix entfernt.
2. **Beispiele als Gesprächsrunden:**
   - Der Systemprompt des Dienstes enthält nur noch die Regeln.
   - Die Beispiele gehen als abwechselnde Runden user (Karte) / assistant (Nachricht) vor die echte Karte. Das gilt für
     jeden Anbieter des Dienstes, in der Form seiner API.
   - Die Beispielsätze bekommen unauffällige, verschiedene Anfänge, kein „Squinting“.
   - Neue Regel im Prompt: keine Wendungen aus den Beispielen übernehmen und nicht mit demselben Wort wie die Beispiele
     beginnen.
3. **Herkunfts-Kürzel in Flare:**
   - Nur mit „Developer diagnostics“ an.
   - Jeder Text in Flare, dessen Wortlaut ein Modell hätte schreiben können, bekommt ein kleines Kürzel: „AI“ für die
     eigene KI, „Pack“ für das Pack, „Written“ für die festgeschriebene Zeile. Das gilt für Posts, Kommentare, Antworten
     und DMs.
   - Ist die Herkunft unbekannt, etwa bei Texten aus Spielständen von vor der Änderung, gibt es kein Kürzel.
   - Die Texte des Kürzels sind Locale-Keys.

## Was sich nicht ändert
- Die Route des Packs: Karte, Systemrunde, ChatML und Dekodierung bleiben byteidentisch (Contract-Fixtures).
- Die Regeln des Prüfers (Zahlen, Filterwörter, Wiederholungen).
- Cloud-Anbieter bekommen kein Stoppzeichen, nur die erste Zeile durch das Angleichen und die Beispiele als Runden.

## Dem Umsetzer überlassen
- Wo die Herkunft je Flare-Eintrag gespeichert wird (mit dem Spielstand oder nur für die Sitzung) und wie das Kürzel
  aussieht: klein, gedämpft, ohne Layoutsprung.
