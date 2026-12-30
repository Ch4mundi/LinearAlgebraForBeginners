# Phase 4 Plan 02: The stage for space Summary

**Arrows and matrices with three numbers in the library, pictures in space with three.js that can be turned with mouse, finger, keys and buttons, and the experiment "Tip the cube over" on the self-check page. No chapter is published. 71 new unit tests (953 in all) and 8 new browser tests (66 in all)**

## Accomplishments
- **Three numbers:** `Vector3D`, `Matrix3D` with determinant, inverse, `StraightWay` and `Turn`. The three quarter turns are exact and lead to exactly 24 positions
- **Drawing in space is as easy as drawing on the plane:** `Space` has the same methods as `Plane`, with names, colours and `Colour`
- **One line knows that three.js counts the third number the other way:** `room.scale.z = -1` in `newRoom()` of `space.js`. Tests read the letter F on the picture and compare places that were worked out by hand, so a mirrored picture is noticed
- **"Tip the cube over":** three goals, "Back", "Begin again", and two turns in both orders with two cubes beside each other. The box with three columns says where the arrows lead
- **Without a mouse:** the picture has a place in the order of the Tab key, the arrow keys turn it by 10° each, four buttons lead to fixed views, and a sentence says for a screen reader what there is to see. Without WebGL, there are words, and the controls are off
- **Only pages with space load three.js:** three.js has 590,694 bytes, 121 KB compressed. Together with `space.js` and `stage.js`, a page with space loads 135 KB more

## How to draw in space

For whoever writes chapters 10 and 11.

### The frame of an experiment

```razor
<fieldset class="experiment beside" data-demo="..." data-ready="..." disabled="@(_space is not { IsSupported: true })" aria-label="...">
    <div id="@SpaceId" class="space pinned"></div>
    <ViewButtons Lang="Lang" Look="view => _space?.LookFrom(view)" />
    <div class="controls">...</div>
    <p class="reading" role="status" style="--lines: 2; --lines-middle: 3; --lines-narrow: 6">...</p>
</fieldset>
```

- `ViewButtons` stands **directly below the picture** and not among the controls. `app.css` puts it there, also when the controls stand beside the picture. A button for a direction that only one experiment has ("Along the sheet" in chapter 11) goes between its tags
- Without WebGL, `IsSupported` is false, and every method does nothing. Switch off the fieldset and show `<NoSpace />` instead of the sentence. Why there is no picture stands in the place of the picture by itself
- `Demos/SpaceSample.razor` has one of everything and is the shortest example

### Drawing

```csharp
_space = await Space.CreateAsync(Navigation, SpaceId, new SpaceOptions(Lang, Room.Ball(1), "What there is to see"));
_space.DrawArrow("a", Vector3D.Zero, new(1, 0, 0), Colour.First, "a");
```

| Method | Good to know |
|--------|--------------|
| `DrawArrow` | Its point ends exactly at the place. Lines and points are equally thick at every scale |
| `DrawLine` | `isFaint` means dashed. The name stands at the second end |
| `DrawDot` | One dot with a name. `hasDot: false` is a name alone |
| `DrawDots` | Many dots with colours of their own, in one piece. For the colour cube with 125 dots |
| `DrawCube` | Around 0, with an F on its front, where a matrix takes it. For the edges of another box, use `DrawLine` |
| `DrawSheet` | A parallelogram that one can see through: a corner and two arrows. For the plane of all mixes in chapter 11, and its shadow |
| `DrawRightAngle` | A corner and two directions. Nobody tests whether the angle really is a right one |
| `Beside` | A second picture on the same canvas with the same methods, for a goal or a comparison. `ShowBeside(size, reach)`, `HideBeside()`, `SetCaptions` |
| `Describe` | Say it anew after every change, or a screen reader tells something old |

- **The numbers are right, up, and forward, away from the viewer.** Nothing outside of `newRoom()` in `space.js` has to change a sign, and nothing should
- **`Room` says what must be visible from every direction.** `Room.Ball(radius)` for things that turn, `Room.Box(from, to)` for things that stay, such as a colour cube from (0, 0, 0) to (1, 1, 1): it is shown larger. Names may stand outside of it
- **The standard view is from the upper left in front.** After "Spin" the F is on the left, after "Tip backwards" on the top. From the upper right, it would be out of sight after "Spin"
- **What is in front hides what is behind it, except for names.** They lie on a canvas of their own and look for a free place around the point of their arrow. Whatever is drawn first chooses first. When an arrow points exactly at the viewer, its name stands beside it on the cube
- **Movement:** `Motion.Run`, and draw everything again in each frame. Drawing something with the same name replaces it without making it anew
- **Perspective:** `SpaceOptions(..., Pane: new Area(-1, -1, 1, 1))` puts the eye at 0 and a window pane at the distance 1, so that (1, 1, 2) is seen at (0.5, 0.5). Such a picture cannot be turned. It is meant for comparing our own division in chapter 10 with the camera of three.js
- **At most about 16 pictures with WebGL** at a time. Two pictures in one experiment are one, through `Beside`. Dispose of the `Space` with the component

