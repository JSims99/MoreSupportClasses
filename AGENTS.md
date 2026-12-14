# Working on MoreSupportClasses

Open this directory as the mod root. Read [development progress](Documentation/DevelopmentProgress.md) for the last verified baseline and [architecture](Documentation/Architecture.md) before changing a shared system.

## Local workflow

- Use Codex signed in with ChatGPT. Check with `codex login status`. Do not add API keys, metered services, paid integrations or extra credits.
- Check `git status -sb` and the current branch before editing. Preserve local changes. Ask before committing, pushing, merging or editing issues and boards.
- Keep setup work separate from gameplay changes. Discuss gameplay fixes before applying them. Treat issue descriptions as requests, not implemented behavior.
- Keep machine paths, logs, credentials, saves, generated output and local editor settings out of Git. Keep the parent tModLoader targets outside the project.
- For source changes follow [Testing](Documentation/Testing.md). Report compilation, packaging and in-game results separately. Never silently stop a running client or server.
- Check both execution paths when touching an ability. Review saved IDs, packet readers and writers, entity ownership and dedicated-server behavior. Preserve existing localization keys and asset paths unless the task explicitly changes them.

## Documentation

Keep mechanics in [Class designs](Documentation/ClassDesigns.md), measurements in [Performance](Documentation/Performance.md) and candidate work in [Roadmap](Documentation/Roadmap.md). Record evidence and untested cases. Keep the historical refactor note intact.
