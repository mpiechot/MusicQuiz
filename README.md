# MusicQuiz

MusicQuiz is a Unity app for guessing songs and soundtracks. Categories and questions are loaded from JSON. Questions can refer to audio and images through resource keys.

## Unity

Open `MusicQuiz/` with Unity **6000.7.1f1**. Open `Assets/Scenes/CategorieScene.unity` to play the startup scene. Choose **Games**, select a question, type an answer and use **Exit** to return to the menu. The bundled `Games.json` contains the legacy question catalog. For questions with audio, supply an `audioResourceKey` such as `resources://song`.

Unity generates its own solution when you open the project in your IDE. Use **Preferences → External Tools → Regenerate project files** and enable generation for **Local packages** to include the shared package projects in that solution.

## Core solution

Open `MusicQuiz.Core.sln` at the repository root or use the .NET SDK.

```sh
dotnet build MusicQuiz.Core.sln
dotnet test MusicQuiz.Core.sln
```

- `Musicmania.Core` contains the category and question models, catalog contract, and quiz session. It targets .NET Standard 2.1.
- `Musicmania.Json` reads category files, the current question format, and the existing `Games.json` format.
- Both solutions compile the same sources from `Packages/com.musicmania.core/Runtime`. Unity imports that directory as a local UPM package with engine-free assembly definitions.
- In Unity, the startup scene's `AppInitializer` builds the VContainer scope. The scope owns the navigation, resource cache, theme, catalog and factory. The factory instantiates and injects screen prefabs under the scope. A quiz session is created for each visit to a category.

## Catalog

`MusicQuiz/Assets/StreamingAssets/Categories.json` maps each category to a question JSON file in the same folder. A current question file contains a `questions` array with fields such as `name`, `exact`, `audioResourceKey`, `imageResourceKey` and `tipps`. The catalog adapter also reads the existing legacy fields. Answers are kept in the active quiz session. Persistent progress is a separate V0.5 milestone.

Run the Unity integration tests with **Window → General → Test Runner → PlayMode**. The navigation test loads the build's startup scene, enters the quiz, evaluates an answer and verifies that the screens can be reopened.

See [AGENTS.md](AGENTS.md) for development rules and [Musicmania V0.5 handoff](Musicmania-V0.5-Handoff.md) for the wider release scope.
