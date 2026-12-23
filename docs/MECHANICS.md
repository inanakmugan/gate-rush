# Game Mechanics — Normative Specification

This document defines game rules, not implementation. Where a rule is stated
here, it is authoritative; code that contradicts it is a bug.

## Vocabulary

| Term | Meaning |
|---|---|
| **Cell** | One grid square |
| **Block** | A rigid set of cells with one or more colours. Never rotates. |
| **Colour of a block** | Its outermost remaining colour |
| **Gate** | An opening on a board edge with a colour and a width |
| **Clear** | Removing a block's current colour |
| **Progress counters** | `TotalClearCount` plus per-colour clear counts |

> **A block's colour is its outermost remaining colour.** Gates, rockets, and
> brooms all match against that colour and no other. Colours beneath it are not
> addressable until they become outermost.

Most blocks carry exactly one colour, so clearing it removes the block. Layered
blocks are the uncommon case and require no special handling: clearing the outer
colour simply exposes the next one.

Every clear emits exactly one `ColorCleared` event, whether or not the block
survives it.

---

## M1 — Base mechanic

### Movement

Movement is **dragging, not teleporting**. The player grabs a block and carries
it with a finger; the block advances one cell at a time and stops when the way
is blocked. The rule layer records the *result* of that drag — where the block
started and where it ended.

- A block advances one cell at a time in the four cardinal directions, unless
  restricted (see M7).
- **A block may reach any position connected to its start by a path of such
  steps.** It is not limited to a straight line: it can turn corners. Every
  intermediate position must be fully legal — the block's whole footprint inside
  the grid, clear of static walls, other blocks, and closed shutter regions.
- This is why a block whose only free neighbour is diagonal cannot move there.
  There is no diagonal step; reaching a diagonal cell requires a free orthogonal
  route around. In play the intermediate steps pass instantly, so the motion
  reads as diagonal even though the rule is not.
- **Blocks never rotate.** A vertical 1×2 block is vertical for the whole level.
- Blocks occupy whole cells only; there are no intermediate positions. While
  dragged, a block is drawn floating between cells under the finger, but
  every position it passes is one a whole-cell block could occupy, and it
  settles into the nearest cell on release (D44).
- Corridors one cell wide therefore admit only blocks one cell thin in the
  relevant axis. This follows from the rules above; it is not a separate rule.

### Gates and exit compatibility

A block may exit through a gate when **all** of these hold:

1. The gate is open (see M2).
2. The gate's colour equals the block's current colour.
3. The block's footprint is flush against the gate's edge.
4. The block's **projection span** onto that edge is **less than or equal to**
   the gate's width. A small block may exit through a wide gate; a wide block
   may not exit through a narrow one.
5. The block's projected span lies **entirely within** the gate's opening —
   partial overlap does not qualify.

> Projection span = the extent of the block's footprint measured along the
> gate's edge. A vertical 1×2 block projects **1** onto the top and bottom edges
> and **2** onto the left and right edges. This is why orientation determines
> which gates a block can use.

For non-rectangular blocks (L shapes), the projection is of the **whole
footprint**, not only the cells touching the wall. An L block projecting 2 cells
requires a gate of width 2 or more, even if only one of its cells touches the
wall — the rest of the block would collide with the wall.

### Exit is move-triggered, never automatic

A block sitting against a compatible open gate does **not** exit on its own. The
player must deliberately push it into the gate.

Consequences:

- **A block may pass in front of a compatible gate without exiting.** Sliding
  past a gate on the way somewhere else is a legitimate manoeuvre.
- **Zero-distance moves are legal and essential.** A block already flush against
  a compatible open gate exits when the player pushes it toward that gate, even
  though it does not change position. Because levels start tightly packed, this
  is typically the *first move of the level*: the block that starts pre-aligned
  with its gate has nowhere to slide, and is cleared in place.
- **A push goes toward the gate.** A block flush against two edges, in a
  corner, clears only when pushed toward the edge that holds its usable
  gate; pushing it into the other edge does nothing (D43).
