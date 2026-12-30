## Agent skills

### Required skills

Load skills with the Skill tool before you read or edit what they cover, in every task, follow-ups included.

Baseline, loaded first for any task here (skip it for typos, README, CI or git housekeeping):
- `se-dev-kharak`: GVK server context, zones, factions, naming and the owner's workflow.

Triggers, loaded only when your task hits them:
- When you read or edit the mod C# (`ModScripts/`), load `se-dev-mod`. Add `se-mod-performance` only for code that runs every tick or on many blocks (update loops, damage handlers, grid scans).
- When you need an engine signature or behavior the skills don't cover, load `se-dev-game-code` to look it up.
- When you work on models (`.blend`, `.mwm`, `.fbx`, `.hkt`, the model tools in `tools/models/`), block icons (`Content/Textures/GUI/Icons`, `Content/Textures/Icons`, `tools/icon_*.py`) in Icon Studio or Blender, SEUT export or the Blender MCP, load `se-dev-blender`.
- When you read or edit the Block Restrictions config (`Content/Data/BlockRestrictions_GVK.sbc`), load `se-dev-blockrestrictions`.
- When a task touches ship cores, grid classes or their limits (hub issues often do), load `se-dev-shipcore`.
- When you read or edit the Python tools (`tools/`), load `python-guidelines`.
- When you write player-facing text (Steam guide, Workshop description, in-game text, player-facing hub issue text, release notes), load `elements-of-style`.
- When you edit AGENTS.md or CLAUDE.md, load `writing-for-agents`.

### Issue tracker

GV-Server-Mods/GVK-Settings is the hub tracker for ALL GVK repos (GitHub Issues + "GVK Server" org board), managed with the `gh` CLI. See `Docs/agents/issue-tracker.md`.

### Triage labels

Default vocabulary: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `Docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `Docs/adr/` at the repo root. See `Docs/agents/domain.md`.

## Design and reference files

Commit the source of every live model under `Source/<item>/`, whatever its size, in the same pull request as the model: its finished `.blend`, small-grid version included, its build scripts and the `.blend` files they start from (owner, 2026-12-26). In a public repo, check each `.blend` for packed images first: the owner's concept art and game screenshots stay local.

Keep design notes, tool data, final renders, icons and reference images up to about 5 MB each in `Docs/design/<item>/`; put trial `.blend` files, high-resolution reference sheets and videos in `C:\Users\blayl\source\reference\GVK_Settings\<item>\` and link them from the design doc, never only in a session scratchpad. Full rule: `~/.agents/owner-rules/design-files.md`.
