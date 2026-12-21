# TODO

Roadmap for the 3D fighting game engine. Current state: two circle characters on a 2D plane;
a deterministic fixed-point simulation at 60 fps, stepped as a pure function over a snapshot-able
`GameState` with per-frame checksums; movement relative to the opponent with walks, sidesteps and
dashes; one attack with hitstun and knockback; a circular arena with ring-out and auto-reset; an
input buffer with hold/tap/double-tap; JSON tuning files; a simple AI; and debug views for state
and input history.

Design decisions so far (see `README.md`): grounded only (no jump or crouch), facing is
independent of the opponent, win by ring-out or on time over best-of-N rounds (no health bar),
block button for defence, played locally, online with rollback, and against the AI.

**Priority:** each section is ordered most important first, and each item is tagged:

- **High:** needed for the core game loop, or blocks other work.
- **Medium:** makes the game noticeably better, or is needed before release.
- **Low:** polish, or only matters later.

## Design questions

These block the items that depend on them, so they come first.

- [ ] **High:** With no health, what does landing hits build toward? (e.g. knockback that grows with each hit, so ring-outs get easier.) Shapes combat, the AI and the timer rule.
- [ ] **High:** When the round timer runs out with nobody rung out, who wins? (e.g. whoever is closer to the arena centre, most hits landed, or a draw.) Blocks the round timer.
- [ ] **Medium:** Double ring-out on the same frame: a draw, or decided by who went further out? Blocks the known issue below.
- [ ] **Medium:** Are characters ever airborne (launchers, juggles), or does "grounded only" rule that out too? Affects hit reactions and combos.

## Known issues

- [ ] **Medium:** If both characters leave the arena on the same frame, P1 always loses: the simulation checks P1 first. (See design questions.)
- [ ] **Low:** Loading a snapshot doesn't range-check its tuning values the way the JSON files are checked. A damaged file with a 0-frame hitstun would load, then divide by zero during play.

## Core simulation

- [ ] **High:** Unit tests for the simulation: determinism (same inputs give the same checksums), snapshot round trips, frame data (an attack lasts exactly its frames), and dash/tap timing. Most of these exist as throwaway scripts; make them a test project that runs on every build.
- [ ] **High:** Enforce determinism with the compiler: move the simulation (`Characters`, `Gameplay`, `Physics`, `Mathematics`, `Config`) into its own project with no MonoGame reference, and add a banned-API analyzer (no `float`/`double` maths, `System.Math`, `Random`, `DateTime`, `Dictionary` iteration).

## Input

- [ ] **High:** Block button.
- [ ] **High:** Gamepad support (needed for two players on one machine).
- [ ] **Medium:** Buffer presses a few frames early, so an action pressed just before the current one ends still comes out.
- [ ] **Medium:** Button combinations and motion inputs (e.g. back+attack, double-tap sidestep), for more moves.
- [ ] **Low:** Rebindable controls.

## Movement and facing

- [ ] **High:** Dashes don't track: commit to the direction at the start, instead of turning toward the opponent every frame as they do now.
- [ ] **High:** Hits spin the target: some or all attacks turn the character they hit, leaving them side-on or with their back turned.
- [ ] **Medium:** Side-on and back-turned states: what changes when you're hit from the side or behind (e.g. can't block).
- [ ] **Medium:** Sidestep as a committed state with startup and recovery, not free movement.
- [ ] **Low:** Different walk speeds forward and back.

## Combat

- [ ] **High:** More than one attack: a move list with per-move frame data, reach, hitstun, knockback and tracking, extending `attack.json`.
- [ ] **High:** Blocking with the block button: front only, guard stun, frame advantage.
- [ ] **Medium:** Throws and throw breaks, so blocking can be beaten.
- [ ] **Medium:** Hitstop: freeze both characters for a few frames on hit.
- [ ] **Medium:** Counter-hits (extra effect when hitting an attack during its startup).
- [ ] **Low:** Hitboxes and hurtboxes per frame, instead of a whole-body circle and a single line.
- [ ] **Low:** Wall bounces (needs walls).

## Match flow

- [ ] **High:** Rounds and best-of-N matches.
- [ ] **High:** Round timer and time-out (needs the timer design question answered).
- [ ] **Medium:** Round intro, ring-out and time-out sequences instead of the debug text.
- [ ] **Medium:** Training mode: frame data display, dummy recording and playback.
- [ ] **Low:** Different arena shapes; walls on some edges.
- [ ] **Low:** Pause menu and character select.

## AI

- [ ] **Medium:** Stronger AI for single-player: reacts to the opponent's state, blocks, punishes missed attacks, avoids the arena edge.
- [ ] **Low:** Difficulty levels.
- [ ] **Low:** Move the AI's tuning (attack chance, how long it holds an action) into a JSON file like the rest.

## Networking and replays

- [ ] **High:** Rollback netcode: predict the remote input, roll back and re-simulate on mismatch. The groundwork is done (pure `Step`, snapshots, checksums, `DesyncDetector`).
- [ ] **High:** Input delay setting and frame pacing, so both machines run at the same rate.
- [ ] **Medium:** Replays: record each frame's inputs with a starting snapshot, play them back, and check the recorded checksums to catch desyncs.
- [ ] **Medium:** Lobby or direct connect.

## Presentation

- [ ] **Medium:** Switch rendering to 3D: perspective camera, ground plane, character models (the simulation stays 2D).
- [ ] **Medium:** Fighting-game camera that keeps both characters in frame and rotates around their midpoint.
- [ ] **Medium:** Skeletal animation driven by state frames, blending between moves; models and animations loaded through the MonoGame content pipeline.
- [ ] **Low:** Hit effects, particles, camera shake.
- [ ] **Low:** Audio: hit, block and whiff sounds; announcer; music.

## Tooling

- [ ] **Medium:** Frame step and slow motion, for checking frame data.
- [ ] **Medium:** Debug overlay toggle: hitboxes, hurtboxes, state names, frame data.
- [ ] **Low:** Move editor for frame data and boxes.

## Done

- [x] Separate simulation from rendering: `GameState` stepped by a pure `Simulation.Step(state, input1, input2)`.
- [x] Save/load state snapshots: copy a `GameState` in memory; `Snapshot.Save`/`Load` for bytes (versioned binary, complete on its own); the AI saves its random state alongside. F5/F9 in game.
- [x] Checksum state each frame to catch desyncs: `Checksum.Of` and `DesyncDetector`, with a shadow simulation standing in for a peer.
- [x] Data-driven tuning: `Data/match.json`, `character.json`, `attack.json`, reloaded with Space.
- [x] Determinism groundwork: no float constants, fixed-point square root, removed `FromVector2`.
- [x] State frame counting: every state lasts exactly its frames.
- [x] Attacks don't track: facing is fixed for the whole attack, so a sidestep during startup makes it miss. Landing a hit turns the attacker to face the target.
- [x] Input buffer with hold, tap and double tap; dashes (double tap toward/away, tap sidestep).
- [x] Simple AI; input history display; ring-out with auto-reset.
- [x] Chargeable attack: hold past startup to charge, up to `maxChargeFrames`; knockback scales from `knockbackSpeed` to `chargedKnockbackSpeed`.
