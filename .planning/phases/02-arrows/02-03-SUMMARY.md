# Phase 2 Plan 03: Chapter 3, Shadows Summary

**Chapter 3 in both languages with three experiments: a shadow on a line that can be turned, the shadows of two parts one after the other, and the search for the right angle. The rule for the dot product is built from what can be seen; 90 new tests (560 in all)**

## Accomplishments
- `/en/shadows` and `/de/shadows` are published, and chapter 2 leads there. Phase 2 is complete
- The question at the end of chapter 2 has its answer, first with a shadow and then with four numbers
- **The rule does not fall from the sky.** The visitor sees that one step casts one number of *b*, that two shadows follow each other, and why the numbers of *b* are the right ones
- Four new words in the glossary: projection, dot product, orthogonal, norm

## How the text builds the rule
1. On a level line, the shadow is the upper number (seen in the first experiment)
2. One step to the right casts the upper number of *b*, one step up the lower one, and both shadows follow each other (seen in the second)
3. Why? Two arrows of the same length cast equally long shadows on each other: fold the sheet of paper between them, and everything changes places. A small picture shows it
4. So the rule holds for an arrow *b* with the length 1. With (4, 3), which is 5 times (0.8, 0.6), everything is 5 times as much. That the dot product is the shadow **times the length of *b*** is not hidden

That the four arrows have the length 1 is first only seen on the circle, and calculated later: 0.64 + 0.36 = 1. Pythagoras is recognised, not proved. A dot product of 0 means a right angle only if both arrows have a length, and the text says so.

## For the next chapters
- **`Plane.DrawShadow(name, from, to, label, labelAt)`** draws a broad turquoise arrow. It can still be seen when another arrow lies on it, and it begins exactly at its place. For chapter 11
- `Write.Rounded(lang, value)`: "2", but "≈ 2.83"
- A dot has no direction, but its name may need one: give the arrow a length far below one pixel, and the name goes that way
- `hasShadow(from, to)` and `expectShadow` in `try.mjs`: both ends, and the broad point
- A thin line that is exactly level or upright is only half as bright at 1280 px in the browser test. Look for it on the phone
- Whether turned arrows hit something is decided with a tolerance for the angle, 1e-9. If a sentence says "only a dot" or "as long as *a* itself", a test compares it with the exact answer
- `EqualShadows.razor` is a picture without anything to operate, drawn on the server

## Files Created/Modified
- `src/LinearAlgebra.Web/Components/Pages/Shadows.razor`, `Components/EqualShadows.razor`
- `src/LinearAlgebra.Web/Content/` - `Chapters.cs` (published), `Glossary.cs`
- `src/LinearAlgebra.Web.Client/Demos/` - `Shadow`, `Parts`, `RightAngle` (rules), `ShadowDemo`, `PartsDemo`, `RightAngleDemo`
- `src/LinearAlgebra.Web.Client/Interop/Plane.cs`, `js/plane.js` - `DrawShadow`
- `src/LinearAlgebra.Web.Client/Controls/Write.cs` - `Rounded`
- `tools/try/` - `shadows.mjs`, shadows in `try.mjs`
- `tests/LinearAlgebra.Web.Tests/` - `ShadowsTests`, `WriteTests`, `ShellTests`

Commits: `614f1f8` (the experiments), `e00c0b8` (the chapter), `e97045f` (shorter sentences, one more check).

## Decisions Made
- The first experiment has no fields for typing. In halves and steps of 15°, every state can be tested
- *b* has the length 2.5 in the first experiment and 1 in the second. Only there the length matters
- If the second shadow leads back, it is drawn beside the line. On the first one, nobody could see it
- The backward shadow gets its minus sign after the first experiment. There, the sentence says "points against *b*"

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The word "shadow" lay on *a* while the shadow is a dot**
- **Found during:** Task 1 (screenshots)
- **Fix:** The name goes away from *a*. A planted fault showed that no test noticed it, so `shadows.mjs` looks now

**2. [Rule 1 - Bug] Short shadows did not look like arrows on phones**
- **Found during:** Task 1 (`shadows.mjs`)
- **Fix:** The point of a short shadow gets shorter, but stays broader than its line

**3. [Rule 1 - Bug] Numbers lay on the second shadow when it leads back, and *b* on its ring at the edge of a phone**
- **Found during:** Task 1 (screenshots, then all states)
- **Fix:** The number of the first shadow gives way to the other side. In the third experiment, there is more room around the places, and names stand beside the arrows

**4. [Rule 1 - Bug] Too little room for the longest German sentence of the first experiment at 970 px**
- **Found during:** Task 1 (every state at 15 widths)
- **Fix:** `--lines: 2`

