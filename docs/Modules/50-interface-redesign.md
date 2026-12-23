# Module 50 — Interface redesign

**Assembly:** `GateRush.UI`, `GateRush.UI.Editor`, `GateRush.Runtime`, `GateRush.Editor`
**Depends on:** Modules 35-47 and 49
**Phase:** After release

---

## Responsibility

One look for the whole interface: every screen, popup, card and the board's
tray in one colour family per theme, so the blocks and gates are the most
colourful things on a level. It also gathers the editor menu into groups and
adds one command that applies the whole look.

It does not change rules, prices, rewards, unlock levels, saves, level data,
layout of the grid, input, or the drawing of blocks, gates and mechanics.

---

## Themes

Three themes follow the front end's paintings: day from campaign level 1,
sunset from 11, night from 21. The start levels come from the same config
entries as the paintings, never from a second list.

| Role | Day | Sunset | Night |
|---|---|---|---|
| rim (top light line) | #A9D0FF | #D3B6FF | #8E98F5 |
| high (top of a gradient) | #5E9BFA | #9C72F2 | #5F69DC |
| body (foot of a gradient) | #3F7DE8 | #7A50DA | #454EBE |
| deep (lip, pills, slots) | #2A5CC0 | #5A37B2 | #333A98 |
| floor (between cells) | #173B8C | #35207A | #1A1D5C |
| cell (a floor cell) | #1E489F | #40298D | #23276F |
| ink (dark text, labels, scrim) | #12306F | #2A1863 | #12143F |

Colours that are the same in every theme:

| Use | Top | Foot | Lip |
|---|---|---|---|
| main button, green | #8BE85A | #3DB427 | #2A8A1C |
| destructive button, close, red | #FF8288 | #EE4453 | #B02638 |
| tag, active streak marker, gold | #FFD75A | #FFA91E | #C9780B |
| light inner panel | #FFFFFF | #EEF1FF | none |

Tag text is #6B3A00. A "-1" on the light panel is #EE4453. Text on coloured
surfaces is white.

- The front end uses the theme of the player's campaign level.
- A level uses the theme of the level being played, in the campaign and in
  free play, so one level always looks the same. A level outside the campaign
  uses the first theme.
- A popup uses the theme of the screen under it.

---

## Shapes

Measures are in the 1080 x 1920 reference canvas. No surface has a dark
outline; a surface is a rounded shape with a vertical gradient, a thin light
line along its top, a solid darker lip under it and a soft shadow.

| Shape | Corner | Lip | Notes |
|---|---|---|---|
| tray, popup body | 52-64 | 14 | high to body in the top 30 percent, rim line 4 |
| card | 44 | 11 | high to body |
| light inner panel | 36 | none | 5 wide deep line around it inside a popup |
| main button | 58 | 14 | full height round ends are not used |
| secondary button | 50 | 11 | theme colours |
| square icon button | 38 | 9 | 128 x 128 |
| round joker button | circle | 11 | 176 across, without the lip |
| pill | half its height | none | deep, slightly sunk |
| tag | 24 | 5 | gold |

The gradient runs over the whole face, from its top edge to the lip, at every
height a shape is used at; only the tray and the popup body end it early. The
main button passes #47C22E at 62 percent. A card or a button is baked for each
height it is drawn at, and the build fails for a height without a sprite. A
disabled main button keeps its shape in grey.

---

## Text

Every interface text is Baloo 2 ExtraBold, with Nunito for characters it
lacks. The logo stays Fredoka and the board's labels stay Lilita One. The font
asset carries one scale, 1.04, and Fredoka's line box: the sizes in the prefabs
and configs, the line pitch and the popup heights keep their meaning. Build UI Art makes the asset and stops, naming the character, when
neither font has one that a text uses. The timer's hourglass stays still while
the seconds change. In a popup a wrapped, centred text never leaves one word
alone on its last line; the privacy text and runtime messages are exempt.

---

## Screens

### Level

