# Roadmap

Ordered so the highest-risk, highest-value work happens first and platform
surprises surface while the project is still small.

---

## Phase 0 — Project setup

Unity 6000.3.22f1, 2D (URP) template, Linear colour space, Input System,
DOTween with its own asmdef, Physics 2D simulation mode set to Script, Force
Text serialisation, visible meta files, single quality level, URP asset tuned
(HDR and post-processing on; MSAA, depth, opaque, 3D lights off).

Folder skeleton and assembly definitions created **before** any code, with
`noEngineReferences` on `Core`, `Solver`, `Meta`, and `Platform`, and
`GateRush.Solver` restricted to the Editor platform. Enabling those flags later
means cleaning up every leak that accumulated in the meantime.

---

## Phase 1 — Puzzle core

*Status: done.*

Grid, blocks, gates, resolution, search, tests, editor. No Unity scene involved
except the editor window.

| # | Module | Spec | Status |
|---|---|---|---|
| 1.1 | `Coord`, `LevelContext`, definitions | `Modules/01-level-context.md` | Done |
| 1.2 | `BoardState` | `Modules/02-board-state.md` | Done |
| 1.3 | `MoveResolver` (fixpoint skeleton, M1 + M7 only) | `Modules/03-move-resolver.md` | Done |
| 1.4 | `MoveGenerator` | `Modules/04-move-generator.md` | Done |
| 1.5 | `ISearchStrategy` + BFS | `Modules/05-search-strategy.md` | Done |
| 1.6 | Test corpus — hand-built 3×3 to 5×5 boards | — | Done |
| 1.7 | Condition system + M2, M3, M10 (and M5's threshold half) | `Modules/06-conditions.md` | Done |
| 1.8 | M8 locks and keys | `Modules/07-locks-and-keys.md` | Done |
| 1.9 | Serialization (JSON DTOs) | `Modules/08-serialization.md` | Done |
| 1.10 | Level Editor — plus SpawnedBlock.RegionOrigin and exact-tiling validation | `Modules/09-level-editor.md` | Done |
| 1.11 | A\* + equivalence tests against BFS | `Modules/05-search-strategy.md` | Done |
| 1.12 | M4 layered blocks — landed with Module 03; editing colour stacks is part of 1.10 | — | Done |
| 1.13 | M6, M9 at runtime — CheckSpawnTriggers. Authoring lands in 1.10 | `Modules/10-spawning.md` | Done |

Gate-compatibility rules (projection span, alignment, orientation) are settled in
1.1–1.3 and carry the heaviest test load. Subtle bugs concentrate there.

**Next after 1.10 — done (D34).** A generator gains a `Width`, mirroring the
gate it is the inverse of (M6): the marker draws at that width, and a queue
block whose projection exceeds it is a warning, the mirror of "a compatible gate
exists but is too narrow". `SpawnedBlockDraft` gains a stable `Id` in the same change —
both touch the level DTO, and no level has been authored yet, so the format can
still change for free. Spec written when reached.

**Added along the way — solver robustness (D35–D41).** Authoring the first real
levels showed the solver could not settle some simple boards. That produced
symmetry reduction (D35), solve results that separate existence from proven
length (D36), the nearest-next-clear strategy (D37), the cancellable Validate
pipeline (D38), and the fixes and rules in D39–D41.

---

## Phase 2 — Playable single level

*Status: done.* 2.0 to 2.7 are complete: 15 levels that introduce every
mechanic in turn, visual polish, development tools, the gate pull and a
prototype menu. Levels chain through Next and the menu's level select.

Board rendering, pointer input, DOTween movement, countdown, win/lose. Planned
with no menus and one hardcoded level; the level set (2.0) and the prototype
menu (2.7) grew it.

Split into three steps so a design or data-model problem surfaces before
Runtime code exists, and a feel problem surfaces before animation and UI
polish exist:

**2.0 — Author and solver-validate the hardcoded level(s).** Done entirely
in the Level Editor (Save + Validate, already built in 1.10) — no Runtime
code touched. Every board tested so far has been a small hand-built
synthetic corpus; this is the first time the editor, the solver, and
serialization run against a real, non-trivial level. Cheaper to find an
editor or data-model gap here than after 2.1 depends on the level format.

*Status: done.* level-0 to level-5 are authored, validate, and carry their own
id, a placeholder gold reward and a solver-suggested time budget, all set in
the editor. level-1 starts with a ready opening move; the others need not,
which D16 allows: it is a guideline, not a rule. The set later grew to 15
levels, level-0 to level-14, one per mechanic in the owner's plan (How to
Play to Final mix). Levels 8 to 15 were searched for and checked with the
project's own A\* outside the editor, then validated in the Level Editor.
The Final mix leaves out the elevator: with all ten mechanics on one board
no candidate could be decided within the solver's budget.

