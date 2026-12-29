# Phase 3 Plan 03: Chapter 6, How much area? Summary

**Chapter 6 in both languages with three experiments: how many times as large every area becomes, a pile of cards that keeps its area however it leans, and the determinant said before the plane moves. The rule is built from the shadow of chapter 3. 54 new tests (719 in all)**

## Accomplishments
- `/en/area` and `/de/area` are published, and chapter 5 leads there. The question at its end, by how much some moves have made the F larger, is answered in the first experiment: "turn and enlarge" and "widen" 2 times, the others not at all
- **Nothing falls from the sky:** the determinant is the dot product of *b* and an arrow at a right angle to *a*, and that is height times base
- **The sign has been seen before it is calculated.** The sentences say the size and the side separately ("3 times as large as before, and the plane has been turned over"). An area is never called negative, and the text says why −3 is no contradiction: it says two things at once
- Two new words in the glossary: parallelogram and determinant

## How the text gets to the determinant
1. Pizzas: twice as wide and twice as high is four times as much
2. One number holds for every area, because every square of the grid becomes the same parallelogram. So one area is enough to know
3. A pile of cards: a parallelogram is as large as the rectangle, base times height
4. Three steps with *a* = (2, 1.5) and *b* = (1, 2): an arrow at a right angle to *a*, the shadow of *b* on it, the dot product. Each step repeats in one sentence what chapter 3 has shown
5. Only then the word, and the rule "crosswise" with a picture
6. Less than 0: *b* on the other side, the shadow points backwards. 0: no height

## For the next chapters
- **`Matrix2D.Determinant` and `IsFlat`.** Never compare the determinant with 0: with tenths, (−2, −1.5), (−1.6, −1.2) misses it by a hair. `IsFlat` is right for all of them
- **`Growth.Describe(lang, matrix)`** is the sentence about areas for any matrix, at rest, turned over and flat included. `Write.Determinant(lang, matrix)` writes the calculation: "2 · 1 − 1 · (−1) = 3"
- **For chapter 7:** the last sentence is "A plane that has grown can shrink again. And one that is flat? That is what chapter 7 is about." The product rule is there as well, so a way back has to make the areas 1/3 as large if the way there has made them 3 times as large. A determinant of 3 gives thirds on the way back, which two decimals cannot show. The planned example has 2, which fits
- **For chapter 8:** "both arrows lie on one line, or one of them has no length" stands here for 0, with a link to chapter 2
- **`<CrossedProducts Lang Matrix />`**: the box with a solid and a dashed frame around the two products, drawn once on the server. It works for other matrices as long as no number is wider than "−1.5"
- **A number field with a button beside it:** `<AnswerField>` in `<div class="own-number">`. The look of text fields is now in `app.css` (`.experiment input[type="text"]`) and no longer in `Columns`, so a field looks the same everywhere
- **`--lines-hint: 3`** on a `.refused` whose hints need more than two lines. Without it, the page jumped as soon as the hint became shorter
- "Say it first" as a pattern (`Predict`): the sign is empty until the plane has moved, another number puts the plane back to rest, a wrong answer stays correctable, the four most likely mistakes have an answer of their own, and whoever is right is not told a calculation that may not have been theirs
- `Enter` in a field does the same as the button beside it. The next field that has a button should do this as well
- In the browser tests: `area.mjs` measures the area of what is drawn instead of using the rule of the chapter. If `isAtRest` is asked at every step, every window takes 20 s longer, so ask only where something has been moving

## Files Created/Modified
- `src/LinearAlgebra.Web/Components/Pages/HowMuchArea.razor`, `Components/CrossedProducts.razor` with its CSS (new), `Content/Chapters.cs`, `Content/Glossary.cs`, `wwwroot/app.css`
- `src/LinearAlgebra.Web.Client/Demos/` - `Growth`, `Cards`, `Predict` (rules), `AreaDemo`, `CardsDemo`, `PredictDemo` (new)
- `src/LinearAlgebra.Web.Client/Controls/` - `Write.cs`, `Columns.razor.css`
- `tools/try/area.mjs`, `tests/LinearAlgebra.Web.Tests/AreaTests.cs` (new), `ShellTests.cs`, `WriteTests.cs`

Commits: `71f71f3` (the chapter), and the one with this summary (last sentences, a larger picture of the two products, one more step in the browser test).

## Decisions Made
- **Turned over also counts** for "3 times as large" and for "another shape of the same size". Of the 3,969 pairs, 108 give 3 and another 108 give −3. An area that is 3 times as large is that whichever side is on top, and the page says so in the task itself
- **A square that has only been turned or turned over is not "another shape".** 8 of the 416 pairs with 1 or −1 are still squares and do not count
- "3 times as large in two different ways": any other matrix is another way
- The question is "Its determinant" and not "factor": the word has just been introduced, and one word less is one word less to learn
- "Move" always starts at rest, also for the second time. Typing or choosing something else puts the plane back to rest at once

## Deviations from Plan

### Changed on purpose

**1. Real cards instead of slanted stripes**
- The plan has thin stripes parallel to *a* that make up the parallelogram exactly. But a card stays a rectangle when a pile is pushed. The experiment shows 8 rectangular cards with small steps at the sides, and the text says that what sticks out on one side is missing on the other. The area is exactly the same with any number of cards

