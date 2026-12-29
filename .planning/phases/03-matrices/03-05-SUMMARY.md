# Phase 3 Plan 05: Chapter 8, Two equations, one place Summary

**Chapter 8 in both languages with three experiments and a still picture: look for prices that fit a receipt until a line appears, see the same two numbers as a crossing and as a mix of arrows, and make one unknown after the other disappear until three equations look like stairs. 55 new tests (823 in all). Phase 3 is complete**

## Accomplishments
- `/en/equations` and `/de/equations` are published, and chapters 2 and 7 lead there
- **The line is seen before anybody claims it.** Every place that fits leaves a dot, and only the third one draws the line. Two would lie on a line anyway
- **One question, three views.** Lines and arrows share one state and one sentence: what is solved as lines is solved as arrows. Taking away is what the reader has done at the very beginning, with the pretzels
- **0 = 0 and 0 = 1 are explained where they appear:** "is always true: it says nothing new" and "can never be true", in the experiment and again in the text
- Two new words in the glossary: system of linear equations and Gaussian elimination

## Promises of earlier chapters, kept in so many words
| Promise | Where it is kept |
|---------|------------------|
| Chapter 2: "you will meet these three cases again" | "None, one or endlessly many: these are the three cases of chapter 2", with a link, and once more for three unknowns |
| Chapter 2, fold: two equations with *s* and *t*, "chapter 8 solves them" | "The formula": "these are the two equations from the formulas of chapter 2. There, the unknowns were called *s* and *t*" |
| Chapter 7: "Many other questions turn out to be the same one. You will solve some of them in chapter 8" | The third paragraph: "'Where did it come from?' in chapter 7 was a question of the same kind" |

The first success criterion of BRIEF.md can be checked now: what the columns say (chapter 4), why the order matters (5), what a determinant of 0 means (6 and 7), when there is no solution (8).

## For the next chapters
- **For chapter 9:** the last sentence is "Many matrices turn nearly every arrow into another direction. Nearly? In chapter 9, you are going to look for those that keep theirs." *Many*, because stretching keeps all directions
- **For chapter 10:** "Three numbers are too many for a place on the plane, and you only go into space in chapter 10." Three equations are three planes there. The list with one solution (1, 2, 3) has small numbers and would fit
- **For chapter 11:** "The two receipts contradict each other" is the way in: there is no solution, so look for the place that fits best
- **`Equation`** knows whether a place fits, its line (`Direction`, `AtHeight`, `AtWidth`), taking away (`Minus`), and how it is written: `Text`, `Parts` for columns, `Try` for "2 · 1 + 3 = 5. That fits."
- **`Plane.DrawLine` takes a name now.** It stands beside the line at the place through which the line is drawn, so choose this place where nothing else is. Without a name, everything is as before
- **`Plane.DrawGoal(..., isLabelBelow: true)`** if something ends above the goal. Decide it from the state, as `TwoViews.IsGoalNameBelow` does
- **Two views of one state:** remove the names of both views before drawing. What is only replaced keeps its layer, and what is forgotten stays
- **Equations below each other:** `.stairs` in `StepsDemo.razor.css`, with every part in its own column. A row is one `role="img"` with the whole equation as its name
- **Text beside a small picture needs `minmax(min-content, 1fr)`.** The page breaks words that are too long, so a column that may become too narrow tears them apart, and no test notices
- In `try.mjs`: `isOff(button)`. The tool has no Shift key, so nobody can go back with Tab in a test
- **For the Picture Lab:** the text promises four corners with two equations each, so eight equations with eight unknowns, and that their solution says how the photo has to be straightened. No more than that. `Elimination` in the library begins with the largest number and exchanges equations for that. The experiment does not, because a person wants whole numbers

## Files Created/Modified
- `src/LinearAlgebra.Web/Components/Pages/Equations.razor`, `Components/TurningLines.razor` with its CSS (new), `Content/Chapters.cs`, `Content/Glossary.cs`, `wwwroot/js/plane.js`
- `src/LinearAlgebra.Web.Client/Demos/` - `Equation`, `Lines`, `TwoViews`, `ThreeUnknowns` (rules), `LinesDemo`, `TwoViewsDemo`, `StepsDemo` with their CSS (new), `Interop/Plane.cs`
- `tools/try/equations.mjs` (new), `tools/try/try.mjs`, `tests/LinearAlgebra.Web.Tests/EquationsTests.cs` (new), `ShellTests.cs`

Commits: `e83548d` (the chapter), and the one with this summary.

Nothing in the older chapters had to be changed.

## Decisions Made
- Nothing in this chapter moves by itself. Every change can be seen at once, so nothing can go on behind the visitor's back
- The experiments say nothing about the lines as long as they cannot be seen: the visitor should find it out
- A place that fits both equations has a dot in both colours. If both lines are the same one, the first is drawn broader below the second, and one name is enough
- "Back" also puts the slider where it was, so that the new equation stands there again
- Prices of 0 and −1: "The numbers fit, but no shop has such prices"
- The change of view is said in words: "Now *x* and *y* are no longer steps to the right and up. They say how much of each arrow you take"

## Deviations from Plan

### Changed on purpose

**1. Larger parts of the plane**
- −2.5 to 6.5 and −2 to 5.7 for the lines, −1 to 9.4 and −2 to 6.5 for the two views. In the plan, (0 | 5) and (3 | −1) lie exactly on the edge, and there would be no room for rings and names

**2. The second equation can be chosen from the beginning**
- The plan offers it after the line. Nothing goes wrong if somebody is quicker, and nothing has to be unlocked