**2.1 — Static skeleton.** Render the board, wire pointer input straight to
`MoveResolver`, apply moves instantly — no animation, no countdown, no
win/lose UI. Proves the simulation and input are wired correctly before any
presentation exists. This is the first point the game is actually
playable by hand.

*Spec: `Modules/11-static-skeleton.md`. Status: done.* A level loads from a
JSON asset, draws with placeholder visuals, and plays by hand: the block
follows the finger cell by cell, a push into the facing gate clears in place
(D43), R restarts, and a solved level is logged.

**2.2 — Polish.** DOTween movement, countdown, win/lose UI, layered on top
of 2.1 once the core loop is confirmed correct.

*Spec: `Modules/12-polish.md`. Status: done.* Blocks glide cell by cell,
a cleared block leaves through its gate, the level runs against a countdown
with M10 bonuses, and a result panel offers Restart and Next.

**2.3 — Free drag.** In the first gameplay video blocks feel magnetised to
the grid. In the reference game a dragged block floats under the finger and
settles into a cell only on release. Presentation and input only; the rules,
the solver and gate behaviour are unchanged (D44).

*Spec: `Modules/13-free-drag.md`. Status: done.* A dragged block floats
under the finger, stops flush against obstacles, slides into corridors
through a corner assist, and settles into the nearest cell on release.

**2.4 — Visual polish before the first shared build (D46).** The first build
is about to be shared, so the prototype look is replaced first, in five
steps, each its own spec and PR:

- **2.4a — Board and blocks.** Background, frame and walls, studded
  one-piece blocks, arrowed gates, the board filling the screen.
  *Spec: `Modules/15-board-and-blocks.md`. Status: done.*
- **2.4b — State visuals.** Frozen blocks and gates as ice with a count,
  locks with chains and a padlock, keys, shutters, generators as machines
  showing their next block, elevators as lift doors. Keys and locks pair
  by the locked block's colour, one locked block per colour in a level
  (D47, D48). *Spec: `Modules/16-state-visuals.md`. Status: done.*
- **2.4c — HUD and feedback**, in two PRs:
  - *Part 1 — HUD and result panel.* Timer in minutes and seconds, level
    number, restart button, the Lilita One font, a styled result panel.
    *Spec: `Modules/17-hud.md`. Status: done.*
  - *Part 2 — feedback animations.* Exits breaking into cubes, the grabbed
    block lifting with a white outline, ice breaking, shutters lifting,
    spawns from generators, elevator doors opening as a wave rises, and the
    "+N s" time bonus. The key flying to its lock and chains falling are
    left for later; a lock simply updates its count and opens.
    *Spec: `Modules/18-feedback-animations.md`. Status: done.* The exit was
    reworked against the reference: the block slides through its gate,
    clipped at the gate's inner line, while cubes stream out beneath it and
    the gate glows inward.
- **2.4d — Mechanic introductions.** A card over the board the first time
  each mechanic appears, as the reference game does, plus How to Play on
  the first level. Which level introduces what is derived from the levels'
  content, so reordering levels moves the cards with them. The countdown
  waits for the last card. Time-bonus blocks gain a board mark.
  *Spec: `Modules/19-mechanic-introductions.md`. Status: done.*
