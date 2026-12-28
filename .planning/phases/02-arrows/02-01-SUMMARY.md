# Phase 2 Plan 01: Chapter 1, Arrows Summary

**Chapter 1 in both languages with three experiments, and browser tests in the repository that do what the text of a page asks for; 72 new tests (400 in all)**

**The owner has read the chapter and approved it as it is (2026-12-28).** With that, these are the pattern for the other chapters: tone, structure, a length of about 1,100 to 1,200 words, the controls beside the plane in wide windows, and "−2" beside the word "up" for an arrow that leads down.

## Accomplishments
- `/en/arrows` and `/de/arrows` are published: one arrow at two places, two arrows one after the other, and an arrow times a number
- The text says openly that an arrow has no place, and why everybody draws it from 0 anyway
- Adding, subtracting and stretching are done by hand first. "Vector" comes after the first experiment, "scalar" after the third
- **`node tools/try/all.mjs <address>` says in about 80 seconds whether every experiment still does what its text promises.** `scripts/publish.sh` runs it, so a chapter without such a test cannot be published

## How to write a chapter

Copy the files of this chapter and change them in this order.

### 1. The page: `Components/Pages/<Name>.razor`

| Part | How |
|------|-----|
| Address | `@page "/{LangCode:regex(^(en\|de)$)}/<slug>"`, `@inherits LocalizedPage`. The slug is already in `Chapters.cs` |
| Head | `<PageHead>` with a title and a description of 50 to 300 characters. No word that only the chapter explains |
| Beginning | `<h1>` is the title from `Chapters.cs`. Then an everyday picture, two or three short paragraphs |
| Middle | What the visitor does, then an experiment, then "Try this" as a list. Only after that the name, in `<dfn id="...">` |
| "Try this" | The instruction in `<strong>`, then a question or what one will see. **Name every button exactly as it is written on it** |
| "Check yourself" | `<ol class="questions">` with exactly three `<li>`, each with `<Fold Title="Answer">` |
| Formula | In a `<Fold>`, `<math display="block">`. Nowhere else |
| "In short" | The last `<h2>`, three sentences, and the last one leads to the next chapter |
| End | `<ChapterPager>`. It shows nothing as long as there is only one chapter |

- `<Column Lang X Y />` writes an arrow in a sentence, `@Write.Place(Lang, new(3, -2))` a place. **Never write one like the other**
- Letters of arrows are `<var>a</var>`. Calculations stand in `<span class="keep">`, or they break in the middle
- A long formula goes into two lines of an `<mtable>`. In one line, *a* + *b* with its columns lost its last bracket on a phone
- `<ChapterLink>` writes "chapter 2", and makes a link out of it as soon as that chapter exists
- The tests in `ShellTests` look at every published chapter: order of the parts, three closed answers, closed formulas, forbidden words, the same number of texts in both languages, words used before they are explained

### 2. The experiment: `Demos/<Name>Demo.razor` and `Demos/<Name>.cs`

- **The rules go into a record without razor:** limits, goals, sentences, and what lies on what. Then they can be tried with every place that a ring can reach. The razor file only connects rings, fields and buttons with it
- One state, one `Set`. `Set` stops a movement. A button calls `_motion.Finish()` first, changes the state, and lets the movement only draw the way there
- Every experiment needs its own `data-demo` and its own `PlaneId`
- `class="experiment beside"`: from 64rem on, the controls stand beside the plane, and the sentence below both. Then everything is visible at once on a small laptop
- `class="plane pinned"` as soon as the experiment is higher than a phone
- Several columns in a row: `<div class="equation">` with `ColumnBox` and signs in `<span aria-hidden="true">`. It stays on one line down to 320 px. `--field` is the widest that a column may get
- `ColumnBox Refused="Tell"` puts the message about a wrong number into one line of your own, `<p class="refused">`. Its room is always there
- One of several possibilities: `<fieldset class="choice">` with radio buttons
- Names of arrows: `LabelAt.Beyond` for arrows from 0, `LabelAt.Beside` if a line goes on beyond the point, `LabelAt.Left` and `LabelAt.Right` at the middle for arrows that begin where others end. For a triangle of arrows, the names stand outside of it (`Walk.NamesAt`)
- `--lines` and `--lines-narrow` for the **longest** sentence. Below 22rem there is one line more by itself. Think of typed numbers such as −1.25: they are longer than what the rings can reach
- Several short sentences: each in `<span class="line">`. On a phone they stand below each other in the normal text size, so that a calculation fits into one line. **Write the space between them as `@(" ")`**, or razor drops it
- Something that explains the controls, such as why a button is faded, belongs into the line for messages and not into the sentence
- `--shape-narrow` if a name at the upper edge has no room on a phone