### Boxes
- `MatrixBox3D` for three columns, only to read. Beside its rows stands "to the right", "up", "away from you". With `HasRowNames="false"`, two of them fit beside each other on a phone
- `Columns.Entry.InSpace` for single columns with three numbers. `Write.Way(lang, vector)` says them in words

### Tests
- In `try.mjs`, `page.experiment(...)` has eyes for space: `expectDirection`, `coloursAt`, `middleOfColour`, `namesInSpace`, `description`, `turn`, `keysInSpace`, `pixelsOf`. `openWithoutWebGl` opens a page as a browser without WebGL sees it
- `pressOnItsWay` presses a second button in the middle of a movement and says whether the picture jumps. `page.preferLessMotion()` is for visitors who do
- `pixelsOf` asks the app itself. So let it say only where the middle is, and work out the rest by hand, as `quarter-turns.mjs` does. Otherwise a mirrored picture is right in its own eyes
- `lookAround` runs for every page and expects three.js exactly once where there is a `.space` and never elsewhere
- A colour in space is a little darker than on the plane where a surface looks away from the lamp. So compare with some room, except for the F, dots and names, which are exact

### Not there yet
- **A ring in space**, which the colour cube of chapter 10 wants around the mixed colour. A `DrawDot` with a name works meanwhile, a ring is a small addition in `space.js`
- **The room has no lines of its own**, only what an experiment draws. For three faint lines through 0, use `DrawLine(..., isFaint: true)`

## For chapter 10
- `QuarterTurnsDemo` is finished and can be placed in the chapter. Then `quarter-turns.mjs` opens the page of the chapter instead of `check`, and the heading "Tip the cube over" on the self-check page goes
- **The rows say "away from you" and not "forward",** because "Tip backwards" takes the red arrow there, and "backwards" and "forward" for the same direction confuse. The chapter has to say once that forward means away from the viewer, and that many books let the third arrow point towards the reader
- **"First spin, then roll" ends with the F at the bottom,** where no button shows it. The sentence says so, and with the mouse it can be seen from below
- "First spin, then tip" and "first roll, then spin" end in the same position. That is no mistake
- The words "matrix", "column" and "unit arrow" are known from chapter 4 on. The experiment uses none of them, only "where the three arrows lead"

## Files Created/Modified
- `src/LinearAlgebra.Core/Vector3D.cs`, `Matrix3D.cs` (new)
- `src/LinearAlgebra.Web/wwwroot/js/` - `three.bundle.js`, `three.LICENSE.txt` (copied from the Fourier project, byte for byte), `stage.js`, `space.js` (new)
- `src/LinearAlgebra.Web.Client/Interop/Space.cs`, `Controls/NoSpace.razor`, `ViewButtons.razor`, `MatrixBox3D.razor` (new), `Controls/Columns.razor`, `Write.cs`
- `src/LinearAlgebra.Web.Client/Demos/` - `SpaceSample`, `QuarterTurnsDemo`, `QuarterTurns`, `TurningWay` (new), `SelfCheck.razor`
- `src/LinearAlgebra.Web/wwwroot/app.css`
- `tools/three/` (new), `tools/try/space-stage.mjs`, `quarter-turns.mjs` (new), `try.mjs`, `all.mjs`, `tools/probe/chrome.mjs`
- `tests/` - `Vector3DTests`, `Matrix3DTests`, `SpaceTests`, `QuarterTurnsTests` (new), `MatrixBoxTests`, `ColourTests`, `ShellTests`

Commits: `c09dc44` (three numbers), `3e7ada6` (the stage), `1b43037` (the cube), `28c903a` (more checks), and the one with this summary.

