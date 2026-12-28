# Phase 3 Plan 01: Chapter 4, Moving the whole plane Summary

**Chapter 4 in both languages with three experiments: two arrows that take the whole plane along, five moves to copy with a letter F, and a place whose end the visitor says before the plane moves. The word "matrix" comes after five of them have been made; 53 new tests (613 in all)**

## Accomplishments
- `/en/moving` and `/de/moving` are published, and chapter 3 leads there
- **"Two arrows decide everything" is explained and not claimed:** every place is a mix (chapter 2), the grid stays a grid, so the place keeps its address
- The difference to chapter 2 is said: there, the address changed, and here, the place moves
- Goals 2 and 3 lie on the same square. Whoever mirrors instead of turning reads "The square lies right, but the F does not."
- Three new words in the glossary: matrix, identity matrix, linear map

## How the text gets to the matrix
1. The light of a window on the floor: who knows two edges of one pane can draw all the others
2. Take two arrows along, and see what stays: 0, straight lines, equal parallelograms. Only on one line there is no grid any more
3. Why two arrows are enough, with (3 | 2) as the example
4. Copy four moves and one without a name. Each name appears after the move has been made, and the names of the books after that
5. Four numbers in two columns: "The first column says what becomes of one step to the right". Then the word
6. Matrix times vector is the mix of chapter 2. The question for (2 | 3) asks backwards, and the text says that chapter 7 answers it

A mirror goes through a flat plane, and a turn does not, if both arrows turn together. The text says so, because the visitor sees it while dragging.

## For the next chapters
- **`Moved.Draw(plane, matrix)`** draws the grid, the square and the F. **`Moved.DrawOutline(plane, matrix)`** draws square and F of a goal as dashed outlines. Call it first, so that it lies below
- `Plane.DrawOutline(name, corners, colour)`: any shape, dashed and without a filling
- **`Handle.Fix(true)`** holds a ring for a while: it follows `MoveTo`, but neither mouse nor keys move it, its circle is dotted, and a finger on it scrolls the page. Say on the page how it gets free again
- `<TwoColumns Lang First Second />`: a matrix in the text. A screen reader hears its columns. `ShellTests` has the list of all matrices of this chapter, number by number: copy this test, because exchanged rows and columns are seen by nobody else
- `class="caption"`: a line above a box with numbers. Give the box the same text as its `Label`
- One button that changes its name ("Move", "Back") keeps the focus of the keyboard. Two buttons, one of them switched off, would lose it
- `Copy.Goals[4]` and `WhereTo.Matrix` are the matrix of the start page
- In `try.mjs`: `hasShape` / `expectShape(colour, corners)` for all sides of a shape at once, `hasFilling(colour, place)`, and **`standStill(ring)`**. A movement that begins where it should end looks right for its first moments: before looking at the end of a way back, wait for `standStill`. A planted fault showed this
- "becomes" / "wird" for the columns: *was aus einem Schritt nach rechts wird*. "Wohin ein Schritt kommt" is no good German
- `all.mjs` takes 7 minutes with four chapters (421 s), and 2 of them are this one. With chapter 5 it will probably pass the limit of 8 minutes. Then let it work on several windows at once

## Files Created/Modified
- `src/LinearAlgebra.Web/Components/Pages/Moving.razor`, `Components/TwoColumns.razor`, `Components/Column.razor`
- `src/LinearAlgebra.Web/Content/` - `Chapters.cs` (published), `Glossary.cs`
- `src/LinearAlgebra.Web.Client/Demos/` - `TakeAlong`, `Copy`, `WhereTo`, `Moved` (rules and drawing), `TakeAlongDemo`, `CopyDemo`, `WhereToDemo`
- `src/LinearAlgebra.Web.Client/Interop/Plane.cs`, `js/plane.js`, `app.css` - dashed outlines, fixed rings, caption
- `tools/try/` - `moving.mjs`, shapes and standing still in `try.mjs`
- `tests/LinearAlgebra.Web.Tests/` - `MovingTests`, `ShellTests`

Commits: `44af206` (the experiments), `34465c5` (the chapter), `1cd6aa3` (a shorter sentence in the glossary).

## Decisions Made
- All five goals can be chosen from the beginning, in any order, and a reached one gets a tick. In chapter 2, the next goal appears only after the last one. Here, somebody who is stuck at the mirror can still see the slanted square
- Choosing a goal puts the plane back to rest. A move always begins there
- "Twice as wide and twice as high" instead of "twice as large" for the first goal: the area is four times as large, and chapter 6 is about that
- The names of the books (scaling, rotation, reflection, shear) stand in the text, but not in the glossary, as planned
- The box in the second and third experiment can only be read. In the second, typing the numbers would be a way around the question

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The word "goal" lay on the ring of the goal on phones**
- **Found during:** Task 1 (screenshots at 320 px)
- **Fix:** The third experiment shows -4.5 to 4.5 and -3.5 to 4.2, instead of -4 to 4 and -3 to 3 as in the others

**2. [Rule 1 - Bug] "b – a": both names stood side by side on phones and looked like a calculation**
- **Found during:** Task 1 (screenshots at 320 px)
- **Fix:** In the third experiment, each name stands at the middle of its arrow, on the left of it

