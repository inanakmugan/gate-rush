# Decision Record

Each entry states the decision, why it was made, and what was rejected. This
file exists so a reader can distinguish decisions from accidents.

---

## D1 — Separate `LevelContext` from `BoardState`

**Decision.** Immutable level data lives in `LevelContext` and is excluded from
hashing. Only mutable state lives in `BoardState`, which is hashed.

**Why.** The solver hashes millions of states. Hashing grid dimensions, block
shapes, and gate widths — none of which ever change — wastes work on every
state. Passing the context by reference costs nothing.

**Rejected.** A single self-contained state object. Simpler to write, but every
hash would carry constant data, and the temptation to mutate shared arrays would
be constant.

**Guard rail.** When unsure whether a field is dynamic, put it in `BoardState`.
An extra hashed field is slow; a missing one is wrong.

---

## D2 — Immutable state with FNV-1a hashing

**Decision.** `BoardState` is immutable; applying an action returns a new
instance. `GetHashCode` uses FNV-1a over every dynamic field, paired with a
full-field `Equals`.

**Why.** Immutability makes the visited set trustworthy and backtracking free.
FNV-1a is fast, disperses well over short byte sequences, and is trivial to
reimplement identically in tests.

**Rejected.** Mutate-and-undo with an explicit action stack. Faster in
principle, but a single missed undo produces corruption that is nearly
impossible to diagnose.

**Later (D35).** Hash and equality are no longer plain full-field: blocks
with an identical static spec are sorted into a canonical order first, so
states that differ only by which interchangeable block sits where collapse
into one. Every dynamic field still participates.

---

## D3 — BFS first, A\* second, behind an interface

**Decision.** `ISearchStrategy` with a breadth-first implementation as the
reference, and `AStarStrategy` (phase 1.11) as an optimisation behind the
same interface. Tests assert both return the same move count on the same
corpus.

**Why.** Difficulty is measured in moves, so the solver must return the
*shortest* solution. BFS guarantees that and is simple enough to be
obviously correct. A\* trades that simplicity for speed via an admissible
heuristic, while still returning the same optimum.

**Heuristic: `h = C - F`.** A plain colour-remaining count is *not*
admissible once `KeyEffect.ClearOuterColor` is involved: a single move can
clear two colours at once, when it completes a lock's `RequiredKeyCount`
and the completing key is `ClearOuterColor`. Since a block can carry a lock
or a key but never both (`BlockValidation.ValidateLock`), at most one such
bonus clear can chain per move. `C` is the plain count — colours remaining
on living blocks, plus colours still queued in generators and elevators.
`F` is the count of still-locked locks that have *at least one* unconsumed
`ClearOuterColor` key. Subtracting "at least one" rather than requiring
*every* unconsumed key be `ClearOuterColor` is what keeps `h` from
overestimating on a lock with mixed-effect keys: the deciding case is a
lock needing two keys, one `ClearOuterColor` and one `UnlockMovement`, with
a 2-move optimum — "every" gives `h = 3` there.

**Rejected.** DFS, for the reason above. Also rejected: counting a lock in
`F` only when *every* unconsumed key targeting it is `ClearOuterColor` —
still admissible, but weaker, and shown to overestimate on the
mixed-key-effect corpus board (Module 05).

**Later (D36, D37).** The solver no longer always returns a shortest
solution: nearest-next-clear returns a playable one, and `SolveResult`
states separately whether its length is proven shortest. BFS and A\* keep
the guarantee above.

**Later (D41).** One shutter opening can now release several waiting
`ClearOuterColor` effects in a single move, so "at most one bonus clear per
move" no longer holds. `F` also counts a still-locked lock with
`ClearOuterColor` waiting, and does not count one with `UnlockMovement`
waiting. Each free clear still belongs to a distinct lock that leaves `F` in
the same move, so `h` still drops by at most one per move;
`AStarStrategy`'s remarks carry the proof.

**Later (D45).** `ClearOuterColor` is removed: keys only unlock, so no
move clears more than one colour. `h = C`, the plain colour count, is
admissible and consistent again; `F` and its proof are gone.

---

## D4 — Three-valued solve result

**Decision.** `Solvable | Unsolvable | Indeterminate`.

**Why.** Exhausting a search budget is not proof of unsolvability. Reporting it
as such would tell a designer their correct level is broken. The editor renders
the three outcomes in three colours.

**Rejected.** A boolean plus a separate timeout flag. Callers forget to check
the flag; the type system should make that impossible.

---

## D5 — Canonical move set with exhaustive fallback

**Decision.** The move generator has two modes. **Canonical** emits only
gate-aligned positions, zero-distance clears, positions that open or close a
generator or elevator region, and positions where the block rests against an
obstacle. **Exhaustive** emits every reachable position. The editor tries
canonical first and falls back to exhaustive.

**Why.** Under reachability-based movement (D27) a block can reach most of the
free area of the board in a single move, so the branching factor is far above
Rush Hour's 30–40 and grows as the board empties. Plain BFS does not survive
that. The overwhelming majority of reachable positions leave a block resting in
open space, changing nothing.

Under this movement model canonical pruning is not an optional optimisation but
a prerequisite for the solver to terminate on realistic boards.

**Safety argument.** Canonical pruning can only produce **false negatives**. Its
move set is a subset of the player's, so any solution it finds is genuinely
playable, and it can never call an unsolvable board solvable. When the solver was
planned as a generation filter, false negatives were free. As an authoring tool
they are expensive, hence the exhaustive fallback.

**Later (D38).** The editor no longer tries canonical first. Validate starts
with exhaustive A\* at a small budget, since only an exhaustive answer is a
proof; canonical-then-exhaustive survives as nearest-next-clear's A\*
cross-check (D37).

---

## D6 — Exploit progress monotonicity

**Decision.** The search treats `(TotalClearCount, generator indices, elevator
indices)` as a monotonically increasing progress vector and stratifies the
search space by it, discarding each stratum's visited set on advance.

**Why.** These values never decrease, so transitions between strata are one-way
and previous strata are unreachable. Peak memory falls from the whole state
space to the largest single stratum.

**Note.** This is the structural difference from Rush Hour, whose state graph is
fully cyclic because nothing is ever removed.

---

## D7 — One event type for all removals

**Decision.** Every removal — move, key effect, rocket, broom — emits
`ColorCleared(blockId, colour)`. Counters listen to that alone.

**Why.** Six of the ten mechanics are "unlock after N removals." One event plus
a condition system replaces six systems. A new mechanic becomes a new condition
type, not a change to existing code.

**On terminology.** An earlier draft named this event `LayerPeeled` and used
"peel" throughout. That framing put layered blocks — an uncommon mechanic — at
the centre of the vocabulary, implying they were structural when they are not.
The data model is unchanged: a colour stack of depth 1 is the ordinary case, and
using one representation for both avoids branching at every consumer. Only the
naming was corrected.

---

## D8 — Fixpoint resolution loop

**Decision.** `MoveResolver` re-evaluates conditions and spawn triggers until
nothing changes, guarded by an iteration limit.

**Why.** Mechanics compose in ways the author cannot enumerate: a shutter
revealing an elevator whose wave carries a key. Any fixed number of passes would
eventually be wrong.

**Rejected.** Explicit per-mechanic ordering. It would need revisiting on every
new mechanic and would silently mis-handle novel combinations.

---

## D9 — Jokers share the move pipeline

**Decision.** Rocket and broom are inputs to the same resolver as a move, not a
parallel system.

**Why.** Their consequences are identical to a move's: counters advance, gates
open, chains fire. A separate path would drift out of sync — the classic symptom
being "the rocket opened the gate but the shutter didn't."

**Consequence.** Rocket is `ClearOuterColor` on one target — exactly the existing
key effect. Broom is the same effect applied to every block currently showing the
chosen colour. Jokers introduce **no new core concept**.

**Later (D45).** The key effect is gone. Rocket and broom never went
through it: they enter the resolver through `TryClearBlock` and
`TrySweepColor`, which share one clear step with a gate exit. Nothing about
jokers changes.

---

## D10 — The solver ignores jokers

**Decision.** Every level must be solvable with zero jokers.

**Why.** Jokers exist to reduce difficulty and are bought with a currency the
player controls. Making them part of the solvability proof would make that proof
depend on the player's wallet.

---

## D11 — Targeting is not movement

**Decision.** Two independent predicates: `CanMove` and `CanBeTargeted`. Frozen
and locked blocks are immovable but targetable. Blocks under closed shutters are
neither.

**Why.** The rules genuinely differ. Deriving one from the other would force
special cases at every call site.

---

## D12 — Time is outside the search space

**Decision.** The countdown is not in `BoardState`. Time-bonus blocks contribute
to a design-time budget calculation only.

**Why.** Moves are unlimited; time is the sole pressure. Encoding remaining time
would multiply the state space by the number of distinct time values for no gain.

**Consequence.** The solver's move count feeds a *suggested time budget* in the
editor, turning a feel-based number into a measured one.

---

## D13 — Truth and visibility are separate

**Decision.** `BoardState` always holds complete truth. A `VisibilityLayer` in
the presentation layer decides what the player sees.

**Why.** Frozen and shuttered content is hidden from the player, not from the
game. If hiding were modelled in state, the solver could not reason about it.

---

## D14 — No undo

**Decision.** No undo system. The in-level button is restart.

**Why.** Direct observation of the reference game: there is no undo control, and
the only pressure is the clock. Undo would defeat that pressure.

**Note.** A secondary source described unlimited undo. Observation of the running
game overrode it.

---

## D15 — No procedural generation

**Decision.** Levels are hand-authored in a purpose-built editor and validated by
the solver. No runtime or offline generator.

**Why.** Reverse generation — placing blocks inward through gates and recording
the inverse move sequence — would have produced provably solvable boards, and
would have made most gating mechanics free: a block's freeze threshold, a gate's
open threshold, a lock/key pairing, and an axis restriction can all be *read off*
the forward solution order at no search cost.

However, generators (M6) and elevators (M9) require choreographing spawn triggers
coherently in reverse, which is substantially harder. The choice was between
procedural generation over a subset of mechanics, or hand-authoring with full
mechanic coverage. Hand-authoring with live solver validation was chosen: it
supports all ten mechanics and yields a tool that stays useful.

**Rejected.** Forward generation — randomise then test — which collapses to a
sub-one-percent acceptance rate once gating mechanics are present.

---

## D16 — Levels start tightly packed with a ready opening move

**Decision.** Levels begin with few or no empty cells, and at least one block
starts flush against a matching open gate.

**Why.** A dense board is not deadlocked as long as one exit is available, since
clearing consumes no space. Density collapses the branching factor, which makes
solver verification tractable and makes the intended order nearly forced — a
prerequisite for a fair fixed time budget. The opening clear also guarantees
immediate feedback on the first tap.

**Observation.** This pattern — full board, one block pre-aligned with its gate —
is the natural output of reverse generation, and is visible throughout the
reference game.

**Later (phase 2.0).** D16 is a design guideline, not a rule the tools
enforce. Most levels will be built this way, but a level without a ready
opening move is legal: the editor reports it as a warning and Validate
accepts it. The development levels 0–4 do not follow it and are kept as they
are.

---

## D17 — JSON via `JsonUtility`, with a DTO layer

**Decision.** Level files are JSON, converted through dedicated DTO types.
`GateRush.Serialization` may reference `UnityEngine`; `GateRush.Core` may not.

**Why.** JSON keeps `Core` free of engine types, diffs readably in version
control, and can be produced by tools outside Unity. `JsonUtility` avoids a
third-party dependency.

**Consequences to respect.** `JsonUtility` cannot serialise nullable value types,
dictionaries, jagged collections, or root-level arrays, writes enums as integers,
and only handles public fields. DTOs therefore use `-1` sentinels for "none",
wrap nested collections in intermediate types, wrap everything in a root object,
and accept integer enums. The Level Editor is the authoring surface, so raw JSON
readability is a convenience rather than a requirement.

**Also.** Every level file and every save file carries a `formatVersion` field,
so a later schema change can be migrated rather than silently misread.

**Rejected.** `ScriptableObject`. It would bind level data to `UnityEngine`, take
the `Core` and `Solver` layers with it, and make bulk operations over hundreds of
levels awkward.

**Later (Module 08).** Enums are written and read as their names, not as
integers: a name diffs readably and cannot be silently reassigned when an
enum gains a member. The DTO layer bypasses `JsonUtility`'s integer default,
so the "accept integer enums" consequence above no longer applies.

---

## D18 — The solver is excluded from player builds

**Decision.** `GateRush.Solver` is an editor-only assembly.

**Why.** Search is unbounded work and WebGL has no threads — running it at
runtime would freeze the tab. Levels are pre-validated, so the shipped game never
needs to search. Enforcing this in the assembly definition makes accidental
inclusion a compile error rather than a performance bug.

**If hints are added later.** Precompute the solution at authoring time and store
it in the level file. The game reads an answer; it does not compute one.

---

## D19 — Platform boundaries behind interfaces

**Decision.** `ILevelSource`, `ISaveStore`, `ITimeProvider`, `IHapticService`,
with per-platform implementations bound at startup.

**Why.** WebGL has no file system and no haptics. Isolating those differences
keeps them out of the rule layers. `ITimeProvider` additionally makes
time-dependent systems testable — life regeneration is verified by advancing a
fake clock instead of waiting forty minutes.

---

## D20 — Real-world time for regeneration and invincibility

**Decision.** Life regeneration and invincibility are driven by UTC timestamps
and elapsed-time arithmetic, not by a running timer, and continue while the game
is closed.

**Why.** A running timer stops when the process does. Storing the moment a life
was lost and computing elapsed time on resume is both simpler and correct.

**Guard.** Clamp negative elapsed time so moving the device clock backwards
cannot grant lives.

---

## D21 — Meta is independent of Core

**Decision.** Wallet, lives, streak, inventory, and progression have no reference
to the puzzle layer. They meet only in `Runtime`, which reports a level result to
`Meta` when a level ends.

**Why.** Economy rules become testable in isolation — "win three, lose one" is a
unit test, not a play session. It also keeps the puzzle layer free of concerns it
should never carry.

---

## D22 — Lifetime gold earned is tracked separately

**Decision.** A cumulative "gold earned" counter exists alongside the spendable
balance.

**Why.** The leaderboard ranks on lifetime earnings, which must not fall when the
player spends.

---

## D23 — Documentation is part of the deliverable

**Decision.** `docs/` is committed to the repository, and `CLAUDE.md` references
those same files rather than duplicating them.

**Why.** These specifications are how the architecture was communicated to an AI
coding assistant; publishing them shows the design work behind the code. A single
source also prevents the published document and the working document from
drifting apart.

---

## D24 — Universal Render Pipeline, Linear colour space

