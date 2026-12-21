# Sgg

An engine for a one-on-one 3D fighting game, built with MonoGame on .NET 10.

## What it is

Sgg is the **simulation** at the core of a 3D fighter: the rules that decide where each
character is, what they are doing, and whether an attack lands. It is not a renderer.

Characters are circles on a flat 2D plane, and every move is a state that runs for a set
number of frames. The 3D look (models, animations, camera, effects) will be added on top
of this later, driven by the simulation's state. Animations will show what the simulation
has already decided; they will never change the outcome.

What's on screen today is a debug view: circles for characters, a line for facing, a line
for attacks, a text readout, and each player's input history.

## Design

### Simulation and game state

The game rules are one pure function, `Simulation.Step(state, input1, input2)`. It takes the
whole game state and the buttons each player holds this frame, and returns the next state.
It reads nothing else and changes nothing else.

`GameState` holds everything the simulation needs as a plain value: both characters (position,
facing, current state and its frame, input history), the match phase, and the tuning data.
Copying it is a complete snapshot. Keep old states and step them again to roll back or replay.

To store a state or send it elsewhere, `Snapshot.Save` turns it into bytes (about 400) and
`Snapshot.Load` turns them back. The format is versioned binary and includes the tuning data
the match was played with, so a snapshot loads on its own and restores bit-for-bit. In game,
F5 saves to `Snapshots/quicksave.bin` and F9 loads it, along with the AI's progress so it
carries on the same way.

`Checksum.Of(state)` gives a 64-bit fingerprint of a state (FNV-1a over its snapshot bytes),
the same on every machine and every run. Peers, or a replay and its recording, compare
checksums each frame; `DesyncDetector` records both sides by frame and reports the first one
that differs. Until there's netcode, the game runs a second "shadow" copy of the simulation
with the same inputs as a stand-in peer. The HUD shows the checksum and turns red with the
frame number if the two ever disagree, which would mean something in the simulation isn't
deterministic.

Rendering, input devices and the AI only read the state; none of them can change it.

### Deterministic, fixed-point simulation

- Runs at a fixed 60 frames per second. All timing is counted in frames, never seconds.
- Game logic uses fixed-point numbers (`Fixed64` from FixedMathSharp), never `float`, so
  the same inputs always produce exactly the same result on every machine. This is the
  basis for replays and rollback netcode.
- Floats only appear when the simulation's state is turned into something to draw.

### Characters don't always face each other

Each character has its own facing angle, and it does **not** stay locked onto the
opponent. A character can end up side-on or turned away during play. Attacks go out along
the attacker's facing, so position and facing both matter: an attack thrown while side-on
can miss an opponent standing right next to you.

Facing changes only at specific moments:

- Walking or dashing turns the character toward the opponent.
- Landing a hit turns the attacker to face the target squarely.
- Standing still, attacking and being hit leave facing as it is.

### Grounded only: no jumping or crouching

Everything happens on the ground plane. There are no jump or crouch states, and there
won't be. Movement is about spacing and angles: walking toward or away from the opponent
and sidestepping around them.

### Movement

- All movement is relative to the opponent. Forward and back change the distance;
  sidestepping circles around them.
- **Dash**: a short, fast burst that can't be cancelled.
  - Forward or back: **double-tap** toward or away. The dash starts on the second press.
  - Sidestep: **tap** a sidestep direction (press and release quickly).
  - Holding a direction walks instead.

### Combat

- An attack has startup, active and recovery frames. While it's active, a straight line runs
  from the attacker's centre along their facing; if it touches the opponent's circle, they're hit.
- An attack lands at most once. Both players' attacks are checked against the same
  positions before either is applied, so neither player gets priority and attacks can trade.
- A hit puts the target in hitstun and knocks them back, and turns the attacker to face them.
- Attacks can be charged. Holding attack past the end of startup pauses the attack there
  (a red line grows in the debug view) until attack is released or the maximum charge is
  reached. Knockback scales with the charge, from light for a tap to heavy at full charge.
  A tap adds no frames, so an uncharged attack is as fast as ever.

### Tuning data

Gameplay values are read from JSON files in `Data/`:

