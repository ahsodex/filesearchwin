# FileSearchWin Plan

## Product requirements

### Core requirements

- Windows only
- Portable application
- Single `.exe` distribution for end users
- No installer required for normal use
- Fast search across large directory trees
- Easy default workflow for non-technical users

### Search scope

- File name search
- Full path search
- File content search
- Binary file search

### Matching modes

- Literal text search by default
- Optional regex search
- Optional fuzzy search for file names and paths only
- Case-sensitive and case-insensitive search

### Filters

- Include filters
- Exclude filters
- Directory selection
- File extension filtering
- Optional future size/date filtering

### Result actions

- Open file
- Open containing folder
- Show path
- Show basic match details
- Provide a content preview where practical

## Recommended technical direction

- Language: C#
- GUI: WPF
- Target framework: .NET for Windows desktop
- Traversal: `System.IO` recursive scanning
- Regex: `System.Text.RegularExpressions`
- Dialogs: Windows desktop dialogs

## MVP scope

### Include in v1

- GUI desktop app
- Search selected folder recursively
- Search file names and paths
- Search file contents
- Search binary files
- Literal and regex modes
- Fuzzy matching for names/paths
- Case sensitivity option
- Results list with open/open-folder actions
- Basic preview/details pane
- Portable release build

### Defer until later

- Persistent indexing
- Background index database
- Saved searches
- Export results
- Shell integration
- Advanced ranking rules
- File watchers / live reindexing
- Hex viewer
- Multi-tab search sessions

## UX rules

- Default behavior should be simple and predictable
- Advanced options should not overwhelm the default UI
- Regex must be optional, never the primary identity of the product
- Fuzzy matching should be clearly labeled as name/path matching
- Content search should favor exact/literal matching unless regex is enabled

## Non-goals for v1

- Linux support
- macOS support
- Cloud search
- Network service architecture
- Installer-based deployment

## Suggested implementation phases

### Phase 1

- Create project structure
- Build basic GUI shell
- Add folder selection
- Add recursive filename/path search
- Display results

### Phase 2

- Add file content search
- Add regex support
- Add binary file scanning
- Add preview/details pane

### Phase 3

- Add fuzzy name/path search
- Improve responsiveness and cancellation
- Tune performance and result presentation
- Produce release build