**Decision.** URP with the 2D Renderer, Linear colour space, on Unity
6.3 LTS (set up on 6000.3.22f1, now patched to 6000.3.25f1).

**Why.** The game needs no lighting, shadows, or custom shaders, and the Built-In
pipeline would produce a smaller WebGL build. URP was chosen for two reasons that
outweigh that: it is the pipeline in use at the studios this project targets, and
it keeps visual effects available without a mid-project pipeline migration, which
grows more expensive the longer it is deferred.

**Note.** Render pipeline does not determine platform support — Built-In targets
Android equally well. The decision is about tooling alignment and future
optionality, not build targets.

**Settings.** HDR and post-processing stay **enabled**, since glow is a plausible
addition and HDR cannot be switched on later without re-tuning every colour.
Disabled: MSAA (it antialiases geometry edges, not sprite alpha), depth texture,
opaque texture, and both main and additional 3D lights. A single quality level is
kept so only one shader variant set is built.

**Convention this implies.** Sprite materials use `Sprite-Unlit-Default`. Under
the 2D Renderer, lit sprites render black when no `Light 2D` is present; lit
materials are introduced only alongside actual lights.

**Later (D88).** HDR and post-processing are off: glow is drawn as sprites with
an additive material and needs neither.

---

## D25 — Exit is a property of the move, not the position

**Decision.** Clearing is triggered by a move, not by where a block sits:

> A move that leaves the block flush and aligned with a compatible open gate
> clears it.

There is no parking on a usable gate. Move a block into that position — right
colour, gate wide enough for the block's projection, projection fully within the
opening — and it clears immediately.

A block *can* sit flush against a compatible open gate without clearing, but
only when it did **not** arrive there by a move. Four cases, all observed in the
reference game:

1. Level start — the block is authored flush against its gate.
2. A frozen block (M3) unfreezes while already flush.
3. A count-gated gate (M2) opens while a block waits in front of it.
4. A shutter (M5) opens, exposing a block already flush against a gate.

In every one of these the player must still push the block in — a zero-distance
move (`Move.TargetOrigin == current origin`). That is what makes zero-distance
moves meaningful rather than redundant, and it is the same interaction as a
level's opening move, which is almost always case 1.

**Why.** Observation of the reference game. A pre-aligned block is not consumed
until it is dragged into its gate, yet a block that is *moved* to rest against a
compatible gate does clear — there is no "leave it parked there safely" state.

**Consequence for the fixpoint loop.** Resolution must never clear a block on
its own. When condition re-evaluation opens a gate, unfreezes a block, or opens
a shutter, it does exactly that and stops; a block left flush against a
now-usable gate waits for the player's next move. Clearing inside the loop is a
plausible-looking mistake and is wrong.

**Consequence for `MoveGenerator`.** Whether a move clears must be readable from
the target position alone. It may not depend on where the block came from.

**Consequences elsewhere.** `Move.TargetOrigin` may equal the current origin;
`MoveGenerator` must emit those moves; `InputController` must accept a drag
whose direction is determined but whose distance is zero.

**Rejected.** A "newly flush" test — clear only if the block was not already
flush against that edge before the move. It makes a move's outcome depend on the
block's previous position, which `MoveGenerator` cannot afford, and it misfires
on a real case: a block already flush against an edge, slid along that edge into
a different gate, is never "newly flush" yet must clear.

**Rejected.** Automatic clearing on adjacency, with no move required. It would
remove zero-distance moves entirely, contradicts observed behaviour, and would
lose blocks by accident while manoeuvring.

---

## D26 — Adjacent layers must differ

**Decision.** A layered block may never have the same colour in two consecutive
positions of its stack. Violations are level data errors, not runtime cases.

**Why.** A rule of the reference game, and it removes work: a broom naturally
touches each block at most once, so no single-pass rule is needed; and a block
parked at a gate can never be cleared twice in place, so the resolver needs no
special handling for that case.

**Consequence.** Every colour in a block's stack needs a reachable compatible
gate somewhere in the level, since the block must travel to a different gate for
each layer. The editor warns when this fails.

---

## D27 — Movement is reachability, not straight-line sliding

**Decision.** A block may move to any position connected to its current one by a
path of single-cell orthogonal steps, where every intermediate position is fully
legal. It is not restricted to a straight line and may turn corners.

**Why.** Observation of the reference game. An earlier model assumed a block slid
along one axis and stopped, and that model was wrong in both directions: it
forbade legal moves that turn a corner, and — because the motion reads as
diagonal on screen — it invited the opposite error of allowing true diagonal
steps.

The decisive observation is a block whose only free neighbour is diagonal: it
cannot move there. So there is no diagonal step. What looks diagonal is a run of
orthogonal steps executed too fast to see individually.

**Not teleportation.** The player drags the block; it advances cell by cell and
halts against obstacles. `Core` records the drag's endpoints, not a jump. The two
are consistent because reachability is exactly the set of places a finger could
carry the block — anywhere unreachable, the block would simply stop on the way.
Blocks occupy whole cells only.

*Later (D44).* The drag is now drawn continuously: the block floats between
cells under the finger and settles into a whole cell on release. The rule
above is unchanged; a continuous position is legal only when every whole-cell
origin it overlaps is.

**Consequences.**
- Path validation in `MoveResolver` becomes a flood fill over legal positions,
  not a straight-line scan. For multi-cell blocks the whole footprint must be
  legal at every step, so an L-shaped block may fail to turn a corner a 1×1 block
  manages.
- `MoveGenerator` enumerates the flood fill's output. This is cheaper than
  scanning each direction separately: one traversal yields the complete set.
- Axis restrictions (M7) still apply — a restricted block uses only its permitted
  step directions during the traversal.
- Branching rises substantially, especially in the mid-game as the board empties.
  Canonical pruning (D5) becomes mandatory rather than merely helpful.
- "Maximum slide" is no longer meaningful as a canonical criterion and is
  replaced by "resting against an obstacle."

**Unaffected.** `Move` already carried a target position rather than a direction
and distance, so its shape is unchanged. Gate compatibility, the event model,
fixpoint resolution, and progress monotonicity are all untouched.

---

## D28 — Precomputed lookups live on `LevelContext`; the occupancy map is lazy per state

**Decision.** `LevelContext` gains two more precomputed lookups alongside
`staticWallLookup` and its shutter-cell lookup: `specByIndex`, an O(1) map
from a block's flat index — spanning top-level blocks and every
generator/elevator spawn slot — to its `BlockSpec`, and a position-based
shutter lookup. These are exposed as `SpecAt`, `ShutterPositionAt`, and
`TotalBlockCapacity`. `BoardState` gains a per-state occupancy map (`int[]`,
cell to living block index or none), built lazily on first use and cached for
the state's lifetime.

**Why.** `IsCellFree` and the predicates built on it (`CanMove`,
`CanBeTargeted`) sit directly in the move generator's flood fill (Module 04),
which calls them potentially hundreds of times per state across millions of
states during a search. Two different costs were compounding there: resolving
a block index to its spec, and resolving a shutter cell to its array
position, both by re-walking data that never changes once a level is loaded;
and answering "what's at this cell" by scanning every block's footprint from
scratch on every single call, even though the board only changes once per
state, not once per call.

**The eager/lazy split.** `specByIndex` and the shutter position lookup are
built eagerly, in `LevelContext`'s constructor, alongside the lookups already
there — they are small, bounded by authored level content rather than by
search size, and every level that gets solved needs both immediately.
`BoardState`'s hash is likewise eager, because every state the search
constructs is hashed at least once — that is the entire point of the visited
set. The occupancy map is the exception: built lazily, on first need, because
most states a search constructs are discarded as duplicates — rejected by
hash or equality — before move generation ever runs on them. An eager
occupancy map would charge every one of those discarded states for a scan
whose result is never read; a lazy one costs nothing until a state actually
survives into the frontier.

**Rejected.** An external cache in `GateRush.Core`, keyed off the
`LevelContext` reference, holding the same precomputed data without touching
Module 01. Rejected for two reasons. First, it would mean two Modules
independently know how to flatten `Generators`/`Elevators` into one index
space and walk shutter geometry — knowledge that is really a property of
`LevelContext`'s own structure, so a change to one walk and not the other
would break silently rather than fail to compile. Second, it raises a
lifetime question a field on `LevelContext` never has to answer: keyed off a
reference with no natural owner, when is an entry evicted? A field dies with
the `LevelContext` it belongs to — in the Level Editor, opening level after
level does not accumulate cache entries the way an external table keyed by
reference would.

**Note.** Closing a module in a prior session does not make it untouchable.
Architecture grows as needs surface during later modules; this entry is that
growth, recorded.

**Later addition (Module 03).** `LevelContext` also precomputes
`MaxResolutionPasses` — the fixpoint-loop iteration bound `MoveResolver` needs
(D8). It is the total number of monotonic progress steps the level can contain:
every clearable colour across every block (top-level and spawned), every
generator spawn, and every elevator wave. This is a pure function of immutable
level data and was being recomputed on every `MoveResolver` call over the whole
flat block-index space; it belongs here for the same reason `specByIndex` does.

---

## D29 — `BlockSpec` carries `Axis`

**Decision.** `MovementAxis Axis` is added to `BlockSpec`, alongside the
`Cells`, `ColorStack`, `UnfreezeAtClearCount`, and `LockId` it already unifies
from `BlockDefinition` and `SpawnedBlock`.

**Why.** `MoveResolver` (Module 03) must honour axis restrictions (M7) for every
block it moves, and it addresses blocks by flat index — the space spanning
top-level blocks plus every generator/elevator spawn slot that `SpecAt`
resolves. Reading `Axis` from `LevelContext.Blocks[i]` instead would only work
for top-level blocks and would reintroduce the second index-to-definition lookup
path that D28 consolidated into `SpecAt`. `Axis` is the same family of field as
the ones `BlockSpec` already carries, so this is a one-line addition to the
struct and its two constructors.

**Note.** Same principle as D28's closing note: closing a module in an earlier
session does not freeze it. A later module surfacing a real need for one more
field on a Module 01 type is normal growth, recorded here rather than worked
around.

---

## D30 — Block cells are normalised at construction

**Decision.** `BlockDefinition` and `SpawnedBlock` shift their `Cells` at
construction so the component-wise minimum is `(0, 0)`. `BlockDefinition` adds
the same offset to `StartOrigin` in compensation; absolute cell positions
(`StartOrigin + cell`) are unchanged.

**Why.** Nothing in the authoring format requires a block's cells to start at
`(0, 0)`, so without normalisation a block's origin could sit outside the grid
while its whole footprint is inside it. Normalising makes "a block's origin is
one of its occupied grid cells" an invariant. That lets the reachability flood
fill in `MoveResolver` — and in `MoveGenerator` (Module 04), the hottest loop in
the project — index a visited-set array by origin cell instead of hashing a
coordinate, and it simplifies the bounding-box arithmetic in the gate-projection
checks.

**Consequence.** A caller that reads `StartOrigin` back gets the normalised
value — the grid cell of the footprint's minimum corner — not necessarily the
number it passed in. The transform preserves every absolute position, so no
level behaves differently.

**Rejected.** Rejecting non-normalised input as an authoring error. It would
push a purely mechanical fix onto the level author for no benefit; the editor
would have to normalise before saving regardless.

---

## D31 — Reachability and gate-exit geometry extracted to `BlockReachability`

**Decision.** The corner-turning flood fill (D27) and the gate-projection /
compatibility check both move out of `MoveResolver` into a new engine-free
`GateRush.Core.BlockReachability`. `MoveResolver` keeps a private instance and
delegates; `MoveGenerator` (Module 04, `GateRush.Solver`) keeps its own private
instance and calls the same code.

**Why.** `MoveResolver.IsReachable` validates a single move against the flood
fill; `MoveGenerator` enumerates that same fill's entire output once per expanded
search node. Two copies would drift, and a drift is silently wrong in the
direction that matters least visibly: the generator would offer a move the
resolver then rejects, or omit one the player could make. One implementation
makes that unrepresentable — the same reasoning as D28's `SpecAt` and the
parameter removal from `ClearOuterColor`.

**Rejected.** Reimplementing the flood fill inside `MoveGenerator`, kept
deliberately identical, with a cross-reference comment in both files. That is
precisely the arrangement D28 rejected: two modules independently knowing one
rule, so a change to one and not the other breaks silently rather than failing to
compile. A comment is not a mechanism.

**Buffers, not sharing.** `BlockReachability` holds the reused BFS frontier and
an origin-indexed visited map — D30 makes a block's origin a grid cell, so it
indexes an array with no hashing. Those buffers are overwritten per scan and
`ReachableOrigins` returns the live buffer by reference, so an instance must
never be shared between callers or reused across a nested call, which
`ISearchStrategy` (Module 05) may introduce. Each of `MoveResolver` and
`MoveGenerator` constructs its own. The stateless predicates
(`IsAtCompatibleExitGate`, `IsRestingAgainstObstacle`, `IsFootprintLegal`) are
static and touch no buffer, which is what lets the generator call them while
iterating the live `reached` list.

**Note.** Same principle as D28's and D29's closing notes: a later module
surfacing a real need to refactor an earlier one is normal growth, recorded here
rather than worked around.

---

## D32 — The progress vector is a `Core` type, read from `BoardState`

