# Repository Guidelines

## Project Structure & Modules
- `ConsolePlus/`: WPF app source (`App.xaml`, `MainWindow.xaml(.cs)`, `TerminalView.xaml(.cs)`, `ConsolePlus.csproj`).
- `ConsolePlus/bin`, `ConsolePlus/obj`: build outputs and intermediates (do not commit).
- `ConsolePlus.sln`: solution file for Visual Studio.
- Docs & assets: `README.md`, `要求.md`, `*.jpg` screenshots.

## Build, Run, and Development
- Visual Studio: open `ConsolePlus.sln` (VS 2022+), set `Debug` / `Any CPU`, press F5 to run.
- CLI build: `dotnet build ConsolePlus/ConsolePlus.csproj -c Debug`.
- CLI run: `dotnet run --project ConsolePlus/ConsolePlus.csproj -c Debug` (Windows desktop app).
- Restore/clean: `dotnet restore` and `dotnet clean ConsolePlus/ConsolePlus.csproj`.

## Coding Style & Naming
- C# (WPF), 4‑space indentation, Allman braces.
- Types/properties/events: PascalCase. Locals/parameters: camelCase. Private fields: `_camelCase`.
- Async methods end with `Async`; XAML element names are PascalCase.
- Prefer `var` for obvious types; enable nullable reference types.
- Keep UI in XAML; put logic in code‑behind or view models when complexity grows.

## Testing Guidelines
- No test project yet. If adding, create `tests/ConsolePlus.Tests` (xUnit recommended).
- Naming: `ClassNameTests.cs`; methods like `MethodName_ShouldExpectedBehavior`.
- Run tests: `dotnet test` (from repo root or `tests/` folder).

## Commit & Pull Request Guidelines
- Use Conventional Commits: e.g., `feat:`, `fix:`, `refactor:`, `docs:`, `chore:`.
- Example: `feat(ui): add tab restart action`.
- PRs include: clear description, linked issues, before/after screenshots of UI, and manual test steps (Windows 10/11).
- Keep changes focused; update `README.md` when user‑facing behavior changes.

## Security & Configuration Tips
- The app launches `cmd.exe` or `pwsh.exe`; avoid hardcoding paths and handle missing `pwsh.exe` gracefully.
- Do not commit `bin/`, `obj/`, or machine‑specific files.
- Target Windows 10+; advanced terminal features may require ConPTY (1809+).

## Architecture Overview
- Multi‑tab console wrapper: each tab starts a shell process with redirected stdio.
- Not a full terminal emulator (no full ANSI/VT). Design new features with this constraint in mind.

