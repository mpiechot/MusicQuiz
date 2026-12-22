# MusicQuiz

MusicQuiz is a Unity music quiz for small gatherings. Players listen to a clip and identify the title or series.

## Quiz

- The UI follows the prototype in `Documentations/Musicmania-UI.html` and scales to a reference height of 720, so it fits phones in landscape and desktop windows. The main menu shows the installed packs as album sleeves with their progress; a long press selects packs for removal. A quiz shows five questions per round as numbered records on a staff, grouped by difficulty; three correct answers unlock the next five, and solving 70% of a difficulty unlocks the next difficulty. Selecting a record plays its clip, and answers get visual and sound feedback. Settings hold the language choice, the progress reset of a pack and the restore of removed packs. See [user interface](Documentations/ui.md).
- On the first visit to a pack, questions are grouped by difficulty and shuffled within each group. Each profile saves its question numbers, latest answers, solved status and revealed hints in local SQLite.
- AppLoad installs the bundled packs Games, Disney and Filme through ResourceManager when they are missing from the local catalog or a newer version is bundled. Pre-release builds use the current development database schema. See [quiz storage and packages](Documentations/quiz-storage.md) for the data format, media handling and test results.
- The interface is available in German and English. It uses Unity's built-in localization, follows the device language until the player picks one in the settings, and falls back to English. Input runs through the Input System package. See [localization and input](Documentations/localization.md).

## Getting Started

1. Open `MusicQuiz/` with Unity 6000.7.1f1.
2. Open `Assets/Musicmania/Scenes/AppLoad.unity` and enter Play Mode. AppLoad owns the VContainer scope and loads `CategorieScene` as the presentation scene.
3. Run **AppNavigationTests** in the Unity Test Runner to verify navigation with generated clips and progress restoration after a scene restart.

The legacy data and scenes are documented in [the archive](Archive/LegacyUnity/README.md). Local music lives in `MusicQuiz/Assets/Musicmania/Music/` and local quiz artwork in `MusicQuiz/Assets/Musicmania/Artwork/`. Git ignores both directories. Keep each artwork file with its Unity `.meta` file so its asset reference stays valid.

See [AGENTS.md](AGENTS.md) for development rules and [C# coding rules](Documentations/csharp-coding-rules.md) for the code style. StyleCop.Analyzers checks the style in the Core build and in Unity.

## Solutions

- Open `Core/MusicQuiz.Core.sln` for the Unity-independent quiz models, answer logic and SQLite adapter. Build it from the repository root with `dotnet build Core/MusicQuiz.Core.sln`.
- Open `MusicQuiz/` in Unity to generate the Unity solution. Enable **Local packages** under **Preferences → External Tools** to include the Core sources in the generated solution.

Both solutions compile the same Core files from the local package at `Core/Package`. The Unity scene's `AppInitializer` configures VContainer, and `ScreenCreator` injects the existing screen prefabs.

## Project Structure
- `Core/` – standalone solution, .NET project, and the shared source package
- `MusicQuiz/` – Unity project root
  - `Assets/`
    - `Musicmania/` – app code, scenes, UI Toolkit assets, and Unity tests
    - `Settings/` – Unity rendering settings and player branding
    - `Third-Party/` – external assets imported directly under Assets
    - `AddressableAssetsData/` – Addressables configuration
    - `StreamingAssets/` – bundled packs (`Games.pack.json`, `Disney.pack.json`, `Movies.pack.json`) and the historical `Games.json`
  - `Packages/` and `ProjectSettings/` – Unity configuration files
- `MusicQuiz-Architecture.drawio` – diagram outlining the high‑level architecture
- `GamesMusicDifficulty.ods` – spreadsheet with question metadata

## Verification

Run the Core tests from the repository root with `dotnet test Core/MusicQuiz.Core.sln`. In Unity, run the Edit Mode tests for build scene, prefab and localization table references and the Play Mode tests for navigation and resource ownership.
