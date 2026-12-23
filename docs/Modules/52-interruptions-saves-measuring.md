# Module 52 — Interruptions, lasting saves and measuring

**Assembly:** `GateRush.Runtime`, `GateRush.UI`, `GateRush.Editor` and
`GateRush.Capture.Editor`
**Depends on:** Modules 23, 25, 29, 32, 38, 50 and 51
**Phase:** After release

---

## Responsibility

What happens when the player leaves the game for a moment, where the web build
keeps its save, the page the web build opens in, a few small faults, and two
editor commands that measure the game before anything is made faster.

It changes no rule, no level, no drawing and no price, and it makes nothing
faster by itself. Desktop and phone browsers count the same: a change that
helps one may not cost the other.

---

## Design decisions (owner)

### The countdown while the player is away (B2)

- While the game has lost focus or is paused, the countdown does not run and
  does not tick. It goes on from the same remaining time when the player is
  back. There is no pause screen.
- Like the hold of D85, this is a condition read each frame, not a stop that
  something must undo: coming back must not start a countdown that an
  introduction card, a fade, a confirmation or an overlay is holding.
- A press on the game always means the player is back, so a browser that never
  reports focus again cannot leave the time standing.
- One frame takes at most a configured time off the countdown, 0.25 s to start
  with, whatever the frame's real length. This is the safeguard for a browser
  that reports nothing.
- The lives' refill keeps using real time.

### A drag that is cut short (B5)

- Losing focus, a pause, a cancelled touch, or finding the pointer up with no
  release seen cancels the drag: the block returns to its origin and no move is
  made. Only a real release makes a move.
- A new press never starts while an old drag is still open; the old one is
  cancelled first, so the board never shows a block where the rules do not
  have it.

### The save survives an upload (D86)

- In the web build the save lives in the browser's `localStorage` under the
  save's own key, so a new upload finds it. In the Editor and anywhere else it
  stays in `PlayerPrefs`.
- When `localStorage` is missing, blocked or full, the save goes to
  `PlayerPrefs` as before, and the game never stops over it.
- A key that `localStorage` does not hold is looked for in `PlayerPrefs`. After
  a write had to go to `PlayerPrefs`, an older copy in `localStorage` must not
  be read back in its place.
- Players of the earlier upload start again once more: their save sits under
  the old upload's path, which a new one cannot find.

### The web page (D87)

- The project has a page template of its own, `Assets/WebGLTemplates/GateRush`,
  chosen by *Gate Rush → Dev → Use Web Page Template*, so every build comes out
  with it.
- The game fills the frame it is given and is never cropped. Up to 9:16 it
  fills the window; in a wider one it stays portrait, centred, with the page's
  colours beside it. There is no footer and no button around it.
- While the build loads: the day sky's colours, the logo and a progress bar.
  No other colour flashes between this page and Home.
- The page keeps the game clear of a notch and the home bar.
- It is drawn at the screen's own density, but at no more than 2 pixels per
  page pixel. Ordinary desktop screens are below that and do not change.
- Typing the name on a phone neither moves nor zooms the page: the browser's
  own text box is there but not seen, and the letters appear in the game's
  field.
- Unity's splash screen is off.

### Small faults

- A move that wins shows and sounds no time bonus (B10).
- Escape while the profile name is being edited ends the edit only; Profile
  stays open (B11). A second Escape closes it as before.
- What the player types in the name field is never overwritten while the field
  is being edited, also when it was opened again right after Enter.
- The Level Editor asks before it is closed, or Unity is quit, with unsaved
  edits (B4), through Unity's own unsaved-changes prompt. Saving a level that
  has no file yet asks for one; cancelling that keeps the edits.
- The lift and drop sounds load with the game like every other clip. The
  command that sets the sounds' import settings covers every clip the sound
  config uses, but leaves the compression of a clip it did not add itself.

### Measure Performance

- *Gate Rush → Dev → Measure Performance* plays the real game in the Editor,
  from a save held in memory, through these situations: Home standing still;
  Home while lives refill; the busiest level standing still; grabbing a block;
  dragging it; a move that clears nothing; a move that clears a block; a Rocket;
  a Broom.
- The level is played in free play, where every joker is there.
- For each: the median and the worst frame time, the garbage made per frame and
  in the worst frame, draw calls, SetPass calls and the count of active and all
  game objects. Each action is repeated and the first run is not counted.
- It writes a plain text file into `Claude outputs/performance`, dated, plus
  `latest.txt`, and when an earlier file is there it prints the change against
  it.
- Editor numbers compare before with after. They do not stand for a browser,
  and the file says so. The verdict is made in the web build, on a desktop and
  on a phone.

### Build Web And Save Sizes

- *Gate Rush → Dev → Build Web And Save Sizes* builds the web player with the
  project's own settings into `Builds/Web`, which git ignores, and writes the
  total, the size of each output file and the 30 largest assets to the same
  folder, dated and as `latest-build-sizes.txt`, with the change printed in the
  same way.
- It changes no project setting and uploads nothing.

---

## Not in scope

The performance changes themselves, texture formats, HDR, code stripping, unused packages, splitting `LevelBootstrap`, and
the other open items of the review.

---

## Done when

- The new behaviour is covered by Edit Mode tests where it is plain logic: the
  frame cap, the hold while away, the drag's endings, the store's fallbacks,
  the bonus on a win and Escape during an edit.
- Both commands run and leave their files.
- In the web build, on a desktop and on a phone: 30 seconds in another tab take
  no time off a level; a drag cut short puts the block back; the save survives
  a second upload; the game is not cropped in the itch.io frame at 540x960;
  typing the name on a phone leaves the page where it is.
