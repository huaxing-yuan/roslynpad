# RoslynPad

Cross-platform C# editor and script runner built on Roslyn, Avalonia, and Morgania — an Avalonia editor based on the vs-editor-api repo (our fork in `vendor/vs-editor-api`). `Morgania.CodeAnalysis.EditorFeatures` is Roslyn's EditorFeatures recompiled from the `vendor/roslyn` submodule against Morgania. The editor and Roslyn live in a VS-MEF graph (`EditorComposition`), separate from the app's System.Composition (MEF2) container; the app bridges into it (e.g. `NavigationBridge`). `RoslynPad.Runtime` is injected into the user's programs, not referenced by the app. The `Morgania.*` libraries, `RoslynPad.Themes`, and `RoslynPad.Runtime.Secrets` ship as NuGet packages, and their `README.md` files show on nuget.org.

Read the relevant section before changing a feature:
- `docs/architecture/editor-integration.md` — composition, theming, folding, clipboard, find/replace, minimap, navigation, rename, diagnostics
- `docs/architecture/build-pipeline.md` — restore, reference directives, script compilation, execution
- `docs/architecture/packaging.md` — release scripts in `deploy/`
- `docs/features/build-output-pane.md` — the Output pane

## Rules

- Style rules are build errors; fix violations rather than suppressing them.
- Fix narrow incompatibilities in vendored sources with `PatchedCompile` items (`Directory.Build.targets`), not by editing the submodule; the build fails when a patch's anchor text disappears.
- Roslyn internals are reached through `IgnoresAccessChecksTo` items, which only publicize package references, not project references.
- A setting that defaults to `true` needs `[JsonIgnore(Condition = JsonIgnoreCondition.Never)]` in `ApplicationSettings.SerializableValues`; otherwise `false` is never written and the opt-out silently reverts on the next load.
- Don't hand-edit generated assets: logos and icons (`node deploy/GenerateIcons.js`, from `docs/roslynpad.svg`) and `Glyphs.axaml` (`src/Morgania.CodeAnalysis.Editor/Resources/Glyphs/generate-glyphs.py`).

## Setup traps

- On macOS the app targets `net11.0-macos` and needs the `macos` workload; without it, build with `-p:IsMacBuild=false` to get a plain `net11.0` app.
- The libraries and tests also target .NET 10; without its runtime, the `net10.0` test runs report "Zero tests ran".
- `vendor/roslyn` must be checked out (`git submodule update --init --depth 1`); otherwise the build fails on missing `.resx` files in EditorFeatures.
- After an Avalonia version bump, delete `src/RoslynPad/bin` and `obj`: incremental builds keep the old `libAvaloniaNative.dylib` in the app bundle and the app crashes at startup.

## Maintaining this file

Keep it to orientation and rules that are easy to break. Per-feature design goes in `docs/architecture/`. Don't record history.