**Decision.** The monotonic progress vector that stratifies the search (D6) —
`(TotalClearCount, generator spawn indices, elevator wave indices)` — is a
`GateRush.Core` type, `ProgressVector`, obtained from the
`BoardState.ProgressVector` property. It is not defined in `GateRush.Solver`
where its first consumer (Module 05's `BreadthFirstStrategy`) lives.

**Why.** Every component is a `BoardState` field, every component is hashed, and
the monotonicity — no action decreases any component — is an invariant
`MoveResolver` maintains. The knowledge of *which* fields form the vector is
therefore `BoardState`'s. Defining it in the solver would split that knowledge
from the code that defines the fields: when phase 1.13 adds generator and
elevator progress to `BoardState`, nothing on the solver side would signal that
the vector must grow a component. `AStarStrategy` (phase 1.11) needs the same
vector, so it must not be trapped inside one strategy.

**Ordering.** `ProgressVector.CompareTo` is lexicographic — `TotalClearCount`,
then the spawn indices in `LevelContext` order. Lexicographic order is a linear
extension of the componentwise partial order, which is what lets the search
retire a stratum's visited set the moment every live frontier node sits at a
strictly greater vector: nothing componentwise ≤ the retired vector can still be
produced.

**Excluded.** `ElevatorWaveActive`. It is set when a wave arrives and cleared
when the region empties, so it is not monotonic and cannot be a stratification
key. States that differ only by it stay distinct under `BoardState` hashing.

**Rejected.** A `ProgressVector` in `GateRush.Solver` built from `BoardState`'s
public getters. Same silent-drift failure as D31 — one rule (which fields advance
monotonically) known in two places.

**Note.** Same principle as D28's, D29's, and D31's closing notes: a later module
surfacing a real need to add a small type to `Core` is normal growth, recorded
rather than worked around.

---

## D33 — The level editor has undo

**Decision.** The Level Editor has undo and redo (Ctrl+Z, Ctrl+Y and
Ctrl+Shift+Z) over whole-level snapshots, to a depth set in
`LevelEditorSettings`. Typing into one field is one undo step. Selection
survives an undo whenever the selected object can still be identified in the
restored level.

**What this reverses.** `09-level-editor.md` originally said no undo, on the
reasoning that level editing is free-form and reversible by hand — delete the
block, place it again — and that an undo stack was a substantial piece of work
for a tool used by one person on small boards.

**Why.** That reasoning did not survive contact with the tool. The hand reaches
for Ctrl+Z before the conscious thought arrives, and an editor that does not
answer feels broken regardless of whether the edit could have been reversed
manually.

It was also far cheaper than estimated, because the estimate assumed a command
stack. `LevelDraft.ToDto()` already produces a complete snapshot, and
`ToDto → FromDto` was already proven lossless by a test over the shared corpus.
So undo is a list of snapshots: every mutation already funnels through one hook,
that hook gained one line, and every existing mutation became undoable without
being touched. No mutation needs to know how to reverse itself, and no future
one will.

**Rejected.** A command stack, each mutation paired with its reverse. More code
for the same result, and every mutation added later would owe a reverse — the
kind of obligation that is silently forgotten.

**Consequences worth recording.**

- The hook runs after a mutation, not before, so the history keeps a trailing
  snapshot of the state before the current mutation rather than being handed
  one.
- A sustained edit — typing a number — fires the hook per keystroke. Entries
  coalesce while the focused control is unchanged, and the chain breaks on any
  selection change, because the same field in two identically shaped panels
  lands on the same control. A click anywhere ends the active text edit;
  without that, the guard that keeps Ctrl+Z from hijacking a field's own text
  undo swallowed every Ctrl+Z after the first.
- The original rule was that selection is never restored. Revised: it is
  restored when the object survives, resolved by id — or, for a wave block,
  which has no id, by index verified against its origin and cells, so restoring
  a deletion can never shift the selection onto a neighbour. Undoing a field
  edit with the panel going blank made the original rule untenable.
- Wave scope survives undo: it is index-based, and `InWaveScope` already falls
  back to the board when the rebuilt level no longer has that wave.

**Unchanged.** D14. The game has no undo; the in-level button is restart. This
decision is about the authoring tool, not the player.

---

## D34 — Generators have a width, capped at two

**Decision.** `GeneratorDefinition` gains an authored `Width` of 1 or 2 cells
along its edge. A queued block whose projection onto the edge exceeds the width
is a warning in the editor, the mirror of "a compatible gate exists but is too
narrow". A block spawns aligned to the generator's offset. Gates and generators
on the same edge never overlap; an overlap is a level data error. The cap of two
is a rule of the game, held as a named constant in `Core`.

**Why.** M6 defines a generator as the inverse of a gate, and a gate has a
colour, a width, and a projection rule. Its inverse had an edge and an offset
and nothing to say how wide it was — so the editor's marker had no width to draw
and the validator had no rule to check. Giving it the gate's width closes both
gaps with a rule the project already has.

The cap comes from observation of the reference game, which never shows a
generator wider than two cells (the same basis as D16 and D25). It costs almost
nothing: of the ten shape presets only the three-long one *along* the edge is
excluded, since the width bounds the projection, not the depth.

**Why offset-aligned.** With a width of two and a one-wide block there are two
places it could spawn. Aligning to the offset is the simplest deterministic rule
and adds no field. A per-entry spawn offset — the generator counterpart of an
elevator wave's `RegionOrigin` — is deferred, not rejected, exactly as
`RegionOrigin` itself was deferred until authoring needed it.

**Rejected.** A width derived from the widest queued block. No field, but no
designer control and nothing to warn about, and the marker would silently grow
with the queue.

**Also.** `SpawnedBlockDraft` gains a stable per-list `Id`, so a selected wave
block or queue entry can be found again after an undo rebuilds the draft
(D33's index-and-shape verification was a stopgap). It is an authoring identity
only — `Core` addresses spawned blocks by flat index (D28) — so it lives in the
DTO and the draft, not in `Core`. `formatVersion` goes to 3; version 2 is
refused. No level has been authored, so no migration path is needed, as with
1 → 2.

**Later.** Levels now exist (Phase 2.0), so the next `formatVersion` change
needs a migration path, not a refusal.

---

## D35 — Symmetric blocks collapse for search identity

**Decision.** `BoardState`'s hash and equality — used only by a search's
visited set — treat blocks sharing an identical static spec (shape, colour
stack, lock/key configuration: everything `LevelContext.SpecAt` fixes per
index) as interchangeable. Within each such group, the per-index dynamic
rows (`Origin`, `ClearedColors`, `Alive`, `Unfrozen`, `Unlocked`,
`KeyConsumed`) are sorted into a canonical order before hashing/comparing.
The state's real `Origins` array, and the `Move` list a solve returns, are
untouched and still name literal block indices — a solution stays exactly
replayable; only the search's "have I seen this configuration before"
bookkeeping gets symmetry-aware.

**Why.** A level built per D16 (dense, one clear-ready block) commonly
repeats the same block many times over — nine identical single-cell green
blocks funnelling through one gate is ordinary, not exotic. Without this,
every permutation of "which green block sits where" is a distinct state to
the visited set: for *n* interchangeable blocks that is a factor of *n!* of
pure, meaningless duplication. On a board with two such groups of 9 and 8,
that factor is ≈1.46×10¹⁰ — enough on its own to exhaust either search
strategy's budget on boards a human finds ordinary. This is not the
branching-factor problem D5's canonical/exhaustive split addresses; it is
the same state reachable by many different-looking paths, which no move-set
pruning removes.

**Rejected.** Pruning symmetric moves at generation time — never generate a
move that swaps two interchangeable blocks' roles. Rejected because
"interchangeable" is a property of the *current* state, not a fixed pair of
blocks, and getting this right at generation time risks silently discarding
a move some other, non-symmetric successor state actually needs. A separate
canonical-key type computed alongside `BoardState` rather than folded into
its own hash/equals. Rejected because it doubles the per-state hashing cost
and creates two identities for the same object that could drift out of
agreement — exactly what D2's single full-field `Equals` was written to
avoid.

---

## D36 — Existence and quality are separate on a solve result

**Decision.** `SolveStatus` stays three-valued (D4): `Solvable | Unsolvable |
Indeterminate`. `SolveResult` (and `LevelSolveResult` / `ValidationResult`)
additionally carry a `LengthLowerBound` and a computed `ProvenShortestLength`
— `Solution.Count` when `LengthLowerBound` reaches it, else null. `Solvable`
states a solution exists; it no longer by itself states that the solution is
shortest.

**Why.** D3 assumed the solver would only ever run BFS or A\*, both
exhaustive and mode-optimal, so every `Solvable` result was automatically
the shortest one. That stopped holding once nearest-next-clear (D37) could
return a playable but not-shortest solution. Existence and quality had to
become independent fields.

**The bound.** A `Solvable` result from BFS or A\* in exhaustive mode is
mode-optimal, so its own length is a tight bound. Any other result —
canonical mode, `Indeterminate`, or nearest-next-clear, which runs
exhaustive but is not optimal — falls back to A\*'s admissible heuristic
(`h = C - F`, D3) evaluated at the initial state, valid whichever strategy
produced the result.

**Consequence.** The Level Editor's suggested time budget (D12) prefers a
proven-shortest length and falls back to an unproven one only when flagged
as such (`IsTimeBudgetFromUnprovenLength`).

**Rejected.** A fourth `SolveStatus` value for "solvable but unproven
shortest." Existence and quality are orthogonal axes — `Unsolvable` and
`Indeterminate` carry no meaningful length either way — so folding quality
into the existence enum would only have to be undone later.

---

## D37 — Nearest-next-clear: enforced hill-climbing under clear monotonicity

**Decision.** A third search strategy, `NearestNextClearStrategy`: enforced
hill-climbing. From the current state, search only the current stratum —
the states reachable before any clear — for a route to any reachable
clear; commit to the first one found; repeat; never backtrack. Requires
`MoveGenMode.Exhaustive`, since canonical pruning (D5) could hide the only
route to a clear and manufacture a false dead end.

**Why.** Some of the simplest levels in the game were exhausting both
BFS's and A\*'s budgets without a verdict — A\*'s heuristic is blind
before the first clear, and colour-distinct blocks are correctly not
collapsed by D35's symmetry reduction, so the branching factor is real,
not a bug. A solver that cannot clear the simplest levels could not be
trusted on harder ones.

**Completeness: clear monotonicity.** Enforced hill-climbing is incomplete
in general — a commitment can walk into a dead end. It is complete
whenever `LevelContext.IsClearMonotone` holds: a clear never turns a
solvable board unsolvable. A move within a stratum can always be undone by
moving back, except that moving back onto a compatible gate clears the
block — itself a clear, and so covered by the same argument. A clear only
ever parks or destroys a block, freeing cells; and everything else a clear
can change — counters, gates, shutters, frozen blocks, locks — only ever
opens further possibility. Under this argument, exhausting a stratum with
no clear reachable anywhere in it proves unsolvability, not merely a
budget limit, so `NearestNextClearStrategy` may report
`SolveStatus.Unsolvable` when `IsClearMonotone` is true.

**`IsClearMonotone`.** True only when the level has no generators, no
elevators, and no lock whose required keys carry different `KeyEffect`
values.

**The flaw the corpus found.** The monotonicity argument's claim that
"keys only unlock or clear" was incomplete: under M8 the key that
completes a lock decides its effect, so when a lock's keys carry
different effects, clear order decides which effect the lock gets.
Expanding the random-board property corpus to cover locks and keys — one
of the two safety measures below — surfaced a board where A\* proved it
solvable and nearest-next-clear reported it unsolvable.
`IsClearMonotone`'s scope was narrowed to also exclude any lock with
mixed-effect keys; the narrowing only ever takes authority away, never
changes an answer nearest-next-clear would otherwise give.

**Two safety measures precede trusting `Unsolvable`:**

- An automatic A\* cross-check (`NextClearRunner`). Whenever
  nearest-next-clear would report `Unsolvable`, the two-stage A\* search
  (canonical then exhaustive, `LevelSolveRunner`, D5) also runs at the
  editor's ordinary budgets before the verdict is surfaced. A\*
  `Unsolvable` confirms it; A\* `Indeterminate` leaves it standing,
  labelled `Inconclusive`, on the monotonicity argument alone —
  expected, since this is exactly the situation nearest-next-clear
  exists for. A\* `Solvable` means the two disagree, and
  `SolverDisagreementException` is thrown rather than either verdict
  surfacing.
- A permanent, expanded property-test corpus. `RandomBoards` was
  expanded to also generate locks and keys (both `KeyEffect` values) and
  shutters, and the scratch-harness checks this argument was validated
  against became permanent Edit Mode tests
  (`NearestNextClearStrategyTests`, `ClearMonotonicityTests`).

**Mechanism.** Each stratum is searched on `NextClearAbstraction`, a
colour-merged copy of the board exact up to the next clear, whenever no
generator or elevator spawn is pending — every block that cannot clear
next shares one merged colour, which is where D35's `BlockSymmetry` gets
its reduction. Every route the abstraction returns is replayed on the
real board through `MoveResolver` before being trusted; a mismatch
throws.

**Consequence.** A `Solvable` result from nearest-next-clear is usually,
but not always, the shortest solution — it commits to the first
reachable clear a best-first search finds within a stratum, not to the
fewest moves overall. This is why D36 separates existence from quality.

**Rejected.** Granting `Unsolvable` authority on the proof alone,
without the A\* cross-check — the corpus expansion had already found one
real gap in the argument itself once, and a cross-check catches an
implementation bug even after the mathematics is believed sound, at no
cost on the common case.

**Deferred.** A second, opt-in mode that proves the shortest solution
rather than just existence. Existence is the priority for the Level
Editor's Validate button; may be added later if a real need surfaces.

**Later (D45).** Every key only unlocks, so no lock can have mixed-effect
keys. `IsClearMonotone` is simply: no generators and no elevators.

---

## D38 — Validate pipeline: quick proof, then nearest-next-clear, cancellable

**Decision.** The Level Editor's single `[ Validate ]` button runs one
pipeline (`ValidationPipeline`): exhaustive A\* at a small "quick"
budget first; if that settles the level, its answer is already a proof
and the run ends there. Anything the quick budget leaves `Indeterminate`
falls through to nearest-next-clear (D37) with its A\* cross-check, at
the editor's normal budgets.

**Why the quick stage is exhaustive-only.** Canonical pruning (D5) is a
subset of the real move set, so a canonical solution is playable but
never provably shortest. Running canonical first bought nothing here: on
the levels where it matters, canonical finds an answer quickly but
unproven, and exhaustive is needed anyway to prove it.

**Threading.** The pipeline touches no Unity API, so it runs on a worker
thread (`Task.Run`); the window polls it from `EditorApplication.update`
and applies the result on the main thread.

**Cancellation.** `.NET` cannot safely stop a thread from outside, so
cancellation is cooperative: `SearchBudget` carries a
`CancellationToken`, and every strategy (BFS, A\*, nearest-next-clear)
checks it once per state expansion — finer-grained than `SearchBudget`'s
existing 1,024-expansion wall-clock poll. Closing the window, entering
Play Mode, or a script recompile all cancel a run in progress the same
way.

**One run at a time.** While a run is in flight, the Validate button
becomes Cancel rather than starting a second run. Editing, loading or
creating a level cancels a run in progress, since its answer would
describe a draft that no longer exists by the time it arrives.

**Errors are never verdicts.** `SolverDisagreementException` (D37), or
any other exception a search throws on a bug, is surfaced as a dialog, a
logged error, and a persistent error box in the footer — never mistaken
for `Indeterminate`.

**Rejected.** Reordering nearest-next-clear's own search to prefer
fewest-moves over fewest-blockers, to shrink the gap to true optimum, at
some cost in speed. Validate's job is existence, not optimality (D36,
D37); worth revisiting if shorter answers turn out to matter more in
practice.

---

## D39 — An axis-restricted block cannot be pushed across its axis

**Decision.** A zero-distance move is a push toward the gate, so it is
legal only in a direction the block's `MovementAxis` permits: a
`HorizontalOnly` block can be pushed in place only into a gate on the left
or right edge, a `VerticalOnly` block only into one on the top or bottom
edge. A move that *arrives* flush and aligned with a compatible gate still
clears whatever edge the gate is on (D25).

**Why.** Observation of the reference game. A block that cannot move
vertically cannot be pushed down into a gate either; the push is a movement
like any other. Arriving is different: the clear is a property of where the
move ends, not of the direction it took.

**Consequence.** Of D25's four cases where a block waits flush against a
usable gate, an axis-restricted block facing a gate across its axis cannot
be cleared in place: it must slide away and come back, and if it has no
room to, it is stuck. `BlockReachability` owns the rule, so `MoveResolver`
and `MoveGenerator` cannot disagree (D31). A push in place also needs the
block to be movable at all (`BoardState.CanMove`): a frozen, locked or
shuttered block flush against its gate is not a ready opening move.

**Rejected.** Ignoring the axis for zero-distance moves — the behaviour
before this decision, never intended. It let the solver clear a block with
a push the player cannot make.

---

## D40 — Validate refuses levels it cannot judge; a rejected move is a bug

**Decision.** Two additions to D38's "errors are never verdicts". A level
with a generator or an elevator gets no verdict until phase 1.13:
`ValidationPipeline.Run` returns a `ValidationOutcome` carrying a reason
instead of a `ValidationResult`, before any search runs, and the editor
shows it as a warning. And every search strategy throws when
`MoveResolver` rejects a move `MoveGenerator` emitted, instead of
skipping it.

**Why.** Without spawning, `IsSolved` can never become true on such a
level, so an exhaustive search reports `Unsolvable` and the pipeline
presented it as proof. A skipped move shrinks the move set silently and
can do the same; the A\* cross-check (D37) cannot catch it, because it
shares the generator and the resolver.

**Mechanism.** `ValidationOutcome` holds exactly one of a
`ValidationResult` or a reason.

**Rejected.** A "no verdict" flag on `ValidationResult`. It would still
expose a `Verdict`, and its default, `Solvable`, is the worst value to
read by mistake. Also rejected: running spawner levels and labelling the
answer unreliable — a label is easy to miss, and an answer known to mean
nothing should not be computed.

**Temporary.** The spawner guard goes when phase 1.13 lands; the
rejected-move throw stays.

**Later (D42).** Phase 1.13 landed and the spawner guard is gone: levels
with generators or elevators get a verdict. `ValidationOutcome` stays, for
the next case no search can judge.

---

## D41 — A key effect waits for a closed shutter

**Decision.** Nothing reaches a block under a closed shutter, a key's
effect included. When a lock's keys complete while its block is under a
closed shutter, the effect waits and applies the moment the shutter
opens, within the same resolution: the lock is removed and, for
`ClearOuterColor`, the outer colour is cleared. The completing key decides
which effect waits (M8).

**Why.** Observation of the reference game: a block under a closed shutter
cannot be dragged or targeted until the shutter opens. The key is still
spent when its carrier dies, so waiting keeps the player from losing it to
an order they could not see — the locked block was hidden.

**The exception this makes.** Module 06's rule is that opening never
clears: opening a gate, unfreezing a block or opening a shutter changes
state and stops. A waiting `ClearOuterColor` is the one clear an opening
can release. It is a key clear arriving late, not a gate exit, so D25 is
untouched: no block is cleared for resting at a gate.

**Consequence.** The state must be able to tell a completed lock whose
effect is still waiting, and which effect it is — with mixed-effect keys
the completing key decides. If that is stored rather than derived, it is
a dynamic field and is hashed like every other (D1). Clear monotonicity
(D37) is unaffected: waiting delays an effect, never removes one.

**Rejected.** Spending the key with no effect: the lock could stay shut
for good because of an order the player could not see. Also rejected:
unlocking at once and dropping only the clear — it splits one effect into
two halves with different timing, for no gain.

**Later (D45).** Superseded. With keys only unlocking, waiting is
unobservable: a block under a closed shutter cannot move either way and its
badge is hidden. A completed lock now opens at once, even under a closed
shutter, and the block stays unreachable until the shutter opens. No key is
lost to an order the player could not see, which was the point.

---

## D42 — Spawning runs at level start, ignores shutters, and holds keys

**Decision.** Phase 1.13's spawn triggers follow three rules the mechanics
left open. A generator or elevator whose target is empty when the level
starts spawns before the first move, so the initial state is itself
resolved. A closed shutter does not stop a spawn: an empty region under one
receives its wave hidden. A key that completes a lock whose block has not
spawned yet is consumed and its effect waits, using D41's mechanism; it
applies when the block spawns, or, if the block spawns under a closed
shutter, when that shutter opens.

**Why.** Observation of the reference game: a spawner fills its space
whenever the space is empty, whether a move, a clear or the level's
authoring emptied it. A shutter hides what is under it; it does not pause
the level's machinery — D41 stops moves, jokers and keys from reaching a
shuttered block, and a spawn is none of those. Holding a key for an
unspawned lock is D41's rule for a hidden lock applied to a lock that is
not there yet: no key is lost to an order the player could not see.

**Consequence.** `BoardState.CreateInitial` returns the state after one
action-free resolution, so the solver, the editor and the runtime all start
from the same settled board, and there is still one resolution path (D9).
A block that spawns flush against a compatible gate is not cleared: it did
not arrive by a move, so it joins D25's four cases as a fifth. The branch in
`ApplyKeyEffects` that returned without consuming a key for an unspawned
lock is replaced, and D40's spawner guard in Validate is removed.

**Rejected.** Waiting for the first move before any spawn: an empty spawner
would sit visibly unfilled until some unrelated move, which reads as a bug.
Letting a closed shutter block spawns: an empty region under one would be
dead until the opening, and nothing about a shutter says it pauses an
elevator. Spending a key on an unspawned lock with no effect: the lock
could stay shut for good because of an order the player could not see —
the outcome D41 already rejected.

**Later (D45).** The key rule is simplified: a key that completes the lock
of a block not yet spawned unlocks its slot at once, and the block spawns
unlocked. Nothing waits.

---

## D43 — A push clears only through the gate it is pushed toward

**Decision.** A zero-distance move is emitted by the input layer only when
the block is pushed toward the edge that holds its compatible open gate. A
block in a corner, flush against two edges, clears only when pushed toward
the one with the usable gate; pushing it into the other edge, a wall or
another block does nothing. `BlockReachability.CanClearInPlace` gains an
overload taking the push `Direction`, true only for the gate on the edge
that direction faces and only when the block's `MovementAxis` permits the
direction (D39).

**Why.** A push is a movement the player makes in a direction; clearing
through a gate on a different edge would read as the block exiting through
a wall. Tightly packed levels (D16) put blocks in corners often, so the case
is common, not exotic.

**Consequence.** `Move` still carries no direction and `MoveResolver` still
judges a zero-distance move with the directionless rule; the directional
check lives before it, in the input layer, and both share one gate scan in
`BlockReachability` (D31). The directional overload is true for some
direction exactly when the directionless one is true, so the solver's
view of which blocks can clear in place is unchanged. Every move the input
layer emits is therefore legal, and a rejected one is a bug (Module 11).

**Rejected.** Letting the resolver accept any push and clear through
whichever gate matches: simpler, but a corner block would clear through the
wrong edge. Adding a direction to `Move`: it would change the solver's move
identity and every search for a distinction only the input layer needs.

---

## D44 — The drag is continuous; the rules stay on the grid

**Decision.** While a block is dragged it is drawn at a continuous position
that follows the finger, not at whole cells. It moves freely between cells,
stops flush against whatever is in its way, and when released settles into
the nearest cell; that cell is the move. The rule layer is unchanged: `Move`
names a whole-cell origin, `MoveResolver` and the solver see only whole
cells, and gates behave exactly as before — a block clears when it is
released flush and aligned with a compatible open gate (D25), and a push in
place still needs a push toward the gate (D43).

**Why.** Feedback on the first gameplay video: the blocks felt magnetised to
the grid. They were. Module 11's drag held a whole-cell origin and Module 12
only tweened from cell to cell, so a block was never shown between two
cells. In the reference game the block floats under the finger and snaps
into a cell only when let go. Its rules are still cell-based: every block
comes to rest on the grid.

**Legality stays in Core.** A continuous position overlaps at most two cells
per axis, so at most four whole-cell origins, and it is legal only when
every one of them is legal by `BlockReachability.IsFootprintLegal`. The
drawn block never covers anything a whole-cell block could not stand on,
and the drag still decides nothing on its own. D27 holds without a special
case: passing diagonally means overlapping both orthogonal neighbours on the
way, so a block whose only free neighbour is diagonal still cannot reach it.

**The released move is reachable by construction.** The nearest cell is one
of the origins the final position overlaps, so it is legal. A continuous
path through legal positions changes its set of overlapped origins only by
origins adjacent to ones already in it, so it implies a path of legal
single-cell steps. A move the resolver rejects is still a bug (Module 11).

**Smoothing is on the pointer, not the block.** The slight lag that softens
the drag is applied to the pointer before the collision sweep. Easing the
drawn block after the sweep could carry it straight across the corner of a
wall between two legal positions.

**Consequence.** Module 12's whole-cell step playback (`StepPlayback`,
`DragController.Stepped`) is replaced; Module 13 specifies the drag.
MECHANICS' presentation convention now says the block follows the pointer
continuously.

