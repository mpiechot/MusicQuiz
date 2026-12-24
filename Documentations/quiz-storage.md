# Fragen-Pakete und Quizfortschritt

[Issue #19](https://github.com/mpiechot/MusicQuiz/issues/19) · [Laufzeitdiagramm](../MusicQuiz-Architecture.drawio)

## Start und Spielstand

AppLoad lädt die mitgelieferten Pakete `Games.pack.json` (103 Fragen), `Disney.pack.json` (50) und `Movies.pack.json` („Filme“, 50) über den ResourceManager. Die Liste steht in `InstalledQuizCatalog.BundledPacks`. Ein Paket wird installiert, wenn es im lokalen Katalog fehlt oder die mitgelieferte Paketversion höher ist als die installierte. Ein solches Update ersetzt die Fragedefinitionen und Tipps; Positionen und Spielstände bleiben erhalten. Bei späteren Starts liest die UI die Paketübersicht und die Anzahl gelöster Fragen aus SQLite. Die Fragenliste in der Paketansicht ist virtualisiert. Audio wird bei Auswahl einer Frage geladen. Danach kann genau ein kurzer, lokal verfügbarer Folgeclip vorgeladen werden.

`musicmania.db` liegt in `Application.persistentDataPath`. Der separate SQLite-Adapter nutzt CsSqlite 1.2.0. Unity und das .NET-Testprojekt verwenden dieselben Adapter-Quellen. Der ScreenManager erhält Katalog und Fortschrittsspeicher getrennt per VContainer. `QuestionPackSummary` ist die unveränderliche Paketübersicht für das Menü. Der Adapter bildet die Datenbankergebnisse darauf ab. Das Setup erstellt das aktuelle Schema in einer neuen Datenbank. Bei einer inkompatiblen Entwicklungsdatenbank meldet die App den Konflikt. Für einen frischen Teststand kann die geschlossene Entwicklungsdatenbank manuell beiseitegelegt werden. SQLite-Journaldateien gehören zu ihrer Datenbank und dürfen bei laufenden Schreibvorgängen nicht getrennt werden.

| Daten | Identität und Verhalten |
| --- | --- |
| `pack`, `question`, `member` | Stabile GUIDs für Pakete und Fragen mit expliziter n:m-Mitgliedschaft. Inhaltliche Korrektur erhöht die Revision. Eine andere Lösung oder ein grundlegend anderer Clip erhält eine neue Frage-ID. |
| `pack_progress`, `progress` | Unabhängig pro lokaler Spieler-ID und Paket. Die App verwendet einen lokalen Spielstand ohne Konto. Die Spieler-ID bleibt im Speicheradapter. Neu hinzukommende Fragen stehen nach der höchsten vergebenen Position. Entfernte Fragen sind ausgeblendet und behalten ihren Spielstand. Die Anzahl wiederhergestellter Tipps wird auf die vorhandenen Tipps begrenzt. |
| `removed_pack` | Vom Spieler entfernte Pakete (ID und Zeitpunkt). `RemovePacksAsync` löscht das Paket samt Mitgliedschaften und Spielstand und trägt es hier ein, damit ein mitgeliefertes Paket nicht beim nächsten Start wieder installiert wird. `RestoreRemovedPacksAsync` leert die Liste; danach installiert `InstalledQuizCatalog` die mitgelieferten Pakete neu (mit leerem Spielstand). Die Tabelle wird bei jedem Öffnen mit `CREATE TABLE IF NOT EXISTS` angelegt, auch in bestehenden Entwicklungsdatenbanken. |
| `media`, `web_clip` | Dauerhafte Dateien über Inhalts-ID, freigegebene Webclips über eine GUID und Version. Die Paketfreigabe zur Veröffentlichung ist standardmäßig gesperrt. |

Die zuletzt eingegebene Antwort und ihre Bewertung werden getrennt vom gelösten Zustand gespeichert. Beim Wiederöffnen lädt die App den aktuellen Katalogstand nach dem Speichern der ausstehenden Änderungen. Offene Änderungen an einem Paket bleiben bei einem Schreibfehler in der laufenden Session verfügbar. „Fortschritt zurücksetzen“ (Einstellungen im Quiz, mit Bestätigung) löscht die Positionen, Antworten und Tipps des aktiven Profils für das Paket. Beim nächsten Öffnen wird neu gemischt. Schreibfehler bleiben in der Warteschlange und können erneut versucht werden. Menüwechsel und App-Pause lösen das Speichern aus. Beim regulären Beenden wartet Unity bis zu 500 ms. Ein abrupter Prozessabbruch kann Änderungen seit dem letzten Commit verlieren.

## Verantwortlichkeiten und Abhängigkeitsgrenzen

| Komponente | Vertrag und Verantwortung |
| --- | --- |
| `QuizSession`, `QuizQuestion`, `QuestionProgress` (Core) | Ordnen Fragen, bewerten Antworten, verwalten Hinweise und erzeugen Fortschritts-Snapshots. Keine Unity-, SQLite- oder Dateisystemabhängigkeit. |
| `IQuizCatalog`, `IQuizProgressStore`, `IResourceSourceRegistry` (Core) | Getrennte Verträge für die Paketübersicht, den Spielstand und die Metadaten von Ressourcenquellen. Die Source Registry liefert den Providern registrierte Orte und Berechtigungen. Der ResourceManager steuert den Zugriff auf die Inhalte. |
| `SqliteQuizStore` (Adapter) | Implementiert die drei Verträge und führt Datenbank-I/O außerhalb des aufrufenden Threads aus. SQL-Abfragen stehen gesammelt in `SqliteQuizStore.Queries.cs`. |
| `ProgressWriteQueue` (Core) | Hält je Paket und Frage den neuesten Snapshot des lokalen Spielstands für die nächste Speicherung. Ein fehlgeschlagener Commit bleibt wiederholbar. Überschreibt keine neuere ausstehende Änderung durch einen älteren abgeschlossenen Schreibvorgang. |
| `AppInitializer`, `InstalledQuizCatalog` | Unity-Kompositionswurzel und Installation des gebündelten Katalogs. Eine Scoped-Store-Instanz wird für den Katalog, den Fortschritt und die Medienregistrierung verwendet. |
| `ScreenManager`, `QuizScreen`, Presenter | Koordinieren Navigation, Status und Ereignisse. Der Core bewertet Antworten und ordnet die Fragen. |
| `ResourceManager`, Provider, `ResourceHandle<T>`, `ResourceLease<T>` | Auflösung nach Quelltyp, gemeinsames Laden und Besitz der Assets. Die gebündelten JSON-Dateien werden als Textressourcen geladen. Der aktive AudioPlayer hält seine eigene Lease. Optionales Prefetching kann höchstens einen weiteren kurzen Clip halten. |

### Invarianten und Fehlergrenzen

- Die Reihenfolge und der Fortschritt gehören dem Paar Profil/Paket. Eine Änderung der Paketmitgliedschaft ersetzt keine Frage-ID und verschiebt keine bereits vergebenen Positionen.
- Ein Import veröffentlicht Mediendateien erst nach Prüfung; der Store verfolgt neu verschobene Dateien für eine kompensierende Bereinigung bei Transaktionsfehlern. Datenbank und Dateisystem sind dabei nicht eine gemeinsame ACID-Transaktion; ein abrupter Prozessabbruch kann unreferenzierte Dateien hinterlassen.
- Die UI zeigt nur bei einer gelösten Frage das Lösungsbild. Ein nachfolgender falscher Versuch verändert zwar die letzte Bewertung, aber nicht das frühere Lösen.
- Optionale Cache-/Prefetch-Fehler dürfen keinen normal abspielbaren lokalen Clip blockieren. Beim Wechsel der Frage oder des Screens werden laufende Anfragen entwertet, veraltete Ergebnisse dürfen die neue Anzeige nicht überschreiben.
- Bei neuen Features zunächst prüfen, welcher Vertrag bzw. welche Verantwortung betroffen ist. Werden Medienintegration, Paketaustausch oder Navigation wesentlich komplexer, weitere spezialisierte Adapter/Anwendungsdienste extrahieren, statt die vorhandenen Klassen weiter mit fachfremden Aufgaben anzureichern.

## Gebündelte Fragen

`Games.pack.json` enthält den installierbaren Startkatalog. Das Paketbild steht im Feld `cover` (z. B. `addressables://Assets/Artwork/Categories/games_img.jpg`). Die Bilder liegen lokal und von Git ignoriert unter `MusicQuiz/Assets/Musicmania/Artwork/Categories/` (Texture Type „Sprite“). Dieser Ordner ist in der Addressables-Gruppe „Default Local Group“ unter `Assets/Artwork/Categories` registriert. Fehlt das Bild, zeigt das Menü das gezeichnete Motiv. Die referenzierten Audio-Dateien kommen aus dem lokalen, ignorierten Addressables-Ordner. Fehlende Clips werden in der Frage gemeldet. Die übrigen Fragen bleiben benutzbar. Die historische Katalogquelle `Games.json` ist im Repository abgelegt.

Die Quiz-Ansicht blendet Fragebilder nach einer richtigen Antwort ein. Alle 103 Games-Fragen, 49 von 50 Filmfragen und alle 50 Disney-Fragen haben einen `imageResourceKey`. Die Bilder liegen lokal in den Paketordnern `Games/`, `Movies/` und `Disney/` unter `MusicQuiz/Assets/Musicmania/Artwork/Questions/`. Addressables registriert die drei Ordner in der „Default Local Group“ unter `Assets/Artwork/Questions/<Paket>`. `BundledPackTests` prüft, dass jedes referenzierte Bild lokal existiert.

Jede Frage hat drei Tipps, vom schwächsten zum stärksten. 47 Fragen stammen aus der historischen `Games.json`, 31 aus den alten Disk-Assets (`Archive/LegacyUnity/.../QuestionDisks`, Schwierigkeit und Titel/Reihe von dort übernommen) 5 aus dem Abschnitt „To Add“ von `GamesMusicDifficulty.ods` und 20 wurden in Issue #20 ergänzt, damit jede Schwierigkeitsstufe etwa 20 Fragen hat (21 / 22 / 19 / 20 / 21). Für die 25 zuletzt genannten Fragen gibt es noch keine Audiodatei unter `Assets/Musicmania/Music/Games/<name>.mp3` ([Issue #33](https://github.com/mpiechot/MusicQuiz/issues/33)); die App meldet den fehlenden Clip bei der Frage. Die Pakete Disney und Filme entstanden aus den vorhandenen lokalen Clips in `Music/Disney` und `Music/Movies` und wurden auf je 10 Fragen pro Schwierigkeit ergänzt; für die ergänzten Fragen fehlen die Clips noch ([Disney #36](https://github.com/mpiechot/MusicQuiz/issues/36), [Filme #37](https://github.com/mpiechot/MusicQuiz/issues/37)). Jede Frage hat drei Tipps; Lösungen stehen in deutscher Schreibweise mit Umlauten. `BundledPackTests` (EditMode) prüft für jedes mitgelieferte Paket die ID, das Cover, eindeutige Frage-IDs, Audio-Schlüssel und drei Tipps je Frage. Die Quiz-Ansicht zeigt alle bereits aufgedeckten Tipps untereinander („Tipp 1: …“). Der Spielstand speichert nur die Anzahl der aufgedeckten Tipps. Ändert ein Paket-Update Reihenfolge oder Inhalt der Tipps, zeigt ein wiederhergestellter Spielstand die ersten Tipps der neuen Definition. Im alten Format stand an erster Stelle ein `?`, aus dem das alte Spiel einen Buchstaben-Tipp erzeugt hat. Dieser Tipp-Typ wird derzeit nicht verwendet (siehe [Issue #20](https://github.com/mpiechot/MusicQuiz/issues/20)).

## Medien und Paketaustausch

- `Media/` neben der Datenbank enthält dauerhaft importierte, inhaltsadressierte MP3-, PNG- und JPEG-Dateien. Der Import verwendet SHA-256 zur Wiedererkennung identischer Bytes. Eine unreferenzierte Datei bleibt im Medienbestand und kann von anderen Fragen oder späteren Paketversionen verwendet werden.
- Der Editor zum Erstellen eigener Fragen mit Vorschau und Clipschnitt ist in [Issue #27](https://github.com/mpiechot/MusicQuiz/issues/27) beschrieben.
- `web://<clip-id>` verweist auf einen durch vertrauenswürdigen App-Code mit Lizenz registrierten HTTPS-MP3-Clip. Der Cache ist pro Clip auf 8 MiB und insgesamt auf 64 MiB begrenzt. Er liegt unter `Application.temporaryCachePath/Musicmania/Cache/` und verwendet Clip-ID plus Version. Nur Clips mit erlaubtem Cache werden darin abgelegt. Eine neue Quell-URL oder geänderte Audiodaten erfordern eine höhere Clip-Version. Spotify und YouTube sind im Quiz nicht als Anbieter aktiv.
- `media://<sha256>`, Addressables und Resources sind weitere Quellen. Bei geteilten Referenzen halten die bestehenden Ressourcen-Leases das Asset bis zur letzten Freigabe offen.

`ExportPackageAsync` und `ImportPackageAsync` stellen das Austauschformat als Dienst bereit. `.musicquiz` ist ein ZIP-Archiv mit `manifest.json` und optionalen Dateien `media/<sha256>.<endung>`. Das Manifest enthält `Format` (aktuell 1), `Pack` (Identität, Version, Autor, Cover und die expliziten Fragedefinitionen) und `Media` (Hash als ID, Größe, Endung, Attribution, Lizenz, Exportfreigabe). Der Export enthält keine Spielerprofile oder Spielstände. Eingebettete Dateien brauchen eine explizite Freigabe und eine Lizenz. Fehlt die Freigabe, bleibt die Frage erhalten und die Anzeige meldet bei der Auswahl einen fehlenden Clip. Ein erneuter Import derselben Revision kann ein bislang leeres Medium ergänzen. Ein Metadaten-Update einer bestehenden Frage behält vorhandene lokale Medienzuordnungen bei.

Der Import prüft Manifestversion, exakte Dateinamen, Duplikate, Link-Einträge, Dateityp, Größe, Hash und Referenzen. Die Grenzen liegen bei 1.024 Einträgen, 4 MiB Manifest, 32 MiB je Medium und 256 MiB Gesamtgröße. Er lädt keine URLs aus dem Archiv. Das Packen, Entpacken und Prüfen der Inhalte läuft außerhalb der SQLite-Schreibwarteschlange. Der Export prüft dieselben Formatgrenzen vor dem Veröffentlichen. Änderungen der Paketmitgliedschaft erfordern eine höhere Paketversion. Grenzen für App-Editor und Marketplace bleiben separat.

## Verifikation und Messwerte

Windows x64, Intel Core i9-12900K, .NET 8. Synthetischer Katalog mit 1.000 Fragen, einem zweiten Paket mit 300 geteilten Fragen und einem gemeinsamen Audio-Key. Einzelmessung der Datenbankoperationen aus dem Integrationstest, nach vorab installiertem Katalog.

| Operation | Zeit |
| --- | ---: |
| Paketübersicht aus neuer Store-Instanz | 1,1 ms |
| Erstes Öffnen des 1.000-Fragen-Pakets mit Positionierung und Commit | 17,5 ms |
| Commit einer Antwort | 4,9 ms |
| Erneutes Öffnen des Pakets | 4,3 ms |

Die Core-Tests prüfen den Roundtrip von Paketmetadaten und einem freigegebenen Testbild unabhängig von externen Werkzeugen. Die Unity-Play-Mode-Tests prüfen die Wiedergabe synthetischer Clips und die Freigabe gemeinsam genutzter Audio-Ressourcen. Gerätekaltstart und Audio-Latenz für Addressables sowie kalte oder warme Webclips benötigen separate Messungen.

Android ist für ARM64 und IL2CPP konfiguriert. Der lokale Entwicklungsbuild aus dem vorherigen Review enthält den Games-Katalog sowie die nativen SQLite- und IL2CPP-Bibliotheken für ARM64. Die Ausführung auf einem Android-Gerät und der iOS-Build mit Xcode samt Gerätetest stehen noch aus.
