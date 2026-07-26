# TODO — Sgg 2D Platformer Engine

## Critical — Core Gameplay

- [ ] **Level loading system** — Replace hardcoded `DebugReset()` geometry with a tilemap/level format (e.g. JSON or TMX). No way to build content without one.
- [ ] **Sprite & animation system** — Entities are colored rectangles. Need sprite sheets, frame-based animation tied to `CreatureState.Progress`, and draw override on `Entity`.
- [ ] **Health / damage / death** — No health, hit detection, knockback, or respawn. Creatures exist until the game resets.
- [ ] **Enemy AI** — The second `Creature` is inert. Need basic patrol/chase/flee behaviors and state-driven movement.
- [ ] **Asymmetric collision fix** — `Game1.Update()` only calls `tp.Item1.Collision(tp.Item2)`, never the reverse. Both entities should resolve.
- [ ] **Null-safety in `WorldSettings.Load()`** — The `?? new WorldSettings()` fallback is commented out. Bad JSON → NRE crash.

## Important — Physics & Feel

- [ ] **Coyote time** — Allow jumping for a few frames after walking off a ledge. Standard for tight platformer controls.
- [ ] **Jump buffering** — Accept jump input a few frames before landing so the jump fires on touch-down.
- [ ] **One-way platforms** — All collisions are solid. Need pass-through platforms (e.g. collide only from above).
- [ ] **Air control** — `WorldSettings.AirControl` is defined but never used. Apply it to horizontal acceleration while airborne.
- [ ] **Wall slide / wall jump** — No wall interaction at all. Common platformer mechanic.
- [ ] **Slope handling** — All surfaces are axis-aligned rectangles. Slopes require different collision math.
- [ ] **Ground probe GC pressure** — `CheckGrounded()` allocates a new `Entity` every frame. Cache a reusable probe object.

## Important — Camera & Presentation

- [ ] **Camera smoothing** — Camera snaps instantly to target. Add lerp/spring follow for polished movement.
- [ ] **Camera bounds** — Camera can show outside the level. Clamp to level rectangle.
- [ ] **Camera centering fix** — Magic divisors `2.05f` / `1.65f` in `Camera.cs` produce asymmetric framing. Use proper centering math.
- [ ] **Parallax backgrounds** — No background layers. Add at least one scrolling layer for depth.

## Medium — Input & Controls

- [ ] **Gamepad support** — `InputBuffer` has gamepad data structures but `Update()` never reads gamepad state.
- [ ] **Double-tap utility** — `IsDoubleTapped()` exists but nothing calls it. Wire it up (e.g. double-tap jump = dash).
- [ ] **Input history cleanup** — `GetHistory()` accumulates events forever. Add bounds or a consumption model.

## Medium — State Machine

- [ ] **Implement `Exit()` lifecycle** — STATE.md documents `Exit()` on states but it is never defined. States need cleanup on transition out.
- [ ] **Fix `JumpState.CheckAllowed()`** — Allows re-entering jump while `velocity.Y > 0` (falling), enabling mid-air jumps. Should require `IsGrounded` only.
- [ ] **Add Falling state** — Jump state covers both ascending and descending. A dedicated Fall state enables separate animations and mechanics.
- [ ] **Update STATE.md** — Documentation describes `StateMachine<T>`, `IState`, and 3 states. Actual code has inline logic and 4 states. Sync them.

## Low — Polish & Infrastructure

- [ ] **Audio** — No sound effects or music at all.
- [ ] **UI system** — Only a raw debug HUD. Need menus, pause screen, health bar, etc.
- [ ] **Save / load** — No way to persist game state.
- [ ] **Particle effects** — No particles for jumps, landings, attacks, etc.
- [ ] **Entity lifecycle** — No spawn/despawn/object pooling system.
- [ ] **Unused code cleanup** — `EntityCollision` struct, `crosshairSize`, and the null-coalescing fallback in `WorldSettings.Load()` are dead code.

## Housekeeping

- [ ] **Remove `install.sh` and `sh`** — Unrelated Claude Code installer scripts. Do not belong in the repo.
- [ ] **Remove `pixel.png~`** — Editor swap file. Add `*~` to `.gitignore`.
- [ ] **Add `.gitignore`** — None exists. Should exclude `bin/`, `obj/`, `*.swp`, `*~`, etc.
