# Phase 4 Plan 03: Chapter 10, Into space Summary

**Chapter 10 is published at `/en/space` and `/de/space`: arrows with a third number, a cube to tip over, a cube of wire on a window pane, and all colours as places in a cube. 215 new unit tests (1,168 in all) and 6 new browser tests (72 in all)**

## Accomplishments
- **"Draw it on the window pane":** the visitor first leaves the third number out, sees a square and a line where a cube and a floor should be, and a slider for the distance that changes nothing. Only then comes dividing by it
- **"Every colour has its place":** three sliders, 125 dots, a ring around the own colour, and a matrix that takes all of them to other places: red and blue exchanged, every number halved, everything grey. A small picture shows what that does to a house and a tree
- **"Tip the cube over"** has moved from the self-check page into the chapter
- **The text keeps what chapters 1, 3, 8 and 9 have promised:** the third number and the list of a hundred numbers, the lamp close by, the three sheets of the three equations, the third arrow that leads out of the plane
- **The stage in space can draw a ring**, and the text can write arrows with three numbers and matrices with three columns
- New in the glossary: perspective, RGB, dimension

| Words, without folded parts | English | German |
|---|---|---|
| Chapter 10 | 1,491 | 1,434 |

## For the next chapters

### In the text
- `<Column Lang="Lang" X="3" Y="2" Z="4" />` is an arrow in space, `<ThreeColumns Lang="Lang" First="new(..)" Second="new(..)" Third="new(..)" />` a matrix for space. A screen reader hears the same numbers. `@Write.PlaceInSpace(Lang, new(1, 2, 3))` writes a place. It has a name of its own because `Write.Place(Lang, new(2, 3))` would otherwise be ambiguous
- **What a reader knows after chapter 10:** the order is right, up, forward. Forward means away from the viewer, and many books count towards the reader. "At a right angle, the dot product is still 0." Two arrows that do not lie on one line fill "a flat sheet through 0, like a tabletop without an edge" / "eine Ebene durch 0, wie eine Tischplatte ohne Rand", and a third arrow is needed to leave it
- **In German, say "Ebene" for the sheet and not "flache Ebene".** Since chapter 6, a plane that has become flat is one that has collapsed onto a line
- **In German, "nach vorn" is away from the viewer, but "vorn" is near.** So the window has a "nahe" and a "ferne Ecke", and never a front one
- "Row" and not "line" for one more line of a calculation. A line is what two sheets meet in

### Chapter 11, the best line
- The last sentence of chapter 10 is: "In space, the mixes of two arrows only fill a flat sheet. What if your goal lies beside it?" The chapter begins there
- `Space.DrawSheet` for the sheet, `DrawRightAngle` for the way down to it, `DrawDot` and `DrawRing` for the goal and its shadow. A ring lies in front of everything and names keep away from it
- The shadow of chapter 3 with light from far away is the one that chapter 11 needs. Chapter 10 has called leaving out the third number such a shadow

### Chapter 13, the lab
- **Dividing by the third number:** `Window.At(place, 1)`, and (x, y, z) → (x/z, y/z) in the formulas. The chapter says that the lab needs two steps, first a matrix with three columns and then dividing, and that the eight equations of chapter 8 say which numbers belong in this matrix. One of its nine numbers can be fixed, because a multiple of the matrix gives the same after dividing. The text does not say this yet
- **Pushing with a third column** stands in the formulas, with a third number that is always 1
- **Matrices for colours:** `ColourCube.MatrixOf` has three of them. Numbers from 0 to 1, red, green, blue. A mix can leave 0 to 1 with other matrices, those of the experiment never do. Our grey is the plain average

### For experiments and their tests
- **A movement between two rules is best a way whose every picture is a real one.** Between leaving out and dividing, an eye steps up to the pane from far away: `Window.At(place, share)`
- New in `try.mjs`: `dots`, `pixelsPerStep`, `rememberDrawing` and `changedPixels` (did the picture really stay the same?), `courseOfDot` and `courseOfRing` (the whole movement picture by picture, with the very first one), `ringsInSpace`, `squareOf` (the colour of a field), `coloursOnScreen` (what stands on the screen, with names and rings), and `ask('seenThroughPane', places, colours)`, which looks at places with the camera of three.js
- `pressFarAway` scrolls to that end of the page which is farther away from the picture
- **Photograph long pages part by part.** Chrome repeats a picture from its top after 8,192 pixels of the device, which are only 4,096 px of a phone page. Whoever compares whole pages before and after sees nothing below that, and gets no warning
- `quarter-turns.mjs` opens the chapter now. It stays a test of its own, so that `space.mjs` does not take twice as long

