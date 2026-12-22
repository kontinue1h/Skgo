# Skgo

An engine for a one-on-one 2D fighting game, built with MonoGame on .NET 10.

## What it is

Skgo is meant to be a small, deterministic engine for a side-view 2D fighter: two
characters, walking and dashing, with guard, attack and grab.

## Current state

The project is at an early stage: characters can walk, dash,
attack, guard and grab, and knock each other out of the arena.

Working:

- A 1024x800 window with a fixed 60 updates per second.
- Match settings read from `settings.json` at startup (see Settings below).
- An arena of any width that fits both characters. The camera zooms to fit all of it on screen.
- `GameState` and a pure `Simulation.Step`, called once per update.
- Walking toward and away for both players. Characters push each other when they
  touch, and can't walk or be pushed off the edge of the arena.
- Dashing toward and away with a double tap.
- Ring-out: the result is shown, play freezes briefly, then a new round starts.
- One attack, with hitstun and knockback that grows with each hit taken.
- Charging an attack by holding the button, for more knockback.
- Guard, which blocks attacks.
- Grab, which starts a grapple. The grappling player then chooses to push, swap or pin.
- A debug view: the arena floor, a rectangle and a crosshair for each character, a darker
  colour while guarding, a growing orange bar while charging,
  active attacks in yellow and grabs in magenta, and a readout of FPS and each character's state and knockback.
- A rudimentary AI that plays P2. It is on when the game starts; Tab switches P2 to the keyboard.
- Esc (or Back on a gamepad) quits.

Not built yet:

- Difficulty for grapple choices. For now every choice succeeds, so a pin always wins the round.
- Counting round wins.
- Snapshots and netcode.

## Design

- **Grounded only.** There is no jumping or crouching, and none is planned. Characters move
  toward and away from each other by walking and dashing.
- **Rising stakes instead of a timer.** A round normally has no time limit. Each character has
  an internal knockback value that builds up as they are hit or pushed; the higher it is, the
  further attacks and grapple pushes send them. Every exchange makes the next one more dangerous, so
  rounds move toward an ending without a clock. There is no health bar.
- **Two ways to win a round.** By ring-out, or by pinning the opponent in a grapple.
- **Characters push each other apart.** Overlapping rectangles are separated by moving both
  characters back equally, so walking into a standing opponent pushes them at half speed. At
  an edge, whoever is against it stays put and the other takes the whole push.
- **Dash.** Pressing a direction twice within `dash.doubleTapFrames` starts a dash on the second
  press. It covers a fixed distance at a constant speed and can't be cancelled, and the
  character can be hit or grabbed throughout. Holding guard takes priority over dashing.
- **Ring-out.** A character is out when their centre passes an edge of the arena. Only being
  knocked back can cause it: walking, dashing and being
  pushed all stop at the edge. If both go out on the same
  frame, the round is a draw.
- **Attacks.** An attack has startup, active and recovery frames and lands at most once. Both
  players' attacks are checked before either hit is applied, so attacks can trade. A hit
  interrupts whatever the target was doing and slides them back during hitstun, for
  `attack.knockback` pixels plus their knockback value, which then rises by
  `attack.knockbackGain`. The value resets each round.
- **Attacks lunge.** While an attack is active it carries the attacker forward by
  `attack.lunge`, rising to `attack.chargedLunge` at full charge, so its real range is
  `attack.reach` plus the lunge. It happens on a miss too, which leaves the attacker closer.
- **Either player can be on either side.** Keys mean left and right on screen. `PlayerKeys`
  translates them to toward and away, which is all the simulation knows. Which side a player is
  on is worked out from the positions, never stored. Use `Simulation.SwapSides` to exchange
  them: it also flips the recorded directions, so a held key keeps its on-screen direction.
- **Weight.** Each character has a weight, where 1 is normal. It slows walking and dashing, but
  shortens how far they are knocked back and strengthens their hits and grapple pushes, both in distance
  and in how much knockback they build up in the opponent. Weight will represent progression
  later, so heavier must always be better overall: when tuning, keep the slowdown small next to
  the gains. Lunges and the push from a blocked attack ignore weight.
- **Charged attacks.** Holding attack past the end of startup pauses it there until the button
  is released or `attack.maxChargeFrames` is reached, when it comes out by itself. Knockback
  rises evenly from `attack.knockback` to `attack.chargedKnockback`. Releasing during startup
  adds no frames. Being hit while charging loses it. Attack beats
  grab, so a charging character can't be grabbed. The answer is to guard: a blocked attack
  leaves the attacker recovering for up to `guard.chargedRecoveryFrames` longer, in proportion
  to the charge, so the defender has time to punish.
