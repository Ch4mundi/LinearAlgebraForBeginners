# Phase 3 Plan 04: Chapter 7, The way back Summary

**Chapter 7 in both languages with three experiments: bring the F home in reverse order, ask every place where it came from until both columns of the way back are found, and draw a small picture forwards and backwards. The rule only confirms what has been read off. 49 new tests (768 in all)**

## Accomplishments
- `/en/way-back` and `/de/way-back` are published, and chapters 4, 5 and 6 lead there
- **The inverse is a table of two addresses.** The box "The way back" is full of question marks until the visitor has dragged the ring to (1, 0) and to (0, 1). The rule comes two headings later and gives the same four numbers
- **"No way back" is lost knowledge.** Endlessly many places lie on each other, and nobody can tell them apart. That dividing by 0 is impossible is called "not the reason, but the sign of it"
- **The reason for drawing backwards is counted:** 432 holes of 576 squares, and 16 holes even in a turn. None if the new pixels ask
- Two new words in the glossary: inverse matrix and invertible

## Promises of earlier chapters, kept in so many words
| Promise | Where it is kept |
|---------|------------------|
| Chapter 4: how to calculate which place ends at (2, 3) | "Without drawing": steps 2 and 3, (3.5, 3.5), divided by 1.75, (2, 2) |
| Chapter 5: how to find without trying the first move that is undone | "There and back, back and there": the inverse matrix of the second one |
| Chapter 5, exercise 3: why *A* · *B* and *B* · *A* are the same | The same section, with a place that goes there and back and one that goes back and there |
| Chapter 6: "And one that is flat?" | "When there is no way back", with a link to chapter 6: every area has become 0, and 0 times any number is still 0 |

## For the next chapters
- **For chapter 8:** the last sentence is "'Where did it come from?' is a question with two unknown numbers. Many other questions turn out to be the same one. You will solve some of them in chapter 8." The fold with the formula already has *x* · *a* + *y* · *b* = (1, 0), and *y* drops out there with an arrow at a right angle to *b*. "None, one or endlessly many" stands here with a link to chapter 2
- **`Mix.To(place, a, b)`** answers "where from?" with one, none or endlessly many. Its second example can lie outside of the picture: for (−2, −1) on the flat plane it is (−4, 1). `CameFrom.Examples` picks two that can be seen
- **For the Picture Lab:** `Pixels` has both ways in a few lines, `SentTo` and `AskedBy`. 0 is the middle of both pictures, the middle of a pixel counts, and `Math.Floor` decides. "Twice as large" sends every middle exactly to a corner between four squares, so there the rounding is a decision and not an accident. Rows count from the top, but in the plane, up is up: `Middle` and `At` are the only two places that know this
- **Pictures as SVG:** one `<path>` for each colour instead of one element for each pixel. There is little to compare, and drawing row by row causes no task longer than 50 ms, even with the processor slowed down to a quarter. For a photo, a canvas is still the right thing
- **A hole is hatched**, and an empty square is not. The holes appear only when everything has been sent, because until then nobody can tell
- **`pinned` works for anything**, not only for a plane. Whatever is pinned takes care of its height itself (half of the window)
- **`Columns.Entry.Value` may be null**: two question marks, spoken as "unknown"
- **`Moves`** has the ways back (`TurnBack`, `SlantBack`, `Narrow`) and `Nothing`
- **A white dot or a ring needs the place of a name?** `CameFrom.IsPointCrowded` decides it for each place, not for each frame, so that no name jumps during a movement
- In the browser tests: `demo.squares('.new')` reads a raster row by row (a colour, "hatched" or empty), `isAtRest` works without a plane, and on a phone the largest SVG of an experiment without a plane has to stay in view like a plane

## Files Created/Modified
- `src/LinearAlgebra.Web/Components/Pages/WayBack.razor` (new), `Content/Chapters.cs`, `Content/Glossary.cs`, `wwwroot/app.css`
- `src/LinearAlgebra.Web.Client/Demos/` - `Undo`, `CameFrom`, `Pixels` (rules), `UndoDemo`, `CameFromDemo`, `PixelsDemo` with its CSS (new), `Moves.cs`
- `src/LinearAlgebra.Web.Client/Controls/Columns.razor`
- `tools/try/way-back.mjs` (new), `tools/try/try.mjs`, `tests/LinearAlgebra.Web.Tests/WayBackTests.cs` (new), `ShellTests.cs`, `MatrixBoxTests.cs`

Commits: `a1d26bd` (the chapter), and the one with this summary.

## Decisions Made
- "Nothing" may stand before or after a move. Nobody waits for it: one move takes the time of one
- Whoever has the right moves in the wrong order is told so. This is the mistake the experiment is about
- "Only the square lies right" has its own sentence, as in chapter 4
- On the flat plane, "Back" can still be pressed. It says why it cannot do anything, and that is the point of the chapter
- What has been found stays in the box while the visitor looks at the flat plane, but there the box shows question marks: nothing is known about that way back
- The word "singular" is not used. "Invertible" is enough

## Deviations from Plan

### Changed on purpose

**1. The flat plane comes before the rule**
- In the plan, it comes after it. But then dividing by 0 would be the first thing a reader meets, and it would look like the reason. Now the reason has been seen before the sign of it appears

**2. A larger part of the plane in the first experiment**
- −5.2 to 5.2 and −4.25 to 4.25. With the ±5 and ±4 of the plan, a corner of the square would have been cut off on its way (up to 4.13)

**3. The two pictures stand side by side at the same scale, also on a phone**
- A pixel is equally large in both, and both stay in view while the controls are used

**4. `Pixels.cs` instead of `PixelMove.cs`**
- It holds the rules of the whole experiment, like the other files beside it

