# Benutzeroberfläche

Vorlage: [`Musicmania-UI.html`](Musicmania-UI.html) (HTML-Prototyp). Umgesetzt mit UI Toolkit, für beide Screens gilt `Assets/Musicmania/Ui/Screens/Musicmania.uss`.

## Layout und Bildschirmgrößen

- `PanelSettings` steht auf *Constant Pixel Size*; `ScreenBase` setzt den Maßstab selbst. Auf Mobilgeräten gilt die gemeldete Pixeldichte / 160 (wie Android-dp, ein typisches Handy im Querformat hat damit etwa 900 × 410 Einheiten). Meldet ein Gerät keine plausible Dichte (unter 80 oder über 1000 dpi), wird die kurze Seite auf 360 Einheiten gesetzt. Der vorherige Modus *Constant Physical Size* mit Referenz-DPI 96 vergrößerte das UI auf Handys um etwa das Vierfache. `ScreenBase` berücksichtigt außerdem den sicheren Bildschirmbereich. Sehr kleine Fenster passen den Layoutbereich von mindestens 360 × 320 Einheiten in die verfügbare Fläche ein. Hochformat und beide Querformate sind für die automatische Drehung freigegeben.
- Die Oberfläche reagiert getrennt auf schmale und flache Ansichten. Kleinere Beschriftungen, kompakte Abstände und Symbolbuttons sparen Platz. Die wichtigsten Touch-Flächen bleiben regulär mindestens 44 Layout-Einheiten groß.
- Hauptmenü und Quiz nutzen ein festes Bildschirm-Layout. Das Hauptmenü zeigt bis zu drei Pakete auf einer Seite, im Hochformat (`stacked`) zwei pro Zeile und das dritte zentriert darunter. Bei weiteren Paketen erscheinen Seitenpfeile. Eine Auswahl zum Entfernen bleibt beim Blättern erhalten.
- Die Quizbühne misst die nach dem Layout verfügbare Breite und Höhe. Davon hängen Plattendurchmesser und Höhenversatz ab. Die Notenlinien nehmen die halbe Bühnenhöhe ein, höchstens aber das 1,6-Fache des Plattendurchmessers. Der Schlüssel richtet sich nach ihrer Höhe. Im Hochformat bleiben die Proportionen dadurch wie im Querformat. Kleinere Platten bekommen auch einen proportional kleineren Höhenversatz. Auf schmalen, ausreichend hohen Panels stehen Tipps unter der Eingabe. In langen Tipptexten kann innerhalb der Tipp-Liste gescrollt werden. Die Liste hat dafür eine schmale Scrollleiste ohne Pfeiltasten.

## Hauptmenü (`MainScreen`)