### 3. The browser test: `tools/try/<slug>.mjs`

```js
import { tryPage } from './try.mjs';

await tryPage('arrows', async page => {
    const demo = page.experiment('walk');
    await demo.drag(page.pick('tip of b', 'Spitze von b'), [-1, 3]);
    await page.expect('the sentence at the goal', demo.sentence(), page.pick('...', '...'));
    await demo.expectArrow('second', [2, 1], [-1, 3]);
});
```

```
node tools/try/arrows.mjs http://localhost:5495/LinearAlgebra            both languages, 1280 and 375 px
node tools/try/arrows.mjs http://localhost:5495/LinearAlgebra de 375     only this window
```

- **Do everything that the text asks for,** and compare ring, fields, sentence and picture each time. One function per experiment that compares all of them (`expectWalk`) saves most of the work
- The visitor: `drag`, `keys`, `type`, `slide`, `press`, `choose`. In the narrow window, a finger does what the mouse does in the wide one
- **Names on the plane belong to what the text relies on,** such as "goal 1" and "goal 2": `expectName(label, colour, from, to)` looks whether a name stands beside its arrow or its goal
- What one sees: `ring`, `numbers`, `box`, `slider`, `sentence`, `text`, `hasArrow`, `hasLine`, `isGoalReached`, `follow` (which way a colour takes during a movement)
- Without being asked, it reports script errors, missing files, requests to other servers, scrolling sideways, experiments that change their height, and on a phone a plane that is not completely visible beside a control or that keeps a finger from scrolling
- **Bring every experiment to its longest sentence once,** also with typed quarters. The test then notices by itself if there is too little room
- For anything that takes its time, give `expect` a function. It is asked again for up to 8 seconds
- Where arrows lie on top of each other, only ask for the part that can be seen. Which one is on top belongs into a unit test
- End with `await page.leave()` in the middle of a movement

### 4. Glossary, list, publishing

- Every `<dfn id>` needs an entry in `Glossary.cs`, 8 to 35 words, and the other way round
- `IsPublished: true` in `Chapters.cs`. Start button, menu, list, links and tests follow from that
- Build and try it as on the server: `dotnet publish -c Release`, Production, then `node tools/try/all.mjs http://.../LinearAlgebra`
- Look at 1280, 375 and 320 px, light and dark, folds open. Read both texts aloud from start to end
- Plant some faults in a copy, one at a time, and see whether the tests find them
- **No test calculates the answers of "Check yourself" or the examples in the text.** Whoever checks the chapter calculates them again
- A formula in a sentence and the comma or full stop behind it belong into one `<span class="keep">`, or the comma may begin the next line

## What was found out while writing
- **The first screenshots showed more than all tests.** Names of arrows crossed out other arrows, the equation broke into two lines on a phone, and the name of the goal lay on its ring
- A sentence made of two parts in razor can lose the space between them. The browser test compares whole sentences and found it
- The arrow of the beginning cannot reach goal 2, but other arrows can. So the text has to say "leave *a* as it is"
- A planted fault found a hole in the test tool itself, see deviation 4
- In English, "way" does not work for everything that is "Weg" in German. The English text has "route" and "directions"