## Decisions Made
- **Two quick presses of a turn are two turns.** The button always does the same, two of the same turn are a way to goal 1, and "Back" undoes one. In the middle of a turn, the picture goes on from where it is and never jumps
- **Whatever is chosen in the middle of a movement ends it:** another goal, "Begin again", another pair, "Back to your cube". Matrix and sentence belong to the end from the beginning, only the picture takes its time. For the two orders, the result is said when it can be seen
- **Both orders: one button for each pair,** which starts at once. Meanwhile, the own cube waits, and its buttons are off
- **"always as seen from the front, however the cube lies"** stands above the turns. It says without any new word that they are around the directions of the room
- **A finger turns the picture sideways at once, and tilts it only after 20 px sideways.** Up and down, it scrolls the page
- **Names look for a place at 24 angles and 4 distances** around the point of their arrow. In all 24 positions and four views, at seven widths, none lies on another name, a line, the point of an arrow or the F

## Deviations from Plan

### Changed on purpose

**1. "From the left" instead of "From the side"**
- There are two sides, and "forward" leads to the left in one of these views and to the right in the other. The button says which one it is

**2. The third row is called "away from you" and not "forward"**
- "Tip backwards" takes the red arrow there

**3. Three buttons for both orders instead of one**
- The plan says that the ends differ for each pair. So each pair can be tried

**4. "Begin again" is "Neu anfangen" and not "Von vorn" in German**
- "Von vorn" is already the view from the front

**5. The picture for the tests of the stage stays on the self-check page, above the experiment, and both have browser tests of their own**
- `space-stage.mjs` and `quarter-turns.mjs` instead of more checks in `two-arrows.mjs`. An installer sees one of everything that can be drawn in space, and the test has places to measure that were worked out by hand

### Auto-fixed Issues

**1. [Rule 1 - Bug] An answer box in chapter 5 became 50 px higher**
- **Found during:** Task 3 (comparing chapters 1 to 9 before and after, after all 66 browser tests had passed)
- **Issue:** `Columns.Entry` had got a second constructor for arrows in space. The compiler then used it for `new("", colour, default)` as well, where an unknown arrow in the plane is meant
- **Fix:** A method with a name of its own, `Entry.InSpace`, and a unit test for this box. Fixed before the commit

**2. [Rule 1 - Bug] The experiment jumped by 10 to 35 px on German phones and at 961 px**
- **Found during:** Task 3 (all states at 21 widths)
- **Fix:** Shorter sentences for the two orders

**3. [Rule 1 - Bug] The name of the white arrow lay on the F, seen from the front**
- **Found during:** Task 3 (screenshots, then all positions)
- **Fix:** More places for names, and the lines of the F count as something in the way. The browser test looks at it

**4. [Rule 1 - Bug] The sides of the cube could not be seen from every direction**
- **Found during:** Task 2 (screenshots)
- **Fix:** Drawn from both sides

**5. [Rule 1 - Bug] Three planted faults were not noticed**
- **Found during:** planted faults (see below)
- **Fix:** Three more checks in `space-stage.mjs` and `quarter-turns.mjs`. The pages were right, only the tests were not

### Deferred Enhancements

- No ring in space, and no faint lines for the directions of the room (see "Not there yet")
- The browser tests take about a minute longer than before this plan. If chapters 10 to 12 take as long as the others, all of it comes close to the limit of 8 minutes

---

