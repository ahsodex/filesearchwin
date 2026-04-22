# FileSearchWin

FileSearchWin is a Windows-only, portable file search utility focused on speed, clarity, and practical everyday use.

## Goals

- Ship as a single portable `.exe`
- Require no installer for normal use
- Make common searches easy
- Support advanced search when needed
- Stay responsive on large directory trees

## Planned capabilities

- Search file names
- Search full paths
- Search file contents
- Search binary files
- Optional regex search
- Optional fuzzy search for names and paths
- Include and exclude filters
- Case-sensitive or case-insensitive search
- Open matching files and containing folders

## Product direction

FileSearchWin should be easy to use by default:

- Literal search should be the default behavior
- Regex should be optional
- Fuzzy search should be optional and limited to names/paths
- The UI should make filename and content search easy to understand

## Platform

- Windows only
- Portable desktop application
- Single executable release build

## Recommended implementation

- Language: C#
- UI framework: WPF
- Target framework: .NET 9 for Windows
- Search engine: direct recursive scanning in-process
- Packaging target: self-contained single-file publish

## Development requirements

To build FileSearchWin locally, install the .NET SDK with Windows desktop support.

- Recommended install method on Windows: `winget install Microsoft.DotNet.SDK.9`
- Typical verification commands:
  - `dotnet --version`
  - `dotnet --list-sdks`

The .NET SDK is only required for development and building. End users should only need the published portable `.exe`.

## Build and publish

- Build the solution: `dotnet build FileSearchWin.sln`
- Run the automated tests: `dotnet test FileSearchWin.sln`
- Run the app during development: `dotnet run --project src/FileSearchWin/FileSearchWin.csproj`
- Publish a single portable Windows executable: `dotnet publish src/FileSearchWin/FileSearchWin.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true /p:DebugSymbols=false /p:DebugType=None`
- Run the one-step release task from VS Code: `Terminal > Run Task > Release: build test publish`
  - This builds, tests, and publishes to [publish/win-x64](publish/win-x64)
  - The output is a single portable `.exe` that includes bundled .NET runtime and runs without requiring users to install .NET separately

The repository includes [NuGet.config](NuGet.config) so self-contained publish can restore the Windows runtime packages from `nuget.org` when needed.

### Minimal executable (requires .NET 9 Desktop Runtime)

If the target machine already has the .NET 9 Windows Desktop Runtime installed, you can build a much smaller single `.exe` (roughly a few hundred KB instead of 70–150 MB) by publishing framework-dependent:

- Publish command: `dotnet publish src/FileSearchWin/FileSearchWin.csproj -c Release /p:SelfContained=false /p:PublishSingleFile=true /p:DebugSymbols=false /p:DebugType=None -o publish/win-x64-fd`
- Or run `Terminal > Run Task > Release: build test publish (framework-dependent)`
- End users need the .NET 9 Desktop Runtime, for example via `winget install Microsoft.DotNet.DesktopRuntime.9`. Without it, launching the `.exe` shows a Windows dialog linking to the .NET download page.

The self-contained build above remains the recommended default for fully portable distribution; the framework-dependent build is an opt-in smaller alternative.

### GitHub tag releases

GitHub Actions can build both release targets and create a GitHub Release automatically.

- Push a version tag like `v0.1.0`
- Workflow: [.github/workflows/release.yml](.github/workflows/release.yml)
- Trigger: `push` tags matching `v*`
- Release assets produced:
  - `FileSearchWin-<tag>-win-x64-self-contained.zip`
  - `FileSearchWin-<tag>-win-x64-framework-dependent.zip`

Example commands:

- `git tag v0.1.0`
- `git push origin v0.1.0`

## Automated validation

FileSearchWin now has an automated test project for the search engine in [tests/FileSearchWin.Tests](tests/FileSearchWin.Tests).

Current automated checks cover:

- literal file-name matches
- text-content matches and preview generation
- case-sensitive matching behavior
- regex content matches
- binary search on/off behavior
- fuzzy name/path matching

For ongoing validation:

- run `dotnet test FileSearchWin.sln` locally after changes
- GitHub Actions runs build + test on pushes and pull requests using [build-and-test.yml](.github/workflows/build-and-test.yml)

The current tests focus on `SearchService`, which is the core search logic. UI behavior in WPF can also be tested later with desktop UI automation tools such as FlaUI if needed.

## Initial UI concept

Core controls for v1:

- Search text box
- Folder picker
- Search button / stop button
- Scope options:
  - File names
  - File contents
- Additional options:
  - Case sensitive
  - Use regex
  - Search binary files
  - Fuzzy name/path match
- Results list
- Preview/details pane

## Development status

The repository now contains an initial C# / WPF MVP scaffold.

## License

This project is licensed under the MIT License. See [LICENSE](LICENSE).
