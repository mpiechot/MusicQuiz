# Musicmania V0.5 – Projektübergabe

## Ziel für V0.5

Musicmania soll einen vollständigen, testbaren Ablauf vom Hauptmenü bis zum gespeicherten Quizfortschritt haben. Die Zielarchitektur umfasst drei Entscheidungen.

- **Vollständige containerbasierte Dependency Injection.** `MusicmaniaContext` vollständig durch explizite Abhängigkeiten und zentral konfigurierte Lebenszyklen ersetzen.
- **Zwei Solutions.** Eine eigenständig baubare .NET-Solution für den Unity-unabhängigen Code und seine Tests. Eine von Unity generierte Solution für das Unity-Projekt.
- **Automatisierte Tests.** Fachregeln und Datenkompatibilität mit .NET testen. Unity-spezifische Integration mit Edit-Mode- und Play-Mode-Tests absichern.

Der Auftraggeber möchte die fachlich beste dauerhaft tragfähige Lösung direkt als Ziel festlegen. Jede Umsetzungsetappe führt zu derselben Zielarchitektur und hat klare Abschlusskriterien. Echte Einschränkungen und Abwägungen konkret benennen. Diese Präferenz wurde auf diesem Rechner in `C:/Users/Marco/.codex/AGENTS.md` gespeichert.

## Geprüfter Checkout

Analysiert wurde `C:/MARPIE/Projekte/Unity/MusicQuiz`. Das Unity-Projekt liegt darin unter `MusicQuiz/`. Git stand auf `main`, bei `b74ccb2` (`Rename prefab providers to collections and guard dependencies (#13)`). `origin/main` zeigte lokal auf denselben Commit. Der Arbeitsbaum enthielt zahlreiche laufende Änderungen. Beim Wechsel in ein anderes Projekt zuerst dessen Repository, Branch, Unity-Version und Arbeitsbaum prüfen. Die folgenden Befunde beschreiben den alten Checkout.

Vor dem Unity-Upgrade lagen 25 lokale Dateiänderungen vor. `DataPrefabCollection` und `PrefabSettings.asset` wurden entfernt. `ScreenPrefabCollection.asset` kam mit dem vorhandenen Quiz-Prefab hinzu. In `CategorieScene` wurde ein GameObject `CategoriesScreen` mit `UIDocument` und Panel Settings angelegt. Das UXML und die `MainScreen`-Komponente fehlten noch. Die alten UXML- und USS-Dateien unter `Assets/UI` wurden gelöscht. Das spricht dafür, dass der Umbau von der alten Kategorieauswahl mit Disks zum UI-Toolkit-Hauptmenü bei dessen Einrichtung im Unity-Editor stand.

Das anschließende Unity-Upgrade änderte zusätzlich Pakete, Projekt- und Rendering-Einstellungen, Addressables-Daten, Materialien und generierte Dateien. Im Arbeitsbaum lagen auch `_Recovery`-Assets. Dateien bei der Übernahme über Referenzen und Unity-GUIDs prüfen und zusammengehörige `.meta`-Dateien mit berücksichtigen.

## Unity-Upgrade und UniTask