**Rejected.** Physics colliders (`Rigidbody2D`): a second authority on
collision that can disagree with Core, with Physics 2D in Script mode for a
reason. Longer, eased tweens between whole cells: softer, but the block
still never rests between cells, which is the feel being asked for.
Continuous positions in the rules: the reference game rests every block on
the grid, and the solver's state space depends on it.

---

## D45 — Keys only unlock

**Decision.** A key has one effect. When the last key a lock requires is
consumed, the lock opens and its block may move. `KeyEffect`, and with it
`ClearOuterColor`, is removed from level data, `Core`, the solver,
serialization and the editor. A completed lock opens at once, even when its
block is under a closed shutter or has not spawned yet, so the state no
longer holds a waiting effect. The level format goes to version 4.

**Why.** Observation of the reference game: keys unlock movement and nothing
else, and nothing clears a block in place except jokers. `ClearOuterColor`
was never observed and no authored level uses it, yet it carried most of
the complexity around keys: the heuristic's `F` term (D3), the mixed-effect
exclusion in `IsClearMonotone` (D37), and the waiting effect released on an
opening or a spawn (D41, D42).

**Why the waiting goes too.** With unlocking the only effect, waiting cannot
be observed. A block under a closed shutter cannot move whether or not it is
locked, and its badge is hidden; the waiting unlock would have applied in
the same resolution that opens the shutter. A slot that has not spawned
keeps its `Unlocked` flag when it spawns, so opening its lock early is the
same as opening it on arrival. D41's and D42's outcome stands — no key is
lost to an order the player could not see — with no mechanism behind it.

**Consequences.**
- A\*: `h = C`. Without a key clear, one move removes at most one colour,
  so the plain count is admissible and consistent.
- `IsClearMonotone`: no generators and no elevators.
- `BoardState` loses `WaitingKeyEffect`, a hashed dynamic field (D1), and
  `CreateInitialWithWaitingKeyEffects`. `MoveResolver` loses
  `ReleaseWaitingKeyEffects` and every waiting branch.
- A key effect no longer emits `ColorCleared`, so keys no longer feed the
  drain loop; conditions and spawns still do.
- The order in which a lock's keys are consumed no longer matters.
- Jokers are untouched (D9): rocket and broom share the clear step a gate
  exit uses, never the key effect.
- `formatVersion` 4: a block no longer carries `keyEffect`. Version 3 is
  refused like every earlier version, and the six authored levels are
  rewritten in the same change, so no file needs a migration path.

**Rejected.** Keeping `KeyEffect` with one value: configuration that can
only ever say one thing. Keeping the waiting mechanism as a flag: an
unobservable path, hashed into every state, for nothing. Leaving the format
at 3: `JsonUtility` ignores the unknown field, so a version-3 file saying
`ClearOuterColor` would silently mean "unlock".

---

## D46 — The game's own art, generated from one recipe

**Decision.** Before the first shared build the game gets a real look in the
style of the reference game: a framed board on a dark background, glossy
studded blocks that read as one piece, gates as coloured openings in the
frame, and state visuals (ice, chains, shutters, generators) to match. The
art is ours. Board and block sprites are generated by an editor tool from
parameters in one asset and committed as PNGs; icons come from CC0 packs
(for example Kenney) and the font from an OFL family (for example Google
Fonts). Nothing is copied from the reference game.

**Why.** The first build is about to be shared, and a prototype look
undersells the work under it. Generating the art keeps it deterministic,
tunable in one place, free of licence questions and clearly the project's
own. Drawing everything in greyscale and tinting at runtime keeps one sprite
set for every colour and for any palette change.

**Consequence.** Phase 2 gains step 2.4 in three parts: board and blocks
(Module 15), state visuals, and HUD with feedback animations. Phase 3's
first WebGL build follows it. `BlockCellRects` is retired in favour of
quarter-tile shapes, which also removes the L block's inner-corner flaw.

**Rejected.** A bought asset pack: faster to look finished, but licences
must be checked, and a portfolio piece should show its own work. Drawing the
sprites by hand in an image editor: every tweak becomes a manual redraw, and
nothing records how a sprite was made. A shader drawing shapes at runtime:
more flexible, but harder to review and to keep identical across WebGL and
Android than committed textures.

**Later (Module 17).** The font is Lilita One (Google Fonts, SIL Open Font
License): a single heavy, rounded weight closest to the reference game's
digits. Its TTF and licence file live under `Assets/Art/Fonts/`.

**Later (7.8).** Lilita One moved to
`Assets/ThirdParty/Fonts/LilitaOne`, beside Fredoka and Nunito, with its
OFL licence; the licence had in fact been missing from the project until
then.

---

## D47 — A lock is known by its block's colour

**Decision.** The player pairs a key with its lock by colour: the lock's
colour is the outer colour of its locked block at level start, and every
key for it is marked with that colour, whatever colour the block carrying
the key has. A level may hold at most one locked block of each colour —
across the whole level, spawned blocks and shuttered blocks included —
and two locked blocks sharing an outer colour are a level data error.
`LockId` stays in level data as the link from a key to its lock; only what
the player sees, and the new rule, change. The separate lock badge palette
indexed by lock id goes.

**Why.** Observation of the reference game: a red locked T block was opened
by keys shown as a key icon with a red mark, on a yellow block. The lock
carries no colour of its own. Two locked blocks of one colour would make a
red key ambiguous, so one colour allows one lock.

**Why the whole level, not "at a time".** The reference game may allow a
second red lock after the first has opened; that is hard to observe, and
checking it would need the order in which spawners and shutters reveal
blocks. One lock per colour per level is simple, static, checked at load,
and costs a designer little.

