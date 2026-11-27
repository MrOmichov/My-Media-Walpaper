# My Media Wallpaper

Desktop video wallpaper player. The Windows MVP uses C#, WPF, Win32 and Windows media playback. Linux is a future target, not an MVP requirement.

## Engineering
- Prefer the smallest maintainable solution. Follow existing conventions; avoid speculative abstractions and unrelated changes.
- Keep OS integration separate from playback and application logic where useful. Verify native API behavior, dependency licenses and resource cleanup.
- Preserve user changes. No destructive Git operations, external publication or new paid services without explicit approval.
- Use relevant repository docs and existing build/test commands. Update docs when behavior or important decisions change.
- Use [README.md](README.md) for the current project status, usage and plans. When the documentation outgrows the README, move detailed material into a dedicated `docs/` directory and keep the README as an entry point.

## Delegation
- The primary agent owns execution, integration and final verification. Handle small tasks directly.
- For substantial work, delegate research or architecture when uncertainty warrants it, implementation to developer, and independent verification to reviewer and qa when useful. Use orchestrator for difficult decomposition only.
- Give each subagent a concrete goal, scope, acceptance criteria and expected output. Parallelize independent tasks only; use one writer per file or isolated worktrees. Avoid nested delegation and redundant agents.
- Resolve actionable findings before completion; rerun affected checks. Never claim unexecuted tests passed.

## Completion
Report changes, evidence from build/tests, remaining risks and manual checks. Windows desktop integration, global hotkeys and playback behavior need real Windows verification before release. Ask before changing product scope or committing to a major technology choice.
