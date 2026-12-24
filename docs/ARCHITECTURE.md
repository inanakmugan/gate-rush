# Architecture

## Guiding principle

**Rules are engine-agnostic; Unity only renders.**

Every rule of this game — how a block moves, when a gate opens, how much gold a
level pays, when a life regenerates — is expressed in plain C# with no reference
to `UnityEngine`. Unity observes that state and draws it.

This is not stylistic. It buys three concrete things:

1. The entire puzzle rule set and the entire economy can be tested in
   milliseconds without opening a scene.
2. The solver can explore millions of board states without the overhead of
   `GameObject`s or `MonoBehaviour`s.
3. WebGL constraints (no threads, no file writes) are confined to one layer
   instead of leaking through the codebase.

## Layers

```
                    ┌───────────────┐
                    │      UI       │  screens, navigation
                    └───────┬───────┘
                            │
                    ┌───────▼───────┐
                    │    Runtime    │  MonoBehaviours, DOTween, input
                    └───┬───────┬───┘
                        │       │
          ┌─────────────▼─┐   ┌─▼──────────────┐
          │     Core      │   │      Meta      │
          │ board rules   │   │ economy, lives │
          └───────────────┘   └────────┬───────┘
                                       │
                              ┌────────▼─────────┐
                              │    Platform      │  interfaces only
                              └──────────────────┘

  ┌──────────┐                    ┌──────────────────┐
  │  Solver  │ ──► Core           │  Serialization   │ ──► Core, Meta
  │ (editor  │                    │  (JsonUtility)   │
  │  only)   │                    └──────────────────┘
  └──────────┘
```

Dependencies point **downward only**. `Core` knows nothing about `Runtime`.
`Meta` knows nothing about `Core`. Neither knows anything about `UI`.

### Core — board rules

Pure C#. Owns the puzzle: the grid, the blocks, the gates, and the rules that
govern how a board changes. Contains no rendering, no timing, no input.

### Solver — design-time search

Pure C#, depends on `Core`. Answers one question: *is this board solvable?* —
and, where it can prove it, in how few moves (D36). Used by the Level Editor
during authoring and by tests.

**Excluded from player builds by assembly definition.** The shipped game never
searches; it only plays back hand-authored levels the solver has approved.

### Meta — progression and economy

Pure C#. Wallet, lives, streak, inventory, level progress, store catalog,
persistence model. Completely independent of `Core` — the two meet only inside
`Runtime`, when a level ends and its result is reported.

Everything it keeps is one `SaveData` (Module 29, D56): the completed
levels (Module 23), the sound setting (Module 25), the wallet and the
lives (Module 30), and the jokers, the win streak and the campaign
position (Module 31). `SaveRepository` owns the rules for loading and
carrying over the save, and reads and writes its text through
`ISaveCodec`, an interface `Meta` declares and `Serialization` implements.
Every default and price comes from `MetaRules`, built from the
`MetaConfig` asset (D60), and lives are read against a time passed in,
never the system clock (D59).

`Runtime` changes all of it through one object, `MetaGame` (D63): campaign
wins and losses, and store purchases. It never saves; the caller saves
after every call that changed the save. Free play reports nothing to it
(D58).

### Serialization — level and save data

Depends on `Core` and on `UnityEngine` (for `JsonUtility`). A **deliberate
exception** to the engine-agnostic rule, isolated to one small layer of
data-transfer objects. `Core` types never carry serialization attributes; the
DTO layer converts between them.

It also references `Meta`, to implement `Meta`'s `ISaveCodec` as
`JsonSaveCodec` (D56). The dependency is inverted on purpose: the save's
rules stay in the pure layer, and only the JSON lives here.

### Platform — engine and OS boundaries

Interfaces that `Meta` depends on — `Core` needs none — with per-platform
implementations supplied at startup:

| Interface | Purpose | Test double |
|---|---|---|
| `ILevelSource` | Retrieve level JSON by index | In-memory dictionary |
| `ISaveStore` | Persist and load a string blob | In-memory dictionary |
| `ITimeProvider` | Current UTC time; the frame delta stays in `Runtime` | Manually advanced clock |
| `IHaptics` | Vibration feedback | No-op |
| `IPurchaseService` | Buy a store product for real money (D72) | `SimulatedPurchaseService`, confirm delegate |
| `ILeaderboardService` | Fetch the ranked leaderboard for the player (D70) | `StubLeaderboardService`, answers later, loaded or failed |

`ISaveStore` (Module 23), `IHaptics` (Module 25), `ITimeProvider`
(Module 30), `IPurchaseService` (Module 36) and `ILeaderboardService`
(Module 39) are built; their implementations, `PlayerPrefsSaveStore` (in the
web build behind a `localStorage` store, D86),
`WebHaptics`, `SystemTimeProvider`, `SimulatedPurchaseService` and
`SimulatedLeaderboardService`, live in `Runtime`. The simulated store
charges nothing and says so on every purchase, and the simulated
leaderboard labels its players as demo players. `ILevelSource` was never
needed: levels load from `Resources`.

### Runtime — presentation

