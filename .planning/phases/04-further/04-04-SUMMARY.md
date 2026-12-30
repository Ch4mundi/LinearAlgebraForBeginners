# Phase 4 Plan 04: Chapter 11, The best line Summary

**Chapter 11 is published at `/en/best-line` and `/de/best-line`: a line through points that do not lie on one, first by eye and then with squares, and the same search in space, where the sum of the squares is the square of a distance. 48 new unit tests (1,218 in all) and 6 new browser tests (78 in all)**

## Accomplishments
- **"Lay the line as well as you can":** by eye first, without any sum. Then every mistake becomes the side of a square, the sentence remembers the smallest sum so far, and a button shows the best line. At the end the points move and the line follows: one point pulled down to 0 makes the whole line level
- **"The same search in space":** two sliders are a line on the left and a mix of two arrows on the right. The squares and the way to the goal show the same number, once as an area and once as a squared distance. Along the sheet, the right angle can be seen as one
- **"Best" is a choice.** The text says who makes it (somebody), why (no mistake hides another one, large ones count more, there is exactly one answer) and what it costs (one point far away)
- **The question at the end of chapter 10** is asked again in the third paragraph and answered with the shadow of chapter 3
- **The library** finds the best line through any points, and says when there is none
- New in the glossary: least squares, transpose

| Words, without folded parts | English | German |
|---|---|---|
| Chapter 11 | 1,451 | 1,350 |

By the same count, chapter 10 has 1,481 and 1,433.

## For the next chapters

### What a reader knows after chapter 11
- A **mistake** / **Fehler** is how far the line misses a point, straight up or down, and nobody has done anything wrong
- **"Closest" means the smallest sum of the squares of all mistakes, and that is the square of a distance**, also with more numbers than anybody can draw: "With a hundred measurements, the goal has a hundred numbers". The length of an arrow times itself is its dot product with itself, so the sum of the squares needs no new word
- The closest mix is the **shadow** of the goal on the sheet, and from there the way to the goal is at a right angle to both arrows
- The **transpose** is in the folded formulas only: "write the columns as rows". Do not call that "turned over" / "umgeklappt". Since chapter 6, this means a negative determinant

### Chapter 12, pictures made of layers
- The last sentence of chapter 11 is: "A picture is made of thousands of numbers. Which few numbers come closest to it?" The chapter begins there
- A picture is a goal with thousands of numbers, and a sum of a few layers is a mix. What is left over is the way from the mix to the goal: its squares add up to the squared distance. So "the squares of the weights that were left out add up to the squares of all mistakes" uses only words that chapter 11 has explained
- `Write.About(lang, value)` writes "about 1.22", but only "2" for an exact number. `Mistake` in `Demos/Mistake.cs` is a point, a place on a line and the square between them

### Chapter 13, the lab
- Chapter 11 has said: four corners give eight equations with eight unknowns, and nothing is left over. A fifth point would give more equations than unknowns, and it would take least squares
- `BestLine.Through` is for lines only. For more unknowns: take the dot product of every column with every column and with the goal, and give them to `Elimination.Solve`

### For experiments and their tests
- **An experiment can hide rings:** `Handle.Show(bool)`. They keep their place, cannot be reached with the Tab key, and all helpers of `try.mjs` leave out rings that nobody can see
- **`SpaceOptions.Direction`** is the direction from which a picture in space is seen at first. `View.Slanted` looks almost straight down on the sheet of this chapter, so it has a direction of its own, and two buttons instead of the four `Views`
- **`ColumnBox3D`** is a column with three numbers and a word above it, for experiments. `Columns` is for two
- New in `try.mjs`: `drawing()` returns all lines, filled shapes, dots and rings of a plane as numbers, `courseOfDrawing('button' or 'choice', name)` the same for every frame of a movement, and `changedArea()` how much of the plane looks different, in squares of the grid. With them, one comparison finds everything that is missing, left behind or in the wrong place, also on the way
- **Ask for many colours at once.** `coloursAt` with 200 places takes as long as with one. The first version of `best-line.mjs` asked one by one and took four times as long
- **Two limits for "is it there?".** On the way, a square can become so small that nobody can say whether it should be there. The test wants to see those above a limit, and allows those below it
- **`all.mjs` starts up to eight browsers at a time**, 70 % of the processors instead of 50 %: the long tests mostly wait for movements. And neighbours no longer begin together, because twelve tests in a row draw in space, which is the hardest work. The results are still printed in the order of the chapters
- **Whether a test is reliable can be found out quickly:** the same one ten to fourteen times at once. That has shown the reason for a test that had failed once, and an error in the app that no full run had found
- **The last picture of a movement can come exactly at its end.** Whatever looks something up in a list with the share of the way has to allow for that

