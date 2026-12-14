# Development progress

## Baseline checked 2026-12-14

- GitHub merged import `c6b88ff` through PR #22 as `e1876a1`. Before setup, local HEAD tracked `origin/import/local-development-baseline`. The fetched main branch was one merge commit ahead with an identical file tree.
- Local environment reported ChatGPT authentication for Codex. Git used Git Credential Manager and a repository-local GitHub no-reply author identity. Remote read access worked.
- Terraria 1.4.4.9, tModLoader stable 2026.10.3.1, .NET SDK 8.0.301. Mod metadata reports MSC 0.1.
- **Verified** — `dotnet build MoreSupportClasses.csproj` completed restore, compilation and packaging with 0 warnings and 0 errors. Debug DLL and PDB present. Compile-only also passed. Earlier migration attempt hit TML003 while the mod was in use. That error did not recur here.
- **Implemented** — [architecture](Architecture.md) and [class behavior](ClassDesigns.md) describe the imported source. Setup adds documentation and editor configuration only.
- **Unverified** — loading this package, live debugger attachment, shield hook compatibility, saved loadouts, single-player behavior and multiplayer synchronization. No gameplay tests were run during setup. Use [Testing](Testing.md).

## Historical evidence

[README-refactor.txt](../README-refactor.txt) names a tested Step 33.20.2 ZIP and describes Step 33.20.3 centralizing entity and targeting logic. It records no test results for that refactor. Its statement about compiler availability applied to that environment.

The current source already contains lifecycle invalidation and network validation beyond the note's description of future work. Their presence does not establish that every slot reuse or authority case is resolved. Record future runs with commit, runtime versions, mode, scenario, expected and actual result, and redacted log evidence.