**Also observed.** The number on the padlock is the count of keys still
required, falling by one per key. A delivered key flies to its lock, and
the last one breaks the chains; 2.4c may start simpler. Locked blocks were
seen under shutters and in elevator waves, never from a generator; nothing
forbids the latter. A lock was only ever seen on a block's outermost colour.

**Open (Phase 5).** A joker can clear a locked block's outer colour (D11).
Whether the lock goes with that colour — M8's "a newly exposed colour is
never locked" suggests it does — is decided with the jokers.

**Rejected.** Keeping the lock-id badge colours: they match nothing in the
reference game and add a second colour code for the player to learn.
Replacing `LockId` with a colour in the data: a key would then target "the
red lock", which reads well but changes serialization, the editor and every
lock test for no gain while the one-lock-per-colour rule holds.

---

## D48 — State visuals follow the reference game

**Decision.** Each mechanic's state is drawn the way the reference game
draws it, in the project's own generated art (D46): frozen blocks and closed
gates as ice with a count; a locked block with chains and a gold padlock
carrying the keys still required; a key as a gold key whose gem shows its
lock's colour (D47); a closed shutter as a slatted panel with a count; a
generator as a machine outside the frame whose screen always shows its next
block, with the number still queued; an elevator as lift doors with no wave
count. Every count sits on one shared badge.

**Why.** Observation of the reference game, from screenshots the owner
collected. Two of these change what the mechanics said about presentation:
M6 had the next block previewed on the target cells when a block in front
of the generator was grabbed, and Module 11 labelled an elevator with its
waves still to come. The reference game does neither.

**Consequence.** A generator machine sits outside the frame, so the camera
fit reserves its depth on every edge that has one. Module 16 specifies
2.4b; the animations — ice breaking, chains falling, the key flying to its
lock, doors opening with the wave rising, shutters lifting — are 2.4c.

**Rejected.** Keeping the wave count on elevators as a convenience: the
reference game withholds it, and how many waves are left is part of the
puzzle. Keeping the grab-time preview alongside the screen: two previews of
one block, one of them hidden until the player happens to grab the right
block.

---

## D49 — Open gates pull a block in

**Decision.** While a block is dragged toward an open gate it can leave
through, the gate pulls it: within `pullRangeCells` of the origin where the
block would arrive flush and aligned with that gate, the drawn block is
drawn a little toward that origin, more the closer it is, and the gate
glows faintly. Released within `captureRangeCells` of that origin while
still being led toward it, the block's move is that origin, so it arrives
and clears there (D25), instead of the nearest cell (D44).

**Why.** The owner, from the reference game: approaching a gate, the block
feels sucked in. Without it the gate's mouth feels dead, and a block left
half a cell short settles back and does nothing.

**Rules stay on the grid.** The captured move is still `Move(block,
origin)` to a whole-cell origin the block reaches in a straight line
through legal positions from where it was drawn, so it is reachable by
construction, as in D44, and the resolver decides the clear exactly as
before. The solver is unaffected: arriving at that origin was always a
move.

**Only when led toward it.** The pull and the capture apply only while the
pointer leads the block toward the gate's origin along that axis. Dragging
away, or across, never pulls the block back, and a release while moving away
settles to the nearest cell as before.

**Consequence.** `DragController` finds the pull's target and decides the
capture, in plain, tested code; `BoardView` draws the pull and the faint
glow. Module 22 specifies it.

**Rejected.** A purely visual pull with release unchanged: the block would
look caught and then settle back short of the gate, which reads as a bug.
Pulling the block all the way in on its own without a release: it takes the
decision away from the player.

---

## D50 — A prototype menu before the first WebGL build

**Decision.** Before Phase 3, the game gets a small front end in the Level
scene: a title screen with Play and Levels, a level select where every
level is playable and completed levels are marked, a Menu button in the HUD
and on the result panel, completed levels saved through `ISaveStore`, and a
closing message after the last level. Module 23 specifies it.

**Why.** The first WebGL build is also the first thing a studio will open.
Someone reviewing it spends a few minutes and should reach any mechanic at
once, so every level is open from the select. A Play screen also gives the
browser the first click it needs before audio or full screen. Without
saved progress, every reload of the page starts again at level 1.

**One scene.** The menu is an overlay built from code, as the result panel
is. A separate menu scene would need the chosen level to cross into the
Level scene, and the usual way is a static field, which the project rules
forbid.

**Small on purpose.** This is not Phase 6's Home and not Phase 4's save
model. The only progress kept is the set of completed levels; Phase 4 takes
it over, and Phase 6 replaces the screens. Module 21 placed a player level
select in Phase 6 and saving in Phase 4; this decision brings the smallest
useful part of each forward for the build.

**Rejected.** No menu at all: the build would open in the middle of level
1, and a reviewer would have no way to reach the later mechanics. Levels
that unlock in order: the real game's feel, but a reviewer would not see
past the first few.

**Later (D58).** The level select moves into a settings page and becomes
free play: every level stays open there, with no lives, gold or streak.
Play starts the campaign, which follows the reference game.

---

## D51 — The first build is published on itch.io

**Decision.** The Phase 3 WebGL build, and the builds after it, are
published on itch.io as an HTML5 upload: a ZIP with `index.html` at its
root, marked Mobile Friendly, portrait.

**Why.** It is free, it is where game portfolios and jam entries are
usually shown, it plays in the browser with one click, and it serves
Unity's compressed builds as they are: it sets `Content-Encoding` for
gzip files and for files ending in `.br`.

**Consequences.**
- Compression is gzip or Brotli without Decompression Fallback; the
  fallback would only add loader size and slower loading.
- The page's embed viewport matches the build's default canvas size, in
  portrait. On a phone itch.io always launches full screen, so the layout
  must already adapt to the screen (it does: the camera fits the safe
  area).
- `PlayerPrefs` lives in IndexedDB under a path that changes with each
  upload, so saved data does not carry over from one upload to the next.
  Module 23 accepts this for the prototype behind `ISaveStore`.
- itch.io's limits apply: at most 1,000 files and 500 MB extracted, 200 MB
  per file.

**Rejected.** GitHub Pages: it does not set `Content-Encoding` for Unity's
compressed files, so the build would need Decompression Fallback. Hosting
it ourselves: more work for no gain at this stage.

**Later (D86).** The save moves to `localStorage`, so it does carry over from
one upload to the next.

**Later (D87).** The build has its own page, which fills whatever frame it is
given, so the viewport no longer has to match the canvas size.

**Later (D89).** The build is gzip: itch.io does not send Brotli files on as
they are.

---

## D52 — Sound comes before the meta game

**Decision.** Audio and haptics, listed under Phase 7, are built now as
Module 25, before Phase 4's meta game. Sound effects come from Kenney's
CC0 packs. One toggle turns sound and vibration off together. Vibration
uses the browser's Vibration API, so the web build vibrates on Android and
not on iOS.

**Why.** The game has had no sound at all. For a portfolio piece aimed at
mobile studios, the feel of a move — the grab, the exit, the win — shows
more than an economy nobody sees in a short video, and the gameplay video
recorded next should have sound. CC0 packs carry no licence risk and need
no credit, and Kenney's packs cover interface, impact and jingle sounds
in one style.

**Consequences.**
- Phase 4 starts after Module 25. Phase 7 keeps notifications, screen
  transitions, privacy text and optimisation.
- Board sounds are tied to Module 18's presentation stages, so they stay
  in step with the animations and stop with them.
- iPhone players get sound but no vibration until a native build (Phase
  8).
- The toggle lives on the prototype menu until Phase 6 builds a settings
  screen; splitting sound and vibration waits for it.

**Rejected.** Making our own sounds now: slower, and not where the
portfolio's value is. A paid pack: unnecessary for a prototype. Separate
sound and vibration toggles: one button is enough on the prototype menu.

---

## D53 — Holding a block in front of a generator previews its next block

**Decision.** While the player holds a block that stands on any of the
cells a generator's next block needs, the board shows that block's
footprint on those cells: translucent cells in its colour, beneath the
blocks. Releasing the block hides it. The machine's screen keeps showing
the next block at all times (D48). Module 26 specifies it.

**Why.** A new screenshot from the reference game shows it: a red L held
in front of a generator, and the generator's next block, a red 2x2,
outlined faintly on its target cells, half hidden under the L. The owner
confirmed it appears only while the block is held. D48 had rejected this
grab-time preview on the belief that the reference game does not show it;
that part of D48 was wrong. The preview answers the question the player
has when grabbing that block: what comes in if I move it.

**Consequences.**
- D48's rejection of the grab-time preview is withdrawn; the rest of D48
  stands.
- M6 states the preview as presentation only; no rule changes.
- The decision of which generators preview is plain, tested code that uses
  the resolver's spawn origin, so the preview lands exactly where the
  block will spawn.

**Rejected.** Showing the preview at all times on free target cells: a
block spawns as soon as all its cells are free, and the owner saw it only
while a block was held. Showing the full block look (studs, marks) on the
board: the machine's screen already does, and a faint footprint reads as
"not there yet".

---

## D54 — The suggested time budget leaves time bonuses out

**Decision.** The Level Editor suggests `base + perMove * moves`, rounded
up, and no longer adds the level's time bonuses (M10). It shows their
total beside the suggestion as information. Module 27 makes the change.

**Why.** A level is won only when every block is destroyed, so every time
bonus reaches the countdown during any winning play. Adding the bonuses to
the starting budget as well gave the player the same seconds twice and
made bonus blocks pointless; levels 9 and 14 already had their bonuses
removed by hand. Without them, a bonus is a real cushion that rewards
clearing its block early, and the suggestion stays fair whenever the
solution reaches the bonus, since the solver does not model time (D12).

**Consequences.**
- M10 and Module 09's metric line now say the bonuses are shown, not
  added.
- Saved budgets of existing levels are unchanged.

**Rejected.** Subtracting the bonuses from the budget: the player could
run out before reaching a bonus that the solution clears late, and the
solver cannot see it. Subtracting a share of them: a tunable with no clear
right value; a designer who wants a tighter level edits the budget by
hand.

---

## D55 — Phase 4 is the meta core in four modules, visible from the start

**Decision.** Phase 4 is built as Modules 29 to 32: the save model (29),
the wallet and lives with `ITimeProvider` (30), the win streak, the joker
inventory, the store's rules and one `MetaGame` facade that a level result
is reported to (31), and the wiring into `Runtime` (32). Module 32 shows
gold and lives as plain text on the HUD and the menu, keeps a campaign
level from starting without a life, asks before an action that costs one
(D57), and moves the level select into a settings page as free play (D58).

**Why.** The roadmap planned Phase 4 with no UI, but a meta game nobody
can see adds nothing to the build a studio opens. Plain text and one
prompt are enough to show that the rules run; Phase 6 replaces them.
Splitting by subject keeps each module to one session, and each spec is
written when the module before it is merged, so no spec encodes guesses
about code that does not exist yet.

