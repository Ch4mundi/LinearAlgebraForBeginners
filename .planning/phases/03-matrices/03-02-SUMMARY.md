# Phase 3 Plan 02: Chapter 5, One move after the other Summary

**Chapter 5 in both languages with three experiments: two moves in both orders with a dashed F for the other one, two arrows that a second move takes further, and four numbers to fill in. Multiplying follows from chapter 4 by following two arrows; 52 new tests (665 in all). The browser tests now run in several windows at once: 130 s for five chapters instead of 421 s for four**

## Accomplishments
- `/en/in-a-row` and `/de/in-a-row` are published, and chapter 4 leads there. Its German title is "Eine Bewegung nach der anderen" in the menu, on the start page, in the glossary and in all links
- **Multiplying is not a rule here, but the answer to a question:** where do the two unit arrows end? "Row times column" is what remains if one asks for only one of the four numbers
- The text says openly that *B* · *A* has to be read from the right, and gives the reason: *A* is the one next to the arrow
- The exchanged order is recognised in the exercises: "This is A · B: first B, then A."
- One new word in the glossary: matrix product. "Composition" is not used

## How the text gets to the product
1. An F on a sheet of paper, turned and turned over, in both orders
2. The order matters, but not always: mirror and widen both change only how far to the right something lies
3. The grid is still a grid, so one matrix is enough. Follow the yellow arrow through both moves, then the red one
4. Now with letters: *A* is the first move, *B* the second one. The dashed arrows are the columns of *A*, and *B* takes them further as in chapter 4
5. Only then the word, the way to write it, and why *A* stands on the right
6. One number alone: a row of *B* meets a column of *A*, which is the dot product of chapter 3

## For the next chapters
- **`Moves`** has the named moves with `Name(lang)`, `Matrix` and `Way(share)`. **For chapter 7:** `Way` from 1 to 0 is the way back, `Moves.Of(matrix)` gives a way to a move without a name, and `Moves.Way(first, then, time)` draws two moves with a stop between them. Run it with `Motion.Run(Moves.SecondsForTwo, ..., isEven: true)`: each of the two eases by itself
- `BothInOne` already has a first move for every second one that is undone by it. The text sends the visitor to chapter 7 for how to find it, and exercise 3 (*A* · *B* = *B* · *A* = at rest) for why both orders give the same. **Both promises have to be kept there**
- The last sentence asks by how much some moves have made the F larger. Chapter 6 answers it
- **`Moved.Draw(plane, matrix, outline)`** draws everything in a fixed order, the outline included. `Moved.DrawOutline` from 03-01 no longer exists
- `NamedArrow` has `IsFaint` for a dashed arrow. If two arrows end at the same place, they share a name ("B·a = b"), so put the solid ones first
- `<MatrixBox Title="B" MarkedRow="0" MarkedColumn="1" />`: one name for the whole box instead of the words above the columns, and a dashed frame around a row or a column
- **`<AnswerField>`**: a field that begins empty and says ✓ or ✗. `Columns` takes it through `Field`. Say the same in a sentence
- `Handle.ShowAt(place)` instead of `MoveTo` while a movement draws the way: an arrow key then goes on from where the ring belongs, and not from where it is at the moment
- `class="choice pairs"`: answers in two columns. `class="equations"`: boxes with signs between them, which wrap. `<math class="long">`: a formula of up to 19 em that gets smaller letters on a narrow phone
- Where a number begins a sentence after a calculation, it is misread: "= 1. 5 is not right". Hence "Your 5 is not right."
- In the browser tests: `matrices.mjs` (F, square, moved places, sentences), `hasOutline` / `expectOutline`, `isDashed`, `isAtRest`, `sign`, `framed`, `numbersIn`, `page.ask('focused')`, the space bar and an empty text for `type`. Two questions with the same answers: `choose('First: turn')`
- `all.mjs <address> [how many]` runs half as many browsers as the computer has processors, but at most six. The order of the output is always the same, and what failed is named once more at the end