**Different from the wording of the plan**
- One picture more than planned (`EqualShadows`). Without it, "fold the paper" would have been a claim
- Changes to `plane.js`, `Plane.cs`, `Write.cs` and `try.mjs`, and rules in `Parts` and `RightAngle` beside `Shadow`
- **The text is longer than the pattern:** 1,496 words in English and 1,413 in German, against 1,310 and 1,205 in chapter 1 by the same count. The reason for the rule takes the room, and two rounds of shortening saved little

### Deferred Enhancements

- At 320 px, the name of *b* lies on the ring of *a* in 5 of 140 states of the second experiment, among them "one step to the right" with "uphill". The arrow itself can be seen
- In the first experiment, a name lies on the ring of the other arrow if both end close to each other: 26 of 2,808 states at 1280 px, 77 at 375 px, 113 at 320 px

---

**Total deviations:** 4 auto-fixed (4 bugs), 2 deferred
**Impact on plan:** None on storyline or structure.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test -c Release` | 560 passed (65 library, 495 web), 0 failed |
| `all.mjs`, published build in Production under /LinearAlgebra | Passed: self-check page, probe and browser tests of all three chapters, both languages, 1280 and 375 px |
| `scripts/publish.sh` in a clone of `e97045f` | "Done", with all of the above |
| All 63 places of *b* in the third experiment | 2 right angles, 1 without a direction, 30 along, 30 against. Compared with the directions of the arrows, not with the dot product |
| Four slopes with all 35 arrows *a* | Both shadows together end where `ShadowOn` says |
| 116 arrows *a* in 24 directions of *b* | "Dot" and "as long as *a*" exactly where they are true, 72 times each |
| Examples and answers of the text | Calculated again with fractions, without the app: 45 of 45 right |
| Chapters 1 and 2 before and after | The same pixels, sentences and heights in all 876 states compared, at 1280, 768, 375 and 320 px. Glossary and start page have changed, as they should |
| Room for sentences | Every state of the second and third experiment and six directions of *b* in the first, both languages, 15 widths from 320 to 1280 px: always enough |
| Names on names | None in 3,011 states at 1280, 768 and 320 px, one at 375 px |
| Links from chapter 2, back, and from the glossary | Work in both languages |
| Reduced motion | The second experiment shows the end at once |
| Tab | Ring, ring, slider, ring, choice, ring, answers, in this order |
| Leaving at five moments of a movement and four times while loading | No error |
| Without JavaScript | The text can be read, and a sentence stands instead of each experiment |
| Screenshots with folds open | Looked at: 1280, 768, 375 and 320 px, light and dark, but not every combination of width, language and colours |

### Planted faults

37 faults, one at a time, each in a copy of a fixed state. The browser test ran in one window for them, English at 375 px.

| Found by | Faults |
|----------|--------|
| `dotnet test` and the browser | **Shadow on the wrong arrow**; **minus sign lost in the sentence**; **b without length counts as a right angle**; **sum does not match the picture**; second shadow begins at 0; dot decided without a tolerance; nearly the longest called the longest; backward shadow on the first one; right angle counts twice; rounded without "≈"; two slopes the same |
| Only the browser | **Minus sign lost in the picture**; shadow on the other side of 0; light, line, ring or sentence do not follow; shadow without *a*; shadow too narrow, without a point, or beginning too early; mark without a right angle, or one that stays; red dots, circle or steps missing; *b* stays after a choice; too little room on a phone; names not beside the line; name of the dot on *a* (only since the test was improved) |
| Only `dotnet test` | Number on the other shadow; word without an entry in the glossary; wrong shadow in the picture for folding |
| **Nothing** | A wrong calculation in the text: only a reader finds it, as before. Too little room between 45 and 60rem: no browser test has this width, it was measured by hand. `PartsDemo` without `_motion.Stop()` or without `_motion.Dispose()`: as in chapter 2, it still ends in the right place |

Those in bold are named in the plan.

## Issues Encountered
- `ShellTests` took "orthogonal" for a forgotten translation. The glossary has it with a capital letter, a sentence does not. Fixed in the test
- One expected value in a new unit test was wrong at first, not the program

## Next Phase Readiness
- Phase 3 can be planned. The chapter ends with its question: two arrows can take the whole plane with them
- The package in `publish/` was not touched. It still holds chapters 1 and 2 only
- Not tested: Firefox, Safari, Windows, a real phone, a real screen reader. Every "finger" is one that Chrome plays

---
*Phase: 02-arrows*
*Completed: 2026-12-28*