Der Editor wechselte von `6000.1.3f1` auf `6000.7.1f1`. Die sechs `CS0619`-Fehler aus dem Screenshot kamen aus dem UniTask-Editorcode `UniTaskTrackerTreeView.cs`. Der Paketcache enthielt zunächst UniTask `2.3.1`. Der Tracker verwendete die alten Unity-Editor-Typen `TreeView`, `TreeViewItem` und `TreeViewState`, die der neue Editor als Compilerfehler behandelt. Cysharp hat die Umstellung in `2.5.11` veröffentlicht. [UniTask-Release 2.5.11](https://github.com/Cysharp/UniTask/releases/tag/2.5.11)

Beim letzten Check standen Manifest, Lockfile und Paketcache bereits auf `2.5.11`. In einem anderen Checkout bei denselben Fehlern den Eintrag in `MusicQuiz/Packages/manifest.json` vergleichen und Unity den Lockfile aktualisieren lassen.

```json
"com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#2.5.11"
```

Weitere beobachtete Versionen waren URP `17.7.0`, Addressables `4.2.0` und Unity Test Framework `1.9.0`. README und Projektanweisungen nannten teilweise ältere Versionen. Beim Abgleich zuerst `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json` und `Packages/packages-lock.json` heranziehen.

## Architekturbefunde

Als Ausgangspunkt eignen sich der zentrale Einstieg `AppInitializer`, das datengetriebene Quiz, getrennte UI-Controls und Presenter sowie die vorhandenen Ressourcen-Provider. Quizregeln, Laufzeitzustand und technische Anbindung sind zurzeit über Screens, Presenter und `MusicmaniaContext` verteilt. Beide vorhandenen Assemblies (`MusicQuiz` und `Musicmania`) haben Unity-Referenzen. Die generierte `MusicQuiz.slnx` enthält beide und stellt deshalb noch keinen unabhängig baubaren Core bereit.

Die folgenden Pfade sind relativ zum Unity-Projekt `MusicQuiz/`.

| Priorität | Beobachtung | Fundstelle |
| --- | --- | --- |
| P0 | In der aktivierten Build-Szenenliste stehen `Archive/Category_Old.unity` und `QuizScene.unity`. Der neue `AppInitializer` liegt in `CategorieScene.unity`. | `ProjectSettings/EditorBuildSettings.asset`, `Assets/Scenes/CategorieScene.unity` |
| P0 | `MusicmaniaSettings` hat keine Zuweisung für Screen-Collection, Theme oder Farbprofil. In der neuen Collection fehlt das Hauptmenü-Prefab. Das bestehende Quiz-Prefab serialisiert noch die früheren Canvas-Felder, während `QuizScreen` ein `UIDocument` erwartet. | `Assets/Musicmania/Settings/`, `Assets/Musicmania/Ui/Screens/QuizScreen/` |
| P0 | Der Kategorienpfad fehlt in den gespeicherten `ResourceSettings`. Der vorgesehene JSON-Loader verwendet `JsonUtility.FromJson<T>` mit einem Kategorienmodell, das von `UnityEngine.Object` erbt. Der Klickpfad zum Quiz ruft eine Überladung mit leerer Fragenliste auf. | `ResourceSettings.asset`, `JsonResourceProvider.cs`, `CategoriesCollectionData.cs`, `ScreenManager.cs`, `QuizScreen.cs` |
| P1 | Der Screen prüft Antworten selbst, der Presenter verändert die letzte Eingabe am Fragenobjekt. Der Pfad für eine richtige Antwort ist leer. Der separate Save-Manager wird im beobachteten Spielfluss nicht aufgerufen und sein Container hat keine aktive Datenstruktur. `Games.json` enthält ein älteres Fragenformat. | `QuizScreen.cs`, `QuestionPresenter.cs`, `Assets/Musicmania/Questions/`, `Assets/StreamingAssets/Games.json` |
| P1 | `ScreenManager.currentScreen` wird geprüft und nie gesetzt. Der vorgesehene Wechsel über `Hide()` greift dadurch nicht. | `Assets/Musicmania/ScreenManager.cs` |
| P1 | Provider werden pro Präfix wiederverwendet. Der Addressables-Provider speichert dabei nur das zuletzt geladene Handle. Nach Laden von A und B kann das Freigeben von A das Handle von B freigeben. Im Cache-Schlüssel fehlt der Ressourcentyp, und `ResourceManager.Dispose()` ist unimplementiert. | `Assets/Musicmania/ResourceManagement/` |
| P2 | Legacy-Disks, Canvas-Prefabs, Archiv-Szenen und auskommentierte Speicherpfade erschweren die Orientierung. README und `MusicQuiz-Architecture.drawio` beschreiben teilweise ältere Abläufe. | `Assets/Musicmania/Disks/`, `Assets/Scenes/Archive/`, `README.md`, `MusicQuiz-Architecture.drawio` |

Unity bestätigt, dass `FromJson<T>` für einfache Klassen und Strukturen vorgesehen ist. [Unity-Doku zu JsonUtility.FromJson](https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/jsonutility/fromjson)

## Zielarchitektur und Containerwahl

**VContainer `1.20.0` ist die Empfehlung für die Unity-Integration.** In der offiziellen Paketliste von Unity 6.7 findet sich kein eigener Runtime-DI-Container für Spielcode. VContainer deckt die zentralen Registrierungen über `LifetimeScope`, Konstruktorinjektion für C#-Klassen und Injection bei dynamisch instanziierten Unity-Prefabs ab. Die Registrierung und der Zugriff auf den Container gehören in die Unity-Initialisierung und die Unity-Prefab-Factory. Screens, Presenter und der Quizablauf erhalten ihre jeweiligen Abhängigkeiten direkt. VContainer wurde in diesem Chat nicht installiert. [Unity-Paketliste](https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/packages-all) · [VContainer-Release 1.20.0](https://github.com/hadashiA/VContainer/releases/tag/1.20.0) · [VContainer-Lebenszyklen](https://vcontainer.hadashikick.jp/scoping/lifetime-overview) · [Injection für Unity-Prefabs](https://vcontainer.hadashikick.jp/resolving/gameobject-injection)

| Teil | Zuständigkeit |
| --- | --- |
| `.NET-Core` | Kategorie- und Fragemodelle, Quizablauf, Antwortregeln, Spielfortschritt und Schnittstellen zum Laden und Speichern. Der Core baut ohne Unity- und Containerreferenzen. |
| `.NET-Adapter` | JSON einlesen und schreiben, Altformate abbilden und auf das Dateisystem zugreifen, wo normales .NET-I/O genügt. Vorhandene Dateien als Kompatibilitäts- und Migrationsfälle verwenden. |
| `Unity` | Einstiegsszene und DI-Konfiguration, UI Toolkit, Screen-Prefabs und Navigation, Plattformpfade, Audio, Medienbeschaffung, Addressables, ScriptableObjects und Rendering. |

Vorgeschlagene Struktur ist eine versionierte `MusicQuiz.Core.sln` mit SDK-Projekten für Core und Tests sowie der generierten Unity-Solution. Den Core aus derselben Quelle als lokales UPM-Paket mit eigener `.asmdef` und `No Engine References` in Unity einbinden. `netstandard2.1` ist das vorgeschlagene Ziel für die gemeinsam verwendete Bibliothek. Der Name der neuen Solution kann dem Zielrepository angepasst werden. [Lokale UPM-Pakete](https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/dependencies-lp/upm-localpath) · [Assembly-Definitionen](https://docs.unity.com/en-us/engine/6000.7/manual/programming-environment/script-compilation/assembly-definition-files/class-assembly-definition-importer)

## Abschlusskriterien für V0.5

1. **Einstieg und Spielablauf.** Die vorgesehene Build-Szene startet mit vollständig verdrahteten Settings, Prefabs und UXML. Ein lokaler Testdatensatz macht den Ablauf vom Hauptmenü über eine Kategorie bis zur Frage, Audioausgabe, Antwort und Rückkehr ins Menü reproduzierbar.
2. **Core und DI.** Die Core-Solution baut und testet eigenständig. Der Quizablauf wird von beiden Laufumgebungen aus derselben Implementierung verwendet. `MusicmaniaContext` und die Übergabe des Kontexts an Screens und Presenter sind vollständig entfernt. Unity erstellt Szenenobjekte und dynamische Prefabs über den vorgesehenen DI-Einstieg und ordnet ihre Lebenszyklen explizit zu.
3. **Verhalten und Daten.** .NET-Tests decken Antwortregeln, Fragenwechsel, Fortschritt, vorhandenes JSON, fehlerhafte Eingaben und Speichern/Laden ab. Die bisherigen Formate bleiben lesbar oder haben eine geprüfte Migration.
4. **Unity-Integration.** Edit-Mode-Tests prüfen Pflichtreferenzen, UI-Struktur und Ressourcenbesitz. Play-Mode-Tests prüfen Start und den Wechsel Menü → Quiz → Menü → Quiz mit lokalen Daten. Ladeabbruch, erneutes Laden und Freigabe mehrerer Ressourcen sind überprüft. .NET- und Unity-Tests laufen separat in CI.
5. **Aufräumen und Dokumentation.** Alt-Szenen, Prefabs und Speicherpfade anhand ihrer Referenzen prüfen. README und Architekturdiagramm auf den funktionierenden Stand bringen. Vor Commits gelten die Repository-Regeln, insbesondere `dotnet build` und `dotnet test`, nullable reference types und StyleCop.

Die Architekturprüfung war statisch und umfasste Quellcode, Git-Stand sowie serialisierte Szenen und Assets. Ein erfolgreicher Unity-Build, Play-Mode-Lauf und eine funktionierende VContainer-Integration wurden im Chat nicht verifiziert. Die Projektimplementierung wurde hier nicht geändert.