## Files Created/Modified
- `src/LinearAlgebra.Web/Components/Pages/InARow.razor`, `Content/Chapters.cs` (German title, published), `Content/Glossary.cs`, `wwwroot/app.css`
- `src/LinearAlgebra.Web.Client/Demos/` - `Moves`, `Order`, `BothInOne`, `RowsColumns` (rules), `OrderDemo`, `BothInOneDemo`, `RowsColumnsDemo`; `Moved`, `NamedArrow`, `CopyDemo`, `PartsDemo`, `WhereToDemo` (changed)
- `src/LinearAlgebra.Web.Client/Controls/` - `AnswerField` (new), `Columns`, `MatrixBox`, `NumberEntry`, `NumberField`
- `src/LinearAlgebra.Web.Client/Interop/` - `Motion.cs`, `Plane.cs`
- `tools/try/` - `in-a-row.mjs`, `matrices.mjs` (new), `all.mjs`, `try.mjs`, `moving.mjs`
- `tests/LinearAlgebra.Web.Tests/` - `InARowTests` (new), `MatrixBoxTests`, `ShellTests`

Commits: `f37976f` (two gaps in the tests of chapter 4), `83369b5` (browser tests in several windows), and the one with this summary (the chapter).

## Before the plan: two gaps in the tests of chapter 4
- **An outline that is no longer dashed** went through. `hasOutline` now demands gaps along every side, and `hasShape` a side without any
- **A movement that goes on while the visitor moves the ring** went through. The test now presses "Back", moves the ring on the way, and sees that the plane is at rest at once and stays there
- An arrow key pressed during the way back went on from a place in between: from (2 | 1), "left" led to (1 | 2). With `Handle.ShowAt` it counts from the place at rest
- Both faults and two more of this kind (every shape dashed; `MoveTo` instead of `ShowAt`) were planted again and are all found, in both windows tried

## Decisions Made
- **The worked example is slant, then turn**, and not slant, then "turn and enlarge" as planned. Its four arrows do not lie on each other, and both experiments can show it. Exercise 1 still is the planned one, and the section about rows and columns uses it
- Experiment 1 shows −3 to 5 and −2.5 to 3.5, and experiment 2 −4.5 to 4.5 and −3.75 to 3.75, instead of −5 to 5 and −4 to 4 as planned. F and names are larger on a phone, and all ends still fit
- The moves are verbs ("turn", "drehen"), because the sentence is "First turn, then mirror". The button is called "Show both moves" instead of "Walk"
- On the plane, the names are "B·a" and "B·b" without spaces: four names have to find a place on a phone
- The dashed frames for row and column are the same for everybody, not a matter of colour
- If the same move is chosen twice, the sentence says that there is only one order, also without the switch for the other one

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The long formula had to be scrolled on phones below 375 px**
- **Found during:** Task 2 (screenshots at 320 px)
- **Fix:** `math.long`. It fits at 320, 345, 360, 375 and 412 px

**2. [Rule 1 - Bug] "= 1. 5 is not right" could be read as 1.5**
- **Found during:** Task 2 (screenshots of the states between two tasks at 768 px)
- **Fix:** "Your 5 is not right." / "Deine 5 stimmt nicht."

**3. [Rule 1 - Bug] The page jumped, and radio buttons were squashed on phones**
- **Found during:** Task 1 (every width from 320 to 1280 px)
- **Fix:** Shorter sentences, more lines kept free, `flex: none` for the buttons

**4. [Rule 1 - Bug] Two moves in a row eased only once, over both together**
- **Found during:** Task 1
- **Fix:** `isEven` in `Motion.Run`

**5. [Rule 1 - Bug] A gap in the new tests: a turn that is squashed on its way went through**
- **Found during:** Task 2 (planted fault)
- **Fix:** `ATurnSwingsRoundAndSquashesNothing`. The same fault goes through no longer

**6. A line that did nothing**
- **Found during:** Task 2 (planted fault that nothing found)
- **Fix:** The fields of the exercises had a key of their own so that no old text stays. Leaving a field does that already, so the key is gone. The browser test now goes to the next exercise with a refused text in a field

### Deferred Enhancements

