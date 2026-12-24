# Module 53 — A lighter web build

**Assembly:** project settings, art import and `GateRush.Capture.Editor`;
`GateRush.Runtime` only where a sprite or a material is chosen
**Depends on:** Modules 15, 18, 33, 47, 50 and 52
**Phase:** After release

---

## Responsibility

The same game with less to download and less to draw. Nothing the player sees,
hears or does changes. Desktop and phone browsers count the same: a change that
helps one may not cost the other.

Measured before the start (Module 52, level 29, in the Editor): about 830 draw
calls in a level against 26 on Home; the web build is 19 MB, of which the code
is 9.0 MB and the data 9.7 MB.

---

## Design decisions (owner)

### Draw calls of the board

- The generated board sprites are packed into one atlas of their own, so
  neighbouring pieces no longer change texture. It stays uncompressed: the
  sprites are smooth ramps, and together they are small.
- The two large rims, of the shutter and the elevator, stay outside it: each is
  drawn once per piece, and without them the atlas is a single page of 1024.
- An atlas alone may not join sprites into one draw. The way Unity joins them
  under the 2D Renderer is looked up and measured both ways, with the SRP
  Batcher on and off, and the better one is kept. Fewer draw calls are only
  worth having if the frame time does not get worse.
- The order in which things are drawn does not change.

### HDR off (D88)

- The camera draws straight to the screen instead of to a larger buffer that is
  copied afterwards. No effect in the game uses values above white.

### Download size

- What the game does not use does not ship: the default font and emoji sprites
  of TextMesh Pro, the textures of post-processing, the splash screen's logo,
  and packages and engine modules nothing refers to.
- Managed code stripping goes to Medium. What is only reached by reflection is
  kept by a `link.xml` with a reason for each entry.
- Avatars and painted icons are compressed. The interface's ramps, panels and
  buttons are not, since compression draws bands on them.
- The build command can also make the smallest build, which takes far longer. The
  quick one is the default; the smallest is for an upload.

### Addition: gzip (D89)

- The build is compressed with gzip instead of Brotli, without Decompression
  Fallback. *Apply Web Build Settings* sets both, and the test of its settings
  covers them.
- The download is measured on the live page after the upload.

### What must not change

- Every capture looks the same as before. A difference is allowed only inside
  avatars and painted icons, and only where it cannot be seen at the size they
  are shown.
- Rules, timing, sounds, levels and saves.

---

## Not in scope

The redraw of the whole board on each move: on an iPhone 13 Pro the busiest
level plays without a hitch, and the animations are built on it. Texture
formats per device, the heap size, and splitting large classes.

---

## Done when

- *Measure Performance* and *Build Web And Save Sizes* show the change against
  the files of Module 52.
- The captures match as described above.
- The web build is played on a desktop and a phone: a level with every
  mechanic, all three jokers, the store, the leaderboard, a name change, and a
  reload that keeps the save.
- The gzip build is live on itch.io, every large file arrives compressed, and
  the save made in the build before it is kept.
