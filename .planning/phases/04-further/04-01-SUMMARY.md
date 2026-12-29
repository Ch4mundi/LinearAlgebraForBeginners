# Phase 4 Plan 01: Chapter 9, Arrows that keep their direction Summary

**Chapter 9 in both languages with three experiments: hunt for the lines that a matrix leaves in their place, make the same move again and again until nearly every arrow points along one of them, and watch a year of rabbits settle at the golden ratio. 58 new tests (882 in all)**

## Accomplishments
- `/en/own-directions` and `/de/own-directions` are published, and chapter 8 leads there
- **The library knows own directions:** `Matrix2D.OwnDirections()` says none, one, two or every one, with the lines and their factors, and `FactorOf(arrow)` the factor of a single arrow
- **The words come after the thing.** The visitor has found lines with the factors 2, ½, 1 and −1 before anybody says eigenvector or eigenvalue
- **It is always lines that are counted.** That an arrow with a negative factor turns around and still counts is said openly where the mirror comes, and the arrow without a length says itself why it does not count
- **"None, one, two or every one" is kept apart from chapters 2 and 8** in its own paragraph: the quarter turn has exactly one mix for every goal, and yet no such line
- Three new words in the glossary: eigenvector, eigenvalue, golden ratio

## Promises of earlier chapters, kept in so many words
| Promise | Where it is kept |
|---------|------------------|
| Chapter 8: "Many matrices turn nearly every arrow into another direction. Nearly? In chapter 9, you are going to look for those that keep theirs" | The second paragraph takes up this sentence with a link, and the first experiment is this hunt |
| Overview: "hunt for the arrows that do not swing round with it, but only become longer or shorter" | The first experiment says "swings round" with the angle, or by which factor |
| Glossary page: "What was a vector, a determinant or an eigenvector?" | The entry exists now |

There are no others (searched in chapters 1 to 8 and the shell, both languages).

## For the next chapters
- **For chapter 10:** the last sentence is "So far, everything has happened on a flat plane. In chapter 10, a third arrow leads out of it." The turning globe, whose axis stays where it is, was left for chapter 10: a turn has no own direction in the plane, but one in space
- **For chapter 12:** the text promises "You are going to meet eigenvectors again in chapter 12, where you take a picture apart into layers". The own lines of the second experiment, (1, 0.5) and (0.5, 1), are at a right angle, and the page says nowhere that this is always so: those of the first one, along (2, 1) and (1, −1), are not. The matrix of the rabbits, (1, 1) and (1, 0), has own lines at a right angle as well, with the factors 1.618 and −0.618
- **`OwnDirections().Lines`** begins with the line whose arrows become longest, whether they turn around or not. For "every one", it contains two of them. A matrix that has been calculated in many steps can get another answer than the exact one: "one" is always on the border
- **`LabelAt.Clear` and `NamedArrow.DrawInTheClear`:** a name looks for a place where no arrow, line or ring crosses it. For arrows that can lie on lines or on each other. Everything else is as before
- **`Moved.Remove`:** the moved grid and the F only while the plane is moved
- **`Move.Way(share)`** goes straight on for a mirror here. If it turned, the lines that stay would leave their place on the way
- **A tick or another sign beside a choice** goes into a `position: absolute` span, or the choices beside it jump. The browser test measures it with `demo.whereIs(choice)`
- **A button that changes its name** ("Move the plane" / "Back to rest") ignores a second click within 0.4 s. Where every press means the same ("Once more"), every press counts
- **Breakpoints for sentences are 720 and 960 px.** The narrowest room is just above them: check 721 and 961 px, not only 768 and 1280. Three sentences were too long at 961 px and in no window of the browser tests
- In `try.mjs`: `pressTwice`, `pause`, `sideOfName`, `crossedOut`, `hasBeside`, `table`, `whereIs`. `page.key('Enter')` does not press buttons there, the space key does