- Names in the second experiment, 1,890 states each: on another name in none at 1280 and 768 px, in 1 at 375 and 5 at 320 px. Partly on the ring of another arrow in about 2 of 100 at 1280 and 768 px, and in 6 to 8 of 100 at 375 and 320 px. They can still be read
- With "turn and enlarge", *a* = (1 | 0) and *b* = (0.5 | 0.5), the name "b" stands close to the tip of the solid arrow B·b. The ring shows which one is meant, but it takes a second look
- Two rings half a square apart lie on each other on a phone, as in chapter 4

---

**Total deviations:** 6 (5 bugs, 1 needless line), 3 deferred
**Impact on plan:** None on storyline or structure.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test -c Release` | 665 passed (65 library, 600 web), 0 failed |
| `all.mjs`, published build in Production under /LinearAlgebra | Passed 3 times in a row: self-check page, probe and browser tests of all five chapters, both languages, 1280 and 375 px, 34 tests in 129, 132 and 128 s |
| `all.mjs` with four chapters | 3 passing runs in a row: 83, 85 and 86 s, before 421 s |
| `all.mjs` with a wrong name in one chapter; with a missing test; stopped from outside | Exit code 1 each time, the failed ones are named, and no browser is left |
| All 16 pairs of the first experiment | Compared with a list worked out by hand. Only mirror and widen agree |
| All 63 × 63 first moves for each of the five second ones | Everything ends on the board, and exactly one is undone each time |
| Every wrong number from −10 to 10 in halves, in every field of the three exercises | Marked as wrong, and only that one |
| Numbers, examples and answers of the text | Calculated again with rows and columns and by following the arrows, without the app: all right |
| Chapters 1 to 4 before and after | The same pixels, sentences and heights in all 1,600 states compared, at 1280, 768, 375 and 320 px. Of long pages, the first 7,000 px |
| Room for sentences | Both languages, 10 widths from 320 to 1280 px: always enough |
| Reduced motion | Both movements show the end at once |
| Keyboard | Exercise 2 is solved with it alone; the Tab key goes through the fields column by column, then to "Show me how" |
| Leaving at five moments of both movements and four times while loading | No error |
| Without JavaScript | The text can be read, and a sentence stands instead of each experiment |
| Length | 1,396 words in English and 1,286 in German by the count of chapter 3. More than the 1,200 aimed at, less than the limit of 1,500 |
| Screenshots with folds open | Looked at: English at 1280 (light), German at 768 (light), 375 (dark) and 320 px (light), English at 320 px (dark) |
| 25 states between tasks | Looked at: German at 768 (light) and 375 px (dark), English at 1280 (dark) and 320 px (light) |

### Planted faults

26 faults in chapter 5, one at a time, each in a copy outside of the repository. The first 20 ran against `dotnet test` and two windows (English at 375 px, German at 1280 px), the others against `dotnet test` and one window.

| Found by | Faults |
|----------|--------|
| `dotnet test` and the browser | **"Back to rest" said too early**; **typical mistake not recognised**; dashed arrows solid; names *a* and *b* exchanged; the sign says the opposite; solved exercises forgotten; no stop between the two moves (in the browser only at 1280 px) |
| Only the browser | ***A* · *B* instead of *B* · *A* in the picture**; **only in the boxes**; **first and second exchanged in the animation** (both experiments, and also if only the way is wrong and the end is right); **row and column marks exchanged**; outline missing, solid, or of the same order; movement that goes on in either experiment; calculation of the other arrow; exchange button without effect; refused text still mentioned in the next exercise |
| Only `dotnet test` | **Wrong pair accepted as "order does not matter"**; the same move twice accepted; a field that keeps its text; a turn that is squashed on its way (only since there is a test for it) |
| **Nothing** | The key of its own for each exercise: it was not needed and is gone. As before, a wrong word or number in the running text is found only by a reader, apart from the matrices, which a test compares |

Those in bold are named in the plan. All seven are found.

## Issues Encountered
- None that are still open

## Next Phase Readiness
- 03-03 can start. The chapter ends with its question
- The package in `publish/` was not touched
- Not tested: Firefox, Safari, Windows, a real phone, a real screen reader, real paper. Every "finger" is one that Chrome plays

---
*Phase: 03-matrices*
*Completed: 2026-12-29*
