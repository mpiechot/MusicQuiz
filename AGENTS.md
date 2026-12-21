# Agent Instructions

## Development Rules
- Write clear and descriptive commit messages.
- Run `dotnet build` and `dotnet test` before committing changes.
- Keep documentation up to date and reflect new features or changes.
- Always follow StyleCop rules in every class.
- Enable and use nullable reference types.
- Follow C# conventions: PascalCase for types and methods, camelCase for variables and fields.
- Prefer small, focused pull requests over large, sweeping changes.

## Code and Documentation
- Keep the domain and application contracts independent of Unity, SQLite and concrete media providers. Use explicit injected dependencies; keep platform composition in `AppInitializer`, not in domain objects.
- Keep responsibilities focused: question rules and progress live in the Core, database/format and media I/O in adapters, and screens/presenters render state and forward actions. Depend on narrow interfaces; do not introduce a service locator or duplicate a domain rule in the UI.
- Document every new or changed public/internal type and nontrivial member with concise English XML comments. Include `summary`, matching `param`/`typeparam`, and `returns` for non-void methods. Use `inheritdoc` for interface implementations and overrides. Constructors use “Initializes a new instance of the … class.”; properties use “Gets …” or “Gets or sets …”.
- For private helpers, explain non-obvious invariants, ownership, cancellation, failure/rollback, or threading decisions. Prefer descriptive names and small methods over comments that repeat the implementation. Do not write placeholder summaries or document trivial private fields merely to increase coverage.
- When changing a persisted format, dependency boundary, resource lifetime or user-visible flow, update the corresponding document in `Documentations/` and README where relevant. Describe actual behavior, limitations and verified tests; do not present intended architecture as implemented.
- For documentation changes, review the changed C# declarations, run `dotnet build Core/MusicQuiz.Core.sln -p:GenerateDocumentationFile=true` to surface XML documentation issues and run the Core tests. Do not suppress new warnings or add unrelated style/refactoring changes to a documentation-only commit. StyleCop is a convention in this repository; a successful build alone does not demonstrate StyleCop analyzer compliance.

## Project Dependencies
- Unity 6000.1.3f1
- com.unity.render-pipelines.universal 17.1.0 (URP)
- com.unity.postprocessing 3.4.0
- com.unity.modules.uielements 1.0.0 (UI Toolkit, used for all UI elements except worldspace UI)
- com.unity.ugui 2.0.0 (used only for worldspace UI)
- com.cysharp.unitask (UniTask)
- com.huggingface.api
- com.unity.addressables 2.4.6
- com.unity.ai.navigation 2.0.7
- com.unity.timeline 1.8.7
- com.unity.device-simulator.devices 1.0.0
- com.unity.collab-proxy 2.8.1
- com.unity.ide.visualstudio 2.0.23
- com.unity.multiplayer.center 1.0.0
- com.unity.2d.animation 10.2.0
- com.unity.2d.pixel-perfect 5.1.0
- com.unity.2d.psdimporter 10.1.0
- com.unity.2d.sprite 1.0.0
- com.unity.2d.spriteshape 10.1.0
- com.unity.2d.tilemap 1.0.0
- com.unity.test-framework 1.5.1