- **Guard.** Holding guard blocks attacks from its first frame, but the character can't walk
  while guarding. A blocked attack slides the defender back by `guard.push` and holds them in
  guard for `guard.stunFrames`; it doesn't raise their knockback value and can't push them
  out of the arena. The defender recovers before the attacker, so blocking up close leaves
  time to hit back.
- **Grab and grapple.** A grab ignores guard. When it connects, it pulls the target in and holds
  both characters together in a grapple. The grappling player then has
  `grab.grappleFrames` to choose, and can change their mind; the last choice happens when the
  time is up:

  | Press | Choice | Outcome | Planned difficulty |
  |---|---|---|---|
  | Toward | Push | Knocks the opponent straight back like a hit; can ring them out | Normal |
  | Away | Swap | Trades places with the opponent, then both are pushed apart | Harder |
  | Grab | Pin | Wins the round | Hardest |

  Only a new press counts, so a direction still held from walking in chooses nothing. Making no
  choice **reverses** the grapple: both stay in place, but the opponent becomes the grappling
  player and gets the same time to choose. A failed attempt could reverse it too, once attempts
  can fail. **Difficulty isn't built yet, so every
  choice succeeds.** It will depend on the opponent's knockback value, and how is still to be
  found by prototyping. The decision is `Decide` in `Simulation.cs`.

  The final game needs a clear visual indicator of the current choice. For now it is debug text
  above the grappling character.

  A grab can't catch an attack until the attack is recovering, or anyone who is stunned. If both
  grabs connect on the same frame, both characters are pushed apart.
- **The AI only presses buttons.** `SimpleAi` reads the state and returns the buttons to hold, so
  the simulation can't tell it from a person. It is there for playing and prototyping alone, not
  as a serious opponent: it approaches, attacks, charges, guards, backs off and grabs at random,
  and usually guards when it sees a charge. In a grapple it waits
  a moment, then mostly pushes, sometimes swaps and rarely pins.
- **Hitstun tremor is only drawn.** A character in hitstun shakes, but the offset is worked out
  while drawing and never touches `Position`. The crosshair stays still to mark the real position.
- **Character states are plain data.** A `Character` stores which state it is in and for how
  many frames. What states do is in static functions in `CharacterStates`, and their timings
  are in the config. Don't make state objects, or store anything that can be worked out (such
  as whether an attack is active): copying `GameState` must stay a full snapshot.
- **Rock-paper-scissors combat.** Grab beats guard, guard beats attack, and attack
  beats grab.
- **Always facing (planned).** Characters face each other at all times; there is no side-on
  or turned-away state.
- **Pure simulation, for rollback netcode.** All game rules live in one pure
  function, `Simulation.Step(config, state, input1, input2)`, which takes the whole game state and
  both players' inputs for a frame and returns the next state. It reads and changes nothing
  else. Rollback works by keeping old states and stepping them again with corrected inputs,
  so the state must be cheap to copy and every step must be deterministic. Rendering, input
  devices and the AI may read the state but never change it. `GameState` and everything in
  it are structs with no references, so assigning a state copies all of it. The netcode
  itself isn't built yet.
- **Config is separate from state.** `GameState` holds only what changes during a match.
  Values fixed for the whole match, such as sizes and speeds, are in `GameConfig`, which is
  immutable and passed to `Step`. It isn't part of a saved state, so both sides of an online
  match, or a replay and its recording, must use the same config.
- **Fixed-point game values.** Positions and sizes use `Fixed64` (from FixedMathSharp)
  through `FixVector2`, not `float`, so that the same inputs can give the same result on
  every machine, which rollback depends on. Convert to `int` or `float` only when drawing.
- **Fixed timestep.** The game updates 60 times per second.
- **Coordinates.** Screen-style: +X is right and +Y is down, in pixels. The origin is
  the centre of the arena floor. A character's
  `Position` is the bottom centre of its rectangle (its feet), and `Size` is width and height.

## Controls

These are the planned bindings. F5 and F9 don't work yet.

| Action | Player 1 | Player 2 |
|---|---|---|
| Move left / right | A / D | J / L |
| Dash left / right | double-tap A / D | double-tap J / L |
| Guard | Z | B |
| Attack (hold to charge) | X | N |
| Grab | C | M |

| Global | Key |
|---|---|
| Toggle P2 between keyboard and AI | Tab |
| Save / load snapshot | F5 / F9 |
| Reload settings and restart | Space |
| Debug: swap the players' sides | F1 |
| Quit | Esc |

## Settings