MonoBehaviours. Reads `Core` and `Meta` state and draws it. Owns DOTween
animation, pointer input, the level countdown, and the visibility overlay
(frozen blocks, shutter fog).

### UI — screens

Home, Store, Leaderboard, Profile, Settings, Win Streak. Screens hold no rules.
A screen never computes whether the player can afford something; it asks `Meta`.

`GateRush.UI` (Module 35, D68) references `Runtime`, `Meta` and `Platform`,
and nothing references it. `Runtime` reaches it only through `IFrontEnd`:
`LevelBootstrap` holds the front end as a MonoBehaviour field and casts it.
`FrontEnd` shows the `FrontEndState` it is given and raises an event for
every request; the bootstrap decides what follows. `UiNavigation`, plain
C#, keeps the selected tab and the overlay stack. Texts, formats and
colours set from code live in `UiConfig`.

The screens are uGUI prefabs under `Assets/Prefabs/UI`. The shared
buttons are laid out by hand; the bars, the pages, the popups and the
front end that holds them are written by an Editor builder in
`GateRush.UI.Editor` (*Gate Rush → UI → Build UI Prefabs*), which nests
the hand-made prefabs and never writes them. The values a module decides
for the hand-made prefabs are set by a second command,
`HandMadePrefabSettings` (*Gate Rush → UI → Apply Hand-Made Prefab
Settings*). Both compare before they write and are safe to run at any
time (D78).

The interface's colours come from three themes in one asset, the Theme
Config: day, sunset and night, each with its start level, painting and
sky (D84). Buttons, panels, the board's tray and the skies are drawn from
those colours by *Build UI Art*, not painted by hand, and the same command
makes the interface's font asset and the logo's. The bootstrap picks
the theme, from the campaign level in the front end and from the level
being played in a level, and hands it to the views; `UiTint` and
`UiThemeSprite` apply it to what they sit on. *Gate Rush → UI → Rebuild
All UI* runs every step in order.

The level's interface is prefabs too, reached through `ILevelUi` the same
way: the HUD and the joker bar (Module 40), and the result panel and the
leave and restart confirmation (Module 41). `LevelBootstrap` builds a
`LevelUiState` or a `LevelResult` and the level UI shows it. Only the
introduction card is still built from code in `Runtime`, since it draws
the mechanics with the game's own art (D46); its shapes come from the
Theme Config, its colours from the level's theme, and its font and texts
from `RuntimeConfig`.

---

## Core concept 1 — static context vs. dynamic state

The single most important structural decision in the project.

**`LevelContext`** holds everything that never changes while a level is played:
grid dimensions, static walls, block shapes, colour stacks, movement axes, gate
positions and widths, lock/key pairings, shutter regions and thresholds,
generator spawn queues, elevator wave contents.

**`BoardState`** holds everything that does change: block positions, which
blocks are alive, how many colours each block has lost, which gates, blocks and
shutters have unlocked, generator and elevator progress, and all counters.

Only `BoardState` is hashed. `LevelContext` is passed by reference alongside it,
shared unmodified across every state the solver visits.

Getting this split wrong is expensive in both directions: putting static data
into the hash makes the solver needlessly slow, and leaving dynamic data out of
the hash makes it **silently incorrect**.

> **Rule for uncertain fields: include them.** An unnecessary field costs
> performance. A missing field costs correctness.

## Core concept 2 — one event, many listeners

Six of the ten mechanics are variations of "unlock something after N
removals." Rather than six systems, there is **one event type**:

```
ColorCleared(blockId, colour)
```

Every removal in the game emits it — a block pushed into a matching gate, a
rocket, a broom. Every counter listens to it.

Most blocks carry a single colour, so clearing it removes the block. A few carry
a stack, in which case clearing the outer colour exposes the next one. **The
event does not distinguish these cases**, which is precisely why layered blocks
need no special handling anywhere else in the system.

Adding a mechanic later means adding a new *condition type* that listens to this
event. It does not mean touching existing mechanics.

## Core concept 3 — fixpoint resolution

Applying a move is not a single step. One move can start a chain:

> The last block of an elevator wave is cleared → it carried a key → a locked
> block opens → the same clear brings the counter to 4 → a shutter opens → the
> elevator's region reads empty → the next wave arrives.

`MoveResolver` therefore loops until nothing changes:

```
1. Validate the move (axis, frozen, locked, shutter, path clear)
2. Move the block
3. If it ends flush against a matching open gate: clear its colour, emit event
   The block STAYS at the gate mouth and now obstructs it
4. Drain the event queue: update counters, deliver keys
   (a key only unlocks; it never emits an event, D45)
5. Re-evaluate every unlock condition (gates, frozen blocks, shutters)
6. Check every spawn trigger (generators, elevators)
7. If anything changed in 4–6, go back to 4
8. Return the new BoardState
```

Step 7 is what makes mechanics composable without knowing about each other.
Guard it with an iteration limit; exceeding it indicates a cycle in the level
data and should throw rather than hang.

**Jokers enter this same pipeline.** A rocket is not a move, but its consequences
are identical to one. There is exactly one resolution path in the codebase.

```
   Player move ──┐
   Rocket      ──┼──► ResolveToFixpoint ──► new BoardState
   Broom       ──┘
```

