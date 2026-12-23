# Module 51 — Joker effects

**Assembly:** `GateRush.Runtime` (with `GateRush.UI`, `GateRush.UI.Editor` and
`GateRush.Editor` where the bar, the art and the captures need it)
**Depends on:** Modules 25, 33, 34, 47 and 50
**Phase:** After release

---

## Responsibility

What the player sees and hears between using a Rocket or a Broom and the board
showing its result: the Rocket flies from its button to the block and explodes
on it; the Broom sweeps once across the board and the blocks of its colour
break as it passes.

It does not change what a joker does, what it costs, when it is spent or saved,
which blocks it can hit, the Clock, or the drawing of blocks, gates and
mechanics.

---

## Design decisions (owner)

### The rules run first (D85)

- The order of Module 34 stays: check, spend, apply, save, then present. The
  effect only delays when the board shows a result that is already decided, so
  leaving, reloading or an error during the flight can lose or double nothing.
- The effect is a new first stage of `BoardView.Present`, the **approach**,
  before the leave stage. A move has no approach. `IsBusy` holds through it, so
  no block can be grabbed and no second joker can be used on the board.
- The button's count and the gold change at once, as today.

### The countdown stands still

- From the moment a Rocket or a Broom is used until its last block is hit, the
  countdown does not run and does not tick. It goes on from the same remaining
  time.
- This is read each frame from the board, not a stop that something must undo,
  so nothing that interrupts the effect can leave the countdown standing.
- When a hit block carries a time bonus, the countdown takes the seconds when
  the joker is applied, but the timer, its "+N s" and the sound wait for that
  block's hit.
- The Clock's use, a confirmation and an overlay keep their own rules. The
  effect goes on playing under an overlay opened during it.

### The Rocket

- It leaves the centre of the Rocket's button and flies to the centre of the
  cell the player tapped, in about 0.5 s, on a light curve, starting slow and
  arriving fast. Its nose always points the way it flies; the painted icon
  points up and to the right, so that angle is configured once.
- It grows a little as it leaves and is drawn over the board and under the
  interface.
- Behind it a short trail: flame close to it, small puffs that fade.
- On impact, in this order and all short: the rocket is gone, a white flash, a
  ring that opens and fades, and the clear itself. A block destroyed by a
  Rocket breaks as in Module 47 but more strongly: more cubes, flying farther,
  within a cap of its own. The board's drawing shakes once by a few hundredths
  of a cell and comes to rest exactly where it was; the camera, the interface
  and the grid that input reads do not move.

### The Broom

- It enters from the left of the board, crosses it once in about 0.8 s with a
  few brushing strokes, leaves on the right and fades. A soft light band as
  high as the board moves with it, so it is clear that it reaches every row.
- A block of the swept colour is hit when the broom passes the centre of its
  footprint. All other timing follows from that: blocks break one after
  another from left to right, and two in the same column break together.
- The caps of Module 47 for one joker still hold for the whole sweep.
- The board is free again once the arrive stage has ended, also while the broom
  is still leaving.
- No shake and no ring: the Broom is the light one of the two.

### What a hit shows

- The same rules as today, only later. A destroyed block breaks apart. A
  layered block peels to its next colour. A frozen block only has its ice
  burst, and stays drawn in ice until the arrive stage: neither effect may show
  a colour the player could not see (M3, D13).
- The arrive stage (thaws, locks, shutters, spawns, badges) starts after the
  last hit, once for the whole joker.
- When the joker solves the level, the result panel still waits for the last
  block.

### Interruptions

- Restart, a level change, a rebuild, disable and destroy end the effect at
  once: every piece goes back to its pool, the board is at rest and drawn from
  the new state, and no sound or hit comes later.

### Cost (D81)

- Pooled sprites and tweens only: no particle system, no new material, no
  render texture, nothing created or destroyed per use, no allocation per
  frame.
- The rocket and the broom are the icons of `JokerIcons`. The ring, the flame,
  the puff and the Broom's light band are small generated sprites, each its own
  texture as the board's other art is.

### Sound and haptics

| Cue | When |
|---|---|
| RocketLaunch | The Rocket leaves its button |
| RocketImpact | The Rocket hits; in place of Exit |
| BroomSweep | The Broom starts across the board |

- The new cues are added at the end of `SoundCue`: its values are saved in the
  sound config.
- A Broom's blocks play Exit or Peel as they are hit, within the sound
  player's repeat limit. Ice and the arrive stage sound as today.
- A Rocket's impact gives the exit's pulse, once.
- The three clips were made for the game: `rocket_launch.wav`,
  `rocket_impact.wav` and `broom_sweep.wav` in `Assets/Audio/Sfx/`.

### Values

Every duration, distance, size, count and ease is in `RuntimeConfig` with a
problem check, and the volumes are in the sound config.

---

## Left to you

- The class that works out the flight and the sweep, as long as it is plain
  arithmetic with Edit Mode tests: position, angle and hit times from start,
  target and progress.
- How `ILevelUi` gives the centre of a joker's button, and how it becomes a
  point on the board.
- The curve's side and height, the strokes' shape, the trail's spacing.

---

## Tests

- The flight starts at the button's point and ends at the tapped cell's centre;
  the angle follows the path at the start, the middle and the end.
- The sweep hits blocks in the order of their centres from left to right, same
  column at the same time, all within the sweep's length.
- The state, the save and the joker's count have already changed while the
  effect is playing.
- The countdown shows the same remaining time before the use and after the last
  hit, and runs again after it; also when a restart interrupts the effect.
- The board is busy from the use to the end of the arrive stage.
- A frozen block shows no colour at any hit.
- A rebuild during the approach leaves no piece, no shake offset, no pending
  hit and no pending sound.
- After any number of uses the pool holds as many pieces as after the first.