- **A gate that opens later needs no special rule.** The waiting block is
  cleared by an ordinary zero-distance move once the player pushes it.

`MoveGenerator` must emit zero-distance moves, and `InputController` must
recognise a drag whose direction is determined but whose distance is zero.

### Exit behaviour

On a successful exit the block **clears its colour and remains at the gate
mouth**. It does not return to its previous position and it does not pass
through.

Consequence: a block sitting in front of a gate **obstructs that gate** for
every other block. This is a genuine trap and a legitimate difficulty tool.

If the block had further colours beneath, it survives with the next colour
exposed. That colour never matches the gate it is parked at (see M4), so the
player must move it elsewhere — it is now blocking a gate it cannot use.

If the block had no further colours, it is destroyed and its cells become free.

### Static obstacles

Cells may be permanently blocked. They are part of `LevelContext` and never
change.

---

## M2 — Count-gated gates

A gate may carry a threshold N. It is closed and colourless (rendered frozen)
until `TotalClearCount >= N`, then opens permanently.

A closed gate rejects all exits.

---

## M3 — Count-gated blocks

A block may carry a threshold N. Until `TotalClearCount >= N` it is **frozen**:

- It cannot be moved by the player.
- Its colour is hidden from the player (visibility only — the solver sees it).
- It still occupies its cells and still obstructs other blocks.
- **Jokers can still target it.**

Once unfrozen it behaves as a normal block, permanently.

---

## M4 — Layered blocks

A block may carry a stack of colours. Only the outermost is the block's colour;
the rest are not addressable until exposed.

- Each exit clears exactly **one** colour.
- **Adjacent layers must differ.** A colour is never immediately beneath itself.
  This is a hard constraint on level data, not a runtime check.
- The player sees the outer colour and the one beneath it. If the stack is
  deeper than two, a numeral shows the remaining count.
- A block with a single colour is an ordinary block. Depth 1 is the default
  case, not a special case.

Every clear counts toward progress counters using **the colour that was
removed**, regardless of what lies beneath.

Because adjacent layers differ, a block parked at a gate can never be cleared
twice in place: the newly exposed colour cannot match the gate it is standing at.

**Level requirement.** Every colour in a block's stack must have a reachable,
compatible gate somewhere in the level. The editor warns when this fails.

---

## M5 — Shutters

A rectangular region may be covered by a shutter with a threshold N.

- While closed, blocks inside are unknown to the player and **unreachable**: no
  block may move into the region, and blocks inside cannot move or be targeted
  by jokers.
- A shutter is either **global** (opens at `TotalClearCount >= N`) or
  **colour-bound** (opens at `ClearCountByColour[c] >= N`).
- Opening is permanent.
- The region is authored fully packed with blocks, cell for cell — a shutter
  exists to hide and later reveal blocks, and an empty cell underneath hides
  nothing. The editor warns, but does not refuse to save, when a region has an
  uncovered cell.
- No move and no joker reaches a block under a closed shutter. A lock
  under one still opens when its keys complete, but the block stays
  unreachable until the shutter opens (M8).

Shutters are the only thing that makes a block untargetable by jokers.

---

## M6 — Generators

A generator sits on a board edge and pushes blocks inward — the inverse of a gate.

- Its output sequence is an **explicit, ordered array in level data**. Nothing is
  random at runtime.
- It spawns the next block when **every cell that block would occupy is empty**.
  If even one is occupied, nothing spawns and the generator waits.
- The player sees the next block's shape and colour before it arrives: the
  generator shows it on its own screen at all times, with the number of
  blocks still queued (D48). This is presentation only.
- While the player holds a block that stands on any of the next block's
  cells, the board also shows the next block's footprint on those cells,
  faintly and beneath the blocks (D53). This is presentation only.
