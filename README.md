# Skgo

A one-on-one 2D fighting game and its engine, built with MonoGame on .NET 10. Two characters try
to knock each other out of the arena, or pin each other in a grapple.

This README starts with how to play, then covers tuning, and ends with how the code works.

1. [Controls](#controls)
2. [Modes](#modes)
3. [Running the game](#running-the-game)
4. [How a round works](#how-a-round-works)
5. [Movement](#movement)
6. [Combat](#combat)
7. [Grappling](#grappling)
8. [Weight](#weight)
9. [Playing alone and debugging](#playing-alone-and-debugging)
10. [Settings](#settings)
11. [How the code works](#how-the-code-works)
12. [Not built yet](#not-built-yet)

## Controls

| Action | Player 1 | Player 2 |
|---|---|---|
| Move left / right | A / D | J / L |
| Dash left / right | double-tap A / D | double-tap J / L |
| Guard | Z | B |
| Attack (hold to charge) | X | N |
| Grab | C | M |

During a grapple, the player in control chooses with the same keys:

| Choice | Press |
|---|---|
| Push | Toward the opponent |
| Swap | Away from the opponent |
| Pin | Grab |
| Stop the point in the timing challenge | Attack |

The other player braces for push, swap or pin with the same keys.

| Global | Key |
|---|---|
| Choose in a menu | Up / Down (or W / S) and Enter |
| Back to the menu; quits from the menu | Esc |
| Reload settings and restart the match | Space |

| Practice only | Key |
|---|---|
| Switch P2 between keyboard and AI | Tab |
| Debug: swap the players' sides | F1 |
| Debug: raise P1's / P2's knockback value | hold F2 / F3 |
| Debug: swing every sprite part around its pivot | F4 |

## Modes

- **Vs. CPU:** P2 is the AI. The first to win `round.winsNeeded` rounds wins the match, followed by
  a choice of rematch or menu.
- **Practice:** nobody plays P2, unless someone uses their keys or Tab switches the AI on. Rounds
  are endless and not counted.

## Running the game

You need the .NET 10 SDK, and the ProggyCleanTT font installed on your system, because it isn't in
the repository. NuGet packages and the MonoGame content tools are restored automatically.

```
dotnet run
```

## How a round works

There are two ways to win a round:

- **Ring-out:** the opponent's centre passes an edge of the arena. Being knocked back can
  cause it, and so can failing a grapple near your own edge. Walking, dashing, lunging and being
  shoved all stop at the edge. If both characters go
  out on the same frame, the round is a draw.
- **Pin:** a choice in a [grapple](#grappling).

The result is shown and the controls are disabled briefly, then a new round starts. The first
player to win `round.winsNeeded` rounds wins the match, and a draw counts for nobody. After the last
round the controls stay disabled until a rematch. Everything keeps
moving meanwhile, so slides and attacks play out, but nothing can change the result.

**Stakes rise instead of a timer running down.** A round normally has no time limit, and there is
no health bar. Each character has a knockback value that builds up when they are hit or pushed
from a grapple. The higher it is, the further the next one sends them, so every exchange makes the
next more dangerous and rounds move toward an ending without a clock. It resets each round.

## Movement

Everything happens on the ground: there is no jumping or crouching, and none is planned.
Characters always face each other, and either can be on either side.

- **Walking** is toward or away from the opponent.
- **Dashing** covers a fixed distance quickly. It starts on the second press of a double tap and
  can't be cancelled, and the character can be hit or grabbed throughout. Every dash, in either
  direction, ends with recovery frames of standing still, so it can't lead straight into a guard.
  Holding guard takes priority over dashing.
- **Shoving:** characters can't overlap. Walking or dashing into someone pushes both back equally,
  so a standing opponent is pushed at half speed. At an edge, whoever is against it stays put.
  Someone being knocked back can't be shoved, so running into them never carries them further.

## Combat

Combat is rock-paper-scissors:

| Move | Beats | Because |
|---|---|---|
| Attack | Grab | An attack can't be grabbed until it is recovering |
| Guard | Attack | It blocks, and the defender recovers first |
| Grab | Guard | It ignores guard |

### Attack

An attack has startup, active and recovery frames, and lands at most once. It carries the attacker
forward while active, even on a miss, so its real range is its reach plus that lunge.

A hit interrupts the target, slides them back and leaves them unable to act during hitstun. If both
attacks land on the same frame, both characters are hit.

**Charging:** holding attack pauses it at the end of its startup until the button is released or it
is fully charged. Knockback, lunge and recovery all grow with the charge, and the
recovery is the same whether the attack hits, misses or is blocked. Being hit loses the charge. A charging
character can't be grabbed, so the answer is to guard.

### Guard

Guard works from the first frame it is held, but the character can't walk while guarding. A blocked
attack pushes the defender back slightly and holds them in guard for a moment. It doesn't raise
their knockback value or push them out of the arena.

The defender recovers before the attacker, which leaves time to hit back up close. Charged attacks
recover more slowly, so blocking one leaves more time.

### Grab

A grab is short and slow, and leaves the character open on a miss. If it connects, it pulls the
target in and starts a grapple. It can't catch anyone who is stunned. If both grabs connect on the
same frame, both characters are pushed apart.

## Grappling

A grapple holds both characters in place, and has two parts.

**1. Choose.** The grappling player has a set time to choose. They can change their mind until
shortly before it runs out, when the choice locks:

| Choice | Outcome if it succeeds | Difficulty |
|---|---|---|
| Push | Knocks the opponent straight back like a hit; can ring them out | Normal |
| Swap | Trades places with the opponent, then both are pushed apart, neither ahead | Normal |
| Pin | Wins the round | Very hard below 50% knockback, then fair |

**Bracing (prototype, on by default):** meanwhile, the grappled player can guess the choice. They
can change their mind until the time runs out, which is slightly after the choice locks. If they are right, the point moves about a third
faster. A wrong guess costs nothing. The grappling player's choice is visible but the brace stays
hidden until the bar appears, so showing one choice and switching late is a bluff. The lock
gives the grappled player a brief chance to answer it. Nothing chosen by then counts as no choice.

**2. Stop the point.** A bar appears with a point sweeping back and forth. Pressing attack stops it.
Stopping it in the green zone carries out the choice.

- The point slows down as the opponent's knockback value rises. A pin is the exception: it is
  very fast until they are near 50%, and only slows from there. A heavier opponent's knockback counts for less.
- The zone is the same size for every choice, but in a different place each time.
- The point always crosses the bar the same number of times, so faster choices also give less time.
- There is only one try. Missing, or never stopping the point, fails.

**A push keeps your turn.** You follow the opponent a short way and can act slightly before them.
Your attack beats theirs, but they still have time to guard it. The follow is always the same
distance, so it keeps you close early in the round, but not once their knockback value sends them
further.

**Failing reverses the grapple,** and so does making no choice. The opponent becomes the
grappling player, with the full time to choose. A grapple can be reversed twice in a row; the next
failure pushes both apart instead, so a grapple always ends.

**Prototype, on by default:** with `grab.failShifts` on, a failure also slides both characters a
short way toward the side of whoever failed. If that takes the player who failed past the edge, they
are rung out. This makes grappling with your back to the edge risky.

Only new presses count in both parts, so a button still held from before does nothing. The current
choice is shown above the grappling character. This is debug text, and the final game needs a clear
visual indicator instead.

**Prototype, off by default:** with `dash.startsGrapple` on, touching the opponent during a dash
toward them also starts a grapple, by the same rules as a grab.

## Weight

Each character has a weight, where 1 is normal. More weight means:

- slower walking and dashing
- less distance when knocked back
- stronger hits and grapple pushes, both in distance and in the knockback value they build up

Weight will represent progression later, so **heavier must always be better overall.** When tuning,
keep the slowdown small next to the gains. Lunges and the push from a blocked attack ignore weight.

## Playing alone and debugging

**The AI** plays P2 in Vs. CPU, and in Practice when switched on with Tab. It is a sparring partner for prototyping, not a
serious opponent. It approaches, attacks, charges, guards, backs off and grabs at random, but:

- The more you attack, the more it guards. This fades when you stop, so mix in grabs.
- After blocking or seeing you miss nearby, it usually hits back while you recover. If a blocked
  charge gives it enough time, it charges its own attack or grabs.
- It sometimes guards when it sees a charge, and after being hit. `GuardScale` in `SimpleAi.cs` sets how
  often it guards overall.

In a grapple it pushes half the time and otherwise swaps or pins, sometimes switching at the last
moment. When grappled it usually braces for the choice it sees. On the bar it aims for the middle of the
zone but can be a few frames off.

**The debug view** draws characters as rectangles:

| Shown as | Meaning |
|---|---|
| Darker colour | Guarding |
| Orange bar | Attack charging |
| Yellow bar | Attack that can hit |
| Magenta bar | Grab that can connect |
| Shaking | Hit, blocking an attack or in a grapple; the crosshair stays still to mark the real position |
| 3/4 as short | Unable to be grabbed, as when attacking, in guardstun or hitstun

At the bottom of the screen, each player's knockback value is shown as a percentage and a bar, P1 on
the left and P2 on the right. 100% means the value alone would send them from the centre of the
arena out of it. A heavier character's rises more slowly, because they are sent less far. The white
line marks where pinning them becomes a fair attempt.

The text in the corner shows each player's side, state, knockback value and weight.

## Settings

All the values a match is played with are in `settings.json`. Edit it while playing and press Space
to restart the match with the new values. If the file has a mistake, the error is shown on screen
and the match carries on with the old values. If there is a mistake when a match is
started from the menu, the error is shown there instead.

Distances are in pixels, speeds in pixels per frame and times in frames, at 60 per second. Decimals
and comments are allowed.

### Ground rules

What the values are meant to achieve. Tune toward these, and change a rule before breaking it.
Knockback percentages are the ones on screen.

| Rule | Set by |
|---|---|
| A pin becomes a fair attempt when the opponent is at about 50% knockback. Below that it generally fails | `timing.pinThreshold` for where, `timing.pinSweepFrames` for how fair |

To judge a timing challenge, work out how many frames the point spends in the zone per crossing:
crossing time × `timing.zone`. One frame is mostly luck, and three is a fair test.

### Arena, characters and rounds

| Field | Meaning |
|---|---|
| `arena.width` | Arena width; at least `round.startDistance` + `character.width` |
| `character.width`, `character.height` | Size of both characters |
| `character.walkSpeed` | Walk speed, toward and away |
| `round.startDistance` | Distance between the characters' centres at the start of a round |
| `round.endPauseFrames` | How long the controls are disabled after a round ends, before the next one starts |
| `round.winsNeeded` | Rounds a player must win to win the match; 0 is endless |

### Weight

| Field | Meaning |
|---|---|
| `weight.p1`, `weight.p2` | Each player's weight; 1 is normal |
| `weight.speedPenalty` | How strongly weight slows walking and dashing, 0 to 1 |
| `weight.knockbackResistance` | How strongly weight shortens knockback taken, 0 to 1 |
| `weight.power` | How strongly weight strengthens hits and grapple pushes, 0 to 1 |

### Dash

| Field | Meaning |
|---|---|
| `dash.doubleTapFrames` | Longest gap between the two presses of a double tap |
| `dash.frames` | How long a dash moves for |
| `dash.recoveryFrames` | How long the character then stands still, unable to act or guard |
| `dash.towardDistance`, `dash.awayDistance` | How far a dash goes in each direction |
| `dash.startsGrapple` | Prototype: `true` if dashing into the opponent starts a grapple |

### Attack

| Field | Meaning |
|---|---|
| `attack.startupFrames`, `attack.activeFrames`, `attack.recoveryFrames` | Length of each part of an uncharged attack |
| `attack.chargedRecoveryFrames` | Recovery at full charge |
| `attack.reach` | How far an attack extends from the front of the attacker |
| `attack.lunge`, `attack.chargedLunge` | How far it carries the attacker forward, uncharged and at full charge |
| `attack.maxChargeFrames` | Longest an attack can be charged; 0 turns charging off |
| `attack.knockback`, `attack.chargedKnockback` | How far a hit sends a target with no knockback built up, uncharged and at full charge |
| `attack.knockbackGain` | How much each hit adds to the target's knockback value |
| `attack.hitstunFrames` | How long a hit or grapple-pushed target can't act. Keep it short enough that a hit on the last active frame leaves the attacker no more than `attack.startupFrames` ahead, or attacks chain into guaranteed combos |

### Guard

| Field | Meaning |
|---|---|
| `guard.stunFrames` | How long a blocked attack holds the defender in guard |
| `guard.push` | How far a blocked attack pushes the defender |

### Grab and grapple

| Field | Meaning |
|---|---|
| `grab.startupFrames`, `grab.activeFrames`, `grab.recoveryFrames` | Length of each part of a grab |
| `grab.reach` | How far a grab extends from the front of the grabber |
| `grab.grappleFrames` | How long the grappling player has to choose |
| `grab.choiceLockFrames` | How long before the time runs out the choice locks; the longer it is, the easier the choice is to brace for |
| `grab.maxReversals` | How many times in a row a grapple can be reversed before a failure breaks both apart |
| `grab.failShifts` | Prototype: `true` if a failed grapple shifts both characters toward the side of whoever failed |
| `grab.failShiftDistance`, `grab.failShiftFrames` | How far they shift, and how long it takes |
| `grab.pushDistance` | How far a push sends a target with no knockback built up |
| `grab.pushFollow` | How far the grappling player follows a pushed opponent |
| `grab.pushRecoveryFrames` | How long until they can act after a push; the smaller it is next to `attack.hitstunFrames`, the bigger their advantage |
| `grab.knockbackGain` | How much each push adds to the target's knockback value |
| `grab.breakFrames`, `grab.breakPush` | After a swap, too many reversals or clashing grabs: how long both are pushed apart, and how far |

### Timing challenge

| Field | Meaning |
|---|---|
| `timing.zone` | Size of the zone, as a fraction of the bar |
| `timing.pushSweepFrames`, `timing.swapSweepFrames`, `timing.pinSweepFrames` | How long the point takes to cross the bar once for each choice; lower is harder. Push and swap are against an opponent with no knockback, pin against one at `timing.pinThreshold` |
| `timing.pinThreshold` | The opponent's knockback from which a pin is a fair attempt, where 1 is 100%. Below it the point speeds up sharply |
| `timing.sweepFramesPerKnockback` | How much each point of the opponent's knockback value adds to that; for a pin, each point past the threshold |
| `timing.maxSweepFrames` | The slowest it can get |
| `timing.bracing` | Prototype: `true` if the grappled player can brace for a choice |
| `timing.bracedSweepFactor` | A right brace multiplies the crossing time by this; lower is harder. No crossing is ever shorter than 1 / `timing.zone` frames, or the point could skip the zone |
| `timing.sweeps` | How many times the point crosses the bar before the attempt fails |
| `timing.stopFrames` | How long the stopped point is shown before the result |

## How the code works

### Principles

- **The rules are one pure function.** `Simulation.Step(config, state, input1, input2)` returns the
  next state, and reads and changes nothing else. This is for rollback netcode, which keeps old
  states and steps them again with corrected inputs. Drawing, input and the AI may read the state
  but never change it. The debug keys F1 to F3 are the exception.
- **The state is plain data.** `GameState` and everything in it are structs with no references, so
  assigning one copies all of it. Don't store anything that can be worked out, such as whether an
  attack is active or which side a player is on.
- **Character states aren't objects.** A `Character` stores which state it is in and for how many
  frames. What each state does is in static functions in `CharacterStates`.
- **Config is separate from state.** Values fixed for a whole match are in `GameConfig`, which is
  immutable. It isn't part of a saved state, so both sides of an online match, or a replay and its
  recording, must use the same config.
- **The simulation uses fixed-point numbers,** never `float`, so the same inputs give the same
  result on every machine. Settings are converted exactly. Convert to `int` or `float` only to draw.
- **The simulation only knows toward and away.** `PlayerKeys` translates left and right by which
  side the player is on. When characters swap sides, their recorded directions are flipped too, so
  a held key keeps its direction on screen.
- **The AI only presses buttons.** It returns the buttons to hold, so the simulation can't tell it
  from a person.
- **Coordinates:** +X is right and +Y is down. The origin is the centre of the arena floor, and a
  character's `Position` is the bottom centre of their rectangle.

### Adding a setting

Add it to the matching record in `GameConfig.cs`, to `Validate` if it has a valid range, and to
`settings.json`. A missing, misspelt or out-of-range field is reported as an error.

### Files

| Path | Contents |
|---|---|
| **Simulation** | |
| `Simulation.cs` | The game rules: the starting state and `Step`. Grapples are in `UpdateGrapple` |
| `GrappleTiming.cs` | The timing challenge: where the point and the zone are |
| `CharacterStates.cs` | What each character state does and can change into |
| `GameState.cs` | Everything that changes during a match, and the `Buttons` a player holds |
| `GameConfig.cs` | The settings and their valid ranges |
| `Mathematics/` | `FixVector2` (fixed-point 2D vector) and `FixedMathUtil` |
| **Input** | |
| `PlayerKeys.cs` | Keyboard layouts, and turning keys into `Buttons` |
| `SimpleAi.cs` | The AI |
| `settings.json` | The values a match is played with |
| `SettingsFile.cs` | Finds and reads `settings.json`: the project's own when run from its build folder, otherwise the copy next to the executable |
| **Drawing and setup** | |
| `Program.cs` | Entry point |
| `Match.cs` | One match being played: its config, state and who controls each player. Started with `MatchOptions` |
| `Game1.cs` | MonoGame game class: the window, loading assets, and running the current screen |
| `Screens.cs` | `IScreen`, which every screen implements, and the input and assets they are given |
| `Menu/` | `MenuScreen` (the main menu) and `MenuList` (the list of choices that menus use) |
| `MatchScreen.cs` | Plays a `Match` in one of the modes, and draws it with its on-screen text |
| `AnimationController.cs` | Chooses each character's pose from the state, and draws them over the debug shapes |
| `Puppet.cs` | A character made of separate images: the parts, their pivots and drawing order |
| `DebugRenderer.cs` | Draws the arena and characters as rectangles |
| `Camera.cs` | Fixed view that zooms to fit the arena |
| `Content/` | Font and texture sources, built through `Content/Content.mgcb` |

## Not built yet

- Anything for the grappled player to do during a grapple
- A proper visual indicator for the current grapple choice
- Saving and loading snapshots, planned for F5 and F9
- Rollback netcode
- Progression through weight
