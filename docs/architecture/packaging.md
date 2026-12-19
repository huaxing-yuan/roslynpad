# Packaging and Release

Scripts in `deploy/`; `Common.ps1` holds shared functions and reads the version from `Directory.Build.props`.

- `CreatePackages.ps1` builds packages for the current OS with `dotnet publish -r <rid>` and `ContinuousIntegrationBuild=true`. Windows produces a `.zip` and an `.appx` (Microsoft Store) and updates the winget manifests; macOS produces a signed and notarized `.dmg` (needs `appdmg` from npm) and a `.tgz` and updates the Homebrew cask; Linux packages (`.tgz`) are built on macOS.
- `PushNuGet.ps1` packs and pushes the library packages (the four `Morgania.*` libraries, `RoslynPad.Themes`, `RoslynPad.Runtime.Secrets`; listed in `docs/packages/README.md`). Each packs its `README.md`, which shows on nuget.org.
- The app version is `RoslynPadVersion` in `Directory.Build.props`. Download URLs use `Get-ReleaseTag`, which drops trailing zero components to match the release tag (`22.0.0` → `22`, `21.1.0` → `21.1`).
- `deploy/brew/roslynpad.rb` is the Homebrew cask, distributed through the `roslynpad/homebrew-tap` repo. `CreatePackages.ps1` rewrites its version and both architecture hashes after notarization — stapling changes the image, so the hash must come last — and copies it into a `homebrew-tap` checkout next to the repo if there is one.
- Logo assets are generated from `docs/roslynpad.svg` by `node deploy/GenerateIcons.js`, including the macOS Icon Composer layer under `src/RoslynPad/Resources/RoslynPad.icon` (only its `icon.json` is hand-authored; the `actool` constraints are documented in the generator).