`settings.json` is read at startup, and again when Space is pressed, which also restarts the
match, so you can tune values while playing. When run from the project's build folder the game
reads the project's own file; otherwise it reads the copy next to the executable. Distances are in pixels, speeds in pixels per frame and times in
frames.

| Field | Meaning |
|---|---|
| `arena.width` | Arena width; at least `round.startDistance` + `character.width` |
| `character.width`, `character.height` | Size of both characters |
| `character.walkSpeed` | Walk speed, toward and away |
| `weight.p1`, `weight.p2` | Each player's weight; 1 is normal |
| `weight.speedPenalty` | How strongly weight slows walking and dashing, 0 to 1 |
| `weight.knockbackResistance` | How strongly weight shortens knockback taken, 0 to 1 |
| `weight.power` | How strongly weight strengthens hits and grapple pushes, 0 to 1 |
| `dash.doubleTapFrames` | Longest gap between the two presses of a double tap |
| `dash.frames` | How long a dash lasts |
| `dash.towardDistance`, `dash.awayDistance` | How far a dash goes in each direction |
| `attack.startupFrames`, `attack.activeFrames`, `attack.recoveryFrames` | Length of each part of an attack |
| `attack.reach` | How far an attack extends from the front of the attacker |
| `attack.lunge`, `attack.chargedLunge` | How far an attack carries the attacker forward, uncharged and at full charge |
| `attack.hitstunFrames` | How long a hit or pushed target can't act |
| `attack.knockback` | How far an uncharged hit sends a target with no knockback built up |
| `attack.chargedKnockback` | The same, at full charge |
| `attack.maxChargeFrames` | Longest an attack can be charged; 0 turns charging off |
| `attack.knockbackGain` | How much further each hit makes later ones send them |
| `guard.stunFrames` | How long a blocked attack holds the defender in guard |
| `guard.chargedRecoveryFrames` | Extra recovery for the attacker when a fully charged attack is blocked |
| `guard.push` | How far a blocked attack pushes the defender |
| `grab.startupFrames`, `grab.activeFrames`, `grab.recoveryFrames` | Length of each part of a grab; recovery also follows a push |
| `grab.reach` | How far a grab extends from the front of the grabber |
| `grab.grappleFrames` | How long the grappling player has to choose before being reversed |
| `grab.breakFrames`, `grab.breakPush` | After a swap or clashing grabs: how long both are pushed apart, and how far |
| `grab.pushDistance` | How far a grapple push sends a target with no knockback built up |
| `grab.knockbackGain` | How much further each push makes later hits and pushes send them |
| `round.startDistance` | Distance between the characters' centres at the start of a round |
| `round.endPauseFrames` | How long play freezes after a round ends |

Decimals and comments are allowed. Numbers are converted to fixed-point exactly, never through
`float`. A missing, misspelt or out-of-range field stops the game at startup with an error
that says what is wrong. On a reload, the error is shown on screen and the match carries on with
the old values.

To add a setting, add it to the matching record in `GameConfig.cs`, to `Validate` if it has a
valid range, and to `settings.json`.

## Building and running

Requires the .NET 10 SDK. NuGet packages and the MonoGame content tools are restored
automatically on build.

```
dotnet run
```

Content (fonts, textures) is built through the MonoGame content pipeline from
`Content/Content.mgcb`. The font is ProggyCleanTT, which isn't in the repository: install it
on your system before building. `Content/font.otf` is a different font and isn't used.

## Project layout

| Path | Contents |
|---|---|
| `Program.cs` | Entry point |
| `Game1.cs` | MonoGame game class (setup, update, draw, on-screen text) |
| `settings.json` | The values a match is played with |
| `GameConfig.cs` | The settings and their valid ranges |
| `SettingsFile.cs` | Finds and reads `settings.json` |
| `GameState.cs` | Everything that changes during a match, as a value: `GameState`, `Character` and the `Buttons` a player holds |
| `CharacterStates.cs` | What each character state does and can change into |
| `PlayerKeys.cs` | Keyboard layouts, and turning keys into `Buttons` |
| `SimpleAi.cs` | Rudimentary AI; returns buttons like a player |
| `Simulation.cs` | The game rules: the starting state and `Step` |
| `DebugRenderer.cs` | Draws the arena and characters as rectangles using a 1x1 texture |
| `Camera.cs` | Fixed view that zooms to fit the arena |
| `Mathematics/` | `FixVector2` (fixed-point 2D vector) and `FixedMathUtil` (constants, angle wrapping) |
| `Content/` | Font and texture sources for the content pipeline |

See `TODO.md` for what's planned next.
