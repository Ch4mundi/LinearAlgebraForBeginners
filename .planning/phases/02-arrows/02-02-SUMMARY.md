# Phase 2 Plan 02: Chapter 2, Mixing two arrows Summary

**Chapter 2 in both languages with three experiments: two sliders that mix *a* and *b*, a search for the pairs that fail, and one place with three addresses; 70 new tests (470 in all)**

## Accomplishments
- `/en/mixing` and `/de/mixing` are published, and chapter 1 leads there
- The visitor reaches every goal first without the streets, then reads the numbers off them. Only after that comes the name "linear combination"
- **The visitor finds three pairs that fail before anybody calls them dependent.** None, one and endlessly many are all seen in one experiment, at two places P and Q
- The question at the end of chapter 1 has its answer: with a second arrow on the same line, you get no further than with one
- Four new words in the glossary: linear combination, linearly dependent, unit vector, basis

## What the text claims, and where it stops
- "Every place has exactly one mix" stands where *a* and *b* run in different directions, and says so. The sliders stop at 2 and move in halves, so the text also says that this needs any number
- On one line: "either no mix at all leads to a place, or endlessly many do, but never exactly one". The shorter "endlessly many lead to a place on the line" would be wrong if neither arrow had a length
- "≈" is explained before it can appear. An amount is only written without it if two decimals say all of it

## For the next chapters
- **`Mix.To(place, a, b)`** gives one mix, none, or two examples of endlessly many. Chapter 8 can use it. It never compares a determinant with 0, `Matrix2D` decides that
- `Write.Mix` writes "1 · a + (−2) · b"
- `PlaneOptions(LinesApart: 1)` as soon as somebody has to count lines. Without it, a phone shows only every second one
- `<label class="switch">` for something that can be on or off, `class="knobs"` for columns with a slider beside each
- `--lines-middle` if a sentence needs more room between 45 and 60rem than in a wide window. **Look at 768 px in German**, that is where it was too little
- In `try.mjs`: `hasStreets(first, second)` and `expectStreets` look whether the streets of two arrows are there and no others
- `expectName` now also reports a name that another one covers. **A test only sees the states it stops at:** go through the states between two goals as well
- Names of arrows give way to names of places and goals. If a part lies on a whole arrow, as in the first experiment, put their names on two sides (`Knobs.NameOfAAt`). Dots that must be seen on an arrow have to be drawn after it
- A formula with two columns *and* two factors needs three lines at 320 px
- `goal&nbsp;1` and `<span class="keep">3-mal</span>`, or a phone breaks the line in between
- A word that is the same in both languages, such as "Basis", is no forgotten translation. `ShellTests` knows this from the glossary

## Files Created/Modified
- `src/LinearAlgebra.Web/Components/Pages/Mixing.razor`
- `src/LinearAlgebra.Web/Content/` - `Chapters.cs` (published), `Glossary.cs`
- `src/LinearAlgebra.Web.Client/Demos/` - `Mix`, `Knobs`, `Fail`, `Address` (rules), `MixDemo`, `FailDemo`, `AddressDemo`
- `src/LinearAlgebra.Web.Client/Controls/Write.cs` - `Mix`
- `src/LinearAlgebra.Web.Client/Interop/Plane.cs`, `js/plane.js` - `LinesApart`, order of the names
- `src/LinearAlgebra.Web/wwwroot/app.css` - `switch`, `knobs`, `--lines-middle`
- `tools/try/` - `mixing.mjs`, streets in `try.mjs`
- `tests/LinearAlgebra.Web.Tests/` - `MixingTests`, `WriteTests`, `ShellTests`

Commits: `5dd4ceb` (the experiments), `56f8b5a` (the chapter), `d6c30f9` (names on a phone) and `fecf7a7` (one more state in the browser test).

## Decisions Made
- The first experiment begins with 1.5 and 1, and the second one with *b* = (−1, 2). With 1 and 1, or with *b* = (−1, 1), they would show the answer to the first question of "Check yourself" before anybody has done anything
- Goals that have been reached stay visible and filled, and one button leads back to goal 1
- "Endlessly many" shows two examples. With only one, it would look like "exactly one"
- Failing arrows count as well when *b* only passes them while being dragged. The red dots show which ones they were

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Every second street was missing on phones**
- **Found during:** Task 1 (reading `plane.js`)
- **Issue:** Below 28 px per step, the plane draws only every second line. The visitor would have counted wrong
- **Fix:** `LinesApart`. Without it, `mixing.mjs` fails

**2. [Rule 1 - Bug] Names lay on each other on phones**
- **Found during:** Task 1 (screenshots)
- **Fix:** Names of arrows give way to all others. **This changes one picture of chapter 1:** in English at 320 px, "1.5 · a" in the third experiment now stands below its arrow. Before, it touched "goal 2". The three experiments of chapter 1, as they look at the beginning, were compared in 12 windows: apart from single pixels that differ between any two runs, all others are the same

**3. [Rule 1 - Bug] Red dots that nobody could see**
- **Found during:** Task 1 (`mixing.mjs`)
- **Issue:** *b* also fails when it ends at Q. The dot of Q covered the red one completely, and the arrow *a* covered others in part
- **Fix:** The red dots are drawn last

**4. [Rule 1 - Bug] Too little room for sentences**
- **Found during:** Task 1 (every state of all experiments, measured at 15 widths)
- **Issue:** One line too little in German at 768 px in two experiments, and in English at 360 px in the third
- **Fix:** `--lines-middle`, and one more line on phones