- Background: the theme's own sky, the top 42 percent of its painting,
  enlarged, softly blurred so clouds stay visible, and drawn a little towards
  the theme's body colour, ahead of time in a small texture. No blur at
  runtime. It covers the screen at every aspect. No vignette lies over it.
- Board: one tray behind the whole grid, about 84 units past it on every side,
  with a floor and one lighter tile per floor cell with thin gaps. It replaces
  the separate frame bars. Each gate sits in a deep slot, 6 units larger than
  the gate on each side. Holes and irregular boards keep reading as they do
  now: a wall is a raised piece on the floor, in the theme's colours. Gates,
  blocks and generator machines keep their position, size and art; a machine
  sits on the tray's edge. The measures hold on a six-wide board and scale with
  the cell.
- Top: home button left, restart button right with a round-arrow glyph, so it
  does not read as undo. Centre, from the top: the level label as plain text,
  a 336 x 104 timer pill with the hourglass, a 190 x 60 gold pill. No ribbon.
  Lives are not shown in a level.
- Jokers: three round theme-coloured buttons, 176 across, 296 apart. A
  selected one stays clear of the tallest board's tray. Owned: a round count
  badge at the top right. None left: a price in an ink pill over
  its foot. Locked: the icon
  faded, a small padlock at the top right corner so the icon stays readable,
  and the unlock level under it. Selected and newly unlocked states stay, with
  a round ring and a round glow that fit the new shape.

### Home, top bar and tab bar

- Top bar: a square button with the avatar, gold and lives pills with round
  green plus buttons, and a square settings button with a white glyph. The
  name under the avatar is removed; the Profile shows it.
- Streak bar: a theme-coloured panel with the flame and the count, the track,
  and under each marker the wins it needs. Markers never touch: they are
  spread along the track, and the fill runs evenly between neighbours. The
  sentence under the track is removed. A collected marker keeps its green
  tick; the next one is gold.
- "GATE RUSH" in two lines in the sky, in Fredoka: the first line
  white to #CFE4FF, the second #FFE884 to #FFB017, with a thick #1D3E96
  outline.
- Play button 620 wide, its face 196 and its lip 14.
- Tab bar: full width, theme gradient, all three names always shown, the
  selected tab on a raised tile.

### Store

Sections Gold, Jokers and Lives, without a page title. Gold and Jokers are
rows of three cards, 320 x 441, each with a light picture area and its button
at the foot. The packs show one coin, one pile and three piles. "Popular" and
"Best value" are gold tags on the card's top edge, clear of the picture. An
unlocked joker shows how many the player has as a round badge; a locked one
shows a padlock and its level in place of the price. Lives is one wide card.
The test store note stays. The page still scrolls when the screen is short.

### Ranks

The tab and the page are called Ranks. The first three stand on a podium,
second, first, third, with avatar, medal, name and score. The rest are light
rows on a tray and scroll. The player's row stays fixed in gold at the tray's
foot whatever the scroll position, and the list leaves that row out. It shows
the player's name, or "You" while the name is still the default. The demo
note, the loading text and the failed text with its retry button stay.

### Popups

Every popup has one shape: a coloured body with the title in white, a light
inner panel with the content, and the buttons under it, the main one as wide
as the content. Popups that close with an X keep it, in the title band.
Content fills the inner panel; a panel is as tall as its content needs and is
never empty. The scrim behind a popup is the theme's ink; its alpha is set for
linear light so that it looks 62 percent dark. Secondary text on the light
panel reaches 4.5:1 as drawn.

- Level Complete: rays, a 230 coin and the gold earned. Next with a small home
  button beside it. In free play there is no reward: a trophy, then Next, Restart
  and home. After the campaign's last level one wide Home button.
- Time's Up: hourglass, heart and "-1", "You lost a life". Restart with home.
  In free play nothing is lost, so the heart, the "-1" and the line are absent.
- Leave and Restart: heart and "-1", the line that says what is lost, Keep
  playing in green first, then the action in red, named Leave or Restart.
- Settings: Sound and Haptics are switches; Privacy is a row with an arrow;
  Levels is the main button.