## Core concept 4 — progress monotonicity

`TotalClearCount`, every `GeneratorSpawnIndex`, and every `ElevatorWaveIndex`
can only increase. No action can decrease them.

This makes the search space **stratified**: within one stratum only block
positions vary; transitions between strata are one-way. Unlike Rush Hour, whose
state graph is cyclic, this game's graph is a directed acyclic layering of
cyclic sub-graphs.

Breadth-first search exploits this: it explores one stratum fully, collects the
actions that advance progress, then moves to the next stratum and **discards the
previous stratum's visited set entirely**. Peak memory drops from "whole state
space" to "largest single stratum." Nearest-next-clear (D37) uses the same
layering differently: it searches only the current stratum, for a route to the
next clear, and commits to it.

## Core concept 5 — time is not part of the search

Moves are unlimited; the only pressure is the countdown. The solver therefore
answers "is there a solution" and, where it can prove it, "how short is it"
(D36); the time budget is *derived* from that answer at design time.

Time-bonus blocks (M10) never enter `BoardState`. They contribute to the level's
effective time budget, which the editor reports as a suggested value.

## Core concept 6 — truth vs. visibility

Frozen blocks and shuttered regions hide information *from the player*. They
hide nothing from the game.

`BoardState` always holds the truth. A separate `VisibilityLayer` in `Runtime`
decides what the player sees. The solver operates on truth and is unaffected.

Conflating these would make the solver unwritable.

---

## Determinism requirements

The solver's guarantees are worthless if the game can diverge from them at
runtime. Therefore:

- Generator spawn queues and elevator wave contents are **explicit arrays in
  level data**. Nothing is rolled at runtime.
- `MoveGenerator` emits moves in a fixed, documented order.
- No `UnityEngine.Random` in any deterministic path. `System.Random` with an
  explicit seed where randomness is genuinely needed (cosmetic effects only).

## WebGL constraints and how each is absorbed

| Constraint | Absorbed by |
|---|---|
| No file system | `ISaveStore` → `localStorage` through a `.jslib`, with `PlayerPrefs` behind it (D86) |
| No async file reads | Levels ship in `Resources`, loaded synchronously |
| No threads | Solver never runs at runtime — it is editor-only |
| Haptics | `IHaptics` → `WebHaptics`, the browser's Vibration API through a `.jslib`; does nothing in the Editor and where the API is missing (every iOS browser). Switched by its own setting, independent of the sound (Module 38) |
| Mouse vs. touch | Unified pointer handling in `InputController` |
| The page around the game | A template of the project's own (D87): fills the frame, shows a loading page until the game reports its first drawn screen through a `.jslib`, caps the drawing density at 2 |
| The browser leaves and comes back | Being away and the time one frame may take are read each frame; nothing is stopped or started (Module 52) |
| Large build size | Medium stripping with a `link.xml`, unused packages and modules removed (D88), gzip without decompression fallback: itch.io sends it on compressed, Brotli data it does not (D89) |
| A stripped engine class | An engine component made only from code depends on its module's packages; `EngineModulesTests` and the size file of a build check them |

Take the **first WebGL build early** — immediately after the first playable
level exists, not at the end of the project. Code stripping occasionally removes
something only reflection uses, and that failure is far cheaper to diagnose in a
small project than a finished one.

## Assembly definitions

| Assembly | References | Platforms |
|---|---|---|
| `GateRush.Core` | — | All |
| `GateRush.Meta` | `GateRush.Platform` | All |
| `GateRush.Platform` | — | All |
| `GateRush.Serialization` | `GateRush.Core`, `GateRush.Meta` | All |
| `GateRush.Solver` | `GateRush.Core` | **Editor only** |
| `GateRush.Runtime` | Core, Meta, Serialization, Platform, DOTween | All |
| `GateRush.UI` | Runtime, Meta, Platform | All |
| `GateRush.Editor` | All of the above except UI, incl. Solver | Editor only |
| `GateRush.UI.Editor` | UI, Runtime, Meta | Editor only |
| `GateRush.Capture.Editor` | Core, Meta, Platform, Serialization, Runtime, UI, Solver | Editor only |
| `GateRush.Tests` | All of the above | Editor only |

`GateRush.Core`, `GateRush.Meta`, `GateRush.Platform`, and `GateRush.Solver`
have `noEngineReferences` enabled. This turns the "no `UnityEngine`" rule from a
convention into a compiler error — which is why `Core` defines its own `Coord`
struct rather than using `Vector2Int`.

## Rendering

Universal Render Pipeline with the 2D Renderer, Linear colour space. Disabled:
HDR, post-processing and the SRP Batcher (D88), MSAA, depth texture, opaque texture, main and
additional 3D lights. Glow and similar effects are sprites with an additive
material.

Sprites are packed into three atlases: `Board` and `UI`, uncompressed because
compression draws bands on their ramps, and `Pictures`, the avatars and painted
icons, compressed.

Sprite materials default to `Sprite-Unlit-Default`. Lit materials are introduced
only alongside actual `Light 2D` components; a lit sprite in an unlit scene
renders black.
