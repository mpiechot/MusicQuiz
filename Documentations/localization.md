# Lokalisierung und Eingabe

[Issue #24](https://github.com/mpiechot/MusicQuiz/issues/24)

## Lokalisierung

Musicmania nutzt die in Unity 6.7 eingebaute Lokalisierung (Modul `com.unity.modules.localizationruntime`, Namespace `Unity.Localization`). Das separate Paket `com.unity.localization` ist nicht installiert. Es ergänzt nur CSV/XLIFF, Google Sheets, Addressables-Tabellen und Pseudo-Lokalisierung, und das brauchen wir derzeit nicht.

| Asset | Inhalt |
| --- | --- |
| `Assets/Musicmania/Localization/Localization Settings.asset` | Aktive Einstellungen (in `EditorBuildSettings` registriert). Sprachen `de` und `en` (Projektsprache). Inhaltsquelle: direkte Referenzen (`ReferencedAssetProvider`). |
| `Assets/Musicmania/Localization/UI/` | Tabellensammlung `UI` mit gemeinsamen Schlüsseln (`UI Shared Data`) und je einer Tabelle pro Sprache (`UI_de`, `UI_en`). |

Startsprache: Die Selektoren werden in dieser Reihenfolge ausgewertet:

1. Kommandozeile (`-language=en`)
2. Gespeicherte Wahl aus den Einstellungen (`PlayerPrefLocaleSelector`, PlayerPrefs-Schlüssel `selected-locale`)
3. Systemsprache des Geräts
4. Englisch

Ohne gespeicherte Wahl und ohne deutsches oder englisches Gerät startet die App also auf Englisch. Für die Sprachen ist keine Fallback-Kette gesetzt, weil jeder Schlüssel in beiden Tabellen vorhanden sein muss.

Weil die Tabellen über direkte Referenzen mit den Einstellungen geladen werden, sind Abfragen nach `LocalizationSettings.InitializeAsync()` synchron möglich. `AppStart` wartet diese Initialisierung ab, bevor das Menü geöffnet wird.

### Verwendung im Code

- `IUiText` (`Musicmania.Ui.Localization`) ist der Vertrag für Texte, die der Spieler sieht. `LocalizationUiText` implementiert ihn für die Tabelle `UI`. `AppInitializer` registriert ihn in VContainer. `ScreenManager`, die Screens und die Presenter erhalten ihn per Injection bzw. im Konstruktor.
- `IUiText` bietet außerdem die verfügbaren Sprachen (`Languages`), die aktuelle Sprache und `SetLanguage(code)`. `LanguageChanged` meldet einen Wechsel (auch über `LocalizationSettings.SelectedLocaleChanged`); die Screens setzen dann ihre Texte neu und bauen die Paketkarten neu auf.
- Schlüssel stehen als Konstanten in `UiTextKeys` (Schema `bereich.name`, z. B. `quiz.load-failed`). Im UI-Code gibt es keine Schlüssel als String-Literale.
- Platzhalter verwenden die Smart-String-Syntax `{0}`. Die Einträge mit Platzhaltern sind in der Tabelle als Smart String markiert.
- Fehlt ein Eintrag, gibt `LocalizationUiText` den Schlüssel zurück und schreibt eine Warnung ins Log.
- UXML-Dateien enthalten keine übersetzbaren Texte; nur das Logo „MUSICMANIA QUIZ“, der Schrägstrich der Kopfleiste, der Violinschlüssel und die Pfeile ‹ › stehen fest im UXML. Die Screens setzen Beschriftungen in `Initialize()` und nach jedem Sprachwechsel, die Presenter beim Aufbau.
- Technische Logs und Exception-Meldungen bleiben englisch und werden nicht lokalisiert.
- Inhalte von Fragen-Paketen (Paketnamen, Tipps) stammen aus den Paketdaten und werden nicht über die UI-Tabellen übersetzt.

### Neuen Text hinzufügen

1. Unter **Window → Localization → Resource Tables** in der Sammlung `UI` einen Schlüssel anlegen und den deutschen und englischen Text eintragen. Bei Platzhaltern **Smart** aktivieren.
2. Den Schlüssel als Konstante mit XML-Kommentar in `UiTextKeys` ergänzen.
3. Im UI-Code `IUiText.Get(UiTextKeys.…)` verwenden.

`LocalizationConfigurationTests` (EditMode) prüft, dass jede Konstante in `UiTextKeys` in beiden Sprachen einen Text hat und dass die Platzhalter formatiert werden.

### Einschränkungen

- Die Sprachauswahl steht in den Einstellungen (Deutsch / English). Ein offener Bestätigungsdialog wird bei einem Sprachwechsel nicht neu beschriftet; er ist aber nur aus den geschlossenen Einstellungen erreichbar.
- Statusmeldungen, die bereits angezeigt werden, bleiben bis zur nächsten Meldung in der alten Sprache.
- Schlüssel, die in der Tabelle stehen, aber in `UiTextKeys` fehlen, erkennt der Test nicht.

## Input System

Das Paket `com.unity.inputsystem` 6.7.0 ist installiert. **Active Input Handling** steht auf **Input System Package (New)** (`activeInputHandler: 1`). Die alte `UnityEngine.Input`-API ist damit deaktiviert. Im Projekt wird sie nicht verwendet. UI Toolkit verarbeitet Zeiger- und Tastatureingaben automatisch über das Input System. Es gibt noch kein projektweites Input-Actions-Asset. Es wird angelegt, sobald die erste eigene Eingabeaktion gebraucht wird.

## Verifikation

- Unity EditMode: 12/12 bestanden, darunter `LocalizationConfigurationTests` und die Prüfung der Screen-Elemente.
- Unity PlayMode: 5/5 bestanden. `AppNavigationTests` wählt im `SetUp` Deutsch, damit die Textprüfungen nicht von der Sprache des Testrechners abhängen.
- Core: `dotnet build` ohne Warnungen, `dotnet test` 22/22 bestanden.
- Der Sprachwechsel in den Einstellungen wurde in einem gerenderten Screenshot des Dialogs geprüft, nicht in einem automatischen Test.