- **2.4e — Layered blocks and editor marks.** 2.4a and 2.4b both left
  layered blocks (M4) on 2.1's placeholder, a small square per cell, so a
  2×2 layered block reads as four blocks. It becomes one block of the
  outer colour with one inset block of the colour beneath, with its peel
  and the depth on the shared badge. The Level Editor shows layered and
  frozen blocks. *Spec: `Modules/20-layered-blocks.md`. Status: done.* A peel
  also glows its gate, streams cubes of the removed colour and bumps the
  block into the gate, as an exit does.

**2.5 — Play any level.** Development tooling so the owner can test any
level without editing the Level scene: a Play button in the Level Editor,
a Gate Rush → Play Level… window listing every level, a one-shot
editor-only start-level override, and keys to step between levels during
Play in the editor and development builds. The scene keeps starting on the
first level. *Spec: `Modules/21-dev-tools.md`. Status: done.* The keys are
Page Down and Page Up.

**2.6 — Gate pull.** An open gate draws in a block dragged toward it, as in
the reference game: the block is pulled a little toward the gate and the
gate glows faintly, and a release close enough arrives and clears (D49).
*Spec: `Modules/22-gate-pull.md`. Status: done.* The work also fixed an
older bug: a block passing through its gate drew as a white silhouette.

**2.7 — Prototype menu.** A small front end for the first WebGL build: a
title screen with Play and Levels, a level select with every level open and
completed ones marked, a Menu button in the HUD and on the result panel,
completed levels remembered across reloads through `ISaveStore`, and "All
Levels Played" with "Thanks for playing!" after the last level. Not Phase
6's Home and not Phase 4's save model; both take it over later (D50).
*Spec: `Modules/23-prototype-menu.md`. Status: done.*

**Cleanup after 2.2 — remove the `ClearOuterColor` key effect.** Keys only
unlock movement: a lock stops a block from moving and nothing else, and no
key ever clears a colour. Nothing in this game clears a block in place
except jokers (Phase 5). `ClearOuterColor` is therefore removed from
`KeyEffect`, `MoveResolver`, the A\* heuristic, serialization, the editor and
their tests, and from M8, D41 and D42. No authored level uses it.

*Spec: `Modules/14-keys-only-unlock.md` (D45). Status: done.* `KeyEffect`
is gone, the waiting effect with it, and the level format is version 4.

Watch the zero-distance move here: a drag with a determined direction but no
displacement must still clear a block at a gate. This is the first move of
most levels and is easy to lose in input handling.

**Known debt.** Small items found along the way, none blocking; each is
taken when its area is next touched.

No item is open; the last ones were cleared by Modules 24 to 28.

- *Level Editor:* done in Module 27 (D54).
- *Solver and presentation:* done in Module 28.
- *Generator preview:* done in Module 26 (D53).

---

## Phase 3 — First WebGL build

Deliberately early. Build, open in a browser, confirm it runs.

Checks: code stripping did not remove anything reflective; portrait framing works
in a landscape page; pointer input behaves as in the editor; `PlayerPrefs`
persistence survives a reload; build size and load time are acceptable; draw
calls and the per-move board rebuild are profiled on a phone (Module 15).

Finding a stripping problem here costs an afternoon. Finding it in Phase 7 costs
a week.

**Hosting: itch.io (D51).** An HTML5 upload: a ZIP with `index.html` at its
root, Mobile Friendly, portrait, the embed viewport matching the build's
default canvas size. Compression gzip or Brotli without Decompression
Fallback. Saved data does not carry over between uploads. The build opens
on the prototype menu (2.7, D50).

*Status: done.* Published at https://inanakmugan.itch.io/gate-rush, Brotli
without fallback, a 13 MB ZIP. It runs in desktop browsers and on an iPhone 13
Pro: every level loads (so stripping removed nothing the levels need), touch
and drag work, and completed levels survive a reload. On the phone it feels
heavier than a native app, which the owner finds acceptable for a WebGL build.
Profiling the draw calls and the per-move board rebuild moves to Phase 7, under
optimisation. Learned on the first upload: a page that fills
its loading bar and stops is first worth a fresh ZIP, with `index.html`,
`Build` and `TemplateData` at its root; the first ZIP was the whole fault.