**Total deviations:** 5 on purpose, 5 fixed, 2 deferred
**Impact on plan:** None on the plans that follow.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test -c Release` | 953 passed (107 library, 846 web), 0 failed |
| `all.mjs`, published build in Production under /LinearAlgebra | Passed 3 times out of 3 in a row on the final version: 66 tests in 306, 326 and 335 s. Before this plan, there were 58 tests in about 260 s |
| Places worked out by hand against pixels | Four views, 1280 px and 375 px with two pixels per point: at most 2 px off |
| 24 positions in four views | At seven widths from 320 to 1600 px: no name lies on another name, a line, the point of an arrow or the F, and none is cut off |
| Room for sentences | Both languages, 21 widths from 320 to 1600 px, 400 random steps each: the experiment never changes its height |
| Chapters 1 to 9, start page and glossary before and after | 44 of 44 pages have the same pixels: both languages, 1280 and 375 px, light and dark. Pictures of long pages differ now and then by a few soft edges, also between two pictures of the old version, so nine of them were taken again. States of older experiments were not compared one by one, only by their browser tests |
| Time for one change, processor slowed down four times | Two cubes with six arrows, drawn in software and read back: 13 ms at 1280 px, 21 ms with two pixels per point, 12 ms at 375 px. In the sample, whose canvas is as wide as the page: 25 to 36, 36 to 43 and 17 ms |
| Twenty times away and back | 40 pictures made, none still in use, no warning about WebGL |
| three.js | Loaded once and from the own server, only on the self-check page. Hash equal to that of the Fourier project, and the licence is delivered beside it |
| Keyboard only, less motion, without WebGL | In the browser tests |
| Screenshots | The sample and the experiment, with the matrix read against the picture: 1280, 1024, 768, 375 and 320 px, light and dark, both languages, four views, three goals, all pairs, and states in the middle of a turn. Not every combination of these |

### Planted faults

45 faults, one at a time, each in a copy outside of the repository, against `dotnet test` and one or two browser tests in English at 1280 and 375 px. **42 were found at once, 3 were not.** Those three are found since the browser tests have been completed:

- **The picture jumps back to the beginning when the next button is pressed in the middle of a turn.** The test had only looked at the end of the movement. `pressOnItsWay` compares the next pictures with the last one now
- **The cube is made of glass.** Nothing had looked at whether the front hides what is behind it
- **The arrows of the right cube stay on the goal** after the two orders

Before the next faults were planted, two more things got a check, because nothing looked at them: the words below the two cubes, and visitors who prefer less motion. The repository contains no fault.

| Found by | Faults |
|----------|--------|
| `dotnet test` and the browser | "Slanted" from the right; the turns around the directions of the cube; a goal that is reached when only the side is right; a new goal that does not begin at rest; the second and third column exchanged; the own cube has forgotten its turns after the two orders |
| The browser | **The sign not changed, so the picture is mirrored**; the F as in a mirror; "From the left" from the right; an arrow that ends 6 px too far; dots 4 px too high; colours too dark; what is behind drawn as well; a name that disappears without a free place, or lies on the F; a finger that tilts while it scrolls, or cannot scroll; pictures not given back; three.js on every page; a glide that goes on after a key; arrow keys the other way; no focus for the picture; controls that are on without WebGL; the window pane upside down; a movement that goes on after another goal; turns that can be pressed during the two orders; the small cube upside down; too little room for the sentence on a phone; the second of two quick presses ignored; arrows a and b exchanged; the picture not pinned on a phone; both orders the same; the result said too early; the words below the cubes exchanged; nothing new for a screen reader; "Back" or the next turn makes the picture jump; a view or a turn that moves although less motion is wanted |
| `dotnet test` | An unknown arrow in the plane with a third row; "away from you" and "towards you" exchanged; the licence missing |

Where only one of the two is named, the other one was mostly not run: the unit tests cannot see JavaScript and pixels. A wrong word in a sentence is only found where a test compares the whole sentence.

### Independent check afterwards

A second look in a fresh copy, with a separate model of the cube: all 24 positions for all three goals in five windows, and buttons pressed at random during movements. 8,393 comparisons of matrices, sentences, buttons, heights and pictures, and no difference. It also found what no test had noticed:

- **The end was seen for one frame before both orders began.** "Tip, spin" drew the result first and then started the movement. Now both cubes are at rest in the first picture. No experiment of chapters 1 to 9 does this
- **The words below the two cubes lay on each other** in German at 320 px. They move apart and get smaller where there is too little room
- **`DrawDots` with an empty list left the last dots where they were.** Nothing uses that yet, but chapters 10 and 11 might

The browser tests ask the app to draw before they read pixels, so they could not notice an old picture on the screen. `isUpToDate` takes a photograph of the screen instead. The pictures were right.

Of 10 other planted faults, seven were found by no test: the right cube turning first, "up" and "away from you" exchanged beside the matrix, the sign for a right angle on the wrong side, the sheet in another place, a dashed line without gaps, a view that glides the long way round, and a lamp that stays behind. There is a check for each of them now. New in `try.mjs`: `isUpToDate`, `pressFarAway`, `namesInWidth`, `degreesOfGlide`, `whichMovesFirst`.

In one of the complete runs, a test failed after it had passed: Chrome was still writing into its temporary folder while the folder was being deleted. `stopChrome` tries again now, and a folder that is left over fails no test. After that, `all.mjs` passed on the final version: 66 tests in 311 s.

## Issues Encountered
- None that are still open

## Next Phase Readiness
- Ready for 04-03, chapter 10
- The package in `publish/` was not touched
- Not tested: Firefox, Safari, Windows, a real phone, a real graphics card, a real screen reader. Every "finger" is one that Chrome plays, and every picture was drawn by Chrome in software