## Files Created/Modified
- `src/LinearAlgebra.Web/Components/Pages/Arrows.razor`, `Components/Column.razor`
- `src/LinearAlgebra.Web/Content/` - `Chapters.cs` (published), `Glossary.cs` (vector, scalar)
- `src/LinearAlgebra.Web.Client/Demos/` - `OneArrow`, `Walk`, `Stretch` (rules), `OneArrowDemo`, `WalkDemo`, `StretchDemo`, `NamedArrow.DrawOnLine`
- `src/LinearAlgebra.Web.Client/Controls/` - `Write.Steps`, `Write.PlaceOrZero`, `ColumnBox` with `Decimals` and `Refused`
- `src/LinearAlgebra.Web.Client/Interop/Plane.cs`, `js/plane.js` - `LabelAt`
- `src/LinearAlgebra.Web/wwwroot/app.css` - `beside`, `equation`, `choice`, `refused`, `--shape-narrow`
- `tools/probe/chrome.mjs`, `tools/try/` - `try`, `two-arrows`, `arrows`, `all`
- `scripts/publish.sh` - runs `tools/try/all.mjs`
- `tests/LinearAlgebra.Web.Tests/` - `ArrowsTests`, `WriteTests`, `ShellTests`, `Repository.cs`

Commits: `662bf8f` (browser tests for experiments), `98711aa` (the chapter) and `4381abc` (names on the plane, after a second check).

## Decisions Made
- **In wide windows the controls stand beside the plane.** Before, the sentence of an experiment was below the edge of a laptop screen. The experiment of the self-check page stays as it was
- "Tip" and "Spitze" for the end of an arrow. "End" is where the visitor arrives
- The buttons of the first experiment are switched off where the arrow would not fit, and a line says why
- The dot of "Walk" stays at the end until something changes. So visitors who prefer less motion see something, too
- The third experiment begins with 1.5 and not with 1. With 1, both arrows would lie on each other

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Names crossed out arrows**
- **Found during:** Task 2 (screenshots)
- **Issue:** Three arrows end at the same place, and their names lay on them, with a dark edge that cut them into pieces
- **Fix:** `LabelAt`, names at the middle of an arrow and outside of the triangle

**2. [Rule 1 - Bug] Missing room on phones**
- **Found during:** Task 2
- **Issue:** The equation broke into two lines, the name of the goal lay on its ring, and long sentences needed one line more than there was
- **Fix:** Columns that get narrower, `--shape-narrow`, one more line below 22rem

**3. [Rule 1 - Bug] The new browser test failed once in ten runs while the Mac was busy**
- **Found during:** Task 1
- **Issue:** A busy computer leaves out frames, and with them the beginning of a movement
- **Fix:** In a test, the clock of the page stands still for whatever a frame takes longer than 34 ms. Afterwards ten of ten

**4. [Rule 1 - Bug] The browser test did not notice when an experiment changed its height**
- **Found during:** Task 3 (planted fault "too little room for the sentence")
- **Issue:** `page.leave()` came before the question about heights, and then the experiments are gone. So this check had never worked in `arrows.mjs`
- **Fix:** `leave()` asks first. **It found a real mistake at once:** in German at 375 px, the sentence of the second experiment needed six lines instead of five after typing quarters. Now each calculation fits into one line there

**5. [Rule 2 - Missing Critical] Nothing checked that a word is explained before it is used**
- **Found during:** Task 3
- **Fix:** `NoWordIsUsedBeforeItIsExplained`, for all chapters

**6. [Rule 2 - Missing Critical] No test noticed exchanged names of the goals**
- **Found during:** the second check, in a fresh clone, before the owner read the chapter
- **Issue:** The browser test saw arrows and rings, but not what was written beside them. With "goal 1" and "goal 2" exchanged, or 2 instead of −2 beside a dashed line, all tests passed, although the text asks for goal 1 first
- **Fix:** `try.mjs` notes what is written on the canvas, and `expectName` compares it with the place
- **Commit:** `4381abc`

**7. [Rule 1 - Bug] A comma alone at the beginning of a line**
- **Found during:** the second check (German, 1280 px, formulas open)
- **Fix:** The formula and its comma stay together
- **Commit:** `4381abc`

**Different from the wording of the plan**
- The sentence of the first experiment is "From (−2, 1), you go 3 to the right and 2 down, and you arrive at (1, −1)." The planned one ("3 to the right lead to") did not work for every number in German
- `Repository.Find` replaces two copies of the same search in older tests
- `all.mjs` is a file of its own, so that one command is enough also without the script. It fails if no chapter is published

### Deferred Enhancements

None.

---