---

## Phase 4 — Meta core

*Status: done.* The save model, gold and lives on a real-time clock, the
win streak with its joker rewards, the store's rules and the campaign are
pure C# behind one `MetaGame`, and the prototype menu and HUD show them in
plain text, with free play from Settings (Modules 29 to 32).

Wallet, lives, streak, inventory, progression, save model, configuration
assets. Pure C#, fully tested, shown in the build only as plain text and
one prompt (D55). Verify "win three, lose one, wait forty minutes" against
a fake clock.

Four modules (D55). Each spec is written when the module before it is
merged.

| # | Module | Spec | Status |
|---|---|---|---|
| 4.1 | Save model: one versioned save, the old keys carried over (D56) | `Modules/29-save-model.md` | Done |
| 4.2 | Wallet, lives and `ITimeProvider` (D20, D22, D59, D60) | `Modules/30-wallet-and-lives.md` | Done |
| 4.3 | Win streak, joker inventory, store rules, campaign progress, `MetaGame` (D58, D61 to D63) | `Modules/31-meta-game.md` | Done |
| 4.4 | Runtime wiring: gold and lives as text, the life prompt, free play in settings (D58, D64) | `Modules/32-meta-wiring.md` | Done |

Not in Phase 4: unlimited lives for a while, until something grants it;
jokers on the board (Phase 5); the screens (Phase 6); notifications (Phase
7).

---

## Phase 5 — Jokers

*Status: done.* The joker rules are tested in Core, spent through
`MetaGame` or free play's allowance, and played from a bar under the
board: the Clock on its button, the Rocket and the Broom selected and used
with one tap, presented in place with the board's existing effects
(Modules 33 and 34, D65 to D67).

Where Phase 1 and Phase 4 meet. Clock, rocket, broom wired into the existing
resolution pipeline. Targeting predicates. Broom chain-reaction tests.

Two modules (D65). Each spec is written when the module before it is
merged.

| # | Module | Spec | Status |
|---|---|---|---|
| 5.1 | Joker rules: Core tests, spending and buying jokers, the session, free play's allowance (D65, D66) | `Modules/33-joker-rules.md` | Done |
| 5.2 | Joker bar, selecting and using jokers, and the presentation of joker clears (D65, D66, D67) | `Modules/34-joker-bar.md` | Done |

---

## Phase 6 — User interface

*Status: done.* 6.1 is done: a uGUI front end in `GateRush.UI`
with three tabs, an overlay stack, the top bar and Home, built from
prefabs laid out by hand and by an Editor builder (Module 35). 6.2 is
done: the Store sells gold packs through a simulated purchase service, and
jokers and the refill for gold, with a Not Enough Gold prompt that routes
to the packs (Module 36, D72). 6.3 is done: a streak bar on Home, the
Win Streak overlay with the reward ladder, and streak rewards announced
on Home (Module 37). 6.4 is done: the player's name and avatar on a
Profile overlay, a Haptics toggle of its own, save format version 4, and
Nunito as the Turkish fallback font (Module 38). 6.5 is done: the
Leaderboard ranks the player on lifetime gold among twenty labelled demo
players behind `ILeaderboardService` (Module 39, D73). 6.6 is done: the
level's HUD and joker bar are prefabs behind `ILevelUi`, and gold is
bought inside a level with the countdown stopped (Module 40, D74). 6.7 is
done: the result panel and the confirmation, which names a streak about to
be lost, are Level UI overlays, and the introduction card takes the theme
(Module 41). 6.8 is done: square joker buttons with corner badges,
game-icons.net joker and settings icons, centred round button icons, the
project's own coin sprites, and the player's name under a framed avatar
in the top bar (Module 42).

Home, bottom tabs (Store / Home / Leaderboard), overlay screens (Profile,
Settings, Win Streak) with a navigation stack, life and gold displays,
insufficient-funds prompt routing to the store, quit-confirmation prompt.

