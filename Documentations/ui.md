# Benutzeroberfläche

Vorlage: [`Musicmania-UI.html`](Musicmania-UI.html) (HTML-Prototyp). Umgesetzt mit UI Toolkit, für beide Screens gilt `Assets/Musicmania/Ui/Screens/Musicmania.uss`.

## Hauptmenü (`MainScreen`)

- **Kopfleiste:** Logo „MUSICMANIA QUIZ“ und Ortsangabe („Hauptmenü“).
- **Paketkarten** (`QuestionPackPresenter`): ein Plattencover (`PackSleeve`), hinter dem eine Schallplatte (`VinylRecord`) hervorschaut. Bei Hover rutscht das Cover nach links und die Platte dreht sich heraus.
  - Unter dem Cover stehen Name, Beschreibung (`description` im Paket) und der Fortschritt („0 / 103 gelöst“).
  - Die Grafiken der drei Motive Games, Filme und Disney werden mit `Painter2D` gezeichnet. Pakete mit anderem Namen bekommen ein neutrales Motiv.
  - Gibt es ein Paketbild (`cover`, siehe [#34](https://github.com/mpiechot/MusicQuiz/issues/34)), liegt es über der Zeichnung.
- **„Paket hinzufügen“ und der Papierkorb** sind sichtbar, zeigen aber nur einen Hinweis an: Eigene Pakete kommen mit dem Frage-Editor ([#27](https://github.com/mpiechot/MusicQuiz/issues/27)).
- In der Fußzeile stehen die Anzahl der Pakete und „Beenden“.

## Quiz (`QuizScreen`)

- **Runden:** Die Fragen werden in Runden zu je 5 aufgeteilt, in der Reihenfolge der Session, also nach Schwierigkeit. **3 richtige Antworten schalten die nächste Runde frei.** Eine kürzere letzte Runde braucht nur so viele, wie sie Fragen hat.
  - Die Regel liegt im Core (`QuizRounds`) und ist dort getestet.
  - Beim Öffnen zeigt der Screen die höchste freigeschaltete Runde. Mit ‹ › oder „Nächste 5“ wechselt man zwischen freigeschalteten Runden.
- **Bühne:** fünf Schallplatten (`QuestionRoundPresenter`) auf Notenlinien, mit zufälligem Höhenversatz pro Runde.
  - Ein Klick wählt die Frage und spielt den Clip, ein zweiter Klick pausiert bzw. setzt fort. Die spielende Platte dreht sich, und Noten schweben um sie.
  - Gold markiert die gewählte Platte, Grün eine richtig beantwortete. Gelöste Fragen spielen nicht erneut.
  - Unter der Platte erscheinen Status wie „Spielt“, „Pausiert“, „Lädt …“ oder „Clip fehlt“.
- **Antwort:** Das Eingabefeld zeigt als Platzhalter „Wie lautet der Titel?“ bzw. „Wie heißt die Reihe?“. Darunter liegen „Check“ und „Tipp“ und eine farbige Rückmeldung: richtig (grün), fast richtig (gold), falsch (rot).
- **Tipps:** „Tipp“ öffnet die Spalte „Aufgedeckte Tipps“ und deckt beim ersten Mal den ersten Tipp auf. „Nächster Tipp“ deckt den nächsten auf. Alle aufgedeckten Tipps stehen untereinander, mit Zähler („2 / 3“).
- **Fortschritt:** oben rechts „n / 3 richtig“ mit drei Balken für die aktuelle Runde.
- Speicherstatus, „Speichern wiederholen“ und „Fortschritt zurücksetzen“ stehen unter dem Antwortbereich. Diese Elemente hat der Prototyp nicht.

## Bausteine

| Klasse | Aufgabe |
| --- | --- |
| `VinylRecord` | Zeichnet eine Schallplatte mit Rillen und farbigem Label (neutral, gewählt, richtig, Paket) und dreht sie, solange `Spinning` gesetzt ist. |
| `PackSleeve` | Zeichnet das Plattencover-Motiv, beschriftet es und legt ein vorhandenes Paketbild darüber. |
| `LineIcon` | Zeichnet die Lucide-Icons des Prototyps (Plus, Haken, Pfeil, Chevron, Papierkorb, Mikrofon, Glühbirne, Play, Pause). |
| `QuestionRoundPresenter` | Zeigt die Fragen einer Runde als Schallplatten und meldet Klicks. |
| `QuestionPackPresenter`, `QuestionPackListPresenter` | Paketkarten und deren Anordnung im Hauptmenü. |

**Schrift:** Inter 4.1 Regular und Bold (`Ui/Fonts/`, SIL Open Font License 1.1, siehe `Inter-LICENSE.txt`). Das Projekt hatte vorher keine Schrift für UI Toolkit, Texte wurden deshalb nicht gezeichnet. Fetter Text verwendet direkt `Inter-Bold.ttf`.

## Abweichungen vom Prototyp

- Der Violinschlüssel links auf den Notenlinien fehlt, weil Inter das Zeichen 𝄞 nicht enthält.
- Das Mikrofon ist deaktiviert. Der Tooltip verweist auf den Party-Modus ([#18](https://github.com/mpiechot/MusicQuiz/issues/18)).
- Die Antwortprüfung ist die des Core: exakt oder „fast richtig“ bis 3 Zeichen Abstand. Die Normalisierung aus dem Prototyp gehört zu [#17](https://github.com/mpiechot/MusicQuiz/issues/17).
- Die Pakete erscheinen alphabetisch (Disney, Filme, Games).
- Das Layout für schmale Bildschirme aus dem Prototyp (2 Spalten, kleinere Platten) ist noch nicht umgesetzt. Die Referenzauflösung ist 1200 × 800.

## Verifikation

- Core-Tests für `QuizRounds`.
- EditMode prüft die benannten Elemente beider Screens.
- PlayMode prüft Navigation, Wiedergabe, Antworten und Tipps über die echte UI.
- Zusätzlich wurden beide Screens einmalig in eine RenderTexture gerendert und mit dem Prototyp verglichen. Der Test dafür wurde danach entfernt.