## Sources for claims about the world
None. The plant and its numbers are made up, the text says nothing about who found the method, and that no plant grows evenly and no measurement is exact is not from a study. The remark about a fifth point in the lab follows from chapter 8.

## Files Created/Modified
- `src/LinearAlgebra.Core/BestLine.cs` (new)
- `src/LinearAlgebra.Web/Components/Pages/BestLine.razor` (new), `Content/Chapters.cs`, `Content/Glossary.cs`, `wwwroot/app.css`, `wwwroot/js/plane.js`
- `src/LinearAlgebra.Web.Client/Demos/` - `FitDemo.razor`, `LineFit.cs`, `FootDemo.razor`, `FootDemo.razor.css`, `Foot.cs`, `Mistake.cs` (new), `TurningWay.cs`
- `src/LinearAlgebra.Web.Client/Controls/` - `ColumnBox3D.razor` (new), `Columns.razor.css`, `Write.cs`; `Interop/Plane.cs`, `Interop/Space.cs`
- `tools/try/best-line.mjs` (new), `try.mjs`, `all.mjs`, `space.mjs`, `quarter-turns.mjs`
- `tests/` - `BestLineTests` in both projects (new), `ShellTests`, `QuarterTurnsTests`

Commits: `4ef13a4` (the library), `4f12429` (the two experiments), `ad3feeb` (the chapter), `1003af8` (more checks after the planted faults, an error in the cube of chapter 10 and two in its tests), and the one with this summary.

## Decisions Made
- **Five points for the line and three for space.** The best line through the five has its ends at 1 and 3, where the rings can be, so whoever searches can really find it. Its sum is 2.5. The equations of the plant have whole numbers, 5m + 3n = 13 and 3m + 3n = 9, and so has their solution
- **The first line falls although the points rise.** Everybody sees that there is a better one
- **The squares stand on the left or on the right of the way to the line**, depending on whether the point lies above or below it. So a rising line does not run through its own squares
- **The right angle is kept apart from the squares.** The text says it in so many words: "You find this right angle in space and not on the left: there, the squares stand straight up and down, whatever the line does"
- **The way to the goal and the three mistakes** have the same colour as the squares, and the three columns goal − mix = mistakes stand below the sliders
- **Which arrow belongs to which unknown** is said with each arrow ("The first arrow is a. Its numbers are the weeks that have passed, and m says how much of it you take"), and in the experiment each arrow stands beside the slider of its unknown

## Deviations from Plan

### Changed on purpose

**1. One question with three answers instead of a switch "Move the points"**
- By eye, with squares, or the points: these are the three steps of the text. A switch beside a button would have allowed states that mean nothing

**2. Own buttons and an own direction for the picture in space**
- The slanted view of the other pictures looks almost straight down on this sheet, and the text needs only two directions: this one and the one along the sheet

**3. Both pictures stand side by side also on a phone**
- What changes on the left has to be seen on the right

**4. "Its length times itself is its dot product with itself" instead of Pythagoras in space**
- These are the words of chapter 3, and they hold for any number of measurements. So there is no root in the text either

**5. "The best line only says how the points lie, and not why they lie there" instead of "A line shows that two things go together, but not why"**
- A best line can be laid through any points, also through some that have nothing to do with each other. So a line alone shows no connection

**6. "Which few numbers come closest to it?" instead of "Which few of them"**
- The layers of chapter 12 are new numbers and not a choice of the old ones

**7. The picture of the first experiment reaches from −1.6 to 5.6 instead of −0.7 to 6**
- So no square of the visitor's own line is cut off

**8. The file names `LineFit`, `Foot` and `Mistake`**
- `Fit` is the name of something else in the client

### Auto-fixed Issues

**1. [Rule 1 - Bug] The sentences of the second experiment had one line too many on a phone in German**
- **Fix:** Shorter sentences, and room for 8 lines. Both experiments keep their height at 11 widths from 320 to 1280 px