Meta is already tested by this point, so this phase is presentation only.

Screens are uGUI prefabs in a `GateRush.UI` assembly, laid out after the
reference game with CC0 art and an open font (D68, D69). Eight modules (D68, D74).
Each spec is written when the module before it is merged.

| # | Module | Spec | Status |
|---|---|---|---|
| 6.1 | UI foundation: the assembly, tabs and overlay stack, theme, shared prefabs, Home (D68, D69) | `Modules/35-ui-foundation.md` | Done |
| 6.2 | Store: gold packs through a simulated purchase service, jokers and the refill for gold, and Not Enough Gold routing to it (D62, D72) | `Modules/36-store.md` | Done |
| 6.3 | Win Streak: Home's progress bar and the ladder screen (D61) | `Modules/37-win-streak.md` | Done |
| 6.4 | Profile and Settings: name, avatar, haptics, save format 4 (D71) | `Modules/38-profile-settings.md` | Done |
| 6.5 | Leaderboard behind `ILeaderboardService`, the player ranked among labelled demo players (D70, D73) | `Modules/39-leaderboard.md` | Done |
| 6.6 | The level's HUD and joker bar as prefabs, and gold bought inside a level (D74) | `Modules/40-level-hud.md` | Done |
| 6.7 | The result panel, the leave and restart confirmation with the streak, and the introduction card in the new theme (D74) | `Modules/41-level-panels.md` | Done |
| 6.8 | Visual fixes: square joker buttons with corner badges, clearer joker and settings icons, centred round button icons, own coin sprites, the name under a framed avatar (D69) | `Modules/42-joker-buttons.md` | Done |

---

## Phase 7 — Polish

The Phase 6 web build has the mechanics finished; what it lacks is polish:
richer interface art, effects, jokers that unlock with introductions, and
balanced sound. With the remaining polish below, the end of this phase is
the game's first full version.

*7.1 — Sound and haptics* came forward and was built before Phase 4 (Module
25, D52): sound effects tied to the presentation stages, a sound toggle on
the menu, and vibration where the browser allows it. *Status: done.*

Optimisation, carried over from Phase 3: profile the draw calls and the
per-move board rebuild (Module 15), on a phone where possible. The WebGL build
plays on an iPhone 13 Pro but feels heavier than a native app.

Found in the Phase 6 web build on a Samsung M33: the joker buttons are
small for a thumb, about an eighth of the screen's width, with wide empty
space around them. Make them about 1.4 times larger, badge included, with
more room between them, and raise the bar a little off the bottom edge so
phones with a gesture bar or rounded corners do not crowd it. Builder
constants and the bottom band's height only; no rule changes. The space
above and below a short board stays: taller boards fill it. Done with the
new art (7.4, D77).

The new levels of 7.3 are designed with the solver in batches of five and
can be built alongside the other modules. The board kept its own art
through 7.4 and gets the new style in a module of its own (7.5), since it
is drawn by code from tiles rather than from generated sprites. Sound
balance comes last, once the effects and the new cards have added their
sounds. Each spec is written when the module before it is merged.

| # | Module | Spec | Status |
|---|---|---|---|
| 7.1 | Sound and haptics (D52) | `Modules/25-sound-and-haptics.md` | Done |
| 7.2 | Joker unlocks: the Clock, Rocket and Broom open at levels 5, 10 and 15 with a New Joker card; locked buttons and Store cards (D76) | `Modules/43-joker-unlocks.md` | Done |
| 7.3 | A campaign of thirty levels: the existing fifteen re-ordered and fifteen new ones (D75) | `Modules/44-campaign-thirty.md` | Done |
| 7.4 | Interface art: a style guide and generated sprites, thirty avatars, the town backgrounds, the larger joker bar (D77, D78) | `Modules/45-interface-art.md` | Done |
| 7.5 | Board art: the blocks, gates, frame and mechanics shaded by a lit model in the new interface's style; the floor and frame kept across moves (D79, D80) | `Modules/46-board-art.md` | Done |
| 7.6 | Effects and transitions: the board's debris in the lit model from one pool, joker clears and a finished elevator's exit, gold flying to its counter, button presses, the screen fade, tab and overlay transitions; the win is the panel and the gold (D81) | `Modules/47-effects.md` | Done |
| 7.7 | Sound balance: a volume per cue, set from measured loudness and the owner's listening; no new cues | no module; values in `SoundConfig.asset`, recorded in `Modules/25-sound-and-haptics.md` | Done |
| 7.8 | The rest: privacy text, the end-of-content screen, optimisation on a phone, removing the third-party art no longer shown | `Modules/49-privacy-and-end-of-content.md` for the privacy text and the end of content; the rest as follow-ups below | Done |