**Not in Phase 4.**
- Unlimited lives for a while (D20's invincibility): nothing grants it
  yet. It comes with the first reward or product that does, on the same
  timestamps as regeneration.
- Using jokers on the board: Phase 5. Phase 4 only counts them.
- The store, Home and the other screens, and insufficient-funds routing:
  Phase 6.
- Notifications, such as lives being full again: Phase 7.

**Rejected.** Pure C# only, wired in with Phase 6: the next build would
look unchanged after a whole phase. One large module: too big to plan and
review in one session.

---

## D56 — One versioned save, its rules in Meta and its JSON in Serialization

**Decision.** Everything the game keeps is one `SaveData`, saved under one
key as JSON with a `formatVersion` (D17). `Meta` owns the model and the
rules for loading it: what a missing, unreadable or too new save gives,
and how the two keys of Modules 23 and 25 are carried over. It reads and
writes the JSON through an `ISaveCodec` interface that `Meta` declares and
`Serialization` implements with `JsonUtility`. `Serialization` gains a
reference to `Meta`.

**Why.** One key is written in one step, so the wallet and the lives can
never be saved half. `Meta` has no engine references and therefore no JSON
reader; inverting the dependency keeps the loading rules in the tested
pure layer and the parsing in the one layer allowed to use `UnityEngine`
(D17). A key per subject would multiply the version and carry-over
handling.

**Consequences.**
- A section added later (the wallet and lives in Module 30, the streak and
  inventory in Module 31) raises `formatVersion`. A save written by an
  older version reads with that section at its default; a version newer
  than the game knows reads as unreadable and is never misread.
- The legacy keys `GateRush.CompletedLevels` and `GateRush.SoundOn` are
  read only when no new save exists, and the new save is written at once.
  They stay in the store and are ignored afterwards; `ISaveStore` gains no
  delete.
- Unreadable data gives the defaults with a logged warning, as in Module
  23, and loading never overwrites it; the next change does.
- D51 still applies: a new itch.io upload starts with an empty save.

**Rejected.** A codec in `Runtime`: the loading rules would leave the pure
layer. A hand-written text format in `Meta`, as `CompletedLevels` has:
fine for a list of ids, fragile for nested sections. A JSON library in
`Meta`: against `noEngineReferences` and D17's choice of `JsonUtility`.

---

## D57 — An attempt that is not won costs one life, when it ends

**Decision.** In the campaign (D58), a life is lost when the countdown
runs out, when the player leaves a level being played through Menu, and
when the player restarts a level being played. Starting an attempt needs
at least one life and spends none. Restarting from the result panel costs
nothing more: a loss has already cost its life, and a win costs none.
Leaving or restarting while playing asks first, stating that a life will
be lost (MECHANICS, Win and loss). Lives come back one at a time on UTC
timestamps, up to a cap (D20); the cap and the interval are configuration.

**Why.** The owner's account of the reference game: an abandoned attempt
counts as a lost one, whether the player leaves or starts over. Charging
when the attempt ends means a won level costs nothing and no attempt is
ever charged twice.

**Consequences.**
- With no life left, Play, Next and the loss panel's Restart do not start
  a campaign level; Module 32 says so in plain text until Phase 6 builds
  the real prompt. Free play is never blocked and never costs a life.
- The keyboard restart (R) follows the same rule as the button. The
  development keys (Page Down and Page Up, Module 21) and a level started
  from the editor tools cost nothing and need no life.
- Closing the tab during a level costs nothing. Accepted: the game cannot
  charge for an attempt it never sees end.

**Rejected.** Spending a life on starting and giving it back on a win: it
would also charge a closed tab, but every way a level can end well would
need a refund path. A free restart: the reference game charges for it.

---

## D58 — Campaign and free play: only the campaign counts

**Decision.** The game has two ways to play. In the **campaign**, Play
starts the campaign level, the next level in order not yet won in the
campaign, and Next goes on to the one after it. A campaign attempt costs
lives (D57), and a win pays the level's `goldReward` into the wallet and
into lifetime gold (D22) and counts for the win streak. In **free play**,
the level select, moved from the title screen into settings, starts any
level. Free play needs no life, costs none, pays nothing and leaves the
streak alone, and Next after a free-play win stays in free play. Where an
attempt was started decides which it is, not which level it is.

**Why.** In the reference game a won level is never played again: there is
only Next. This build is a portfolio piece, and someone reviewing it must
reach and replay any mechanic at once (D50), without being stopped by
lives and without farming gold and jokers through replays. Keeping the two
apart lets the campaign follow the reference game exactly.

**Consequences.**
- Campaign progress is its own section of the save (Module 31): the
  position of the campaign level in the level order. It is separate from
  the completed marks, so winning level 7 in free play neither skips it in
  the campaign nor takes away its gold.
- A level won either way is marked completed in the level select.
- After the last level the campaign is over: Play shows "All Levels
  Played" (Module 23), and free play stays open.
- Levels completed before Phase 4, carried over by D56, keep their
  completed marks; the campaign still starts at the first level.
- The level files' `goldReward` values are still placeholders; they are
  tuned together with the store prices in Module 31.
- Until Phase 6 builds the settings screen, Module 32 gives the title
  screen a Settings page holding the sound toggle and the level select.
  During free play the HUD shows "Free Play" where the lives would be.

**Rejected.** Every level open with the full meta game: replays would farm
gold and jokers, and a reviewer who loses a few times would be locked out
until lives come back. Paying only a level's first win: it stops the gold
farm, but not the streak farm or the lock-out. A hidden unlimited-lives
switch: a reviewer would neither find it nor see the meta game at work.

---

## D59 — Lives are a count and a timestamp, read against a clock

**Decision.** The lives are saved as a count and the UTC moment the next
life started to come back (D20). Every question about them takes the
current time from `ITimeProvider`: how many there are now, whether one can
be spent, how long until the next. The lives that came back while the game
was closed are counted when it is next asked. The cap is 5, a life comes
back every 20 minutes, and a new player starts with 500 gold (D22); all
three are configuration, in a `MetaConfig` asset.

**Why.** A running timer stops with the tab; a timestamp does not, and it
makes the rules testable by moving a fake clock instead of waiting (D19).
Settling the count only when asked keeps the saved state small and exact.

**The rules.**
- At the cap no life is coming back. Losing one at the cap starts the wait
  at that moment; losing one below the cap leaves the wait running.
- Each full interval since the wait started gives one life, up to the cap;
  the part of an interval already waited is kept.
- A clock that reads earlier than the wait's start gives nothing and
  starts the wait again from the current time (D20's guard). Setting the
  clock back can cost a part of an interval, never gain a life.
- A saved count above the cap, after the cap is lowered, reads as the cap.

**Rejected.** Saving a "lives full at" moment instead: it is the same
information, but a lowered cap or a changed interval would make it wrong.
Counting down a timer in `Update`: it stops when the tab closes. Taking
`DateTime.UtcNow` directly in `Meta`: untestable, and it hides the
dependency D19 makes explicit.

---

## D60 — A section missing from an older save takes its default from the rules

**Decision.** Format version 2 adds the wallet and the lives. When a save
of an older version is read, every section that version did not have takes
the value a new player would get, built from the same `MetaRules` the game
runs with: the starting gold and full lives. The codec is given the rules
for this, and builds those defaults through the `Meta` types themselves,
not with numbers of its own.

**Why.** "Full lives" depends on the configured cap, which the codec
cannot know otherwise. Passing the rules in keeps one source for every
default, so a save read from version 1 and a save created fresh can never
disagree. It is the rule D56 left for this module.

**Consequences.**
- A player who played before Module 30 starts it with 500 gold and full
  lives.
- Values a codec would never write, such as negative gold or lives, read
  as unreadable rather than being corrected.

**Rejected.** Defaults hard-coded in the codec: a second copy of the
configuration. A separate "section missing" flag returned to the
repository: more surface for the same result.

---

## D61 — The win streak pays jokers at thresholds

**Decision.** Each campaign win adds one to the win streak; any campaign
loss (D57: the countdown running out, leaving or restarting while playing)
sets it back to 0. Free play never touches it (D58). When the streak
reaches a threshold, the player gets that threshold's jokers: 1 Clock at 3
wins, 1 Rocket at 5, 1 Broom at 10. Past the last threshold the streak
keeps counting with no further reward. The best streak is kept beside it.
The table is configuration.

**Why.** Jokers are the reward that matters to a player who is on a run,
and they make the inventory real before Phase 5 lets them be used. A fixed
table is easy to read and to test; reaching a threshold again after a loss
pays again, which is what a streak is for.

**Consequences.**
- A new player starts with 1 of each joker, so Phase 5 can show them at
  once; this too is configuration.
- Phase 4 only counts jokers. Using one on the board is Phase 5.

**Rejected.** Gold for every win of a streak: gold already comes from each
win (D58). A table that repeats after the last threshold: it would make
long streaks a farm. A streak counted in free play: replays would farm it
(D58).

---

## D62 — The store sells jokers and a refill for gold

**Decision.** The store's rules are in `Meta`: a Clock costs 100 gold, a
Rocket 200, a Broom 300, and refilling the lives to the cap costs 300. A
purchase that the balance cannot pay changes nothing. Refilling full lives
is refused and costs nothing. Every level pays 50 gold for a campaign win;
that value is level data, set in the Level Editor. The prices are
configuration.

**Why.** The store's screen is Phase 6, but whether a player can afford
something is a rule, and screens ask `Meta` (ARCHITECTURE, UI). With 500
starting gold and 750 from the whole campaign, a player can buy a few
jokers or refills, and gold is worth something without being scarce in a
portfolio build.

**Consequences.**
- Module 32 shows no store yet; the rules are tested and wait for Phase 6.
- The refill price is the same whatever the number of lives missing.

**Rejected.** A refill priced per missing life: harder to read on a button
for little gain. Real-money products: not in a portfolio build (reversed by
D72: gold packs are sold through a simulated purchase service).

---

## D63 — One MetaGame object takes every campaign result and purchase

**Decision.** `Runtime` changes the meta game only through `MetaGame`,
which holds the save and the rules and reads the time from
`ITimeProvider`. It reports a campaign win with the level's gold reward, a
campaign loss, a joker bought and a refill; free play reports nothing.
Each call returns what changed, and the caller saves the whole save after
any call that changed it (D56). The campaign's position in the level order
is a section of the save, advanced by a campaign win.

**Why.** One entry point keeps the rules of D57, D58, D61 and D62 together
and testable without a scene: "win three, lose one, wait forty minutes" is
a unit test. Returning results instead of saving inside keeps `MetaGame`
free of the store and lets `Runtime` keep its one save path
(`SaveOrWarn`).

**Consequences.**
- `Meta` still knows nothing of `Core`: the gold reward is passed in, and
  whether the position is past the last level is the catalog's question.
- Format version 3 adds the streak, the best streak, the campaign position
  and the jokers. An older save reads them as a new player has them (D60):
  a streak of 0, the campaign at its start and the starting jokers.

**Rejected.** Saving inside `MetaGame`: it would need the store and
duplicate the bootstrap's handling of a failed save. Separate services for
each subject: more wiring for the same rules.

---

## D64 — The prototype front end shows the meta game in plain text

**Decision.** Module 32 wires `MetaGame` into the prototype front end of
Module 23 (D50) without Phase 6's screens:

- The title page shows the gold and the lives as text, with the time to
  the next life, and has Play and Settings. Settings holds the sound
  button and the level select, which starts free play (D58).
- Play starts the campaign level. With no life it shows "No lives" with
  the time to the next life and a refill button priced from the rules,
  unavailable when the balance is short (D62).
- During a campaign level the HUD shows the gold and the lives; during
  free play it shows "Free Play" where the lives would be.
- Menu and Restart while a campaign level is being played open a
  confirmation that a life will be lost (D57). While it is open the
  countdown and the board stop; "Keep playing" resumes.
- A campaign win's result panel adds one line, the gold earned. The streak
  and its rewards are not shown until Phase 6's Win Streak screen.
- The development tools (a level started from the editor, Page Down and
  Page Up) play free play: no life needed, none spent, no gold or streak.

**Why.** The meta game has to be seen to be judged, and a refill button is
the one store action that a player out of lives needs, so it shows the
store's rules at work without building the store. Pausing during the
confirmation keeps the prompt from costing the player time they did not
choose to spend. The development tools must never drain the owner's lives
while testing.

**Consequences.**
- Every text, size and colour of the new elements lives in
  `RuntimeConfig`, with checks in `Problems()`, as Module 23's do.
- The bootstrap saves after every `MetaGame` call that changed the save,
  through `SaveOrWarn`; a win saves once for its completed mark and its
  gold.
- Phase 6 replaces these screens; their rules stay in `Meta`.

**Rejected.** Showing the streak on the result panel: the owner prefers
the panel to stay simple. Keeping the countdown running behind the prompt:
it would punish reading it. A campaign for the development tools: testing
a level would cost lives.

---

## D65 — A joker is spent only on a valid use, and bought at once when none is left

**Decision.** Phase 5 is built as Module 33, the rules (tests for the
existing joker entry points of D9, `MetaGame` spending jokers, the session
applying them), and Module 34, the joker bar, targeting and presentation.
In the campaign a joker comes from the inventory (D61). When none of that
kind is left, its button shows the store price (D62) and pressing it buys
one and uses it at once, if the balance covers it. A joker is spent only
when its use is valid: a Rocket needs a targetable block (D11), a Broom
needs at least one targetable block showing the chosen colour, and a Clock
needs a level being played with a countdown. The Clock adds 20 seconds. A
Rocket or Broom is aimed by tapping a block: the Rocket clears that
block's outer colour; the Broom sweeps that block's colour. The countdown
keeps running while the player aims.

**Why.** Spending a joker on a tap that does nothing would feel like a
theft. Buying on the spot is how the genre sells boosters, and the store's
rules already exist. Aiming by tapping keeps one gesture for both targeted
jokers, and leaving the clock running keeps the pressure the countdown
exists for (D12).

**Consequences.**
- A frozen block can be hit by a Rocket and swept by a Broom (D11), but
  tapping it cannot choose the Broom's colour, since that colour is hidden
  from the player (M3, D13).
- Using a joker does not touch the win streak, and a level won with jokers
  is an ordinary win.
- The Clock's seconds are configuration in `MetaConfig`.

**Rejected.** A Broom colour palette: a second control for the same
choice. Pausing while aiming: the player could stop the clock at will.
Spending the joker before checking the target: an invalid tap would cost a
joker.

---

## D66 — Free play has its own jokers, three of each per level

**Decision.** A level played in free play (D58) starts with 3 of each
joker, its own allowance, separate from the campaign inventory. The
allowance is not saved, comes back full on Restart and on every new level,
and cannot be topped up: at 0 the button is unavailable. Free play never
reads or spends the campaign inventory or gold. The count is
configuration.

**Why.** Someone reviewing the build should be able to try every joker on
any mechanic, which free play exists for, without draining the campaign's
economy or being given an endless supply that hides what a joker costs.

**Consequences.**
- The allowance lives in `Runtime`; `MetaGame` still hears nothing of free
  play.
- The development tools play free play (D64), so they get the allowance
  too.

**Rejected.** Unlimited jokers in free play: nothing would show that they
are scarce. Sharing the campaign inventory: a reviewer would spend the
campaign's jokers on replays. A saved free-play inventory: more state for
a convenience.

---

## D67 — A Rocket or Broom button selects the joker; a tap on a block uses it

**Decision.** Pressing the Rocket or Broom button selects that joker, and
the next tap on a valid block uses it at once, with no confirmation.
Pressing the same button again unselects it; pressing the other one
switches. A tap that is not a valid use (an empty cell, a block under a
closed shutter, a frozen block for the Broom) does nothing and keeps the
selection. Menu, Restart, the confirmation, the end of the level and a new
level clear the selection. Nothing is spent until the tap is valid (D65).
The Clock has no target: its button uses it at once. While a joker is
selected, a press on the board never starts a drag.

**Why.** The reference game puts a joker to work the moment its button is
pressed, so a button pressed by mistake is a joker lost, one of its more
irritating sides. A confirmation step would slow a game built on quick
moves. Selecting without spending keeps the same two taps and makes a
mistaken press free: press again, or simply keep playing.

**Consequences.**
- A selected joker is shown on its button; the countdown keeps running
  while one is selected (D65).
- In the campaign, a joker the player holds none of is bought on the valid
  tap, not on the button press.
- The selection belongs to the level being played and is never saved.

**Rejected.** Using the joker on the button press, as the reference game
does: a mistaken press costs a joker. A confirmation after the tap: a
third step in a fast game. A tap elsewhere cancelling the selection: a
near miss on a small block would throw the choice away.

---

## D68 — Phase 6 builds the screens as uGUI prefabs in a UI assembly

**Decision.** Phase 6 replaces the prototype front end (D50, D64) with
real screens, built as uGUI prefabs laid out in the Editor and driven by
code in a new `GateRush.UI` assembly. The game stays in one scene. Home
and two more tabs sit at the bottom, Store, Home and Leaderboard, and
Profile, Settings and Win Streak open over them on a navigation stack. The
layout follows the reference game; its art does not (D69). The interface
stays in English. Six modules, each spec written when the one before it is
merged:

- 6.1 the UI foundation: the assembly, the tabs and the overlay stack, the
  theme, the shared button and top bar prefabs, and Home in place of the
  prototype title page;
- 6.2 the Store, and routing to it when the gold is short;
- 6.3 the Win Streak: Home's progress bar and the ladder screen;
- 6.4 Profile and Settings (D71);
- 6.5 the Leaderboard (D70);
- 6.6 the level's own interface (HUD, joker bar, result panel,
  confirmation, no-lives page) in the new theme, as prefabs. (D74 splits
  it into 6.6 and 6.7; the no-lives page became the Lives overlay in
  Module 35.)

**Why.** Screens built from code were right for a prototype, but every
layout tweak went through code and nothing could be seen in the Inspector.
Prefabs are how mobile studios build interfaces, and they let the owner
lay out a screen directly. Screens hold no rules: they ask `Meta`, which
is tested (ARCHITECTURE, UI).

**Consequences.**
- `GateRush.UI` references `Runtime`, `Meta` and `Platform`; nothing
  references it but the scene. The prototype menu in `Runtime/UI` is
  removed when Home replaces it.
- The store sells only what D62 sells, for gold. No real-money purchases,
  live events, notifications (Phase 7), music, social sign-in or account
  deletion. (D72 adds gold packs for real money through a simulated
  purchase service.)
- English text lives on the prefabs and in configuration; localization
  would be a later module.

**Rejected.** Keeping screens built from code: the owner could not lay
them out. UI Toolkit: less common in the studios this portfolio targets,
and the game already runs on uGUI. One scene per screen: a scene load for
every tab.

---

## D69 — The interface uses CC0 art and an open font, never the reference game's art

**Decision.** The screens take the reference game's layout and nothing of
its art. Buttons, panels and toggles come from Kenney's UI Pack, icons
from Kenney's Game Icons and Board Game Icons, and avatars from Kenney's
Animal Pack Redux, all CC0. Text uses Fredoka, under the SIL Open Font
License. The packs and the font live under
`Assets/ThirdParty/`, and README credits them. Colours, sizes and the font
are one theme the screens share.

**Why.** Copying a published game's characters or icons would be a
copyright problem and would read as a clone in a portfolio. The owner has
no art of his own; these packs are free for any use, consistent in style
and close enough to the genre's look. A credits section shows the licences
were checked.

**Consequences.**
- Art can be replaced later on the prefabs without code changes.
- One exception to CC0 (Module 42): the joker icons and the settings cog
  come from game-icons.net under CC BY 3.0 (Clock, Rocket and cog by
  Lorc, Broom by Delapouite), because no CC0 pack had a clear rocket or
  broom. README credits them, and the licence sits beside the files.
- Only the sprites the screens use are imported, at the packs' larger
  size, so they stay sharp on phones.
- Fredoka is imported as a TextMeshPro font asset. It lacks Ğ, ğ, İ, Ş
  and ş; the interface is English, and Module 38 (6.4) adds Nunito
  ExtraBold, also under the SIL Open Font License, as a dynamic fallback,
  so player names can use them.

**Rejected.** The reference game's assets: not ours. Drawing art now: not
the point of this phase. Plain rectangles: a portfolio screen should look
finished.

---

## D70 — The leaderboard sits behind a service; the first one is local and honest

**Decision.** The Leaderboard screen reads its rows from an
`ILeaderboardService` in `Platform`. The first implementation is local: it
returns only the player's own entry, ranked on lifetime gold (D22), with
the name and avatar of D71. The screen says that the online leaderboard is
not connected. There are no weekly, world or country tabs.

**Why.** There is no server, and a table of invented players would not be
honest in a portfolio. The interface shows the screen working and where a
backend plugs in, as `ISaveStore` and `IHaptics` already do.

**Consequences.**
- A real backend is a new implementation of the service, not a change to
  the screen.
- Tests can give the screen any rows through a test implementation.

**Rejected.** Invented players: dishonest (reversed by D73: labelled demo
players). A real backend now (Firebase, PlayFab): a large detour, and
awkward in a web build. A "Coming soon" tab: shows nothing of the
architecture.

---

## D71 — The player has a name, an avatar and a haptics setting, saved in format 4

**Decision.** The save gains the player's name, the chosen avatar and
whether haptics are on, and its format becomes version 4. A new player,
and an older save, get the name "Player", the first avatar and haptics on,
from the rules (D60). A name is trimmed and 1 to 16 characters long.
Profile shows and edits the name and avatar; Settings has a Haptics toggle
beside Sound.

**Why.** The leaderboard needs a name and a face, and Profile is where a
player sets them. Haptics could only be switched off with the sound;
players expect a toggle of its own.

**Consequences.**
- `TryFromDto` carries a version 3 save forward with the defaults (D56,
  D60).
- Profile's statistics come from what the save already holds: levels
  completed, the campaign level, the best streak and lifetime gold. A
  first-try win count is not tracked.
- The characters a name may use, and how the avatar is saved (by its id,
  never its position), are set in Module 38's spec.

**Rejected.** A name only on the leaderboard: Profile is the natural
place. Free-form avatars (photos): needs storage and moderation.

---

## D72 — Gold is sold for real money through a purchase service; the first one is simulated

**Decision.** The Store sells gold packs for real money as well as the
jokers and the refill of D62. Purchases go through an `IPurchaseService`
in `Platform`. The first implementation, `SimulatedPurchaseService`,
charges nothing: every purchase opens a test sheet that names the pack
and its price, says that the store is simulated and no money is charged,
and asks Buy or Cancel. The Store page says the same in a line that is
never hidden. A pack's gold is a rule in `Meta`; its price text belongs to
the service. Bought gold goes into the balance and never into the lifetime
gold. When a gold purchase is refused for want of gold, a Not Enough Gold
prompt gives the shortfall and a Get Gold button to the Store's packs.
Three packs: 500 gold for $0.99, 1,500 for $2.49 and 4,000 for $4.99;
they are configuration.

**Why.** A store that sells only for gold cannot help a player who is out
of gold, so there is nothing to route to. The money loop, gold running
short, an offer, a purchase, is the core of a free-to-play puzzle game and
what the studios this portfolio targets build every day; it has to be
shown working. A service interface keeps a real store a new
implementation, as `ISaveStore` does and `ILeaderboardService` will
(D70), and
the simulated one keeps the build honest: nobody can mistake it for a
real charge.

**Consequences.**
- D62's rejection of real-money products and D68's "no real-money
  purchases" are reversed for gold packs only. Jokers and the refill are
  still bought with gold.
- The leaderboard ranks on lifetime gold (D22, D70), so buying gold
  cannot raise a player's rank.
- No save change: gold already lives in the save, and a simulated store
  has no receipts to keep.
- The in-level purchase of a joker when the gold is short (D65) is routed
  in 6.6, with the level's own interface.

**Rejected.** A Store that sells only for gold with a dead "Not enough
gold" message: shows nothing of the loop. A free gold gift in place of
packs: a new rule that still would not show a purchase. A sheet that
imitates Google Play or the App Store: it would look like a real charge.
Counting bought gold in lifetime gold: the ranking could be bought.

---

## D73 — The first leaderboard ranks the player among labelled demo players

**Decision.** The first `ILeaderboardService` (D70) is simulated: twenty
demo players from configuration, each an invented name, an avatar and a
lifetime gold score, with the player ranked among them on their own
lifetime gold (D22). The Leaderboard page says "Demo players. The online
leaderboard is not connected." in a line that is never hidden while the
table is simulated. The demo scores spread from 40 to 980, so the
campaign's 750 gold climbs most of the table but not to the top
(doubled to 80 to 1,960 for the thirty-level campaign, D75).

**Why.** A table with one row shows almost nothing of the screen: no
ranking, no scrolling, no highlighted row among others. The Store already
simulates a real-money purchase under a label (D72); the leaderboard
follows the same rule, simulated and said to be, so no one mistakes it
for real players.

**Consequences.**
- D70's rejection of invented players is reversed for labelled demo
  players only; the service interface and a real backend as a new
  implementation stand.
- Demo names are invented handles, never a real person's or brand's
  name, and pass the player name rule (Module 38).
- Bought gold never raises the player's rank (D22, D72).

**Rejected.** Only the player's own row (D70's first form): an empty
screen in a portfolio. Unlabelled demo players: they would pass for real
ones. Demo scores that move over time: more invention for little gain.