**2. [Rule 1 - Bug] "−0,5" broke into two lines in its column at 320 px**
- **Fix:** A number in a column never breaks (`Columns.razor.css`, for all chapters), and the columns of this experiment have slightly smaller letters below 22rem. The older chapters look as before, also with "−2,75" in every field at four widths

**3. [Rule 1 - Bug] `BestLine.Through` returned null for an infinite place instead of refusing it**
- **Fix:** It refuses everything that is not a finite number, and says so

**4. [Rule 1 - Bug] The new browser test failed in 3 of 4 windows when seven browsers were at work**
- **Issue:** On the way, one square had a side between the two limits of the test, which were almost the same. The page was right
- **Fix:** Two limits that are clearly apart (see "For experiments and their tests")

**5. [Rule 1 - Bug] The test of chapter 10 could not notice an old picture on the screen**
- **Found during:** planted faults
- **Issue:** `isUpToDate` draws the picture after its photograph. Asked again until the answer is yes, it always is. My own test had the same mistake
- **Fix:** In `space.mjs` and `best-line.mjs` it is asked once, before everything else that draws. Both find the planted fault now, and the comment in `try.mjs` explains it

**6. [Rule 2 - Missing check] Nobody would have noticed a sentence that a screen reader does not read out**
- **Fix:** A unit test for the experiments of every chapter

**7. [Rule 1 - Bug] A rare error in the cube of chapter 10**
- **Found during:** the same browser test fourteen times at once, to find the reason for 8. It was seen once
- **Issue:** The last picture of a movement can come exactly when it ends. The clock of the browser is not quite even, so then perhaps 2799.99999995 of 2800 milliseconds are over. The movement has not ended yet, but its eased share is already 1, and `TurningWay.At` looked for a turn after the last one. The next picture put it right, so a visitor saw nothing, but it was an uncaught error in the browser. Measured with two starts of Chrome: with one of them never, with the other one about once in 260 times that both cubes turn
- **Fix:** At the end of its way, the cube is where the last turn ends. A unit test failed before and passes now. The other movements calculate with the share directly and cannot do this

**8. [Rule 1 - Bug] The browser test of the cube could fail although the page is right**
- **Found during:** a full run while other browsers were at work as well. Three more times in about 40 runs with fourteen at once
- **Issue:** A name in space stays where it is until another place is clearly better. With few pictures on the way, the "a" ends beside the point of its arrow and not beyond it, and the test wanted it beyond
- **Fix:** The test uses the check that it has for names anyway: close to the point of its own arrow, for all three of them, and the matrix as well