Between 7.5 and 7.6 two small jobs landed on their own. Levels 28 and 29
each had a lock with one more key carrier than it required; the extra key
was destroyed only after the lock had opened in the proven shortest
solution, so it was a decoy. The spare keys were removed and the time
budgets re-derived by the editor's formula; a survey of all thirty levels
found no other case. A small interface tour then centred the joker icons
on the button face, replaced the square unlock glow with a round gold one
(a RoundGlow sprite from Generate Art), and sized the result panels per
shape so a free-play win and Time's Up no longer leave an empty middle;
its values are builder constants reproduced by Build UI Prefabs (D78).

Follow-ups for 7.8. Done: the layered block's outer colour now matches a
plain block of the same colour (the 0.85 darkening of Module 46 is
removed); the joker icons are 145 units, clear of the count pill; the
third-party art no longer shown is removed by a reference-checking
editor command, Lilita One sits in `Assets/ThirdParty/Fonts/LilitaOne`
with its OFL licence, and the Top Bar's leftover cog override is gone.

Also done: the privacy text and the end of content (Module 49); the
joker's icon on the New Joker card back to 360 units with a size check;
the unused Home notice removed from the code and from Home Page.

Kept as is unless players say otherwise: the New Joker card shares the
introduction card's size, so with one icon in its 720-unit illustration
area it reads large; the fix, if needed, is a shorter illustration area
for joker cards only (about 480 units).