| File | Contents |
|---|---|
| `match.json` | Arena centre and radius, how long the ring-out pause lasts, start positions |
| `character.json` | Size, walk speed, dash length and speed, and the hold and double-tap windows |
| `attack.json` | Startup, active and recovery frames, line length, and on hit: hitstun length and knockback; maximum charge frames and knockback at full charge |

Edit a file and press Space in game to reload them all; the match restarts with the new
values. The current values are shown in the debug readout. If a file has a mistake (a
missing or misspelt field, or a value out of range) its error is shown in red and that
file's previous values stay in use. Comments are allowed in the files.

The files are read from the project folder when you run with `dotnet run` or VS Code, so
edits apply without rebuilding. A copy is also placed next to the executable on build.
Numbers are converted to fixed-point exactly (never via float), so the simulation stays
deterministic.

### Input

Input has three layers:

1. **Devices** (`Input/`): the keyboard and the AI each report which of a character's five
   buttons (toward, away, sidestep clockwise, sidestep counter-clockwise, attack) are down
   this frame. Nothing more.
2. **Character input** (`Characters/Input/`): each character owns an input buffer that
   turns those raw buttons into an `InputFrame`. Its history is part of the character's
   state, so it resets with the match and can be saved with it.
3. **States** read the character's `InputFrame`.

The input buffer classifies every press, counted in frames:

- **Held**: down for 10 frames or more.
- **Tapped**: released before that. Known only on release.
- **Double-tapped**: pressed again within 12 frames of a tap's release. Reported on the
  second press.

Forward and back dashes use double taps; sidestep dashes use taps. The keyboard and the AI report the same raw buttons, so they produce
identical events.

### AI

A simple AI can play either character. It approaches, circles, waits and backs off at
random, and attacks only when its attack line would hit. It uses its own seeded random
generator, so the same seed always plays the same way.

### Arena

The arena is a circle. A character whose centre leaves it is out (ring-out): play freezes,
a message shows for about a second, then the match resets.

## Planned direction

Decided but not built yet. Details and open questions are in `TODO.md`.

- **Facing:** attacks and dashes will commit to their starting direction instead of tracking
  the opponent, and hits will be able to spin the target side-on or turn their back.
- **Defence:** a dedicated block button.
- **Winning:** by ring-out, or on time when the round timer runs out; matches are best of
  N rounds. There is no health bar.
- **Play modes:** local on one machine, online with rollback netcode, and against the AI.

## Controls

| Action | Player 1 | Player 2 |
|---|---|---|
| Toward / away | D / A | J / L |
| Sidestep | W / S | I / K |
| Dash forward / back | double-tap D / A | double-tap J / L |
| Dash sidestep | tap W / S | tap K / I |
| Attack | F | O |

| Global | Key |
|---|---|
| Reload `Data/*.json` and reset match | Space |
| Toggle P2 between keyboard and AI | Tab |
| Save / load snapshot | F5 / F9 |
| Zoom out / in | Q / E |
| Quit | Esc |

## Building and running

```
dotnet run
```

Content (fonts, textures) is built through the MonoGame content pipeline from
`Content/Content.mgcb`.

## Project layout

| Folder | Contents |
|---|---|
| `Characters/` | `Character` (one character's data), `Fighter` (its per-frame logic and movement), and the state behaviours (`States/`: idle, walk, dash, attack, hitstun) |
| `Characters/Input/` | `Buttons`, the `InputBuffer` and the `InputFrame` it produces. No MonoGame. |
| `Gameplay/` | `GameState` (the whole game as a value), `Simulation.Step` (the rules: phases, attack resolution, ring-out and reset), `Snapshot` (state to bytes and back), `Checksum` and `DesyncDetector` |
| `Physics/` | Circle pushing and attack-line hit tests |
| `Mathematics/` | Fixed-point vector and helpers |
| `Config/` | Shared parsing and validation for the JSON tuning files |
| `Data/` | The JSON tuning files |
| `Input/` | Devices: keyboard layouts and controller, and the AI. Each reports raw `Buttons`. |
| `Rendering/` | Camera, the debug renderer and the input history display |

See `TODO.md` for what's planned next.