## Sources for claims about the world
All read on 30 December 2026.
- **A screen mixes colours from tiny red, green and blue lights:** [RGB color model](https://en.wikipedia.org/wiki/RGB_color_model). It also has the numbers from 0 to 1, black and white at the two ends, and yellow from red and green
- **Many programs give green more weight, because our eyes are most sensitive to it:** [Grayscale](https://en.wikipedia.org/wiki/Grayscale) with the weights of Rec. 601 and Rec. 709, the [Filter Effects of CSS](https://www.w3.org/TR/filter-effects-1/) (0.2126, 0.7152, 0.0722) and [Pillow](https://pillow.readthedocs.io/en/stable/reference/Image.html) (299, 587, 114 of 1000)
- **Tracing on a window pane with one eye closed and the head still:** [Museum of Science](https://www.mos.org/leonardo/activities/open-window) and [Drawing Machines](https://drawingmachines.org/post.php?id=3), both about Leonardo da Vinci. The chapter does not mention Leonardo
- That the far edge of a sheet is shorter in a photo is not from a source: it follows from dividing by the distance

## Files Created/Modified
- `src/LinearAlgebra.Web/Components/Pages/Space.razor`, `Components/ThreeColumns.razor` (new), `Components/Column.razor`
- `src/LinearAlgebra.Web/Content/Chapters.cs`, `Glossary.cs`
- `src/LinearAlgebra.Web.Client/Demos/` - `WindowDemo.razor`, `Window.cs`, `ColourCubeDemo.razor`, `ColourCubeDemo.razor.css`, `ColourCube.cs` (new), `SelfCheck.razor`
- `src/LinearAlgebra.Web.Client/Controls/Write.cs`, `Interop/Space.cs`, `src/LinearAlgebra.Web/wwwroot/js/space.js`
- `tools/try/space.mjs` (new), `try.mjs`, `quarter-turns.mjs`, `own-directions.mjs`
- `tests/` - `IntoSpaceTests` (new), `ShellTests`, `MatrixBoxTests`

Commits: `da1ed59` (the two experiments), `7e7ec7a` (the chapter), `9454091` (more checks after the planted faults), `cc2598b` (the test of chapter 9), and the one with this summary.

## Decisions Made
- **Which way the third number counts** is said with the first arrow: forward, away from you, into the screen, and in many books the other way round. Before the first experiment the text says why "forward" is called "away from you" there
- **Leaving out comes first, also in the experiment.** Its sentence says that the slider for the distance changes nothing, and why, so that nobody takes it for broken
- **A dot always has the colour of its place.** When all dots move, each of them changes its colour on the way, as the colour does that it stands for
- **For those who cannot tell colours apart:** the numbers of the colour stand in the sentence, and a word says which corner it is or almost is: "That is almost white". The axes have names. Yellow and red are never used for "first" and "second" in this experiment, and the text says that this red is a light and not the red arrow
- **No matrix box beside the colours.** The third question asks what a matrix does to a colour, and the box would have shown the answer
- **What no matrix can do** is said with parallel lines only, as chapter 4 has shown them

## Deviations from Plan

### Changed on purpose

**1. The words "near" and "far" instead of "front" and "back" on the window pane**
- "Forward" is away from the viewer in this course, and the front of the cube is what is near. In German both are "vorn"

**2. The floor begins at the pane, 1 away from the eye, and ends at 12**
- So nothing is ever divided by a number close to 0, and the floor fills the lower part of the pane

**3. The way from one rule to the other is a movement**
- The plan wants the difference to be seen. Each picture on the way is what an eye sees that steps closer to the pane

**4. "Every number is halved" instead of "half as bright"**
- The numbers of a screen are not amounts of light: half the number is only about a fifth of the light

**5. "One more row" instead of "one more line"**
- Two paragraphs later, two sheets meet in a line

**6. Two side remarks have been left out**
- That every turn in space leaves a line in its place, unlike a quarter turn in the plane, and that an old black-and-white photo has no way back either. The text would have been longer than 1,500 words

### Auto-fixed Issues

**1. [Rule 1 - Bug] The sentences of the window had one line too many at 961 px**
- **Fix:** Shorter sentences. The experiment keeps its height at 21 widths

**2. [Rule 1 - Bug] "0, 1 Schritt" read like the number 0,1 in German**
- **Found during:** reading the text from beginning to end
- **Fix:** Two parts of a sentence instead of a comma

**3. [Rule 1 - Bug] The formula for pushing was wider than a phone with 320 px**
- **Found during:** screenshots with all folds open
- **Fix:** The class for long formulas, which chapter 5 already uses

**4. [Rule 2 - Missing check] Nobody would have noticed rows and columns exchanged in `ThreeColumns`**
- The only matrix in the text is the same with both exchanged
- **Fix:** A unit test with nine different numbers

**5. [Rule 1 - Bug] Four planted faults were not noticed**
- **Found during:** planted faults (see below)
- **Fix:** Five more checks in `space.mjs`, `quarter-turns.mjs` and `ShellTests`. The page was right, only the tests were not

**6. [Rule 1 - Bug] The browser test of chapter 9 could fail although the page is right**
- **Found during:** `scripts/publish.sh`, which made no package because of it. It had not happened in the full runs before
- **Issue:** With the rabbits, the turning arrow hides the thin line of an earlier month just before it arrives. On a phone, the arrow already counts as arrived while it still hides that line, and the test looked only once. Drawing the moment picture by picture has confirmed that nothing at all lies between the two
- **Fix:** In `own-directions.mjs`, the test waits for the line, as it does for everything that moves. It still notices a line that is really missing (planted)

### Deferred Enhancements
- On a phone, the name "green" covers three or four dots of the cube, because the green axis ends in the middle of them
- The browser tests take 30 to 120 s longer than before this plan, depending on what else the computer does. The slowest run took 432 s of the 480 s that are allowed, so chapters 11 and 12 need shorter tests, or more of them at the same time
- At the beginning, the sides of the wire cube lie exactly on the lines for 1 and −1, so the numbers of the axes are partly hidden by them. They are free as soon as the cube is moved or divided

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test -c Release` | 1,168 passed (107 library, 1,061 web), 0 failed |
| `all.mjs`, published build in Production under /LinearAlgebra | Passed 3 times out of 3 in a row on the final version: 72 tests in 338, 354 and 379 s, and once more in `scripts/publish.sh`, in 432 s. Three runs before the last fix of a test took 386, 386 and 385 s, and one failed (see 6 above). Before this plan, there were 66 tests in 311 s |
| Corners on the pane | Every corner at every position of both sliders against fractions, all parallel edges of the cube towards one place, and nothing near drawn smaller than something farther away |
| Our own division against the camera of three.js | All eight corners at most 1 px apart |
| Colours | All 125 dots under each matrix, no number outside of 0 to 1 also on the way, all 9,261 positions of the three sliders with their sentences. Grey seen from the front and from above: all dots on one line, nothing beside it |
| Random presses, also in the middle of movements | 50 rounds in each of four windows for the pane and the colours, compared with a separate model: no difference |
| Room for sentences | Both languages, 21 widths from 320 to 1600 px, 400 random steps each: none of the three experiments changes its height |
| Numbers and answers in the text | Calculated again without the app |
| Chapters 1 to 9 before and after | 36 pages: both languages at 1280 and 375 px, each in light or dark. 25 are the same to the last pixel. In the other 11, all from chapters 1, 3, 8 and 9, only the line with the new link to chapter 10 differs by the soft edges of its letters, and the pager of chapter 9, which now has a next chapter. The links have been drawn as plain text for this. States of older experiments were not compared one by one, only by their browser tests |
| Without WebGL, without JavaScript | The text can be read, the pane still works without WebGL, and words say why the others do not |
| What the page loads | 55 requests, 2.6 MB without a cache, 138 KB more than chapter 9 for three.js and the stage. Nothing from elsewhere |
| Keyboard only, less motion | In the browser tests |
| Package | `scripts/publish.sh` in a clone outside of the repository: done, version 0.1.0 (cc2598b). Folder 133 MB, zip 60 MB. three.js and its licence are in it, equal to those in the repository. The chapter and all other browser tests pass with the web files of the package. The .exe itself runs only on Windows and was not started |
| Screenshots | Whole page with open folds: English at 1280, 375 and 320 px, German at 1280, 768, 375 and 320 px, light and dark. The experiments in several states and in the middle of a movement. Not every combination of these |

### Planted faults

41 faults, one at a time, each in a copy outside of the repository, against `dotnet test` or the browser tests in English at 1280 and 375 px, or both. **Of the first 36, 32 were found at once and 4 were not.** Those four are found since the tests have been completed:

- **The names and the ring lie behind the picture.** The tests had asked the app for its names and not looked at the screen. `coloursOnScreen` takes a photograph now: the ring crosses other dots, and the name of an arrow that points at the viewer lies on the cube
- **The dots jump when another move is chosen in the middle of a movement.** The jump was too small in the state that the test had looked at. Now it chooses something else after a small part of a long way
- **"Before" and "After" exchanged** above the two pictures of the colours
- **A name that lies on the ring.** The test puts the ring at black and near the end of each axis now, and looks from every side

One more fault stopped the whole app and says nothing about the tests, so it is not counted. The repository contains no fault.

| Found by | Faults |
|----------|--------|
| `dotnet test` and the browser | **The third number with the wrong sign** in the sentence; **divided by the square of the distance**; **front and back exchanged**; **rolling in the wrong direction**; **rows and columns exchanged** beside the cube; **grey with weights that do not add up to 1**, or with unequal ones; a wrong word for a colour |
| The browser | **The third number with the wrong sign** in the picture; near and far exchanged in the picture only; **red and blue exchanged in the dots but not in the picture**, and the other way round; **letters behind the cube**; a ring that stays behind, or lies behind the dots; an old picture on the screen; the sliders for green and blue exchanged; the names of two axes exchanged; the end of a movement seen for one frame before it begins, on the pane and in the colours; a press in the middle of a movement that makes the picture jump, or a movement that goes on after a slider has been moved, in both; dots that keep the colour of the place they come from; colours beside the cube that do not follow; no floor lines that lead away; too little room for a sentence on a phone, in both; movements although less motion is wanted; sliders that are on without WebGL; a screen reader that hears nothing new; a name on the ring; an experiment missing on the page; the line of an earlier month missing in chapter 9 |
| `dotnet test` | Rows and columns exchanged in the matrix of the text; another matrix in the third question; the numbers of a column in another order, or spoken in another way than shown; "Before" and "After" exchanged; the chapter not published |

The faults that the plan asks for are in bold.

### Independent check afterwards

A second look in a fresh copy, with a separate model of both new experiments: every position of the pane at 1280 px and half of them in three more windows, the colours at up to 119 positions of the sliders, about half of them at 1280 px with all four matrices and the others with one, and buttons pressed at random during movements. 18,964 comparisons of sentences, colours, spoken texts, heights and pictures in five windows, and no difference. Nothing in the chapter had to be changed.

Of 9 other planted faults, four were found by no test. There is a check for each of them now:

- **The edges between the near and the far side stay behind** when the cube moves to the side
- **The colours beside the cube change only at the end** of a movement
- **The ring has no dark edge**, so it can hardly be seen among white dots
- **The solution in the text has its numbers in another order.** `ThePlacesInTheTextOfChapter10AreRight` puts it into the three equations of chapter 8, and calculates the other places in the text again

After that, 1,170 unit tests pass, and `all.mjs` passed on the final version: 72 tests in 362 s.

## Issues Encountered
- None that are still open

## Next Phase Readiness
- Ready for 04-04, chapter 11
- The package in `publish/` was not touched
- Not tested: Firefox, Safari, Windows, a real phone, a real graphics card, a real screen reader. Every "finger" is one that Chrome plays, and every picture was drawn by Chrome in software