## Files Created/Modified
- `src/LinearAlgebra.Core/OwnDirections.cs` (new), `Matrix2D.cs`
- `src/LinearAlgebra.Web.Client/Demos/` - `Hunt`, `Again`, `Rabbits` (rules), `HuntDemo`, `AgainDemo`, `RabbitsDemo` (new), `Moved.cs`, `NamedArrow.cs`, `Interop/Plane.cs`
- `src/LinearAlgebra.Web/Components/Pages/OwnDirections.razor` (new), `Content/Chapters.cs`, `Content/Glossary.cs`, `wwwroot/js/plane.js`
- `tests/LinearAlgebra.Core.Tests/OwnDirectionsTests.cs`, `tests/LinearAlgebra.Web.Tests/OwnDirectionsTests.cs` (new), `ShellTests.cs`
- `tools/try/own-directions.mjs` (new), `tools/try/try.mjs`, `tools/try/equations.mjs`

Commits: `dfed803` (library and hunt), `d5a61bc` (again, rabbits), `98c5d6d` (the chapter), `7d05406` (the last corrections), and the one with this summary.

**Older chapters:** nothing in their texts or experiments was changed. The browser test of chapter 8 got two checks that were missing: on which side of a line its name stands, and the white rim of the dots that fit both equations.

## Decisions Made
- "How many lines **through 0** keep their place?" In a slant or a mirror, other lines stay as a whole, too
- The first picture is a T-shirt that is pulled: true without "imagine", and it also has a factor
- The rabbits show only the direction of the arrow, always equally long. The numbers are in the table. The line with its factor appears once the third decimal has settled
- Fibonacci begins with a pair that breeds in the first month. So "one adult pair, no young one" is his question, and the table ends at his answer, 377 pairs. The experiment begins with a young pair, because then every step can be seen
- "Adults / young" in English and "Erwachsene : Junge" in German: the sign ÷ looked like a plus

## Sources
- **Fibonacci:** Latin text and translation by Tony Phillips, Stony Brook University (math.stonybrook.edu/~tony/archive/118s13/fibonacci.html): one pair, how many in a year, a pair gives birth in the second month after its own birth, 377 pairs after twelve months
- **PageRank:** Brin and Page, "The Anatomy of a Large-Scale Hypertextual Web Search Engine", Computer Networks and ISDN Systems 30 (1998), 107-117: "can be calculated using a simple iterative algorithm, and corresponds to the principal eigenvector of the normalized link matrix of the web". The same paper says that no single factor should have too much influence on the order
- **"Eigen":** Jeff Miller, Earliest Known Uses of Some of the Words of Mathematics (mathshistory.st-andrews.ac.uk/Miller/mathword/e)
- **Golden ratio:** mathworld.wolfram.com/GoldenRatio.html

Left out: the golden ratio in shells, faces and temples.

## Deviations from Plan

### Changed on purpose

**1. The ring of the second experiment can stand on 0**
- The plan excludes it. A sentence says why nothing happens there, and the ring behaves like every other one

**2. No rabbits at all is allowed**
- "No rabbits at all: then there are none next month either" instead of a refusal

**3. The lines of the second experiment are as yellow as in the hunt, not pale, and the plane of the rabbits has no grid**
- The same thing has the same colour. A grid would invite to read numbers of pairs there, but the arrow only shows a direction

**4. The F and the moved grid are only there while the plane is moved**
- For the hunt, they would lie below the arrows

### Auto-fixed Issues

**1. [Rule 1 - Bug] Sentences needed one more line at 961 to 990 px, and the experiments jumped**
- **Found during:** Task 3 (all states at 16 widths; no window of the browser tests is that wide)
- **Fix:** Three shorter sentences

**2. [Rule 1 - Bug] With the first tick, the moves beside it jumped by 16 px, although a comment said that nothing jumps**
- **Found during:** Task 3 (comparing screenshots)
- **Fix:** The tick takes no room any more. The browser test compares the places of all choices, and fails with the old version

**3. [Rule 1 - Bug] A browser test did not notice the second part being drawn to the wrong place**
- **Found during:** Task 3 (planted fault)
- **Fix:** It also looks at the shorter part after the first move, except on a phone, where this part is hardly longer than its own point

**4. [Rule 1 - Bug] Names lay on lines, arrows and rings, above all on phones**
- **Found during:** Tasks 1 and 2 (all states at four widths)
- **Fix:** `LabelAt.Clear`, and places for the names of lines that depend on where the arrows are

**5. Task 2 was first committed with a failing browser test**
- The command printed the result and committed in one step. The picture was right and the test wrong. Corrected, everything run again, and the local commit replaced before anything was built on it. Since then: look at the result first, commit afterwards

### Deferred Enhancements

