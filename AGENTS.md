# Agent Instructions

## Development Rules
- Write clear and descriptive commit messages.
- Run `dotnet build` and `dotnet test` before committing changes.
- Keep documentation up to date and reflect new features or changes.
- Follow the C# rules in `Documentations/csharp-coding-rules.md`. StyleCop.Analyzers checks them: as errors in the Core build and as warnings in Unity. Do not add new StyleCop warnings.
- Enable and use nullable reference types.
- Follow C# conventions: PascalCase for types and methods, camelCase without a prefix for parameters, locals and private fields. Use `this.` only to resolve a name conflict.
- Prefer small, focused pull requests over large, sweeping changes.

## Code and Documentation
- Keep the domain and application contracts independent of Unity, SQLite and concrete media providers. Use explicit injected dependencies; keep platform composition in `AppInitializer`, not in domain objects.
- Keep responsibilities focused: question rules and progress live in the Core, database/format and media I/O in adapters, and screens/presenters render state and forward actions. Depend on narrow interfaces; do not introduce a service locator or duplicate a domain rule in the UI.
- Load gameplay resources and bundled content through ResourceManager and its providers. Source registries supply lookup metadata to the providers. Persistence adapters own database, staging and export files.
- Document every public and internal type and member with concise English XML comments. Include `summary`, matching `param`/`typeparam`, and `returns` for non-void methods. Use `inheritdoc` for interface implementations and overrides. Constructors use “Initializes a new instance of the … class.”; properties use “Gets …” or “Gets or sets …”. Additional parts of a partial class use `<content>` instead of `<summary>`.
- Put opening and closing `<summary>` and `<remarks>` tags on their own lines. Use the existing multiline XML documentation layout.
- Always declare accessibility explicitly. `public` is the default for types and for members that other classes use; `private` is for class details and `protected` for intended inheritance hooks. Use `internal` only when a member must be reachable from another class in the same assembly, cannot be `private`, and a caller from another assembly would break an invariant. State that reason in `<remarks>`.
- Separate platform-dependent code with partial classes, one file per platform, each file wrapped entirely in `#if`. Follow the platform rules in `Documentations/csharp-coding-rules.md`.
- Musicmania is pre-release. Start with the current schema for disposable development databases. Add compatibility and migration code only when maintaining supported persisted data becomes a product requirement. Keep historical fixtures and user data intact.
- For private helpers, explain non-obvious invariants, ownership, cancellation, failure/rollback, or threading decisions. Prefer descriptive names and small methods over comments that repeat the implementation. Do not write placeholder summaries or document trivial private fields merely to increase coverage.
- When changing a persisted format, dependency boundary, resource lifetime or user-visible flow, update the corresponding document in `Documentations/` and README where relevant. Describe actual behavior, limitations and verified tests; do not present intended architecture as implemented.
- For documentation changes, review the changed C# declarations, run `dotnet build Core/MusicQuiz.Core.sln -p:GenerateDocumentationFile=true` to surface XML documentation issues and run the Core tests. Do not suppress new warnings or add unrelated style/refactoring changes to a documentation-only commit. The Core build enforces StyleCop; for Unity code, check the Unity console or compile log for StyleCop warnings.

## Project Dependencies
Keep this list in sync with `MusicQuiz/Packages/manifest.json`.

- Unity 6000.7.1f1
- com.musicmania.core (local package `Core/Package`: quiz models, answer logic, SQLite adapter)
- com.unity.render-pipelines.universal 17.7.0 (URP)
- com.unity.postprocessing 3.5.4
- com.unity.modules.uielements 1.0.0 (UI Toolkit, used for all UI)
- com.unity.inputsystem 6.7.0 (Input System; the legacy Input Manager is disabled)
- com.unity.modules.localizationruntime 1.0.0 (built-in localization, see `Documentations/localization.md`)
- com.unity.addressables 4.2.0
- com.cysharp.unitask 2.5.11 (UniTask)
- jp.hadashikick.vcontainer 1.20.0 (VContainer)
- com.nuskey.sqlite3.unity 1.2.0 (CsSqlite)
- StyleCop.Analyzers 1.3.180 (see `Documentations/csharp-coding-rules.md`)
- com.unity.ai.navigation 2.0.17
- com.unity.timeline 6.7.0
- com.unity.2d.animation 17.0.4, com.unity.2d.pixel-perfect 6.0.0, com.unity.2d.psdimporter 16.0.3, com.unity.2d.sprite 1.0.0, com.unity.2d.spriteshape 17.0.2, com.unity.2d.tilemap 1.0.0
- com.unity.test-framework 1.9.0
- Editor tooling: com.unity.ide.visualstudio 2.0.30, com.unity.collab-proxy 2.15.0, com.unity.device-simulator.devices 1.0.1, com.unity.multiplayer.center 3.0.0