**2. Slightly other parts of the plane**
- ±4.2 and ±3.2 in the first experiment (all of the parallelogram and its line can be seen), −2 to 4.4 and −0.45 to 4.35 for the cards (larger on a phone)

**3. More controls than planned**
- The matrix is shown beside the first experiment, with "Back to rest". `Enter`, and a hint for whoever presses "Move" without a number

**4. More answers than planned**
- A minus sign too many has its own answer, and so has the sum of the two products

### Auto-fixed Issues

**1. [Rule 1 - Bug] The page jumped by one line on a phone, in German**
- **Found during:** Task 2 (`area.mjs`, 375 px)
- **Fix:** `--lines-hint`

**2. [Rule 1 - Bug] Too little room for sentences at 768, 820 and 900 px, and at 360 px in German**
- **Found during:** Task 2 (every state at 17 widths)
- **Fix:** `--lines-middle`, and a shorter sentence about the pile

**3. [Rule 1 - Bug] The name "height" lay on the pile when it leaned to the left**
- **Found during:** Task 1 (screenshots)
- **Fix:** `Cards.HeightAt`

**4. [Rule 1 - Bug] The picture of the two products was too small on a phone, and "1.5" touched its frame**
- **Found during:** Task 2 (screenshots at 320 px)
- **Fix:** Larger letters, wider frames

**5. Two gaps in the text**
- **Found during:** Task 2 (reading as a beginner)
- **Fix:** Why the area of one parallelogram is the number looked for ("So if it has become 2.5, every area is 2.5 times as large"), and that the light falls on the dashed arrow at a right angle, without which the shadow would not be the height

### Deferred Enhancements

- On a phone, the name of one arrow lies partly on the ring of the other one in 14 of 3,969 states of the first experiment at 375 px and in 55 at 320 px. It can still be read
- On a phone, "height" lies on the horizontal axis. It has a background of its own
- In narrow windows, the dot product below the cards wraps after its plus sign
- The nearly flat plane (0.25 times as large) is a narrow stripe in which the F cannot be recognised. That it has been turned over can only be read there

---

**Total deviations:** 4 on purpose, 5 fixed, 4 deferred
**Impact on plan:** None on storyline or structure.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test -c Release` | 719 passed (65 library, 654 web), 0 failed |
| `all.mjs`, published build in Production under /LinearAlgebra | Passed 4 times: self-check page, probe and browser tests of all six chapters, both languages, 1280 and 375 px, 40 tests in 164, 196, 167 and 176 s. The first run was before the last sentences, the others on the final build |
| All 3,969 pairs of the first experiment | Size, side and flat compared with the area of the four corners, not with the determinant |
| All 16 states of the cards | Shadow (−0.6, 0.8), area and dot product 2.5; the outline of the cards has the area 2.5 as well |
| Numbers, examples and answers of the text | Calculated again with exact fractions and without the app: all right |
| Chapters 1 to 5 before and after (the look of text fields has moved) | The same pixels, sentences and heights in all 2,512 states compared, at 1280, 768, 375 and 320 px, with text typed into every field. The self-check page differs only in the milliseconds it measures, also from itself |
| Room for sentences | Both languages, 17 widths from 320 to 1600 px: always enough |
| Names on the plane | On no other name in all 3,993 states, at 1280, 768, 375 and 320 px |
| Unusual input | "abc", "1000", "1/2", "-", an empty field, comma and point, −3 with both minus signs, a number and another round during the movement |
| Reduced motion, leaving at five moments of the movement and four times while loading, tab order, without JavaScript | As it should be, no error |
| Formulas | Fit at 320, 345, 360, 375 and 412 px |
| Length | 1,374 words in English and 1,276 in German by the count of chapter 3. A little less than chapter 5, but more than the 1,200 aimed at |
| Screenshots | Whole page: English at 1280 (light) and in part at 320 px (dark), German at 1280 (dark, folds open), 768 (light), 375 (dark, folds open) and 320 px (light). States between tasks: German at 768 (dark) and 375 px (light), English at 1280 (light) and 320 px (dark) |

### Planted faults

28 faults, one at a time, each in a copy outside of the repository, against `dotnet test` and one or two windows. **All are found.**

| Found by | Faults |
|----------|--------|
| `dotnet test` and the browser | **Plus instead of minus** (in the library, and only in the written calculation); **sign lost**; **triangle instead of parallelogram** (three places); **shadow on *a***; **"turned over" for a half turn** (in the sentence and as found); another number leaves the plane where it is; sign shown too early; solved rounds forgotten; the same way counted twice (in the browser only since the test tries it) |
| Only the browser | **Rows and columns exchanged in what is drawn** (both experiments); shadow only drawn on *a*; movement that goes on after typing or choosing; no movement at all; plane or pile one step behind; "Back to rest" forgets what has been found; `Enter` without effect; the name of the height on the pile; too little room for the hint |
| Only `dotnet test` | **Rows and columns exchanged in the picture of the two products**; **flat compared with 0** (in the library and only in the chapter); a turned square as another shape |

Those in bold are named in the plan. As before, a wrong word in the running text is found only by a reader.

## Issues Encountered
- None that are still open

## Next Phase Readiness
- 03-04 can start. The chapter ends with its question
- The package in `publish/` was not touched
- Not tested: Firefox, Safari, Windows, a real phone, a real screen reader, real cards. Every "finger" is one that Chrome plays

---
*Phase: 03-matrices*
*Completed: 2026-12-29*