- At 320 px, the name "w" touches the number −2 of the axis in one state of the second experiment. Names do not avoid the numbers of the axes
- On phones, a very short part of the second experiment disappears below the ring

---

**Total deviations:** 4 on purpose, 5 fixed, 2 deferred
**Impact on plan:** None on storyline or structure.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test -c Release` | 882 passed (77 library, 805 web), 0 failed |
| `all.mjs`, published build in Production under /LinearAlgebra | Passed 3 times out of 3 in a row on the final version: self-check page, probe and browser tests of all nine chapters, both languages, 1280 and 375 px, 58 tests in 258, 260 and 259 s. Before that, it passed once on the first version of the page (257 s) |
| 6,561 matrices, all places of the ring against all moves, all starts and steps, 15 starts of rabbits for 12 months | Unit tests in whole numbers, against lines and factors found by hand |
| Numbers, examples and answers of the text | Calculated again with exact fractions and without the app: all right |
| Chapters 1 to 8 before and after | 2,380 states, both languages, 1280 and 375 px: the same pixels, sentences and heights, except for the new link to the next chapter at the end of chapter 8. In one run, three states of chapter 4 differed. The old build differed from itself in the same places while the computer was busy, and on an idle computer both were the same twice |
| Room for sentences | Both languages, 16 widths from 320 to 1600 px, 1,025 states each: always enough, and no experiment changes its height |
| Names on the plane | Hunt (504 states) and second experiment (139 states): on nothing else, at 1280, 768, 375 and 320 px. For the rabbits, only the browser test looks at them |
| Formulas, matrices and the table | Fit at ten widths from 320 to 1280 px |
| Keyboard only | In the browser test, with Tab, arrows and the space key |
| Leaving while loading and in the middle of a movement, forced colours | No error |
| Length | 1,321 words in English and 1,249 in German by the count of chapter 3 |
| Chapters 8 and 9 read in a row in both languages | The first page answers the question at the end of the other |
| Screenshots | Whole page with all folds open: English at 1280 (light) and 320 px (dark), German at 768 (light and dark) and 320 px (light). States of the experiments, also between two matrices: 320, 375, 768 and 1280 px |

### Planted faults

38 faults, one at a time, each in a copy outside of the repository, against `dotnet test` and one or two windows. **37 were found at once. One was not** (the second part drawn to the wrong end after a move); it is found since the browser test has been corrected. The repository contains none.

| Found by | Faults |
|----------|--------|
| `dotnet test` and the browser | **The line found one place beside**; **the factor without its sign**, in the library and only in the experiment; **rows and columns exchanged** in the matrix of the hunt; **the arrow without length counts**; **"one" and "two" exchanged**; **the parts do not add up**; **adults and young exchanged** in the matrix; **division by 0**; a hint that stays for the next move; the name of the strong line where w goes; the name of a line below an arrow (only at 375 px); another arrow keeps the moves; solved moves without a tick; "Begin again" with another arrow |
| Only the browser | A line drawn one place beside; the box shows rows as columns; the words "one" and "two" exchanged; the second part drawn to the wrong end; adults and young exchanged in the table or at the axes; **"Begin again" keeps the dots**, or the directions of the rabbits; the movement goes on behind the visitor's back, in each of the three experiments; a double click takes the move back; names of arrows on lines, in both experiments; sliders exchanged; the line of the rabbits from the beginning; a tick that takes room; the arrow does not come to rest at its end; too little room on a phone, in all three; the plane not pinned |
| Only `dotnet test` | A matrix in the text with rows as columns |

Those in bold are named in the plan. As before, a wrong word in the running text is found only by a reader.

### Independent check afterwards

A second look in a fresh copy: 21,442 comparisons of sentences, tables, buttons and heights with a separate calculation, in five windows, and no difference. Of 11 other planted faults, the tests did not find three: the arc of the angle on the wrong side, the wrong month marked in the table, and a name on the ring. `own-directions.mjs` looks at all three now. One sentence of "In short" has been completed: with the factors 1 and −1 of the mirror, neither line wins.

## Issues Encountered
- None that are still open

## Next Phase Readiness
- Ready for 04-02, the stage for space
- The package in `publish/` was not touched
- Not tested: Firefox, Safari, Windows, a real phone, a real screen reader. Every "finger" is one that Chrome plays

---
*Phase: 04-further*
*Completed: 2026-12-29*