- Introduction cards: the name as the title, a gold tag ("New!",
  "New joker" or "Welcome"), a large picture, the sentence, and a "Got it"
  button in place of the X. On How to Play the arrow between the block and the
  gate is ink, since white does not show on the light panel.
- Streak Reward: "N wins in a row!" as the title, the prize large, its name,
  the unlock line when the joker is still locked, Collect.
- Lives, Win Streak, Profile, Levels, Privacy, Not Enough Gold, Get Gold, Test
  Purchase, the purchase message and End of Content take the same shape with
  their present content and behaviour. Get Gold is wider, to hold three cards.
  End of Content also shows a trophy and one line about playing again.
- The level buttons in Levels take the square button's shape and keep their
  states: green, the theme's face, and deep for a locked level.

---

## Editor commands

```
Gate Rush/Level Editor
Gate Rush/Play Level…
Gate Rush/UI/Rebuild All UI
Gate Rush/UI/Apply Theme Defaults
Gate Rush/UI/Build UI Art
Gate Rush/UI/Apply Hand-Made Prefab Settings
Gate Rush/UI/Build UI Prefabs
Gate Rush/UI/Fill Avatar Catalog
Gate Rush/Art/Generate Art
Gate Rush/Art/Comparisons/Lighting
Gate Rush/Art/Comparisons/Effects
Gate Rush/Art/Comparisons/Mechanics
Gate Rush/Art/Comparisons/Time Bonus
Gate Rush/Dev/Capture All Screens
Gate Rush/Dev/Run Tests And Save Results
Gate Rush/Dev/Move Campaign To Last Level
Gate Rush/Dev/Delete Retired Files
Gate Rush/Dev/Add Missing Sound Cues (Module 51)
```

- *Apply Theme Defaults* writes the values above into the config asset each
  time it runs, so a colour is tuned in the defaults, not in the Inspector.
- *Build UI Art* draws the shapes above, the blurred skies and the missing
  glyphs from code and the config's colours, deterministically, and sets their
  import settings.
- *Rebuild All UI* asks once, then runs Apply Theme Defaults, Build UI Art,
  Apply Hand-Made Prefab Settings and Build UI Prefabs in that order. It checks
  every input first and stops at the first step that fails, naming it.
- Running any of them twice changes nothing the second time.
- *Run Tests And Save Results* runs the Edit Mode tests and writes the counts
  and every failure with its message to `Claude outputs/tests.txt`.
- *Delete Retired Files* deletes the files on its list with their .meta files,
  after asking once. It deletes nothing if something still uses one of them.
- The two finished one-shot commands, the third-party clean-up and the font
  move, are deleted. The test that nothing uses the removed files stays.

---

## Design decisions (owner)

- **Block, gate and mechanic art does not change.** They are the approved part
  of the look, and everything here exists to set them off.
- **One colour family per theme.** Colour is information in this game; an
  interface in its own bright colours competes with the blocks.
- **Theme colours live in one config**, read by prefabs, code and art. The
  surface colours leave `UiPrefabBuilder`'s constants (R3).
- **The look is applied by commands**, not by hand in the Inspector (D78).
- **The interface's shapes are generated by code** (D84), so a colour or a
  corner changes in one place. The painted icons, avatars and paintings of D77
  stay.

---

## Left to you

How a shape gets its theme colours, how the theme reaches a view, how the
steps of *Rebuild All UI* are structured, class and file names, and how the
builder is split.

---

## Tests

- The theme follows the paintings' start levels: 1, 10, 11, 20, 21 and 30, and
  a level outside the campaign.
- A level's theme is the same in the campaign and in free play.
- Every theme colour is opaque, and white text on body and on deep, and ink on
  the light panel, meet a stated contrast.
- No built prefab uses a sprite the redesign replaced.
- Every menu command sits in one of the groups above.
- Building the art or the prefabs twice gives the same result.
- The player's fixed row shows the right rank, and "You" only for the default
  name.
- In free play, Level Complete shows no reward and Time's Up no lost life.