**Total deviations:** 7 auto-fixed (5 bugs, 2 missing critical), 0 deferred
**Impact on plan:** None on structure or scope.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test -c Release` | 400 passed (65 library, 335 web), 0 failed |
| `all.mjs`, published build in Production under /LinearAlgebra | Passed: self-check page, probe in both languages, `arrows.mjs` in both languages at 1280 and 375 px. About 80 seconds |
| Ten runs in a row of `arrows.mjs`, three of them while every core was busy | All ten passed: 64 seconds each, 83 to 86 while busy |
| Ten runs in a row of `two-arrows.mjs`, three of them busy | Ten passed. In a series before, one failed, see deviation 3. After that only `leave()` was changed in the tool, which this test does not use |
| `scripts/publish.sh` in a clone | "Done" in 111 seconds, with the probe and all browser tests. It stops without a package if `arrows.mjs` is missing (a unit test says so), and if the plane is not pinned (`arrows.mjs` says so) |
| Goals and limits | `ArrowsTests` counts the solutions of every goal and tries every place that a ring can reach |
| Longest sentences, also with two decimals, at 375, 360 and 320 px | There is always enough room |
| Sideways scrolling and cut formulas at 375 and 320 px, folds open | None |
| Reduced motion | The dot stands at the end two frames after "Walk" |
| Tab, first two experiments and the beginning of the third | Both rings, fields, then buttons and choices, in this order |
| Leaving the page at six moments of a movement in each experiment, and four times while loading | No error |
| Long tasks while dragging | None above 50 ms, the slowest frame took 4.4 ms |
| Without JavaScript | The text can be read, and a sentence stands instead of each experiment |
| Start page | "Start with chapter 1", chapter 1 is a link, the other twelve say "coming soon" |
| "vector" before it is explained | Not on the page, except in the menu |
| Screenshots at 1280, 1024, 768, 375 and 320 px, light and dark, folds open | Looked at |
| Words without experiments and folds | English 1,221, German 1,123. The plan said about 1,000 |

### Planted faults

45 faults, one at a time, each in a copy with its own published build. The unchanged copy passed. Seven of the first 15 were planted again after the last change of the clock in `try.mjs`, with the same result.

| Found by | Faults |
|----------|--------|
| `dotnet test` | Missing glossary entry; open formula; fourth question; forbidden German word; "Vektor" before it is explained; names of *a* and *b* exchanged |
| `dotnet test` and the browser | Chapter without a browser test; goal 2 can be reached; *b* drawn from 0; the arrow may leave the picture; the dot always goes along *a* first |
| Only the browser, `arrows.mjs` | Rings exchanged; the beginning changes the tip; a button leads elsewhere; orders exchanged; a movement goes on after a change; goal drawn elsewhere; plane not pinned; the result shows *a*; the fields of *a* change *b*; dashed lines missing; too little room for the sentence; wrong factor behind a button; no line through 0 and *a*; missing space between sentences; a typed number moves the beginning; a button has another name than in the text; picture from another server; page wider than a phone |
| Only the browser, `two-arrows.mjs` and the probe | All 15 in the experiment of the self-check page, among them those that nothing in the repository found in 01-04 |
| **Nothing** | `WalkDemo` without `_motion.Dispose()`. Nothing happens then either: the movement goes on for at most 1.6 seconds on a plane that is gone |

In the second check, six more. The wrong step of the slider and a wrong sum were found at once. Exchanged names of the arrows were known to the unit tests, and the browser test sees them now, too. Exchanged names of the goals and a missing minus beside a dashed line are found since `4381abc`. **A wrong number in a question of "Check yourself" is found by nobody but a reader.** The unchanged copy passed each time.

## Issues Encountered
- German chapter 5 has the title "Eins nach dem anderen", and so has the second experiment here. Decide in 03-02 whether one of them needs another name
- **Plant faults in a copy of a fixed state,** not of the folder in which work is going on
- **Look at a fault that is not found.** Of three, one was a hole in the test, one changed nothing at all, and one was only tidying up that is not needed at the moment

## Next Phase Readiness
- Approved, so 02-02 can begin. Its plan has been compared with this summary
- The package has not been installed yet. The owner is asked again now (decision in ROADMAP.md)
- The pager has nothing to show before chapter 2 is there. Its first real use is 02-02
- Not tested: Firefox, Safari, Windows, a real phone, a real screen reader. Every "finger" is one that Chrome plays

---
*Phase: 02-arrows*
*Completed: 2026-12-28*