**3. No number for the unknowns that computers cope with**
- The plan says "thousands". Without a source, the text only says that the steps can go on in the same way with many more than three

**4. "Many matrices turn nearly every arrow" instead of "A matrix moves nearly every arrow"**
- Not true for every matrix, for example not for stretching

### Auto-fixed Issues

**1. [Rule 1 - Bug] The name of the goal covered the end of the arrows**
- **Found during:** Task 1 (browser test, *x* = 1.5 and *y* = 2)
- **Fix:** The name stands below the goal if the arrows pass above it or end there. All 98 states are calculated in a unit test

**2. [Rule 1 - Bug] The first experiment changed its height in German between 345 and 375 px**
- **Found during:** Task 1 (browser test at 375 px, then all states at 14 widths)
- **Issue:** "Beide Geraden anzeigen" is longer than "Gerade anzeigen", and the second button moved to the next line
- **Fix:** The buttons always stand below each other

**3. [Rule 1 - Bug] At 320 px, words beside the still picture were torn apart ("Gleichun g 2")**
- **Found during:** Task 3 (screenshots at 320 px)
- **Fix:** The picture gets a little smaller instead, and a name and its number stay on one line

**4. [Rule 1 - Bug] At 320 px, "y und z einsetzen" moved the buttons, and −13 nearly touched the equals sign in every window**
- **Found during:** Task 2 and the last look at all states (screenshots)
- **Fix:** "Put in both" / "Beide einsetzen", and a wider last column

### Deferred Enhancements

- Names of lines lie partly on the ring if somebody drags it there, beside the line: in 22 of 884 states at 1280 and 768 px, 73 at 375 px and 113 at 320 px
- If the red arrow goes on through the goal (first pair, *x* = 2 and *y* from 1.5), the name of the goal hides a part of its way, wherever it stands. For *y* = 1.5, it touches the end of the arrow at 375 and 320 px
- After the last "Write it down" of the second and third list, the button is switched off and loses the focus. In Chrome, the Tab key still goes on to "Back". Not tested in other browsers

---

**Total deviations:** 4 on purpose, 4 fixed, 3 deferred
**Impact on plan:** None on storyline or structure.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test -c Release` | 823 passed (65 library, 758 web), 0 failed |
| `all.mjs`, published build in Production under /LinearAlgebra | Passed 3 times out of 3 in a row on the final version: self-check page, probe and browser tests of all eight chapters, both languages, 1280 and 375 px, 52 tests in 235, 255 and 245 s. Before that, it passed 5 times out of 5 on earlier versions of this chapter |
| All places of the ring, all 98 states of the two views, all steps of the three lists | Unit tests. Exactly one state of the sliders solves each pair, and exactly one position of the slider makes the unknown disappear each time. The results are compared with `Elimination` |
| Numbers, examples and answers of the text | Calculated again with exact fractions and without the app: all right |
| Chapters 1 to 7 before and after | The same pixels, sentences and heights in 2,120 of 2,124 states, both languages, 1280 and 375 px. The other four are the text of chapter 7, where "chapter 8" has become a link |
| Room for sentences | Both languages, 16 widths from 320 to 1600 px, 2,025 states each: always enough, and no experiment changes its height |
| Names on the plane | On no other name in all 1,080 states, at 1280, 768, 375 and 320 px |
| Keyboard only | All three lists to the end and back to the beginning |
| Leaving while loading and after a choice, tab order, forced colours, without JavaScript | As it should be, no error |
| Formulas and the still picture | Fit at ten widths from 320 to 1280 px, and no word is torn apart |
| Length | 1,337 words in English and 1,272 in German by the count of chapter 3 |
| Chapters 4 to 8 read in a row in both languages | No word before it is explained, the same names for the same things, each chapter answers the question of the one before |
| Screenshots | Whole page: English at 1280 and 320 px (light), German at 768 (light) and 320 px (dark). 26 states of the experiments each: English at 1280 (light) and 320 px (dark), German at 768 (dark) and 320 px (light and dark) |

### Planted faults

25 faults, one at a time, each in a copy outside of the repository, against `dotnet test` and one window. **All are found.**

| Found by | Faults |
|----------|--------|
| `dotnet test` and the browser | **The line after two places**; **both unknowns exchanged**; **rows and columns exchanged as arrows** (only the second pair shows it); **"none" and "endlessly many" exchanged**, for three unknowns and for two lines; **step added instead of taken away**; **button can be pressed too early**; the line of the last second equation stays; the same place counts twice; "Back" leaves the slider at 0; the slider not reset by writing down; the name of the goal always above |
| Only the browser | "Begin again" keeps the dots, or leaves the ring where it is; the other view forgets the numbers; the lines stay in the arrow view; names of the lines exchanged, or missing; dots of the second equation missing; another list goes on in the middle; the slider still there on the way up; too little room on a phone; the plane not pinned |
| Only `dotnet test` | **A turned line that misses the crossing**; rows without a name for screen readers |

Those in bold are named in the plan. As before, a wrong word in the running text is found only by a reader. That words were torn apart in a narrow window was found only by looking at the page: no test in the repository would notice it.

## Issues Encountered
- None that are still open

## Next Phase Readiness
- Phase 3 is complete. Next: plan phase 4 with `/create-plan`. Chapter 12 needs a photo of the owner that may be published
- The package in `publish/` was not touched
- Not tested: Firefox, Safari, Windows, a real phone, a real screen reader. Every "finger" is one that Chrome plays

---
*Phase: 03-matrices*
*Completed: 2026-12-29*