**5. The formula explains the numbers with an arrow at a right angle to *b***
- The plan says "with the view along *b*". Chapter 3 has shown exactly this: at a right angle, only a dot is left, and the dot product is 0

### Auto-fixed Issues

**1. [Rule 1 - Bug] On a phone, the name *a* covered half of the white dot, already at the beginning**
- **Found during:** Task 3 (screenshots at 320 px)
- **Fix:** `CameFrom.IsPointCrowded`: the name goes to the middle of the arrow where the ring or the dot needs its place

**2. [Rule 1 - Bug] The formula of the inverse was cut off at 320 px**
- **Found during:** Task 3 (screenshots at 320 px)
- **Fix:** Two lines, with "det" as in chapter 6

**3. [Rule 1 - Bug] Too little room for some sentences and hints: at 1000 px, and at 360 and 320 px in German**
- **Found during:** Task 1 (every state at 15 widths)
- **Fix:** Two lines for "This is what happened", `--lines-narrow: 7`, shorter hints

**4. [Rule 1 - Bug] The question marks were read out as "not found yet", also on the flat plane, where nothing can be found**
- **Found during:** Task 1
- **Fix:** "unknown"

**5. Sentences that said too much or too little**
- **Found during:** Task 3 (reading as a beginner)
- **Fix:** "Backwards" was only in the heading and is now explained. "Only the mirror is its own way back" is true for these moves and says so now. "Step 4 would fail" says why

### Deferred Enhancements

- On a phone, the name of an arrow touches the ring at one place of the flat plane, (1, 1), and at 320 px also at (3, 1). The text asks for neither
- At 320 px, task 4 stands alone on a second line
- The browser tests of this chapter take 71 to 74 s for each window, longer than any other: there are ten movements to wait for

---

**Total deviations:** 5 on purpose, 5 fixed, 3 deferred
**Impact on plan:** None on structure. In the storyline, the flat plane and the rule have changed places.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test -c Release` | 768 passed (65 library, 703 web), 0 failed |
| `all.mjs`, published build in Production under /LinearAlgebra | Passed 5 times out of 5: self-check page, probe and browser tests of all seven chapters, both languages, 1280 and 375 px, 46 tests in 226, 235, 227, 229 and 228 s. The last run was with the final tests; the pages were the same in all of them |
| All 100 ways through the first experiment | Exactly one solution for each task (for the quarter turn, "nothing" may stand before or after it), worked out a second time without matrices |
| All 35 places on both planes | One origin each with at most two decimals; on the flat plane endlessly many for 3 places and none for 32 |
| Every pixel of both moves in both directions | Worked out a second time with 28 digits and without a matrix. In the turn, no middle comes closer to the edge of a square than 0.013 |
| Counted numbers | Twice as large: 144 hit, 432 holes, 576 answers. Turn: 136 hit, 8 of them twice, 16 holes, 144 answers |
| Numbers, examples and answers of the text | Calculated again with exact fractions and without the app: all right. The formulas with letters with 200 random matrices |
| Speed of the third experiment | No task longer than 50 ms, also with the processor slowed down to a quarter |
| Chapters 1 to 6 before and after | The same pixels, sentences and heights in all states compared (3,004). Only pages on which "chapter 7" has become a link differ, and the self-check page, which shows milliseconds |
| Room for sentences | Both languages, 17 widths from 320 to 1600 px: always enough |
| Names on the plane | On no other name and on no white dot in all 305 states, at 1280, 768, 375 and 320 px |
| Reduced motion, leaving at four moments of each movement and four times while loading, tab order, forced colours, without JavaScript | As it should be, no error |
| Formulas | Fit at 320, 345, 360, 375 and 412 px |
| Length | 1,304 words in English and 1,220 in German by the count of chapter 3 |
| Screenshots | Whole page with all folds open: English at 1280 and 320 px (light), German at 768 (light) and 320 px (dark). States of the experiments, also in the middle of a movement: English at 1280 and 320 px (light), German at 768 (light and dark), 375 and 320 px (dark) |

### Planted faults

33 faults, one at a time, each in a copy outside of the repository, against `dotnet test` and one window. **All are found,** one of them only after the check had been improved.

| Found by | Faults |
|----------|--------|
| `dotnet test` and the browser | **Undoing in the same order accepted**; the moves made in the wrong order; **signs not changed**; **not divided by the determinant**; **flat plane with a single origin**; **a place beside the line with one**; **forwards and backwards exchanged**; **holes counted wrongly**; turned to the right; the raster mirrored; the new picture stays after another choice; solved tasks forgotten, or solved without "Go"; another plane during the way back |
| Only the browser | **Both columns of the way back exchanged** (in the box); **a hole that looks like a dark pixel**, or like an empty square; movement or drawing that goes on after another choice, in all three experiments; the hint in the next task; "no way back" at the next place; the ring dragged at rest; back and there exchanged; white dot or outline at the wrong place; the wrong button chosen; forwards and backwards exchanged at the buttons; too little room for a sentence; the pictures not pinned |
| Only `dotnet test` | Both columns exchanged in the text; the flat plane fills the way back; waiting for "nothing" |

Those in bold are named in the plan. That the pictures were not pinned was not noticed at first: the check looked only at the controls. Now the sentence below each experiment has to be visible together with its picture as well, in all chapters. As before, a wrong word in the running text is found only by a reader.

## Issues Encountered
- None that are still open

## Next Phase Readiness
- 03-05 can start. The chapter ends with its question
- The package in `publish/` was not touched
- Not tested: Firefox, Safari, Windows, a real phone, a real screen reader. Every "finger" is one that Chrome plays

---
*Phase: 03-matrices*
*Completed: 2026-12-29*
