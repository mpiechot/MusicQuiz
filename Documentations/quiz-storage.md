# Fragen-Pakete und Quizfortschritt

[Issue #19](https://github.com/mpiechot/MusicQuiz/issues/19) · [Laufzeitdiagramm](../MusicQuiz-Architecture.drawio)

## Start und Spielstand

AppLoad installiert beim ersten Start `Games.pack.json` mit der Paket-ID `games` und 47 festen Frage-IDs. Bei späteren Starts vergleicht AppLoad zunächst `Games.pack.version.txt` mit der installierten Version. Bei einem Bundle-Update muss diese Versionsdatei zur Version in `Games.pack.json` passen. AppLoad installiert eine neuere Version mit bestehenden Fragenpositionen und Spielständen. Im normalen Startpfad liest die UI nur die Paketübersicht und die Anzahl gelöster Fragen aus SQLite. Die Fragenliste in der Paketansicht ist virtualisiert. Audio wird bei Auswahl einer Frage geladen. Danach kann genau ein kurzer, lokal verfügbarer Folgeclip vorgeladen werden.

`musicmania.db` liegt in `Application.persistentDataPath`. Der separate SQLite-Adapter nutzt CsSqlite 1.2.0. Unity und das .NET-Testprojekt verwenden dieselben Adapter-Quellen. Der ScreenManager erhält Katalog und Fortschrittsspeicher getrennt per VContainer. `CategoryData` ist die unveränderliche Paketübersicht des Katalogs für das Menü. Der Adapter bildet die Datenbankergebnisse darauf ab. Die Medienprovider erhalten nur die Schnittstelle für Dateipfade und freigegebene Webquellen. Das Schema ist über `PRAGMA user_version` versioniert. Die erste Positionierung und Erweiterungen einer Fragenliste sowie einzelne Fortschrittsänderungen werden transaktional geschrieben. Für eine Kopie der Datenbank App und Editor-Play-Mode vorher beenden. SQLite-Journaldateien gehören zu ihrer Datenbank und dürfen bei laufenden Schreibvorgängen nicht getrennt werden.

| Daten | Identität und Verhalten |
| --- | --- |
| `pack`, `question`, `member` | Stabile Paket- und Frage-IDs mit expliziter n:m-Mitgliedschaft. Inhaltliche Korrektur erhöht die Revision. Eine andere Lösung oder ein grundlegend anderer Clip erhält eine neue Frage-ID. |
| `pack_progress`, `progress` | Unabhängig pro Profil und Paket. Die UI verwendet das lokale Profil. Neu hinzukommende Fragen stehen nach der höchsten vergebenen Position. Entfernte Fragen sind ausgeblendet und behalten ihren Spielstand. Die Anzahl wiederhergestellter Tipps wird auf die vorhandenen Tipps begrenzt. |
| `media`, `web_clip` | Dauerhafte Dateien über Inhalts-ID, freigegebene Webclips über stabile ID und Version. Die Paketfreigabe zur Veröffentlichung ist standardmäßig gesperrt. |
| `import_history` | Kennzeichnet abgeschlossene Erstimporte und verhindert, dass Altstände nach einem Reset erneut erscheinen. |

Die zuletzt eingegebene Antwort und ihre Bewertung werden getrennt vom gelösten Zustand gespeichert. „Fortschritt zurücksetzen“ mit Bestätigung löscht die Positionen, Antworten und Tipps des aktiven Profils für das Paket. Beim nächsten Öffnen wird neu gemischt. Schreibfehler bleiben in der Warteschlange und können erneut versucht werden. Menüwechsel und App-Pause lösen das Speichern aus. Beim regulären Beenden wartet Unity bis zu 500 ms. Ein abrupter Prozessabbruch kann Änderungen seit dem letzten Commit verlieren.

## Verantwortlichkeiten und Abhängigkeitsgrenzen

| Komponente | Vertrag und Verantwortung |
| --- | --- |
| `QuizSession`, `QuizQuestion`, `QuestionProgress` (Core) | Ordnen Fragen, bewerten Antworten, verwalten Hinweise und erzeugen Fortschritts-Snapshots. Keine Unity-, SQLite- oder Dateisystemabhängigkeit. |
| `IQuizCatalog`, `IQuizProgressStore`, `IQuizMediaCatalog` (Core) | Getrennte, schmale Lese-/Schreibverträge. Katalogleser brauchen keine Export- oder Speichermethoden; Medienprovider kennen keine SQL-Abfragen. |
| `SqliteQuizStore` (Adapter) | Implementiert die drei Verträge; serialisiert den Datenbankzugriff pro Instanz und führt blockierende I/O außerhalb des aufrufenden Threads aus. Die Partial-Dateien trennen Schema, Migration, Medien und Paketaustausch im Quellcode, bilden aber weiterhin eine gemeinsame Implementierung. |
| `ProgressWriteQueue` (Core) | Hält pro Profil/Paket/Frage den neuesten ausstehenden Snapshot; ein fehlgeschlagener Commit bleibt wiederholbar. Überschreibt keine neuere ausstehende Änderung durch einen älteren abgeschlossenen Schreibvorgang. |
| `AppInitializer`, `InstalledQuizCatalog` | Unity-Kompositionswurzel und Installation des gebündelten Katalogs. Eine Scoped-Store-Instanz wird für den Katalog, den Fortschritt und die Medienregistrierung verwendet. |
| `ScreenManager`, `QuizScreen`, Presenter | Koordinieren Navigation, Status und Ereignisse; fachliche Bewertung und dauerhafte Ordnung werden nicht im UI neu implementiert. |
| `ResourceManager`, Provider, `ResourceHandle<T>`, `ResourceLease<T>` | Auflösung nach Quelltyp, gemeinsames Laden und Besitz der Assets. Der aktive AudioPlayer hält seine eigene Lease; optionales Prefetching hält höchstens einen weiteren kurzen Clip und gibt ihn unabhängig frei. |

### Invarianten und Fehlergrenzen

- Die Reihenfolge und der Fortschritt gehören dem Paar Profil/Paket. Eine Änderung der Paketmitgliedschaft ersetzt keine Frage-ID und verschiebt keine bereits vergebenen Positionen.
- Ein Import veröffentlicht Mediendateien erst nach Prüfung; der Store verfolgt neu verschobene Dateien für eine kompensierende Bereinigung bei Transaktionsfehlern. Datenbank und Dateisystem sind dabei nicht eine gemeinsame ACID-Transaktion; ein abrupter Prozessabbruch kann unreferenzierte Dateien hinterlassen.
- Die UI zeigt nur bei einer gelösten Frage das Lösungsbild. Ein nachfolgender falscher Versuch verändert zwar die letzte Bewertung, aber nicht das frühere Lösen.
- Optionale Cache-/Prefetch-Fehler dürfen keinen normal abspielbaren lokalen Clip blockieren. Beim Wechsel der Frage oder des Screens werden laufende Anfragen entwertet, veraltete Ergebnisse dürfen die neue Anzeige nicht überschreiben.
- Bei neuen Features zunächst prüfen, welcher Vertrag bzw. welche Verantwortung betroffen ist. Werden Medienintegration, Paketaustausch oder Navigation wesentlich komplexer, weitere spezialisierte Adapter/Anwendungsdienste extrahieren, statt die vorhandenen Klassen weiter mit fachfremden Aufgaben anzureichern.

## Migration aus JSON

AppLoad sichert alle alten JSON-Dateien aus `saves/` unter `LegacyBackup/saves/` und lässt die Ursprünge bestehen. Importiert wird die bisherige Games-Kategorie, wenn Titel oder bekannte Altbezeichnung eindeutig und Position frei sind. Alte nullbasierte Positionen werden einsbasiert. Bei archivierten Aliasen bleiben die bisherigen Antworten und deren Bewertung anhand des alten Titels erhalten. Fragezeichen aus dem alten Format gelten als leere Antwort. Überzählige und unzuordenbare Dateien bleiben in der Sicherung. Der Import meldet deren Zahl einmal im Unity-Log. Ein isolierter Probelauf mit den vorhandenen Spielständen hat 79 Dateien gesichert und für 44 Fragen die gespeicherte Position übernommen. Vier davon hatten Antworten. Für 34 alte Fragendateien gab es keine eindeutige Entsprechung im installierten Paket.

`Games.json` im Repository ist die historische Katalogquelle. `Games.pack.json` ist der installierbare Ausgangskatalog. Die darin referenzierten Audio-Dateien kommen aus dem lokalen, ignorierten Addressables-Ordner. Fehlende Clips werden in der Frage gemeldet. Die übrigen Fragen bleiben benutzbar.

## Medien und Paketaustausch

- `Media/` neben der Datenbank enthält dauerhaft importierte, inhaltsadressierte MP3-, PNG- und JPEG-Dateien. Der Import verwendet SHA-256 zur Wiedererkennung identischer Bytes. Eine unreferenzierte Datei bleibt im Medienbestand und kann von anderen Fragen oder späteren Paketversionen verwendet werden.
- `ImportClipAsync` schneidet eine ausgewählte lokale Datei mit einer installierten FFmpeg-Version mit `libmp3lame`. Eingabeformate richten sich nach FFmpeg. Ausgabe ist MP3 mit 128 kbit/s und höchstens zwei Minuten Laufzeit. Der getestete Schnitt läuft auf Windows. Ein On-Device-Encoder für Android und iOS ist nicht eingebunden. Spieler auf Mobilgeräten können fertig importierte MP3-Clips aus dem Paket abspielen.
- `web://<clip-id>` verweist auf einen durch vertrauenswürdigen App-Code mit Lizenz registrierten HTTPS-MP3-Clip. Der Cache ist pro Clip auf 8 MiB und insgesamt auf 64 MiB begrenzt. Er liegt unter `Application.temporaryCachePath/Musicmania/Cache/` und verwendet Clip-ID plus Version. Nur Clips mit erlaubtem Cache werden darin abgelegt. Spotify und YouTube sind im Quiz nicht als Anbieter aktiv.
- `media://<sha256>`, Addressables und Resources sind weitere Quellen. Bei geteilten Referenzen halten die bestehenden Ressourcen-Leases das Asset bis zur letzten Freigabe offen.

`ExportPackageAsync` und `ImportPackageAsync` stellen das Austauschformat als Dienst bereit. `.musicquiz` ist ein ZIP-Archiv mit `manifest.json` und optionalen Dateien `media/<sha256>.<endung>`. Das Manifest enthält `Format` (aktuell 1), `Pack` (Identität, Version, Autor, Cover und die expliziten Fragedefinitionen) und `Media` (Hash als ID, Größe, Endung, Attribution, Lizenz, Exportfreigabe). Der Export enthält keine Spielerprofile oder Spielstände. Eingebettete Dateien brauchen eine explizite Freigabe und eine Lizenz. Fehlt die Freigabe, bleibt die Frage erhalten und die Anzeige meldet bei der Auswahl einen fehlenden Clip. Ein erneuter Import derselben Revision kann ein bislang leeres Medium ergänzen. Ein Metadaten-Update einer bestehenden Frage behält vorhandene lokale Medienzuordnungen bei.

Der Import prüft Manifestversion, exakte Dateinamen, Duplikate, Link-Einträge, Dateityp, Größe, Hash und Referenzen. Die Grenzen liegen bei 1.024 Einträgen, 4 MiB Manifest, 32 MiB je Medium und 256 MiB Gesamtgröße. Er lädt keine URLs aus dem Archiv. FFmpeg sowie das Packen, Entpacken und Prüfen der Inhalte laufen außerhalb der SQLite-Schreibwarteschlange. Änderungen der Paketmitgliedschaft erfordern eine höhere Paketversion. Grenzen für App-Editor und Marketplace bleiben separat.

## Verifikation und Messwerte

Windows x64, Intel Core i9-12900K, .NET 8. Synthetischer Katalog mit 1.000 Fragen, einem zweiten Paket mit 300 geteilten Fragen und einem gemeinsamen Audio-Key. Einzelmessung der Datenbankoperationen aus dem Integrationstest, nach vorab installiertem Katalog.

| Operation | Zeit |
| --- | ---: |
| Paketübersicht aus neuer Store-Instanz | 1,1 ms |
| Erstes Öffnen des 1.000-Fragen-Pakets mit Positionierung und Commit | 17,5 ms |
| Commit einer Antwort | 4,9 ms |
| Erneutes Öffnen des Pakets | 4,3 ms |

Ein Play-Mode-Test auf demselben Rechner hat einen synthetischen Ton mit FFmpeg geschnitten, die Originaldatei entfernt und den importierten MP3-Clip über `LocalMediaProvider` geladen und abgespielt. Das erste Laden des 0,5-Sekunden-Clips dauerte 30,9 ms. Gerätekaltstart, UI-Zeit und Audio-Latenz für Addressables sowie kalte oder warme Webclips benötigen separate Messungen.

`dotnet test Core/MusicQuiz.Core.sln` führt den Katalogtest erneut aus. Mit `MUSICMANIA_FFMPEG` auf dem Pfad zur FFmpeg-Datei starten zusätzlich die .NET- und Unity-Tests mit synthetischen Clips. Android ist für ARM64 und IL2CPP konfiguriert. Der lokale Entwicklungsbuild enthält den Games-Katalog sowie die nativen SQLite- und IL2CPP-Bibliotheken für ARM64. Die Ausführung auf einem Android-Gerät und der iOS-Build mit Xcode samt Gerätetest stehen noch aus.
