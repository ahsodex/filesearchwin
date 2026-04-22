# Copilot Instructions

Product scope, search behavior, platform rules, packaging goals, and roadmap live in [PLAN.md](../PLAN.md) and [README.md](../README.md). This file only contains AI/coding directives. When product facts change, edit `PLAN.md` — not this file.

## Implementation preferences

- Prefer C# for all application code
- Prefer a native-feeling desktop GUI using `WPF`
- Prefer small, focused modules over large files
- Prefer clear and maintainable code over clever abstractions
- Prefer responsiveness and cancellation support for long searches
- Prefer direct scanning first; defer indexing unless required

## Coding guidance

- Preserve existing style within each file
- Avoid unrelated refactors
- Add comments only when they improve clarity
- Prefer explicit error handling and user-friendly messages
- Use efficient filesystem traversal and parallel work where appropriate

## UI guidance

- Keep the default UI simple
- Surface advanced options with clear labels
- Avoid cluttering the main workflow
- Prioritize: search term, folder, scope, options, results, preview

## Priority order

1. Correctness
2. Responsiveness
3. Simplicity of UX
4. Performance tuning
5. Additional features