---

## D74 — The level's interface is two modules, with gold bought inside a level

**Decision.** The last part of Phase 6 is two modules. 6.6 (Module 40)
moves the HUD and the joker bar to prefabs in the new theme and adds gold
bought inside a level: in the campaign, a joker the player holds none of
and cannot afford can be pressed, and its press opens Not Enough Gold over
the level; Get Gold opens the gold packs there. While either is open the
countdown and the board stop, and the level goes on when they close; the
player then presses the joker again. 6.7 (Module 41) moves the result
panel, the leave and restart confirmation and the introduction card to the
new theme. The confirmation also says that the win streak will be lost
when there is one. The result panel stays without the streak (D64). The
introduction card keeps its drawings and flow and only takes the new
theme's panel, font and close button.

**Why.** The two parts differ: the HUD and the bar are on screen for the
whole level and carry the in-level purchase, while the panels open at its
edges. Split, each module stays reviewable. Buying gold without leaving
the level is the genre's usual loop, and leaving would cost a life (D57).
A player who leaves a level on a streak should know the streak goes too.

**Consequences.**
- Phase 6 has seven modules, 35 to 41.
- A campaign joker's button can be pressed when the balance is short;
  `JokerButtons` changes accordingly. Free play is unchanged (D66).
- The in-level overlays reuse the front end's prefabs; nothing is bought
  for the player on return.

**Rejected.** One module for all five parts: too large to review. A
greyed button with no route to gold: the loop of D72 would stop at the
level's edge. Sending the player to the Store: a life lost to buy gold.
The streak on the result panel: the owner keeps the panel simple.

---

## D75 — The campaign is thirty levels, with each new thing spread out

**Decision.** The campaign grows from fifteen levels to thirty. The
fifteen existing levels are kept and re-ordered, and fifteen new ones are
placed between them, so that each new mechanic or joker is followed by one
or two levels that practise it before the next arrives. The order is:

- 1 to 3: the tutorial, the base rules, a harder base level.
- 4 layered blocks, 5 the Clock (D76), 6 practice, 7 axis-restricted
  blocks, 8 practice, 9 count-gated blocks, 10 the Rocket, 11 count-gated
  gates, 12 a mix, 13 time-bonus blocks, 14 practice, 15 the Broom.
- 16 locks and keys, 17 practice, 18 shutters, 19 practice, 20 a mix,
  21 generators, 22 practice, 23 elevators, 24 practice, 25 a mix.
- 26 to 29: harder mixes. 30: the existing final level.

The existing levels keep their content and take positions 1, 2, 4, 6, 7,
8, 9, 11, 12, 13, 16, 18, 21, 23 and 30. The new levels are designed with
the solver, which checks that each is solvable and measures it, and are
delivered in batches of five that the owner plays before they are merged.

**Why.** After Phase 6 the mechanics are finished and what is left is
polish, including jokers that unlock with their own introductions (D76). In
fifteen levels, levels 10 to 14 each introduced a new mechanic in a row,
with no level to practise any of them. Thirty levels leave room for that,
and for the three joker levels, without a new mechanic.

**Consequences.**
- The mechanic introduction cards (Module 19) follow the new order by
  themselves: a card shows on the first level a mechanic appears in.
- A campaign win still pays 50 gold, so the whole campaign pays 1,500. The
  store prices (D62) stay; the demo leaderboard's scores (D73) are spread
  again so that a player who finishes the campaign climbs most of the
  table and still does not reach the top.
- The campaign position in the save is a position in the level order
  (D58). A save made before the re-order points at the level now in that
  position, and completed marks follow the level files. The build is not
  released, so saves made before the change are reset by hand, and the
  next build's notes say so; the save format does not change.

**Rejected.** Keeping fifteen levels and moving the jokers into them: the
last five levels would stay one new mechanic each. New levels only at the
end: the dense stretch would stay. A save migration for the re-order: no
released save needs one.

---

## D76 — Each joker unlocks at a campaign level and is introduced there

**Decision.** In the campaign, the Clock unlocks at level 5, the Rocket at
level 10 and the Broom at level 15; the levels are configuration. A joker
is unlocked once the campaign position has reached its level, so it stays
unlocked after that level and for a finished campaign. A new player starts
with no jokers, and reaching a joker's level gives one of it. On that level
a "New Joker" card in the introduction card's theme shows the joker's
icon, name and one sentence on what it does; after it closes, the joker's
button is marked until the joker is first used. Each of the three levels
is designed so the joker helps.

A locked joker's button shows a lock and the level it opens at ("Lv 10")
and cannot be pressed. The Store shows a locked joker locked and does not
sell it. A streak reward (D61) for a locked joker is added to the
inventory as usual and appears when the joker unlocks. Free play is
unchanged: every joker is available there, three of each (D66).

**Why.** Jokers open at set levels with their own introductions, as the
genre does. Meeting all three at level 1, before the board's rules are
clear, teaches none of them; one at a time, each with a level built for it,
teaches each. Giving one on unlock lets the introduction say "try it" with
something to try.

**Consequences.**
- `Meta` decides whether a joker is unlocked from the campaign position
  and the configured levels, and gives the joker when the position
  reaches its level; the save format does not change for unlocking.
- The starting jokers of D61 become 0 of each, by configuration.
- The joker bar and the Store draw a locked state; the leave confirmation
  and the in-level gold loop (D74) never offer a locked joker.

**Rejected.** Jokers open from the start: all three would arrive before the
rules they act on are clear. Unlocking by streak or gold: harder to explain
than a level. Separate tutorial levels outside the campaign: the unlock
level is the tutorial. Hiding a streak reward until unlock by not giving it:
the reward would be lost.

---

## D77 — The interface art is redrawn with an image generator

**Decision.** Phase 7 replaces the interface's Kenney look with a richer,
glossy style in the spirit of the Turkish puzzle studios the portfolio is
aimed at. The art is generated with an image generator (ChatGPT) from a
written style guide: palette, button and panel shapes, outline, light
direction and the list of sprites needed. The owner generates the
images; they are cleaned, trimmed, given their 9-slice borders and sized
before they enter the project, under `Assets/Art/`. The prompts never use
another game's screenshots, names or characters. README credits the art
as AI-assisted. Kenney's avatars and any sprite not redrawn stay as they
are (D69). (Module 45 redrew the avatars too: thirty animal avatars in
the same style replace Animal Pack Redux. Kenney's white button glyphs
stay.)

**Why.** Generated art can bring the interface to the genre's level. The
owner has no artist; CC0 packs look flat next to the studios' games. A style
guide keeps the generated pieces consistent with each other.

**Consequences.**
- D69's rule of CC0 art and open fonts gains this exception; the fonts
  stay.
- The prefabs and the builder take the new sprites; colours and sizes
  stay in `UiConfig` and the builder's constants, so no rule changes.
- The larger joker bar found on the Samsung M33 build is done with the
  new art.

**Rejected.** Imitating a named game's screens: a clone in a portfolio and a
copyright risk. Commissioned art: no budget. Keeping Kenney: it looks flat
next to the genre's games.

---

## D78 — Hand-made prefab values are set by one editor command

**Decision.** The values of the hand-made prefabs (Button Close, Button
Primary, Button Round, Button Secondary, Level Button, Top Bar, Tab Bar,
Home Page), which `UiPrefabBuilder` nests and never writes, are no longer
changed by hand in the Inspector. One permanent editor command,
`HandMadePrefabSettings` (*Gate Rush → Apply Hand-Made Prefab Settings*),
holds them as named constants and sets them by Hierarchy path. It compares
each value first and saves a prefab only when something differs, so it is
safe to run at any time. A new hand-made change is added there as a
constant and a step, not as a new one-shot script.

**Why.** The owner's Editor steps for Module 45 were long lists of fields
to find and type in, across nested prefabs with overrides; mistakes were
easy and tiring to hunt. A command makes the change exact and repeatable,
and keeps the values in code, where review and tests see them.