**3. [Rule 1 - Bug] Too little room for the longest sentences, so the page jumped**
- **Found during:** Task 1 (`moving.mjs` at 375 px, then every width)
- **Fix:** Shorter sentences for the slanted square and for "all five", and more lines are kept free

**4. [Rule 1 - Bug] The browser test did not notice a way back that leads forward again**
- **Found during:** Task 2 (planted fault)
- **Fix:** `standStill`. The same fault goes through no longer

**Different from the wording of the plan**
- The first text said that the grid *always* stays a grid. On one line it does not. Now it says "almost always", and that flat moves count as linear maps, too
- A fixed ring did not exist. `plane.js`, `Plane.cs` and `app.css` have changed for it, besides the dashed outline
- "The ring can only be dragged at rest" stands as "Press “Back”, and you can drag the ring again." below the button, and only while it matters
- **The text is a little longer than 1,200 words:** 1,295 in English and 1,233 in German by the count of chapter 3, which has 1,496 and 1,413

### Deferred Enhancements

- At 375 and 320 px, a name lies partly on a ring in some states: in the first experiment in 52 and 75 of 715 states, nearly all with a tip at the upper or lower edge. In the third in 1 and 4 of 50. All of them can still be read
- Two rings half a square apart lie on each other on a phone, and the finger gets the red one. Whoever wants the yellow one has to move the red one first.

---

**Total deviations:** 4 auto-fixed (3 bugs on the page, 1 in a test), 2 deferred
**Impact on plan:** None on storyline or structure.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test -c Release` | 613 passed (65 library, 548 web), 0 failed |
| `all.mjs`, published build of `1cd6aa3` in Production under /LinearAlgebra | Passed: self-check page, probe and browser tests of all four chapters, both languages, 1280 and 375 px, in 421 s |
| All 143 × 143 pairs of arrows for each of the five goals | Exactly one covers square and F, and exactly one only the square. Compared by the corners that can be seen, not by the numbers |
| All 143 × 143 pairs in the first experiment | "Flat" exactly where the products are equal, "at rest" once |
| All 25 places of the third experiment | On the board, at most one decimal, only 0 stays, only (2 \| 2) reaches the goal |
| Examples and answers of the text | Calculated again with fractions, without the app: all right |
| Chapters 1 to 3 and the self-check page before and after | The same pixels, sentences and heights in all 1,356 states compared, at 1280, 768, 375 and 320 px. The only difference is the measured time on the self-check page (22 and 23 ms) |
| Room for sentences | Both languages, 15 widths from 320 to 1280 px: always enough. All states of the third experiment, 429 pairs in the first, and 40 states of the second |
| Names on names | None in 765 states at 1280, 768, 375 and 320 px (first and third experiment, German; English at 320 px) |
| Links from chapter 3, back, and from the glossary | Work in both languages |
| Reduced motion | "Move" shows the end at once |
| Tab | Ring, ring, four fields, button in the first experiment; "Move" keeps the focus when it becomes "Back" |
| A finger on the fixed ring | Scrolls the page, and the place stays |
| Leaving at five moments of a movement and four times while loading | No error |
| Without JavaScript | The text can be read, and a sentence stands instead of each experiment |
| Start page | Its sentences about the matrix still fit, nothing was changed |
| Screenshots with folds open | Looked at: German at 1280 (light), 768 (light) and 320 px (dark), English at 1280 (dark) and 375 px (light) |

### Planted faults

28 faults, one at a time, each in a copy outside of the repository. The browser test ran in one window for them, English at 375 px. The three that nothing found at first were planted again after the test had been made stricter.

| Found by | Faults |
|----------|--------|
| `dotnet test` and the browser | **Mirror accepted for the quarter turn**; **place that ignores the second arrow** (rule); **"flat" missing in the sentence**; **goal reached one step too early** (second and third experiment); another goal does not begin at rest; right and up exchanged in the calculation; reached goals forgotten |
| Only the browser | **Columns written as rows** and **columns exchanged in the box** (in the experiments); **F that does not move along**; **place that ignores the second arrow** (picture); goal filled too early; ring not fixed, or fixed for ever; F missing in the outline; outline of another goal; tick missing; dashed route around the wrong corner; too little room on a phone; ring that stays behind; way back that leads forward and outline with a filling (both only since the test was made stricter) |
| Only `dotnet test` | **Columns written as rows** (in the text, twice); "matrix" before it is explained |
| **Nothing** | `WhereToDemo` without `_motion.Dispose()`: as in chapters 2 and 3, no error follows. A wrong word or number in the running text: only a reader finds it, apart from the matrices, which a test compares |

Those in bold are named in the plan. All seven are found.

## Issues Encountered
- A last change to a glossary sentence made it 36 words long, and `ShellTests` allows 35. It was committed before the tests had run again, so `34465c5` alone has one failing test. `1cd6aa3` puts it right

## Next Phase Readiness
- 03-02 can start. The chapter ends with its question: what if one move follows another?
- The package in `publish/` was not touched. It still holds chapters 1 and 2 only
- Not tested: Firefox, Safari, Windows, a real phone, a real screen reader. Every "finger" is one that Chrome plays

---
*Phase: 03-matrices*
*Completed: 2026-12-28*
