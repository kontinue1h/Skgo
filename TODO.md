# TODO

Three major items, broken into small tasks in rough order. All three read the game state and never
change it, except for loading snapshots. Rules they share:

- Anything that can be worked out from the state (`State`, `StateFrame`, positions) isn't stored.
- Rollback can replace recent states with corrected ones. Animation and sound have to cope with
  the state jumping, not only with it moving on by one frame.

## 1. Animation controller

Draws characters as sprites made of separate parts (head, body, legs and so on), chosen from the
game state.

### Groundwork
- [ ] Move character drawing out of `MatchScreen` behind one call, so rectangles and sprites can be swapped
- [ ] Add a key to show the debug rectangles over the sprites, for checking reach and position
- [x] Decide the list of parts, their draw order, and which part each one is attached to. Head, torso,
      and arms and legs in one piece: most poses will need limbs redrawn at a new angle anyway, so
      elbows and knees aren't worth it
- [ ] Let a pose swap a part's image for a redrawn one, with its own pivot
- [ ] Decide the art scale: sprite pixels compared with `character.width` and `character.height`

### Data
- [ ] Define a part: texture region, pivot point, and attachment point on its parent
- [ ] Define a pose: offset, rotation and sprite for each part
- [ ] Define a clip: poses with frame times, and whether it loops
- [ ] Load clips from a file, and reload them with Space like `settings.json`
- [ ] Make placeholder art: one plain shape per part

### Controller
- [ ] Choose the clip from `CharacterState`, and the pose from `StateFrame`
- [x] Fit clips to the lengths in the settings, so tuning attack startup doesn't break the animation
- [x] Hold the wind-up pose while an attack charges, using `AttackCharge`
- [x] Mirror the whole character by which side it is on
- [x] Blend briefly between clips. This needs memory of the last pose, so keep it in the drawing code only
- [ ] Let parts act separately, such as legs walking while the body is hit

### Clips
- [ ] Idle, walk toward and away
- [ ] Dash toward and away, with recovery
- [x] Attack: startup, charge, active, recovery
- [x] Guard and guard stun
- [ ] Hitstun
- [ ] Grab: startup, active, miss
- [ ] Grapple, for both characters: holding, held, timing challenge, push and follow, swap, pin, break
- [ ] Ring-out, win and lose
- [ ] Move the hit and grapple shaking over from `DebugRenderer.Tremor`

## 2. Rollback netcode

`Simulation.Step` is already pure and `GameState` copies by assignment. What's left is everything
around them.

### Snapshots
- [ ] Save with F5 and load with F9 in Practice, keeping one snapshot in memory
- [ ] Decide what loading does to the AI: its plan and random numbers aren't in `GameState`
- [ ] Write a `GameState` to bytes and read it back exactly
- [ ] Add a checksum of a `GameState`, for comparing two machines
- [ ] Add a checksum of a `GameConfig`, because both sides must play with the same settings

### Inputs
- [ ] Send left and right instead of toward and away, and translate them inside each step. Toward
      depends on the side the player is on, and a rollback can change that after the key was read
- [ ] Separate reading the keyboard from stepping in `Match`, so inputs can come from anywhere
- [ ] Keep a history of both players' inputs by frame
- [ ] Record a match's inputs and play them back, for reproducing bugs

### Rollback, on one machine
- [ ] Keep the last several states in a ring buffer
- [ ] Predict a missing input by repeating that player's last one
- [ ] When the real input differs, load the state before it and step forward again
- [ ] Sync test: roll back and replay every frame, and compare checksums
- [ ] Fake a delayed opponent in Practice, with adjustable delay and loss
- [ ] Add input delay as a setting, and limit how far ahead of the opponent the game can run
- [ ] Measure the time taken to replay the longest rollback, which must fit in one frame

### Online
- [ ] Choose a transport, such as plain UDP or a library
- [ ] Send inputs with several recent frames repeated, so one lost packet doesn't matter
- [ ] Connect two players directly by address: agree on sides, settings checksum and start frame
- [ ] Keep the two games at the same speed when one runs ahead
- [ ] Compare checksums during play, and stop with a message if they differ
- [ ] Handle disconnects, quitting and rematches
- [ ] Add Online to the main menu, with host and join screens

## 3. Sound controller

Plays sounds by watching the game state change.

### Groundwork
- [ ] Add one placeholder sound to `Content.mgcb` and play it
- [ ] Add volume and mute settings, kept apart from `settings.json` match values
- [ ] Load sounds by name, so a missing file is silent instead of a crash

### Finding events
- [ ] Compare the previous and current state to find what just happened, such as a state being entered
- [ ] Tell a hit from a block, and a light hit from a charged one
- [ ] Test the events by running recorded inputs, without playing any audio

### Playing
- [ ] Vary pitch slightly, and limit how many copies of a sound play at once
- [ ] Pan by the character's position in the arena
- [ ] Start and stop looping sounds, such as charging
- [ ] With rollback, don't play a sound again when its frame is replayed
- [ ] With rollback, decide what happens to a sound whose event turned out not to happen

### Sounds
- [ ] Footsteps and dash
- [ ] Attack swing, charging, fully charged
- [ ] Hit, stronger with more knockback, and block
- [ ] Grab, grapple start, choice locked, right brace
- [ ] Timing challenge: point stopped, success, failure
- [ ] Push, swap, pin, break
- [ ] Ring-out, round start, round end, match won
- [ ] Menu move and choose
- [ ] Music, for the menu and the match

## Order

Snapshots and the input changes come first: they are small, and practice, replays and sound tests
all use them. Animation and sound can then go in either order. Going online comes last.