**Consequences.**
- The rule of D68 stands: the builder still never writes a hand-made
  prefab. The command is a separate, idempotent step the owner runs
  before *Build UI Prefabs*.
- `HandMadePrefabSettingsTests` read the real prefabs and fail until the
  command has run, so a forgotten step shows up in the test run.
- The command lives in `GateRush.UI.Editor` and never ships in a build.

**Rejected.** Inspector steps in each report: the problem. A one-shot
script per change, deleted afterwards: the values and their tests would
go with it. Letting the builder write the hand-made prefabs: they are
hand-made so the owner can lay them out; the command only sets what a
module decides.

---

## D79 — The board is restyled to the interface's look, still generated by code

**Decision.** Phase 7 brings the board to the glossy look of the new
interface (D77): blocks with one dark purple outline on every colour, a
lighter top and a darker lip, a white gloss band and glossy studs; a
palette in the interface's family; a dark purple frame and floor;
glossy gate openings; a plain purple background; and every mechanic's
state visual in the same style. The board's art stays generated by the
editor tool from one recipe and tinted per colour (D46). The owner first
generates a target image of the board and one of the mechanics with the
image generator; once approved they are kept in `docs/media` as the
reference the recipe is tuned against, and never ship.

**Why.** Next to the new interface the Phase 2 board reads as
unfinished, and the board is what the player looks at most. The board is
drawn by code from tiles, in any shape and colour, so generated sprites
cannot replace it; but a target image fixes what "finished" means before
any code, and the recipe keeps the result tunable and deterministic.

**Consequences.**
- The outline and the gloss are drawn untinted, so they look the same on
  every colour; the rest stays greyscale and tinted.
- Where the interface already has a piece the board needs, such as the
  red count badge, the board may use the interface's sprite.
- Rules, sizes, layout and timings do not change; the introduction cards
  follow because they draw with the board's art.

**Rejected.** Drawing the blocks by image generator: a block can be any
shape and colour, and the pieces would never line up. Hand-drawing the
board's sprites: D46's reasons stand. Leaving the board as it is: it is what
the player looks at most, and it would be the least finished part.

---

## D80 — The board is shaded by a lit model, not drawn with outlines

**Decision.** The board's art keeps D79's aim and D46's method but not
D79's drawing: blocks, the frame, gates and every mechanic are shaded
from a height field lit by one light, with ambient, diffuse and specular
terms and ambient occlusion, instead of a dark outline, a darker lip and
a white gloss band. A block's edge rises as a quarter circle; its face
sprite holds the grey shade and two board shaders add the specular, so a
block is still one greyscale sprite set tinted per colour. Each look is
first rendered by a small reference script and approved, and the recipe
is ported to match it.

**Why.** Built from hand-placed bands, the target's look read as flat
and artificial in play, however the bands were tuned. A lit height field
gives the soft, plastic toy-brick look of the reference games from a few
physical values, keeps every shape seamless because each pixel depends
only on its distance to its own piece's edge, and can be checked pixel
by pixel against the reference.

**Consequences.**
- No outline, lip or gloss band on the board; the measured targets of
  Module 46 for them no longer apply. A soft floor shadow sits under
  every raised body instead.
- Parts of a fixed colour (ice, gold, metal, the frame) are baked in
  colour from `RuntimeConfig`; parts whose colour varies stay grey and
  are tinted at runtime.
- The board paints its own count badge rather than using the interface's
  sprite, which D79 allowed.
- Rules, sizes, layout and timings are unchanged, as D79 required.

**Rejected.** Tuning the outlined look further: several rounds did not
lift it. Hand-painted or generated block sprites: D46's and D79's
reasons stand. A real 3D board: it would change the rendering, the board
fit and the WebGL cost for a look the 2D model already reaches.

---

## D81 — Effects stay cheap, and the win is the panel and the gold

**Decision.** The effects of Phase 7 are a handful of pooled sprites
moved by tweens, in the board's lit art (D80) and the interface's own
sprites: no particle systems, post-processing, render textures or new
materials, and nothing created or destroyed per piece during play. A win
is shown by the result panel's entrance and the gold flying to its
counter; the board does not celebrate.

**Why.** The game ships to phones through WebGL, where draw calls,
overdraw and garbage collection cost more than on a desktop, and the
reference games keep their effects light. A confetti celebration was
built and played: it delayed the panel and added little the panel and
the coins do not already say.

**Consequences.**
- The board's debris comes from one pool made once per view; caps per
  block and per move bound every burst.
- Optional extras that double draw calls, such as the cubes' specular
  layer, are generated but off by default.
- Gold is held on screen at its old value until the last coin lands, so
  the counter always ends on the wallet.
- Interface motion (presses, tab and overlay transitions, the screen
  fade) re-batches its canvas only for its own short duration; the fade
  has its own one-Image canvas.

**Rejected.** A win celebration on the board: tried and removed.
Particle systems for the debris: more flexible, but heavier on WebGL and
harder to keep deterministic than seeded layouts. Creating and
destroying a GameObject per piece, as Phase 2 did: avoidable garbage on
every exit.

---

## D82 — The web build is the release, and Phase 8 closes the project

**Decision.** Gate Rush ships as its WebGL build on itch.io and nothing
else: no Android or iOS build is made. Phase 8 publishes the finished
game, rewrites its itch.io page and README, and closes the project; work
moves to the next portfolio project.

**Why.** The game is a portfolio piece, and its readers open a link. A
browser build reaches them on a desktop or a phone without an install,
and the code, the documents and the tests are where the engineering
shows. A phone build would bring the optimisation deferred at the end of
Phase 7, native haptics and a store's requirements, for little a
reviewer would see.

**Consequences.**
- The README and the itch.io page name the web as the only target; the
  README's mention of Android is removed.
- The phone optimisation stays deferred, with its list in the roadmap's
  Phase 7, should a phone build ever be made.
- Native haptics, which Module 25 left for Phase 8, are not built; the
  browser's Vibration API remains the only vibration.
- Sound is checked in the web build itself, since the web encodes clips
  differently from the Editor (Module 25).

**Rejected.** An Android build for the portfolio: an APK is harder for a
reviewer to open than a link, and it would add the phone work above. More
polish before release: Phase 7 delivered the polish it planned.

---

## D83 — Lives ignore a clock set back and restored; an unreadable save is kept

**Decision.** `Lives` keeps its own clock in memory that only moves
forward by the real time between readings, and the saved wait start
never moves back; regeneration still runs on real time while the game is
closed (D20). An unreadable save is copied to a backup key before the
first new save replaces it, and a different backup is never overwritten.

**Why.** An independent code review reproduced two faults: setting the
device clock back and then restoring it refilled every life (one life
and ten real minutes became five), breaking D20's guard; and an
unreadable save was silently replaced by a new player's save on the next
win or loss.

**Consequences.**
- Module 30's lives rules and its Resolved section describe the new
  rule; 14 tests cover both fixes, including 200 seeded set-back and
  restore sequences.
- A clock set forward still gives the lives it reads; without a trusted
  clock this cannot be prevented, and D20 only guards the backward
  direction.
- The level countdown running through a paused or hidden tab is a
  separate finding and is not changed here.

**Rejected.** Keeping the old rule that restarted the wait at the earlier
time (the fault itself); resetting the save to defaults without a backup
(loses progress on a single bad field).

---

## D84 — The interface takes one colour family per theme

**Decision.** The interface is redrawn (Module 50). Panels, buttons, bars and
the board's tray take one colour family, which changes with the campaign:
blue by day, purple at sunset, navy at night, on the same levels as the
paintings. The surfaces are generated by code from the config's theme
colours; the painted icons, avatars and paintings of D77 stay, and so does
all block, gate and mechanic art. One editor command applies the whole look.

**Why.** The menu was a bright painted town and the level a dark purple
board, with buttons in several colours of their own, so the two did not read
as one game and the interface competed with the blocks. In one quiet family
the blocks and gates are the most colourful things on the screen, which is
where the player must look.

**Consequences.**
- The level's background is a blurred sky from the theme's painting instead
  of the plain purple of D79, and one tray replaces the frame's bars.
- D77's painted button, panel, pill, bar and ribbon sprites are replaced.
- Lives are no longer shown inside a level; the menu shows them.
- The surfaces need no image generator, so a colour changes in the config.
- A stretched nine-slice squeezes its gradient into one band, so cards and
  buttons are baked once for each height they are used at. That costs about
  one more atlas page and needs no new material or shader.
- The project blends in linear light, so an alpha read off a design in screen
  colours looks weaker in the game. The scrim, the muted text and the tinted
  rows store the alpha that gives the intended result as drawn.
- The interface's font is Baloo 2 ExtraBold. Its font asset carries one scale
  (1.04) and the line box the layout was built on: every size, line pitch and
  popup height keeps its meaning instead of being tuned again. Nunito, the
  fallback, is scaled to match.
- The top bar, the tab bar and the Home page are now written by the builder;
  only the shared buttons stay hand-made (D78). The editor commands named in
  earlier entries sit in the menu's UI, Art and Dev groups.

**Rejected.** A darkened town behind the board: too busy behind the pieces.
One fixed colour for every level: the paintings already change, and the level
would stop matching the menu. Redrawing the surfaces with the image
generator: three themes would triple the sheets.

---

## D85 — A joker's effect plays after its result is decided, on stopped time

**Decision.** A Rocket flies from its button to the block and explodes there,
and a Broom sweeps once across the board (Module 51). The joker is spent,
applied and saved the moment it is used, as before; the effect only delays
showing the result. The countdown stands still until the last block is hit,
and no block can be moved meanwhile.

**Why.** Both jokers cleared their blocks with nothing linking the button to
the result, so the strongest action in the game was the least visible. The
effect takes about half a second, and time the player paid to win back should
not be spent watching it, nor should a level be lost during it.

**Consequences.**
- An interrupted effect needs no recovery: the state and the save are already
  right, and the board is drawn from them.
- The countdown's hold is read from the board each frame instead of being
  stopped and started, so no interruption can leave it standing.
- The effects keep to the pooled sprites and tweens of D81.

**Rejected.** Applying the joker on impact: leaving during the flight would
have to refund or finish it. Letting the countdown run: half a second lost for
each joker, and a level could end between the tap and the hit. Letting blocks
move during the flight: the target could leave its cell before the hit.

---

## D86 — The web save lives in localStorage

**Decision.** In the web build the save is kept in the browser's
`localStorage` under the save's own key, with `PlayerPrefs` behind it when
`localStorage` cannot be used (Module 52). Elsewhere it stays in
`PlayerPrefs`.

**Why.** Unity keeps `PlayerPrefs` under a path made from the page's address,
and itch.io gives every upload a new one, so each update reset every player's
progress. D51 accepted that for a prototype; it is wrong for a released game
that is still being updated. `localStorage` belongs to the site, not to the
upload, and Module 23 had put the save behind `ISaveStore` for this change.

**Consequences.**
- The first upload with this change still starts from an empty save. The ones
  after it do not.
- The key stands beside other games' keys on the same site, so every key keeps
  the `GateRush.` prefix.
- Clearing the browser's site data still erases the save, and a browser may do
  so by itself after a long time unused.

**Rejected.** Writing to a fixed folder in Unity's browser file system: it
works too, but needs file writes and a flush that ends later, against the
rule of no file system in the web build. A server: there is none, and nothing
else needs one.

---

## D87 — The web build has its own page

**Decision.** The web build opens in a page template of the project instead of
Unity's default one (Module 52). The game fills the frame up to 9:16 and stays
portrait in a wider one, a loading page shows the logo, the drawing density is
capped at 2, and Unity's splash screen is off.

**Why.** The default page puts a footer of 38 pixels under a canvas of a fixed
size, so in a frame as high as the canvas the game was cut off at the top and
the bottom. The loading page is also the first thing anyone sees of the game.
On a phone the default page zoomed and scrolled away while a name was typed.

**Consequences.**
- The itch.io frame only has to be portrait; its size no longer has to match
  the build's canvas (D51).
- Above a density of 2 the picture is scaled up by the browser. On such small,
  dense screens the difference is hard to see, and a phone at 3 draws less than
  half the pixels.
- Fullscreen is itch.io's button, not the page's.

**Rejected.** Unity's *Minimal* template: no footer, but also no loading page
and a canvas that does not follow the frame. A larger itch.io frame: it only
makes room for the footer.

---

## D88 — HDR is off, and what the game does not use does not ship

**Decision.** The render pipeline draws without HDR and without the SRP
Batcher, unused packages, modules and default assets leave the project, and
managed code stripping is Medium (Module 53).

**Why.** HDR was left on for glow effects that were later drawn as sprites, so
it only cost a second buffer the size of the screen and a copy each frame. The
web build is downloaded before the first screen, and part of its 19 MB was
never used.

The SRP Batcher draws each sprite on its own. Without it Unity joins
neighbouring sprites of one atlas and material. Level 29 standing still, in the
Editor: 832 draw calls and 1.12 ms with it, 44 and 1.21 ms without; the frame
that redraws the board 15.5 ms with it, 16.4 ms without. In a browser each draw
call costs more than in the Editor.

**Consequences.**
- A new pipeline asset or Quality level must have the SRP Batcher off too.
- Between moving pieces with the same sorting order, such as a rocket's cubes
  and sparkles, Unity decides which lies on top.
- The Tilemap module stays although the game has no tilemap: `SpriteMask`
  depends on it, and Unity drops every module that depends on a missing one,
  whatever `link.xml` says. A test and the size file name an engine class that
  a web build would lose.
- An effect that needs values above white, such as bloom, first needs HDR and
  the post-processing data back.
- Code reached only by reflection must be named in `link.xml`, and every web
  build is played through before it is uploaded.
- Adding a package back is one line in the manifest.

**Rejected.** High stripping: a few hundred kilobytes more for faults that only
show in the web build. Compressing the whole interface atlas: the ramps would
show bands.

---

## D89 — The web build is gzip

**Decision.** The web build is compressed with gzip instead of Brotli, still
without Decompression Fallback. *Apply Web Build Settings* sets both.

**Why.** D51 took it that itch.io serves Brotli files as they are. Measured on
the page on 24 December 2026, it does not: the data file, 5.3 MB in the build,
arrives uncompressed at 12.5 MB, and the code arrives recompressed as gzip. A
player downloads about 23 MB of a 12.6 MB build. The data file of a gzip build
arrives compressed.

**Consequences.**
- The build folder grows, the download shrinks: the size on disk is not what a
  player downloads. After an upload the transferred sizes are read on the live
  page.
- Browsers accept gzip over plain HTTP as well, so a build can be tried on a
  phone on the same network.

**Rejected.** Keeping Brotli: its files are the smallest on disk, not on the way
to the player.

---
