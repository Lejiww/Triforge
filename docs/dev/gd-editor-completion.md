# Triforge GD Editor: completion and integration plan

Updated December 31, 2026. This working backlog records the GitHub/source audit, the 1.13 follow-up integration, and requests for help. It distinguishes released work, implemented changes awaiting review, and remaining implementation or verification.

Implementation branch: [SageAzakaela/Triforge: aza/gd-completion-113](https://github.com/SageAzakaela/Triforge/tree/aza/gd-completion-113). The three integrations below are implemented and tested; merge, release, and manual acceptance remain pending. The later priorities are a proposed backlog, not assignments or release commitments.

Review and coordination: [PR 166 — World Overview field loading and complete Item Maker recipes](https://github.com/Lejiww/Triforge/pull/166). Requests for help are posted there; please use that discussion to coordinate a slice of the remaining work.

## Where we stand

The major GD Editor contribution is already integrated in upstream 1.13.0. The task is to connect the remaining branches, finish authoring workflows, and prove a complete playable project survives saving and distribution.

- [PR 145](https://github.com/Lejiww/Triforge/pull/145) brought in map-first campaign editing, event drafts and routes, reusable enemy attacks, PNG sprite imports, cues, item authoring, and dungeon painting.
- [Lejiww's follow-up](https://github.com/Lejiww/Triforge/pull/145#issuecomment-8243365937) fixed missing previews, empty item menus, grouped-door removal, and opting into game pictures. Those fixes must survive every port.
- Lejiww exposed combat functionality through the public API. Preserve those APIs when porting follow-ups; the older and rewritten PR heads were compared by file tree rather than commit ancestry alone.
- [Move maps, issue 151](https://github.com/Lejiww/Triforge/issues/151#issuecomment-8248240982), including neighbor and new-map placement, is already addressed upstream. Do not reimplement it from an older branch.
- Earlier portable `.tfblend` recipe and draft/cancel protections are part of the baseline. Flat/clear terrain and Uncle/Priest work are already merged.
- The audit found no unresolved review threads on PR 145. This does not establish that every user journey has been playtested.

## Integration baseline and rules

Branch `aza/gd-completion-113` is based on upstream `d658c6a` (1.13.0). Upstream main was rechecked before submission and still pointed at that base. Validation uses disposable copies and separate profiles.

Keep the map as the primary authoring surface and Story Overview optional. Reuse the existing combat, companion, quest, loot, and event systems. Keep imported game imagery opt-in. Save and test through disposable fixture copies. Follow [CONTRIBUTING](../../CONTRIBUTING.md) for anything attached to a report or contribution.

## Priority 0: integrate the completed local follow-ups

### World Overview field loading — implemented; review pending

Port of `52160f2`, saved as local commit `e7c2e85`.

A rendered destination preview could exist without editable tile data. Reopening that field now reloads the actual tiles; generation waits for a usable current field; custom-field destinations render as fields with their own artwork.

Verified: the new regression fails on unchanged upstream production code, then passes with the fix. Loaded-game and blank-project runs passed 15 checks each; the existing map-arrangement suite passed 22 checks. Cancellation, generation/population, tile preservation, and Undo are covered. The full Release solution build passed with zero errors. These are automated editor/runtime checks, not a new manual gameplay session.

### Item effects and allied summons — implemented; review pending

Source commit `d8809a9`, integrated as `1c4ddcb`: release/impact effects, weapon afterimages, directional animated casts, and summoned companions using the existing party/combat/save systems.

The port uses the current sprite API and adds public companion registration/scaling so the new modules pass Lejiww's public-API build check. Automated tests cover authoring, Cancel/Undo, persistence, runtime damage and healing, safe contact with Link, dismissal without magic, equipped-only lifetime, project variant artwork/size, and effect expiry. Multiplayer behavior remains a separate verification gate.

### Unified “On use” workspace — implemented; review pending

Source commit `c5bba4f`, integrated as `17184d1`: one item recipe combining cast, weapon, effects, summon, terrain, recovery, and common-event behavior; test the whole unsaved draft.

Verified: the disposable trial includes all current behaviors, palette and cost, including private unaccepted edits in the expanded cast/command dialogs. The source project is not saved by testing; Cancel restores the original; individual behavior Undo/Redo works. The updated workflow passed the loaded-game and blank-project item suites, plus the existing chest/item/dungeon suites. The compact-window render was inspected, and its controls-fit checks passed.

The old commit would have silently copied game sprites when adding behaviors. That regression was removed: game artwork remains opt-in through Appearance, selected/imported art remains stable, and automatic game previews follow the recipe without being baked into the project. The guide now explains this behavior. The full Release solution build, including `ApiCheck`, passes. The validation summary and remaining acceptance gates are recorded below.

## Priority 1: connect the separate GD workflows branch

The fork's `aza/gd-editor-workflows` branch, head `95f2cca`, contains a separate body of work absent from current main and the campaign branch. The audit found the branch on GitHub but no corresponding PR. It is not included in this integration.

- **Clipboard:** finish native cross-process copy/paste and clipboard flush checks. The current implementation requires compatible reference/project data and does not copy artwork. Verify failure messages and project-boundary handling.
- **Tiled/Aseprite import:** connect import preview, mapping, placement, and save/reopen. Document flattened layers and animation baked at time zero; Tiled event objects are not imported. Check Aseprite tag mapping and alpha limitations. This is distinct from the shipped PNG enemy-sheet importer.
- **Tilesheet/stamp workflow:** connect the picker and placement path, verify scaling and selection, and make imported stamps reusable after reopening.
- **Link animation preview:** whole-frame preview exists on the branch, but timing/order is session-only and is not connected to runtime persistence. Build on the existing LinkBody/PosePictures API from [PR 128](https://github.com/Lejiww/Triforge/pull/128).
- **Overview destinations:** reconcile against the field-cache fix and Lejiww's current map-arrangement behavior before porting.

Port this branch in reviewable slices after the item work; build and test each user-facing workflow rather than applying the full branch without reconciliation.

## Priority 2: complete a project from authoring to distribution

### State testing and diagnosis

Add reusable test presets for switches, variables, inventory, and self-switches. Show which event page is active and why. The current guide still describes some of this as deferred.

Expand “Check my game” beyond its existing map/key/room/autorun checks: detect missing shared attack patterns, deleted actor variants, missing items/common events, and missing imported resources. Findings should navigate directly to the authoring location.

### Campaign round trip

Create a small disposable acceptance project with two outdoor maps, a house, a dungeon puzzle, a custom item, an enemy squad, and a boss. Build it using the intended editor flow, then save, close, reopen, play, save the game, reload it, export `.tfgame`, import into a fresh profile, and complete the same route.

Verify two-way transitions, rewards given once, actor and event state, item configuration, resource portability, and useful diagnostics. A successful source build or isolated test does not close this milestone.

### Scene composition

Make common events and reusable scene composition discoverable from map editing. Confirm dialogue, movement, cues, camera behavior, and return-to-game control compose predictably. Keep Story Overview optional.

## Priority 3: combat, ownership, and ecosystem integration

- **Combat rehearsal:** the planner's picture and the game agree on time, place and damage of every kind of attack (`--attackparity`). It shows no scenery and not the enemy's own moves: Triforge's shots pass through scenery, real lunges stop earlier at walls. The planner says so, and "Try it in the game" shows the real fight.
- **Squads and behavior:** formations, leaders, guards, patrols, conditional tactics, awareness, factions, and body geometry need a coherent editor workflow using the existing APIs. Shared attack patterns alone do not complete this.
- **Multiplayer ownership:** explicitly review item effects, common events, summons, rewards, damage, and target choice against 1.13's per-player execution. Some paths still use `Game.Link` and local input directly. This is an integration gate, not a demonstrated multiplayer bug. [PR 164](https://github.com/Lejiww/Triforge/pull/164), independent places, was still open during the audit; do not assume it shipped.
- **GdeMcp bridge:** [PR 115](https://github.com/Lejiww/Triforge/pull/115), from rages4calm, exports looks/basic stats through `EditorBridge.Put`. Boss phases and dialogue shots remain mod-side. Reuse shared combat/events definitions when connecting these workflows.
- **Room copying:** API 14.40 copies room looks/puzzles but excludes story events, placed creatures, and lights. Track this known limitation from [issue 137](https://github.com/Lejiww/Triforge/issues/137); do not re-report the already-fixed original OpenDungeons patch problem.
- **Existing game systems:** evaluate the quest, loot, companion, weapon, and cutscene APIs in [PR 119](https://github.com/Lejiww/Triforge/pull/119) before introducing replacements.

## Priority 4: polish and documentation

- Reconcile map markers based on an event's first page with the inspector's selected page, so the visible state is understandable.
- Improve chest state artwork; closed/open states currently share a sprite in the reviewed workflow.
- Verify paired-return authoring across transition types. House entrances already create a two-way pair; retain that behavior.
- Update guides and wiki descriptions to match the actual event and item UI after the ports settle.
- Exercise keyboard navigation, small windows, import/picker/clipboard behavior, and macOS/Linux. Automated Windows headless checks do not establish these.
- Finish dungeon animated-tile, lighting, and layer interactions; verify mixed-style areas retain portable blend recipes.
- Review `codex/generator-vegetation-style` (`0d45de6`, `f108eaf`, `3870ad9`) as a separate visual change. Its grove/canopy work is absent from main. Review a representative result before treating it as finished art.

Optional packaging work ([issue 147](https://github.com/Lejiww/Triforge/issues/147)) remains on Lejiww's list. Touch-map work ([PR 161](https://github.com/Lejiww/Triforge/pull/161)) was open at audit time. Keep the separate 3D track ([issue 155](https://github.com/Lejiww/Triforge/issues/155)) outside this completion effort.

## Completion standard

An item is complete only when it is connected to a discoverable editor workflow, persists correctly, survives Cancel/Undo where relevant, behaves in the actual runtime, and has appropriate verification recorded. Distinguish “integrated locally,” “built,” “automatically tested,” “manually playtested,” and “released.” They are separate states.

The first three integrations are implemented on this branch: field-cache fix, effects/summons, and whole-draft On use. Next: separate workflow branch → state diagnostics → full campaign round trip. Reassess polish priorities from that playable milestone. These follow-ups are awaiting review and have not been released.


## Validation of this integration

| Check | Result |
| --- | --- |
| World field cache, loaded / blank project | 15 / 15 passed |
| Existing map arrangement suite | 22 passed |
| Item workspace/effects, loaded / blank project | 141 / 140 passed |
| Existing inventory/chest/dungeon suite, loaded / blank project | 55 / 55 passed |
| Full Release solution build, including ApiCheck | Passed; compiler warnings remain |
| Whitespace checks | Passed |

These are automated Windows editor and engine checks using disposable data copies, not a manual campaign playthrough. The field-cache test was first run against unchanged upstream production code and failed at the expected cold destination-preview check; it passed with the fix. The 900 × 600 item workspace render was inspected and its controls-fit assertions passed.

The whole-item UI tests intercept the launcher and inspect the disposable project and launch arguments. Separate engine tests run the saved item behavior. Launching the actual external game window from the new button remains a manual acceptance step.

The item checks cover Cancel/Undo, persistence, magic charging, simultaneous cast/weapon/terrain/recovery behavior, effect expiry, companion damage/healing and safe contact, project variant size, party restoration from file data, dismissal without magic, equipped-only lifetime, and native/custom inventory navigation. The existing chest suite checks save/reopen and one-time rewards.

To reproduce, build `Triforge.sln` in Release, then run `TriforgeEditor.dll --selftest <fresh-output-folder> --assets <your-local-data> --maps a:2c` with each of the following separately: `--world-field-cache --tilesfrom`, `--world-field-cache --brushfield`, `--arrange`, `--itemeffects`, `--itemeffects-blank`, `--inventorydungeon`, and `--inventorydungeon-blank`. Use a fresh folder and disposable profile for each run. Reports should contain results and reproducible steps; game assets and rendered game imagery are not attached to this contribution.

## Help requested

These are requests for review or volunteers, not assigned ownership. Please identify an area in the PR before starting overlapping implementation work.

| Area | Concrete help requested | Useful result |
| --- | --- | --- |
| Public API and lifecycle | Lejiww: review `CompanionRegistry.Add`, `Companion.Scale`, the new ApiCheck coverage, and the field-cache/generator guards against the intended API and editor lifecycle. | Approval of the interface and lifecycle, or a specific preferred alternative. No new NotYet exceptions were added. |
| Multiplayer ownership | Beardmosexual / PR 164 contributors: review how item common events, summon ownership, target selection, rewards and damage should bind to the acting player, especially when players occupy different places. | The intended ownership contract plus a two-player test matrix; identify which changes belong here versus the multiplayer PR. Current checks are single-player. |
| GdeMcp connection | rages4calm / PR 115 contributors: identify the best bridge from generated definitions to the editor's shared attack, item and event data, starting with the existing EditorBridge.Put path. | A small schema/API proposal and one import-save-reopen example, reusing the shared runtime. |
| Manual authoring and platform checks | Volunteers on Windows, macOS and Linux: launch Try whole item from inline settings and both expanded dialogs, cancel, reopen, and verify keyboard and narrow-window operation. | Platform/version, precise steps, expected/actual behavior, and a focused fix or issue. Clipboard/import work belongs to the separate branch. |
| Campaign round trip | A volunteer to build the small two-outdoor-map/house/dungeon/custom-item/squad/boss acceptance project described above using their own permitted resources. | A checklist for play → save/reload → export → import into a fresh profile, with broken links or missing resources recorded. |
| Diagnostics and workflow integration | Volunteers for state presets, active-page reasons, broken-reference checks, and the separate clipboard/Tiled/Aseprite/animation branch. | Claim one small slice, name its dependencies, and include a save/reopen and failure-case check. |

PRs 161 and 164 were still open when rechecked for this submission; PR 115 was merged. Behavior from the open PRs is not counted as released support here.
