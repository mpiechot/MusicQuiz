# C# coding rules

[Issue #26](https://github.com/mpiechot/MusicQuiz/issues/26) · [Platform pattern, issue #25](https://github.com/mpiechot/MusicQuiz/issues/25#issuecomment-7949798857)

These rules apply to the Core (`Core/`) and the Unity code (`MusicQuiz/Assets/Musicmania/`). They follow Microsoft's C# coding conventions and the .NET runtime coding style. Where those sources say nothing, StyleCop's defaults apply. Every deviation from either source was decided on purpose and is listed with its reason.

Sources:
- [C# coding conventions](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions)
- [C# identifier names](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names)
- [.NET runtime coding style](https://github.com/dotnet/runtime/blob/main/docs/coding-guidelines/coding-style.md)
- [Recommended XML documentation tags](https://learn.microsoft.com/dotnet/csharp/language-reference/xmldoc/recommended-tags)
- [StyleCop.Analyzers rules](https://github.com/DotNetAnalyzers/StyleCopAnalyzers/tree/master/documentation)

## Accessibility

- Always declare accessibility explicitly, including on types (Microsoft, SA1400).
- **`public` is the default** for types and for members that other classes use. Use `private` for details of a class and `protected` for intended inheritance hooks.
- **Use `internal` only for a concrete reason:** the member must be reachable from another class in the same assembly, it cannot be `private`, and a caller in another assembly would break an invariant. Name the reason in a `<remarks>` element. Current examples:
  - The `QuizQuestion` constructor: only `QuizSession` assigns the numbers and the order.
  - The `ResourceLease<T>` constructor: only `ResourceHandle<T>` creates leases, so its reference count stays correct.
- Deviation: Microsoft's analyzer CA1515 recommends `internal` as the default for application types. We do not follow it. Test assemblies would need `InternalsVisibleTo`, and `internal` would then carry no meaning.
- Seal classes that are not designed for inheritance (.NET runtime style).

## Naming

- PascalCase for types, namespaces, methods, properties, events and constants. camelCase for parameters and locals. Interfaces start with `I`, type parameters with `T`.
- **Private fields are camelCase without a prefix**, including static fields.
- **`this.` only where it resolves a name conflict**, typically in a constructor (`this.store = store;`).
- Deviation: Microsoft uses `_camelCase` and `s_camelCase` without `this.`. StyleCop's default uses `camelCase` with `this.` everywhere (SA1101). We keep the existing project style, so SA1101 is off.
- Parameters of overrides and interface implementations keep the names of the base declaration (SA1315).
- Use English names. Names that must match an external format, such as JSON fields read by `JsonUtility`, may break these rules with a targeted suppression (see below).

## Layout

- `using` directives go **outside** the namespace, with `System` namespaces first (Microsoft, `stylecop.json`).
- Unity compiles C# 9, so use block-scoped namespaces. Do not use file-scoped namespaces.
- Allman braces and four spaces. **Always use braces**, even for single-line `if` and `for` statements (SA1503). Deviation: the .NET runtime style allows omitting braces in limited cases.
- **Trailing comma** after the last element of multi-line initializers, enums and switch expressions (SA1413). Microsoft does not specify this.
- One top-level type per file, and the file name matches the type (SA1402, SA1649).
- Member order (SA1201–SA1204): fields, constructors, events, properties, methods, nested types. Within each group, order by accessibility (`public` first) and put `static` before instance members.
- No file headers (SA1633 is off). Microsoft does not use them either.
- Parameter line breaks are not enforced (SA1116 and SA1117 are off).
- `var` only when the type is obvious from the right-hand side (Microsoft).
- Enable nullable reference types in every file (`#nullable enable` in Unity code).

## XML documentation

- **Document all `public` and `internal` types and members** (SA1600). Private members get a comment only for a non-obvious invariant, ownership, cancellation, rollback or threading decision. Deviation: Microsoft only requires publicly visible members.
- Write in English, in complete sentences that end with a period.
- Include `summary`, a `param` for each parameter, a `typeparam` for each type parameter, and `returns` for non-void methods. Use `exception` for intentionally thrown exceptions.
- Use `<inheritdoc />` for interface implementations and overrides.
- Fixed wording (StyleCop, SA1623 and SA1642):
  - Constructors: "Initializes a new instance of the <see cref="X"/> class."
  - Properties: "Gets …", "Gets or sets …" or "Gets a value indicating whether …".
- Put `<summary>`, `<content>` and `<remarks>` tags on their own lines, with the text indented by four spaces after `///`.
- **Partial classes:** the main file (`Type.cs`) has the `<summary>`. The other parts describe their content with `<content>` (SA1653).
- Test classes and test methods describe themselves through their names. Documentation rules are off for test projects.

## Platform-dependent code

Separate platform-dependent code with **partial classes**. The decision is in issue #25.

- `Type.cs` contains the shared part. `Type.Android.cs`, `Type.iOS.cs` and `Type.Editor.cs` contain the platform parts, and each of these files is **wrapped entirely** in `#if`.
- Platform parts with native calls exclude the editor: `UNITY_ANDROID && !UNITY_EDITOR` or `UNITY_IOS && !UNITY_EDITOR`. A separate editor part serves Play Mode.
- Declare platform behavior as a partial method **with an access modifier**, for example `private partial UniTask<byte[]> EncodeAsync(…)`, so that a missing implementation fails the build. `partial void` without a modifier is forbidden, because the compiler silently removes calls to it when no implementation exists.
- A platform without an implementation gets an explicit part that throws `PlatformNotSupportedException`, not an empty stub.
- Shared state lives only in the shared part.
- The partial class is an adapter in the Unity assembly. It implements a Core interface, and `AppInitializer` registers it. The Core stays platform-free.
- Code inside `#if` only compiles for its platform. Build every affected target platform before merging changes to platform parts.

## Suppressions

Suppress a rule only for an external constraint, as close to the code as possible, with `[SuppressMessage(..., Justification = "...")]`. Example: the Spotify DTOs in `SpotifyResourceProvider`, whose field names must match the JSON. Do not suppress rules project-wide outside the configuration listed below.

## Tooling

| Place | Configuration | Severity |
| --- | --- | --- |
| Core (`dotnet build`) | `Core/Directory.Build.props`: StyleCop.Analyzers 1.3.180, XML documentation file, `stylecop.json`. Rule switches in `.editorconfig`. | Errors (`TreatWarningsAsErrors`) |
| Unity (`Musicmania`, test assemblies) | `Assets/Musicmania/Analyzers/StyleCop.Analyzers.dll` with the `RoslynAnalyzer` label. Rule switches in `Musicmania.ruleset` and the test rulesets. `csc.rsp` creates the XML documentation file so that the documentation rules run. | Warnings, so that a style issue never blocks Play Mode |

- `stylecop.json` and `.editorconfig` in the repository root are the source of truth. The Unity rulesets mirror the rule switches. Keep both in sync when a rule changes.
- Unity cannot pass `stylecop.json` to the analyzer, so SA1200 (`using` placement) is off in the Unity rulesets. The Core build checks it.
- The analyzer only covers the Unity assemblies under `Assets/Musicmania`. Third-party code under `Assets/Third-Party` is not checked. The Core sources compiled from `Core/Package` are checked by `dotnet build`.
- Expected state: `dotnet build Core/MusicQuiz.Core.sln` builds without warnings, and Unity compiles without StyleCop warnings.