Sound balance (7.7) needed no module: the cue volumes in
`SoundConfig.asset` were reset from measured loudness (LUFS, which
accounts for a sound's length) and then by ear. The event cues sit
within about 3 dB of each other, the win and loss jingles about 4 dB
below them because they play in a quiet moment, the small frequent cues
4 to 7 dB below the events, and the lift and drop well in the
background. No cue was added; the effects of 7.6 stay silent beyond the
cues they already raise.

Deferred to a phone build: the optimisation on a phone is set aside
while the web build is the only target and no phone build is planned. If
one is made, it starts by measuring the frame rate on a phone and takes
these with it: `RefreshLevelUi` and the front end's `RefreshMeta`
rewrite every view whenever any field changes, once a second while a
life regenerates, and format their strings each time; Build UI Prefabs
rewrites prefabs it did not change, which makes every rebuild noisy in
review; a generated sprite sheet with edge-extended padding if draw
calls matter.

---

## Phase 8 — Release

*Status: done.* The finished game is published on itch.io as a WebGL build
(Brotli without fallback, an 18 MB ZIP) and is the only target; no phone build
is planned (D82).

The itch.io page was rewritten for the finished game: a new cover and five
screenshots, a description with the jokers, the meta game, what is new since
the Phase 3 build, the credits and the privacy text of Module 49, release
status Released, no payments, and the AI disclosure extended to graphics. The
README gained a Screens section, a new gameplay GIF of level 30 and a new
Level Editor image, and its status now describes the finished game.

Found in the first web build of Phase 8: the button tap and the block's lift
sounds did not play, and the drop sounded faint. The web build encodes clips
as AAC, which needs at least 1024 samples and can alter the first 1024; those
three clips were shorter or had their attack there. They are now padded,
uncompressed WAV files, and their volumes were set again by ear (Module 25).

---

## After release

*Status: open.* Work after the published build. The itch.io version was
rebuilt on 23 December 2026 with everything up to Module 53.

Done:
- CI: the engine-free assemblies and their Edit Mode tests build on plain
  .NET 8 and run on GitHub Actions on every push, with line coverage in the
  job summary (about 94 percent); README badge.
- Fixes from the code review (D83, Module 30): lives ignore a clock set back
  and restored (B1), and an unreadable save is kept aside instead of being
  overwritten (B3), each with regression tests.
- The save backup tests of B3 run in CI too.
- *Gate Rush → Dev → Capture All Screens*: an editor command that plays the real
  game, brings up every screen and popup and saves an image of each, more
  than 80, for comparing the interface before and after a change. It plays from
  saves held in memory (`DevSaveOverride`), so the player's save is never
  touched.
- With exactly 0 gold, the counters in the menu and in a level showed the
  text saved in their prefabs; they now show 0.

- Module 50 (D84): the interface redesign. Three colour themes that follow
  the campaign, one shape for buttons, panels, popups and cards, the board on
  one tray, a logo on Home, and a grouped editor menu with *Rebuild All UI*,
  *Run Tests And Save Results* and *Delete Retired Files*.

- Module 51 (D85): the Rocket flies from its button to its block and explodes,
  and the Broom sweeps once across the board while the countdown stands still.

- Module 52 (D86, D87): the countdown and a drag when the player leaves for a
  moment (B2, B5), a web save that survives an upload, a web page of the
  project's own, the small faults B4, B10 and B11, and two commands that
  measure performance and build size. Tried in the web build on a desktop and
  on a phone.
- The first measurement, in the Editor on level 29, the busiest: an ordinary
  frame takes about 1.3 ms, the frame that redraws the board 15 to 16 ms with
  0.5 MB of garbage; a level needs about 830 draw calls, Home 26. The web
  build is 19 MB; the interface atlas is 21 MB of it before compression.

- Module 53 (D88, D89): a lighter web build. Level 29 needs 44 draw calls instead of
  832, HDR is off, and the download went from 19 MB to 12.6 MB in the smallest
  build, 13.6 MB in a quick one. Played through on a desktop and a phone.
  Those are sizes on disk: on itch.io the Brotli build arrived as about 23 MB.
  The gzip build, live since 25 December 2026, is 15.8 MB on disk and arrives as
  15.7 MB. Levels and gold were kept across the upload.

Open, from the code review (`docs/portfolio/CODE-REVIEW.md`) and a
static performance analysis:
- Performance: the board rebuilt on every move and canvas rebuilds. Not felt on
  an iPhone 13 Pro, so only if a slower phone shows it.
- Level Editor: false shutter-coverage warning for elevators and generators
  under a shutter (B8); the threshold warning's bound too loose (B9); editor
  tooling that can half-write or overwrite assets (B12).
- Level loading: a missing nullable field becomes a real id (B6, initialise
  the DTO sentinels to -1); a missing top-level array loads as empty (B7).
- Core: the corner push direction (D43) is checked only in Runtime (B13); a
  push direction on `Move`, validated in the resolver.
- Project rules: Runtime writes the save outside `MetaGame` (R1); the
  few colours still in `UiPrefabBuilder` constants (R3); serialised tunables nothing
  reads (R4); the remaining items R5-R8 and the dead code of D4 in the
  review.
- Design: split `LevelBootstrap` into a plain-C# `LevelFlow` state machine
  with tests, plus store, profile and camera parts (D1); split
  `RuntimeConfig` and `LevelEditorWindow` (D2).

---

## Working rhythm

One module per session. Plan, approve, implement, test, review, commit. Update
`DECISIONS.md` whenever a real choice is made — the record is worth as much as
the code.

Module specifications are written **when their phase is reached**, not in
advance. A spec written three phases early encodes assumptions the intervening
work will have invalidated.

M5 completed in phase 1.7 apart from its visibility half, which is presentation
(phase 2): unreachability, immovability, untargetability and threshold opening
all landed with the condition system.