- After its sequence is exhausted, the generator is destroyed.
- A level is not complete while any generator still has output pending.
- A generator spans one or two cells of its edge — the reference game never
  shows a wider one. A queued block's projection onto that edge (the same
  projection a gate measures) may not exceed the generator's width; its extent
  into the board is unconstrained. A block spawns flush against the
  generator's edge, aligned to its offset.
- Edge features never overlap. Two gates, two generators, or a gate and a
  generator on the same edge may sit side by side, but their spans are
  disjoint. An overlap is a level data error, not a warning.
- A generator whose cells are empty when the level starts spawns before the
  first move. A closed shutter over its cells does not stop it: spawning is
  not a move (D42).
- A block that spawns flush against a compatible gate is not cleared; like a
  block authored there, it waits for a push (D25).

---

## M7 — Axis-restricted blocks

A block may be restricted to horizontal-only or vertical-only movement, shown by
an arrow.

An axis restriction limits pushes as well as slides. A zero-distance move
(M1) pushes the block toward its gate, so an axis-restricted block can be
pushed in place only into a gate at one end of its axis. A block that
*arrives* flush and aligned with a compatible gate clears on that move
whatever edge the gate is on: a horizontal-only block sliding along the
bottom row into line with a bottom gate exits through it.

Design implication: every colour of such a block needs a compatible gate
it can arrive at — one at an end of its axis, or one on the edge its fixed
row or column touches. The editor warns when there is none.

---

## M8 — Locks and keys

A block may carry a **lock**; another block may carry a **key**. The player
pairs them by colour: **a lock is known by the colour of its locked block**,
and a key is marked with that colour, whatever colour the block carrying it
has (D47). A red locked block is opened by keys marked red, which may sit on
blocks of any colour.

- **One locked block per colour in a level.** Two locked blocks of the same
  colour would be unreadable — the player could not tell which one a red key
  opens. This counts every locked block the level will ever hold, including
  those under shutters and in elevator waves, not only the ones on the board
  at once.
- **The lock is on the outermost colour.** A locked block's colour, for
  pairing, is its outer colour at level start; a lock never sits on a colour
  beneath.
- A locked block cannot be moved by the player. Its colour and shape remain
  visible. It still obstructs.
- **Jokers can still target a locked block.**
- A lock may require more than one key; the required count is shown on the lock.
- When a key-carrying block is destroyed, its key is consumed.
- **Keys only unlock.** When the last required key is consumed, the lock
  opens and the block becomes movable. No key ever clears a colour; nothing
  in this game clears a block in place except jokers (D45).
- A lock opens the same way when its block is under a closed shutter or has
  not spawned yet — still in a generator's queue or a later elevator wave.
  The block is unlocked at once and becomes reachable when the shutter
  opens or it spawns (D45).
- A lock needs at least as many keys in the level as it requires. Fewer is
  a level data error: the lock could never open.

A lock is a single per-block flag, not a per-colour property. A newly exposed
colour is never locked.

---

## M9 — Elevators

An elevator occupies a rectangular region of arbitrary size.

- Its waves are **explicit, ordered arrays in level data**.
- The next wave arrives when the region contains **no blocks at all**.
- After its final wave is cleared, the elevator is destroyed.
- The player is not shown how many waves remain: the region shows lift
  doors, and a wave rises through them (D48).
- A level is not complete while any elevator still has waves pending.
- **Waves arrive fully packed.** The blocks in a wave tile the region exactly:
every cell covered once, no gaps, no overlaps. Shapes are unrestricted — L
shapes are common — so the tiling can be intricate, and the interlocking is
itself part of the puzzle. Placement is authored, since a region usually admits several tilings.
`SpawnedBlock` therefore needs a position relative to the region's `Min`
corner for elevator waves; generator output needs none, since its position
derives from edge and offset. The editor validates the tiling: total cell
count must equal the region's area, with no overlaps and nothing outside the
region.

Elevators may sit beneath shutters, and their waves may contain frozen or locked
blocks. No special handling is required: the fixpoint loop composes these.

