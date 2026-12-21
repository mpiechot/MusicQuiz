# MusicQuiz

MusicQuiz is a Unity music quiz for small gatherings. Players listen to a clip and identify the title or series.

## Quiz

- The UI Toolkit menu loads category summaries through the catalog interface. The selected category loads its question definitions, and the selected question loads its audio.
- On the first visit to a category, its questions are ordered by difficulty and shuffled within each difficulty. Their numbering, answer results and shown hints are retained for the current app run.
- The Core evaluates answers as correct, close or incorrect. Saving across app restarts is tracked separately in [issue #19](https://github.com/mpiechot/MusicQuiz/issues/19).

## Getting Started

1. Open `MusicQuiz/` with Unity 6000.7.1f1.
2. Open `Assets/Musicmania/Scenes/AppLoad.unity` and enter Play Mode. AppLoad owns the VContainer scope and loads `CategorieScene` as the presentation scene.
3. Run **AppNavigationTests** in the Unity Test Runner to exercise the quiz with a sample catalog and two generated clips. The normal AppLoad scene shows an empty catalog state until a production `IQuizCatalog` is registered.

The legacy data and scenes are documented in [the archive](Archive/LegacyUnity/README.md). Local music lives in `MusicQuiz/Assets/Musicmania/Music/` and local quiz artwork in `MusicQuiz/Assets/Musicmania/Artwork/`. Git ignores both directories. Keep each artwork file with its Unity `.meta` file so its asset reference stays valid.

See [AGENTS.md](AGENTS.md) for development rules and conventions.

## Solutions

- Open `Core/MusicQuiz.Core.sln` for the existing Unity-independent quiz models and answer logic. Build it from the repository root with `dotnet build Core/MusicQuiz.Core.sln`.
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
    - `StreamingAssets/` – existing `Games.json` reference data
  - `Packages/` and `ProjectSettings/` – Unity configuration files
- `MusicQuiz-Architecture.drawio` – diagram outlining the high‑level architecture
- `GamesMusicDifficulty.ods` – spreadsheet with question metadata

## Verification

Run the Core tests from the repository root with `dotnet test Core/MusicQuiz.Core.sln`. In Unity, run the Edit Mode tests for build scene and prefab references and the Play Mode tests for navigation and resource ownership.