**5. [Rule 1 - Bug] The first formula lost its last bracket at 320 px**
- **Found during:** Task 2 (screenshots)
- **Fix:** Three lines instead of two

**6. [Rule 1 - Bug] On the way to goal 1, a name disappeared on phones**
- **Found during:** Planted faults (one about names was not found, and the reason was looked for)
- **Issue:** At 375 px, "−1 · b" covered "1.5 · a" in 15 of 243 states of the first experiment. The states of the goals themselves were fine, so neither the screenshots nor the test had shown it
- **Fix:** The names of the two whole arrows stand beyond their points, or on the other side. Now no name lies on another one at 1280, 768 and 375 px. At 320 px it still happens in 9 (German) and 11 (English) of 243 states
- **Commit:** `d6c30f9`

**7. [Rule 2 - Missing Critical] The browser test did not notice names that lie on each other**
- **Found during:** Planted faults
- **Fix:** `expectName` looks whether another name was written over it, and measures from the edge of a name. Two more states on the way to the goals, one more beside P
- **Commits:** `d6c30f9`, `fecf7a7`

**Different from the wording of the plan**
- `Knobs`, `Fail` and `Address` beside `Mix`, and changes to `plane.js`, `Plane.cs`, `Write.cs` and `app.css`, which the plan does not list. Same pattern as in chapter 1: rules outside of razor
- One button "Back to goal 1" instead of several
- Two examples for "endlessly many" instead of one

### Deferred Enhancements

- On phones, a name can cover a part of an axis number and leave a fragment of it. That was so in chapter 1 already. Omitting covered numbers would change the approved pictures of chapter 1, so it was left alone
- In the second experiment, a name lies on an arrow in 4 to 6 of the 117 places for *b*, for example with *b* = (2, 2) on a phone. Everything can still be read

---

**Total deviations:** 7 auto-fixed (6 bugs, 1 missing critical), 2 deferred
**Impact on plan:** None on storyline or structure.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test -c Release` | 470 passed (65 library, 405 web), 0 failed |
| `all.mjs`, published build in Production under /LinearAlgebra | Passed: self-check page, probe and browser tests of both chapters, both languages, 1280 and 375 px |
| `scripts/publish.sh` in a clone of `d6c30f9` | "Done" in 161 seconds, with all of the above. After that only `mixing.mjs` was changed, and run again |
| Examples and answers of the text | Calculated again with fractions, without the app: 16 of 16 right, among them the claim that there are never exactly two mixes (15,625 cases) |
| All 117 places for *b* | 7 fail, and all of them lie on the line of *a*. For these, P has none and Q endlessly many. For the other 110, P has a different mix each time and Q always 1.5 and 0 |
| Room for sentences | Every state of all experiments (more than 1,000) in both languages at 15 widths from 320 to 1280 px: always enough |
| Link from chapter 1 to chapter 2, in the text and at the end, and back | Works in both languages. All glossary links reach their word |
| Reduced motion | The third experiment shows the end at once, in one step |
| Tab | Sliders, switch, button, ring, fields, ring, choice, answers, in this order |
| Leaving at five moments of a movement and four times while loading | No error |
| Without JavaScript | The text can be read, and a sentence stands instead of each experiment |
| Screenshots with folds open | Looked at: 1280, 768, 375 and 320 px, light and dark, but not every combination of width, language and colours |
| Words, counted like chapter 1 at the same time | English 1,248 (chapter 1: 1,310), German 1,183 (1,205). This count includes "Try this" and the questions |

### Planted faults

36 faults, one at a time, each in a copy of a fixed state with its own published build. The unchanged copy passed. After the last change of the names, six of them were planted again, with the same result.

| Found by | Faults |
|----------|--------|
| `dotnet test` and the browser | **Q has one mix although the pair fails** (in the rule, and only on the page); **a pair that fails twice counts twice**; **P and Q exchanged in the sentence**; grid stretched the other way; rounded without "≈" |
| Only the browser | **Sliders exchanged**, and only their names exchanged; **streets of another pair** in each of the three experiments; **P and Q exchanged on the plane**; the switch does nothing; goals never filled; part of *b* begins at 0; pen at the corner; the button keeps the goals; no red dots; red dots below Q; ring ignores typed numbers; route along *b* first; every second street on a phone; too little room for the sentence in experiments 1 and 2; dashed arrow too long; name of *a* on the old side; names of goals and of P not respected (only since the tool was improved) |
| Only `dotnet test` | A later goal can be reached first; names inside of the bend; word used before it is explained; glossary leads nowhere; place written like an arrow |
| **Nothing** | A wrong answer in "Check yourself": only a reader finds it, as before. `AddressDemo` without `_motion.Dispose()`, and dragging without `_motion.Stop()`: nothing wrong can be seen then either, the grid only slides on to its right end |

Those in bold are named in the plan. "Too little room" in experiment 2 is only found in English at 375 px: in German, all of its sentences need the same six lines there.

## Issues Encountered
- In the first run of the browser test, the check for the streets itself was wrong: arrows and names cover a part of them. It now only looks at places that nothing covers
- `ShellTests` failed once because the chapter was published before its browser test existed. That is what this test is for

## Next Phase Readiness
- 02-03 can begin. The chapter ends with its question: how much of an arrow points in one direction?
- The package for the server is built after this (decision in ROADMAP.md)
- Not tested: Firefox, Safari, Windows, a real phone, a real screen reader. Every "finger" is one that Chrome plays

---
*Phase: 02-arrows*
*Completed: 2026-12-28*