### Deferred Enhancements
- At a width of 320 to 375 px, the name of the arrow b lies on the thin edge of the sheet when one looks along it, and in German "Anfang" almost touches the axis above it. Both can be read
- A ring at the left end of the line covers the number of the axis beside it
- With m = 0 and n = 0, the largest square of the second experiment reaches over the edge of its narrow plane

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test -c Release` | 1,218 passed (114 library, 1,104 web), 0 failed |
| `all.mjs`, published build in Production under /LinearAlgebra | Passed 3 times out of 3 in a row on the final version: 78 tests in 296, 286 and 285 s. Before, 72 tests took 357 s on the same computer. Two runs of earlier versions failed, because of 4 and 8 above |
| Library | 1,000 sets of points against fractions, mistakes at a right angle to both arrows, all points on one line, two points, all above each other |
| Positions of both experiments | All 81 lines and all 35 mixes: exactly one is the best. The squares and the distance have the same number in each of them |
| Area of the drawn squares | First experiment: counted in pixels, 2.5 plus the outlines. Second one: calculated from the corners that have been drawn, 1.5, and the distance in space, measured in pixels between the two dots, has the square 1.5 |
| Every picture of a movement | Line, squares, points and rings fit together, nothing jumps, and the first picture is the one from before. Also if a key is pressed or something else is chosen on the way |
| Room for sentences | Both languages, 11 widths from 320 to 1280 px, 29 and 35 states: neither experiment changes its height |
| Names in space | All 35 positions from both directions in four windows: no name lies on an arrow, on the way to the goal or on a direction |
| Numbers and answers in the text | Calculated again with fractions, without the app |
| Chapters 1 to 10 before and after | 40 pages with open folds, both languages at 1280 and 375 px, in light or dark, part by part: the only differences are the entry of chapter 11 in the menu and the pager of chapter 10. Compared before the last commit, in which only the end of the turning cube changes (7 above). On the start page, chapter 11 is no longer announced as "coming soon", and the glossary has two more entries. Links were drawn as plain text for this. States of older experiments were not compared one by one, only by their browser tests |
| Chapters 3, 8, 10 and 11 | The shadow, the contradiction and the sheet have the same words |
| Without WebGL | The first experiment works, and words say why the second one does not |
| Keyboard only, less motion | In the browser tests |
| Screenshots | Whole page with open folds: English at 1280 and 768 px in light, German at 1280 and 320 px in dark and at 375 px in light. Both experiments in several states, with the largest squares and in the middle of a movement, at 1280, 768, 375 and 320 px. Not every combination of these |

### Planted faults

66 faults, one at a time, each in a copy outside of the repository, against `dotnet test` and `best-line.mjs` in English at 1280 px and German at 375 px. **60 were found at once. 5 were found by no test, and one only on the phone.** All six are found since the tests have been completed:

- **Another choice in the middle of a movement makes the picture jump.** The test had only pressed a key there
- **The sign for the right angle stays behind** when the mix leaves the best place. In the wide window, the test had looked only at the new place of the mix
- **An old picture in space on the screen** (see 5 above)
- **Another sheet, or none at all.** The test looks at its four edges now, and at three places on it and one beside it
- **A screen reader hears nothing new**

The repository contains no fault.

| Found by | Faults |
|----------|--------|
| `dotnet test` and the browser | **Distances instead of squares**; **squares at a right angle to the line**, or with half their width, or on the other side; **the best line forgets the last point**; **both arrows exchanged**; no "about" before a rounded number; the square of a rounded distance; the view along the sheet from another side; a smallest sum that is only the last one; a line that is called the best although only one end is right; points that stay moved; mix minus goal; "at a right angle" in every description |
| The browser | The arrows exchanged only in their boxes or only in space, and their sliders; **a right angle everywhere**, never, or at the goal; **the plane or the space shows the state before**; the end seen for one frame before the movement, no movement at all, a movement that goes on after a key; rings, points or squares that do not move along; squares, arrows, the way, the mix or a column that stay behind; squares before anybody has asked for them, or in another colour; the names of the weeks, of the ends of the line, of the columns or of the sliders exchanged; b from 0 and not from the tip of a; rings that should be hidden; the last point without a ring; the button for the best line always on; too little room for a sentence on a phone; a description that stays the same; controls that are on without WebGL; movements although less motion is wanted; an experiment missing on the page |
| `dotnet test` | **Points above each other divide by 0** (nobody can do that in the experiment); a wrong number in the text, in the formula, in an arrow and in a solution; the chapter not published |

The faults that the plan asks for are in bold.

### Independent check afterwards

A second look in a fresh copy, with a separate model of both experiments in whole numbers: all 81 lines, all 35 mixes and random points, sentences, columns, rings, spoken texts and heights in five windows, and buttons pressed at random during movements. It found one error and one clumsy sentence:

- **Some halves were rounded down.** The squares of the points at 1.5, 0.5, 0.5, 1 and 0.5 add up to 0.575, and the experiment said "about 0.57". As a double, 0.575 is a little less than that. `Write.Round` first takes the decimal number that a visitor would calculate with. All chapters write their numbers with it, and so do the fields for typing a number
- In German, "Von dort steht der Weg" in the last section is "Von dort aus steht der Weg" now

Of 10 other planted faults, four were found by no test. There is a check for each of them now: points below the squares, a wrong square among the reasons for the rule, a number in a column that needs two lines, and a narrow plane without room for the highest square. New in `try.mjs`: `brokenNumbersInWidth`.

A hint for comparing pictures: when the pixels of a canvas are read for the first time, Chrome changes its way of drawing, and the soft edges of lines look slightly different from then on. So read them once before the comparison begins.

## Issues Encountered
- None that are still open

## Next Phase Readiness
- Ready for 04-05, layers (SVD) in the library
- The package in `publish/` was not touched, and no new one was built
- Not tested: Firefox, Safari, Windows, a real phone, a real graphics card, a real screen reader. Every "finger" is one that Chrome plays, and every picture was drawn by Chrome in software
