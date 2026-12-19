# Build and Restore Pipeline

How RoslynPad restores, compiles and runs documents. Code: `src/RoslynPad/Build/` (`ExecutionHost`, `MSBuildHelper`, `BuildCode`), `src/RoslynPad.BuildTasks/`, `src/RoslynPad/Roslyn/FileBasedPrograms/`.

## Restore

Restore is a design-time build: `dotnet msbuild -restore -t:Compile -p:DesignTimeBuild=true -p:SkipCompilerExecution=true`. It harvests references, analyzers and usings, and with `-p:ProvideCommandLineArgs=true` the effective `CscCommandLineArgs`, all through `-getItem`, with the JSON diverted to `output.json` by `-getResultOutputFile`. Stdout stays a human-readable log that streams into the Build pane; cache hits show a short cached-restore message instead of replaying earlier output. There is no stub source file and no `bin` output.

Implicit usings come from that build, not from settings; settings usings are additive. Non-script documents feed the harvested compiler arguments through Roslyn's command-line parser (`RoslynHost.ApplyCommandLineArguments`, applied in `OpenDocumentViewModel.OnRestoreCompleted` before the harvested usings), so the editor's parse and compilation options match the evaluated project. Scripts keep their host-authored options, because their `CoreCompile` never invokes `Csc`.

The generated project lives in a temp build directory with empty `Directory.Build.props`/`.targets`, so nothing next to the document is imported.

A document carrying a download mark (`DownloadMark`: Mark-of-the-Web on Windows, `com.apple.quarantine` on macOS) doesn't restore until the user trusts it in `TrustDocumentDialog`, because restoring runs package build assets and loads package analyzers in-process. Every restore trigger in `OpenDocumentViewModel` goes through `UpdatePackages`/`EnsureRestoreTrustedAsync`.

## Reference directives

`ReferenceDirectiveHelpers` is the only parser for `#r` and `#:package`. `ExecutionHost.ParseReferences` and the open-time `#r` → file-based migration (`DocumentView.MigrateReferenceDirectivesAsync`) both read it. The migration works off the workspace's tree rather than re-parsing, and skips any `#r` it can't express (plain assembly paths, unknown frameworks, anything after the first token), since `#:` may not follow code.

`ExecutionHost` restores whenever the set of `#:` directives changes, not just the libraries they resolve to: `#:property`/`#:sdk` change the generated csproj without adding a reference. `#:property TargetFramework=...` (e.g. `net10.0-windows` with `#:property UseWindowsForms=true`) overrides the platform's TFM for the generated csproj only; the SDK dropdown and `global.json` still pin the selected SDK. Only the open document's directives are read — a `#load`ed file's directives never reach restore.

## Scripts

Scripts (`.csx`) also compile through `dotnet build`. The script csproj imports the SDK explicitly (`Sdk.props`/`Sdk.targets` elements) so its `CoreCompile` override, which invokes `RoslynPad.BuildTasks.ScriptCompileTask`, wins over the SDK's — an `Sdk` attribute imports targets after the body, so a body-defined target would lose. `MSBuildHelper.ConvertToScriptCsproj` applies the same transform to `dotnet project convert` output. Scripts route harvested usings through `RoslynPadImports`, since they can't consume generated global-usings files. There is no in-process script compiler.

The task assembly targets netstandard2.0, because the MSBuild node runs on the runtime of whatever SDK the platform selector pins into `global.json`, and older selectable SDKs mean older nodes. It ships with its Roslyn closure in `BuildTasks/` next to the app (copy targets in `Directory.Build.targets`, alongside `runtimes/`). Its `CoreCompile` honors `-p:SkipCompilerExecution`, so design-time restore skips it.

## Trailing-expression rewrite

`ExecutionHost` rewrites a trailing bare expression into `.Dump()` before compiling. The rewrite round-trips through text (written to `Program.cs`/`.csx` and re-parsed), so `BuildCode.GetDumpCall` parenthesizes the receiver. `MsbuildLogRegex` accepts both csc's `(line,col)` and the task's `(line,col,endLine,endCol)` spans. The editor hides the diagnostics this rewrite makes moot — see Trailing-expression diagnostics in `editor-integration.md`.

## Runtime

`RoslynPad.Runtime` is injected into executed programs (`runtimes/net`, `runtimes/netfx` next to the app). It provides `.Dump()`, has no external dependencies, and talks to the host as NDJSON over stdout/stdin.