- **Kopfleiste:** Logo „MUSICMANIA QUIZ“, rechts „Paket-Creator“ und „Einstellungen“. Der Paket-Creator zeigt bis zum Frage-Editor ([#27](https://github.com/mpiechot/MusicQuiz/issues/27)) nur einen Hinweis.
- **Paketkarten** (`QuestionPackPresenter`): das Paketbild als Plattencover (`PackSleeve`), hinter dem eine Schallplatte (`VinylRecord`) hervorschaut. Bei Hover rutscht das Cover nach links und die Platte dreht sich heraus.
  - Die Bilder kommen aus `Artwork/Categories` (Feld `cover` im Paket). Ein Verlauf oben und unten hält den Paketnamen lesbar. Der Name steht nur auf dem Cover; einen erfundenen Untertitel gibt es nicht.
  - Fehlt das Bild, bleibt das mit `Painter2D` gezeichnete Motiv (Games, Filme, Disney oder neutral) sichtbar.
  - Unter dem Cover steht zentriert nur der Fortschritt („0 / 103 gelöst“). Die Paketbeschreibung (`description`) wird im Menü nicht angezeigt.
  - Die Platte hinter dem Cover bekommt per Code eine exakt quadratische Pixelgröße. Mit Prozentangaben in USS war sie leicht oval, und ihr runder Schatten passte nicht zur gezeichneten Scheibe.
- **Pakete entfernen** wie auf einem Smartphone-Homescreen:
  - Langes Drücken (550 ms) auf eine Karte startet die Auswahl. Ausgewählte Karten wackeln und tragen oben rechts einen Haken.
  - Weitere einfache Klicks wählen Karten an oder ab. Ist keine Karte mehr gewählt, endet die Auswahl.
  - Unter den Karten erscheint „Entfernen (n)“. Danach fragt ein Dialog „Wirklich entfernen?“ mit „Ja“ / „Nein“.
  - Ein Klick auf eine freie Stelle bricht die Auswahl ab.
  - Entfernte Pakete verschwinden mit ihrem Spielstand. Mitgelieferte Pakete werden beim nächsten Start nicht wieder installiert, bis man sie in den Einstellungen mit „Entfernte Pakete wiederherstellen“ zurückholt.
- Ganz unten steht eine Fußzeile mit der Anzahl der Pakete; rechts erscheinen Statusmeldungen.

## Einstellungen (`SettingsPresenter`)

Ein Dialog über dem aktuellen Screen:

- **Sprache:** Deutsch / English. Die Wahl gilt sofort; alle sichtbaren Texte werden neu gesetzt. Die Sprache wird gespeichert (siehe [Lokalisierung](localization.md)).
- **Im Hauptmenü:** „Entfernte Pakete wiederherstellen“.
- **Im Quiz:** Abschnitt „Paket „Name““ mit „Fortschritt zurücksetzen“, danach ein Bestätigungsdialog.

## Quiz (`QuizScreen`)

- **Kopfleiste:** „MUSICMANIA / Paketname“. Ein Klick auf das Logo führt zurück zu den Paketen. Rechts öffnet das Zahnrad die Einstellungen.
- **Runden und Schwierigkeiten:** Die Fragen werden pro Schwierigkeit (Sehr leicht bis Sehr schwer) in Runden zu je 5 aufgeteilt; eine Runde mischt nie zwei Schwierigkeiten. Innerhalb einer Schwierigkeit gilt die Reihenfolge der Session.
  - Innerhalb einer Schwierigkeit schalten 3 richtige Antworten die nächste Runde frei. Eine kürzere Runde braucht nur so viele, wie sie Fragen hat.
  - Die nächste Schwierigkeit öffnet sich, sobald 70 % der Fragen der aktuellen gelöst sind (aufgerundet, z. B. 15 von 21). Das gilt auch, wenn eine spätere Runde der aktuellen Schwierigkeit noch gesperrt ist.
  - Die Regeln liegen im Core (`QuizRounds`, `DifficultyProgress`) und sind dort getestet.
  - Beim Öffnen zeigt der Screen immer die erste Runde. › geht genau eine Runde (5 Fragen) weiter und ist ausgegraut, solange diese gesperrt ist. ‹ geht zur vorherigen freigeschalteten Runde. „Zur neuesten Runde“ springt zur weitesten freigeschalteten Runde und erscheint nur, wenn man nicht schon dort ist.
  - Über dem Runden-Fortschritt steht die aktuelle Schwierigkeit als farbiges Etikett, ein Balken mit den gelösten Fragen der Schwierigkeit und einer Markierung bei 70 % sowie „9 / 15 für Leicht“. Ist die nächste Schwierigkeit offen, steht dort „Leicht freigeschaltet“ und der Button „Weiter zu Leicht“ springt in deren erste Runde. Schmale Ansichten zeigen für diese Aktion ↑ und für den Sprung zur neuesten Runde ». In der schwersten Schwierigkeit steht „n / m gelöst“.
  - Beim Rundenwechsel wischen die Platten zur Seite weg (vorwärts nach links, zurück nach rechts). Kurz bleiben nur die leeren Notenlinien stehen, dann blenden die neuen Platten nacheinander an ihren Positionen ein. Eine Platte mit Fragebild erscheint erst, wenn das Bild geladen ist (spätestens nach 1,5 s), damit keine Bilder nachträglich aufploppen. Während des Wegwischens werden Klicks ignoriert.
  - Oben links steht „n / 3 richtig“ mit drei Balken für die aktuelle Runde.
- **Bühne:** Violinschlüssel und fünf Schallplatten (`QuestionRoundPresenter`) auf Notenlinien, mit zufälligem Höhenversatz pro Runde. Die Fragennummer steht auf dem Label in der Mitte der Platte und dreht sich mit. Sie zählt in der Reihenfolge der Runden (1–5, 6–10, …), nicht nach der gespeicherten Position: Nach Paket-Updates kann eine Schwierigkeit Lücken in den Positionen haben (Frage in eine andere Stufe verschoben, neue Fragen hinten angehängt).
  - Ein Klick wählt die Frage und spielt den Clip, ein zweiter Klick pausiert bzw. setzt fort. Das gilt auch für bereits gelöste Fragen.
  - Die gewählte Platte hat einen Regenbogenrand. Während der Clip läuft, dreht sie sich und vier wechselnde Noten (♩ ♪ ♫ ♬ 𝅗𝅥 𝅘𝅥𝅯) schweben in Regenbogenfarben um sie.
  - Der Clip blendet zu Beginn über bis zu 0,35 Sekunden ein und am natürlichen Ende über bis zu 0,6 Sekunden aus. Ist der Clip zu Ende, steht die Platte wieder in der Ausgangslage. Sie bleibt gewählt (Regenbogenrand), ohne Noten. Ein weiterer Klick spielt den Clip erneut.
  - Wählt man eine andere Platte, dreht sich die vorherige ebenfalls zurück, damit ihre Nummer lesbar bleibt.
  - Während ein Clip läuft, leuchtet der Hintergrund lila und rosa, und stark weichgezeichnete Noten ziehen langsam nach oben (`MusicBackdrop`, USS `filter: blur()`). Bühne und Antwortbereich sind halbtransparent, dadurch wirkt die UI wie Milchglas davor. Keine Note verschwindet abrupt: Sie zieht entweder ganz aus dem Bild oder löst sich unterwegs auf, wird dabei etwas größer und blasser, und ein paar kleine Noten schweben sanft aus ihr heraus.
  - Eine richtig beantwortete Platte hat ein grünes Label. Das beim Rundenaufbau geladene Bild der Frage (`imageResourceKey`, falls vorhanden) blendet mit der Richtig-Animation über den Rillen ein. Lädt es noch, beginnt die Überblendung, sobald das Bild bereit ist.
  - Fehlt der Clip, wird die Platte blass dargestellt.
- **Antwort:** Über dem Eingabefeld steht für die gewählte Frage „Exakter Titel erforderlich“ oder „Name der Reihe reicht“. Darunter stehen das Eingabefeld mit Platzhalter, Mikrofon, „Check“ und „Tipp“ in einer Zeile. Rückmeldung zur Antwort gibt es über Effekte und kurze Töne (`FeedbackTones`, zur Laufzeit erzeugt):
  - richtig: Platte leuchtet grün auf, Noten sprühen heraus, aufsteigender Dur-Akkord; der Clip stoppt.
  - schaltet die Antwort die nächste Runde frei: Noten fliegen über den ganzen Screen, Banner „Nächste 5 freigeschaltet!“, schnelles Arpeggio über zwei Oktaven.
  - schaltet die Antwort die nächste Schwierigkeit frei: Notenregen, Banner „Leicht freigeschaltet!“ und Fanfare.
  - sind alle Fragen der Runde gelöst: Notenregen von oben, Fontänen aus beiden unteren Ecken, goldenes Banner „Perfekt! Alle 5 richtig“ und eine kurze Fanfare (`CelebrationLayer`).
  - fast richtig: goldenes Leuchten, zwei gleiche Töne.
  - falsch: rotes Leuchten, Platte und Eingabefeld schütteln sich, absteigender Ton.
  - leere Eingabe: das Eingabefeld schüttelt sich.
- **Tipps:** „Tipp“ öffnet „Aufgedeckte Tipps“ neben oder unter der Eingabe und deckt beim ersten Mal den ersten Tipp auf. „Nächster Tipp“ deckt den nächsten auf. Alle aufgedeckten Tipps stehen untereinander, mit Zähler („2 / 3“).
- Speicherstatus und „Speichern wiederholen“ erscheinen nur bei Bedarf unter der Eingabe.

## Bausteine

| Klasse | Aufgabe |
| --- | --- |
| `VinylRecord` | Zeichnet eine Schallplatte mit Rillen und farbigem Label (neutral, gewählt, richtig, Paket), optional mit Nummer, Fragebild und animiertem Regenbogenrand. Dreht sich, solange `Spinning` gesetzt ist; `ResetRotation()` stellt die Ausgangslage her. |
| `PackSleeve` | Zeichnet das Plattencover-Motiv, beschriftet es und legt ein vorhandenes Paketbild darüber. |
| `LineIcon` | Zeichnet die Lucide-Icons des Prototyps und zusätzlich Zahnrad, Stift und Schließen. |
| `ConfirmDialog` | Ja/Nein-Dialog über dem Screen; ein Klick daneben zählt als „Nein“. |
| `MusicBackdrop` | Glühender, weichgezeichneter Notenhintergrund hinter dem Quiz, blendet beim Abspielen ein und aus. |
| `CelebrationLayer` | Vollbild-Feier aus fliegenden Noten mit Banner, über der ganzen UI und ohne Klicks abzufangen. |
| `FeedbackTones` | Erzeugt die kurzen Antwort-Töne als `AudioClip`. `AudioPlayer.PlayEffect` spielt sie neben dem Clip ab. |
| `SettingsPresenter` | Einstellungsdialog (Sprache, Paket-Fortschritt, entfernte Pakete). |
| `QuestionRoundPresenter` | Zeigt die Fragen einer Runde als Schallplatten, animiert Noten und Antwort-Effekte und lädt die Bilder gelöster Fragen (eigene Leases, beim Rundenwechsel freigegeben). |
| `QuestionPackPresenter`, `QuestionPackListPresenter` | Paketkarten, langes Drücken, Auswahlmodus und Anordnung im Hauptmenü. |

**Schriften** (`Ui/Fonts/`, beide SIL Open Font License 1.1):

- Inter 4.1 Regular und Bold für alle Texte (`Inter-LICENSE.txt`). Fetter Text verwendet direkt `Inter-Bold.ttf`.
- Noto Music für den Violinschlüssel und die Noten (`NotoMusic-LICENSE.txt`), weil Inter diese Zeichen nicht enthält.

## Abweichungen vom Prototyp

- Das Mikrofon ist deaktiviert. Der Tooltip verweist auf den Party-Modus ([#18](https://github.com/mpiechot/MusicQuiz/issues/18)).
- Die Antwortprüfung ist die des Core: exakt oder „fast richtig“ bis 3 Zeichen Abstand. Die Normalisierung aus dem Prototyp gehört zu [#17](https://github.com/mpiechot/MusicQuiz/issues/17).
- Die Pakete erscheinen alphabetisch (Disney, Filme, Games).
- Die Antwort-Rückmeldung (Effekte und Töne) ist ein erster Stand und wird noch verfeinert.

## Verifikation

- Core-Tests für `QuizRounds` (Runden pro Schwierigkeit, 3-von-5, 70 %-Regel mit gesperrter Zwischenrunde, Aufrunden) und für das Entfernen und Wiederherstellen von Paketen.
- Die Schwierigkeitsanzeige wurde mit dem Games-Paket als Screenshot geprüft (Fortschritt, freigeschaltet mit Skip-Button, nächste Schwierigkeit, 4:3).
- EditMode prüft die benannten Elemente beider Screens und dass Cover und Fragebilder der mitgelieferten Pakete existieren.
- PlayMode prüft Navigation, Wiedergabe (auch einer gelösten Frage), Antworten (über die Klasse `correct` der Platte), Tipps, das Freischalt-Banner und den Wiedereinstieg in Runde 1 über die echte UI.
- Hintergrund und beide Feiern wurden als Screenshots geprüft; die Töne wurden nicht angehört.
- Der PlayMode-Layouttest prüft die Paketnavigation und die sichtbaren Quiz-Bedienflächen mit drei aufgedeckten Tipps bei 760 × 340, 360 × 640, 960 × 720 und 360 × 320 Layout-Einheiten. Die Tests simulieren keine echte Android-Tastatur und keinen Touch.
- Menü und Quiz (mit und ohne aufgedeckte Tipps) wurden mit den mitgelieferten Paketen bei 960 × 432, 800 × 360, 640 × 360, 412 × 915, 360 × 640 und 1280 × 800 Einheiten in eine RenderTexture gerendert und angesehen. Der Test dafür wurde danach entfernt. Die DPI-Skalierung selbst wurde noch nicht auf einem echten Gerät geprüft.