An elevator whose region is empty when the level starts places its first wave
before the first move. A closed shutter does not hold a wave back: an empty
region under one receives its wave hidden, and the blocks stay unreachable
until the shutter opens (D42). "No blocks at all" means any living block — one
the player moved into the region holds the next wave back as surely as the
wave's own.


---

## M10 — Time-bonus blocks

A block may carry a bonus of N seconds, added to the countdown when the block is
**destroyed** (final colour cleared), not on each clear.

Time is not part of `BoardState` and not part of the search space. The
editor's suggested time budget leaves bonuses out and shows their total
beside it (D54).

A block destroyed by the winning move shows no bonus.

---

## Win and loss

**Win:** no living blocks remain, every generator is exhausted, and every
elevator is exhausted.

**Loss:** the countdown reaches zero, or the player leaves the level
voluntarily. Voluntary exit **costs a life** and must be preceded by a
confirmation prompt stating so.

The countdown stands still while the player is away from the game, and no block
stays held (Module 52).

---

## Jokers

Jokers are meta-layer items applied during play. **The solver ignores them
entirely** — every level must be solvable without any joker.

| Joker | Effect |
|---|---|
| **Clock** | Adds N seconds to the countdown. No board effect. |
| **Rocket** | Clears the colour of one player-selected block. |
| **Broom** | Clears the chosen colour from **every** block currently showing it. |

Both rocket and broom match on the block's *current* colour. Neither can reach a
colour beneath it; that colour becomes targetable only once exposed.

Because adjacent layers differ, a broom naturally touches each block at most
once — a block whose red is cleared cannot show red again immediately, so no
special single-pass rule is needed.

### Joker targeting rules

Targeting is **not** the same question as movement. A block may be untargetable
while movable, or targetable while immovable.

| Block condition | Movable by player | Targetable by joker |
|---|---|---|
| Normal | Yes | Yes |
| Frozen (M3) | No | **Yes** |
| Locked (M8) | No | **Yes** |
| Under a closed shutter (M5) | No | **No** |

### Joker clears are ordinary clears

They emit `ColorCleared`, increment all counters, and trigger the same fixpoint
resolution as a move. There is no second removal path in the codebase.

A broom can produce many clears at once, potentially opening several gates,
shutters, and frozen blocks in a single resolution pass, which may in turn
trigger elevators and generators. **This is the single best stress test for the
fixpoint loop and must be present in the test corpus.**

---

## Level design conventions

Not runtime rules, but properties the Level Editor should measure and report.

- **Tight packing.** Levels start with few or no empty cells. This collapses the
  search space and makes the intended order nearly forced, which is what makes a
  fixed time budget fair.
- **A ready opening move.** At least one block should start flush against a
  matching open gate, cleared by a zero-distance move. A fully packed board is
  not deadlocked as long as this holds — clearing consumes no space.
- **Presentation must not teleport.** The block follows the pointer
  continuously, halts flush against obstacles and never passes through
  one; the player can steer around a blockage without releasing, and the
  block settles into the nearest cell on release (D44). Snapping straight to
  the destination would misrepresent the rule and hide why some destinations
  are unreachable.

### Editor warnings

- No legal move at level start.
- No block starts flush against a matching open gate it can be pushed into
  (D16).
- A colour in some block's stack has no compatible gate anywhere in the level.
- A compatible gate exists but is too narrow for that block's projection.
- An axis-restricted block has no compatible gate it can arrive at.
- A generator is too narrow for a queued block's projection (D34).
- A gate, shutter or frozen-block threshold exceeds the total number of clears
  available.
- A shutter region has a cell no block covers (M5).

### Level data errors (not warnings)

- Two adjacent layers of the same colour.
- Overlapping blocks at start, footprints outside the grid, gates outside their
  edge, keys pointing at non-existent locks.
- A lock with fewer keys in the level than it requires, a block carrying both
  a lock and a key, two locks sharing an id, or two locked blocks sharing an
  outer colour (D47).
- Overlapping edge features (M6).
- An elevator wave with no blocks: every wave must tile its region (M9).
