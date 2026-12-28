# Phase 1 Plan 04: Matrix Box, Self-check and Probe Summary

**A matrix box in which four numbers are read and typed in both languages, one place that writes numbers, places and sums, a first experiment that uses everything, and a self-check page that finds a wrong grid in the pixels; 87 new tests (328 in all)**

## Accomplishments
- Rings, fields, slider and sentence always say the same, whichever of them the visitor changes. A change takes about 1.4 ms, at worst 10.5 ms
- "1.5", "1,5", "-1", "−1" and ",5" are understood in both languages. While somebody is typing, nothing is rewritten and nothing jumps
- `/en/check` and `/de/check` test a device in one to two seconds, and `tools/probe/probe.mjs` reads the result with one command
- The gap that 01-03 left is closed: a grid that is upside down, mirrored, incomplete, or has rows and columns mixed up, now fails in the repository's own check

## How to add an experiment

`Demos/TwoArrows.razor` is the pattern: copy it, **give it a new `data-demo` and a new `PlaneId`**, and take away what the chapter does not need. This was tried once: a copy without slider and buttons, together with the original on one page. The excerpt below leaves out the texts and the drawing. Its idea: **there is one matrix, and whoever changes it calls `Set`.** Everything else follows from there.

```razor
<fieldset class="experiment" data-demo="moving" data-ready="@(_isReady ? "true" : "false")" disabled="@(!_isReady)" aria-label="...">
    <div id="@PlaneId" class="plane pinned"></div>
    <div class="controls">
        <MatrixBox Lang="Lang" Value="_matrix" ValueChanged="Set" Within="Reach" />
        <div>
            <Slider Lang="Lang" Label="..." Colour="Colour.Second" Min="Reach.XMin" Max="Reach.XMax" Step="0.05" Format="0.00"
                    Value="_matrix.Second.X" ValueChanged="Slide" />
            <div class="presets">
                <button type="button" @onclick="ShowTheWay">...</button>
                <button type="button" class="quiet" @onclick="() => Set(Matrix2D.Resting)">...</button>
            </div>
        </div>
    </div>
    <p class="reading" role="status" style="--lines-narrow: 3">
        <DemoLoading Lang="Lang" IsReady="_isReady"><L Lang="Lang"><En>...</En><De>...</De></L></DemoLoading>
    </p>
</fieldset>
```

```csharp
private static readonly Area Reach = new(-3, -2.5, 3, 2.5); // the same for rings, fields and slider

_first = _plane.AddHandle("...", _matrix.First, Colour.First, Track.Free(0.01, Reach), place => Set(_matrix with { First = place }));

private void Set(Matrix2D matrix)
{
    _motion?.Stop();
    _matrix = matrix;
    Draw(matrix);
    StateHasChanged(); // a handle does not do that by itself
}
```

In the page: `<Demo Lang="Lang"><MovingDemo Lang="Lang" @rendermode="InteractiveWebAssembly" /></Demo>`

- `pinned` keeps the plane in view on a phone while the controls below it are used. Leave it out if everything fits into 375 x 553 px anyway
- `--lines` and `--lines-narrow` say how many lines the longest sentence needs, above and below 45rem. Then the experiment never changes its height
- The sentence stands in `DemoLoading` from the beginning, invisible. It must not need anything that is only known when the experiment is ready

## Writing numbers

| Call | English | German |
|------|---------|--------|
| `Write.Number(lang, -1.5)` | −1.5 | −1,5 |
| `Write.Place(lang, arrow)` | (2, 3) | (2 \| 3) |
| `Write.Way(lang, arrow)` | 2 to the right, 1 up | 2 nach rechts, 1 nach oben |
| `Write.Sum(lang, 2, -1)` | 2 + (−1) = 1 | 2 + (−1) = 1 |
| `Write.Products(lang, (2, 3), (1, 4))` | 2 · 3 + 1 · 4 = 10 | 2 · 3 + 1 · 4 = 10 |
| `Write.Part(lang, -1)` | (−1), at the beginning −1 | the same |
| `Write.Fixed(lang, 1.5, "0.00")` | 1.50 | 1,50 |

- At most two decimals, a real minus sign, never "-0"
- **"≈" instead of "=" if something was rounded**, so 0.33 · 3 ≈ 1. Whoever checks a sum with the numbers on the page never finds a mistake
- Everything that writes a number uses this, also the start page and `Track.Describe`

## The controls

| Control | What it does |
|---------|--------------|
| `<MatrixBox Lang Value />` | To read. A screen reader hears "first arrow: 2 to the right, 1 up" |
| `<MatrixBox Lang @bind-Value Within />` | To change. `Within` is an `Area`, as for `Track.Free`. `First` and `Second` are the words above the columns, `Label` is needed if there are several boxes |
| `<ColumnBox Lang Word Colour Value />` | The same for one arrow, also with `@bind-Value` |
| `<Slider ... />` | As in the Fractals project. Its colour is that of what it changes |
| `<RunButton Lang IsRunning Toggle />` | Play and stop |
| `Portions`, `Turn` | Divide long calculations, for chapter 12 and the lab. `Turn.LoadAsync` first, or a hidden tab gets on only once per second |

- The boxes belong on the board. On white paper, their yellow would be too pale to read
- Several boxes side by side: `align-items: start`. The ones that can be changed have a line for messages below them
- A matrix in a formula: `<mtable class="matrix">` between two `<mo>` brackets puts its numbers in the middle. All other tables in formulas stay on the left, for calculations in several lines. **This was the open question from 01-02**
- What is not a number is said in words below the box, and the last number goes on counting. A lone "-" is no mistake. Typed numbers are rounded to two decimals, or field and plane would not say the same

## Self-check and probe

```
node tools/probe/probe.mjs http://localhost:5495/LinearAlgebra/en/check
```

| Check | What it finds |
|-------|---------------|
| `numbers` | Missing language data, wrong separators |
| `plane` | `Plane.IsDrawn()`: arrows, F, parallelogram and grid are on the canvas |
| `grid` | `GridPlaces` calculates 13 places that must have a line and 5 that must have none, and `Plane.HasMovedGridAt` looks there in the pixels. The matrix (2, −1 / 1, 1.5) is not symmetric, otherwise mixed up rows and columns would look right |
| `way-back` | A matrix times its inverse |
| `speed` | Two matrices of 200 x 200. This Mac needs 22 ms, the limit is 250 |
| `version` | Server and client come from the same build |

On a chapter page, the probe waits until every experiment is ready. It also fails for a request to another server, a missing file and every error in the browser. No link leads to the page, and search engines stay out.

## Times

One change with everything that follows: C#, Blazor and drawing. 150 changes each, load average 2.6 to 2.8, on battery. The work of the graphics card afterwards is not included.

| | Middle | Worst | Asked for |
|---|---|---|---|
| Normal: ring / slider / field | 1.4 to 1.5 / 1.3 to 1.4 / 1.4 ms | 10.5 / 7.6 / 4.0 ms | 16 ms |
| Four times slower | 3.8 to 4.2 / 3.6 to 3.7 / 3.2 to 3.4 ms | 20.4 / 23.5 / 10.4 ms | 50 ms |

An earlier run with a load of 4 to 5 had 36.5 ms as its worst value, four times slower.

## Files Created/Modified
- `src/LinearAlgebra.Web.Client/Controls/` - `Write.cs`, `NumberEntry.cs` (what a typed text is), `NumberField`, `Columns`, `MatrixBox`, `ColumnBox`, `Slider`, `RunButton`
- `src/LinearAlgebra.Web.Client/Demos/` - `TwoArrows`, `SelfCheck`, `GridPlaces.cs`, `Speed.cs`, `DemoLoading`, `Portions.cs`
- `src/LinearAlgebra.Web.Client/Interop/` - `Turn.cs`; `Plane.HasMovedGridAt`; `Track.Describe` uses `Write.Way`
- `src/LinearAlgebra.Web/` - `Check.razor`, `turn.js`, `plane.js`, `app.css`, `MovedPlane.razor` (writes its numbers with `Write`)
- `tools/probe/probe.mjs`
- `tests/LinearAlgebra.Web.Tests/` - `WriteTests`, `MatrixBoxTests`, `GridPlacesTests`, `PortionsTests`, two tests in `ShellTests`, and `LiveRenderer.cs`, which sends key input to a component without a browser

## Decisions Made
- The experiment of the self-check is a component of its own, `TwoArrows`, so that chapter 4 can begin with a copy
- The brackets look like those on the start page
- "Show the way" moves only the picture. The numbers are those of the end all the time

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A German place broke into two lines**
- **Found during:** Task 2 (screenshot at 320 px)
- **Issue:** Browsers begin a new line after "|", even before a space that forbids it. "(2 |" stood at the end of one line and "1)" on the next
- **Fix:** An invisible word joiner (U+2060) after the bar. Tests that compare such texts have to know that
- **Verification:** 116 widths from 90 to 900 px, both languages. The build before failed there
- **Commit:** this plan's commit

**2. [Rule 1 - Bug] The experiment got lower by 31 px when it was ready, at 320 px**
- **Found during:** Task 2
- **Issue:** "The experiment is loading" needs three lines there, the sentence after it only two. Every later experiment would have had this
- **Fix:** Below 22rem, `.reading` always has room for three lines
- **Commit:** this plan's commit

**3. [Rule 1 - Bug] Matrices in formulas were on the left in Chrome**
- **Found during:** Task 1
- **Issue:** Chrome does not look at `text-align` in the cells of a formula
- **Fix:** `justify-items` as well
- **Commit:** this plan's commit

**4. [Rule 1 - Bug] The slider could say "−0.00"**
- **Found during:** Task 2
- **Issue:** The slider, taken from the Fractals project, does not write its number with `Write`. A ring can bring it to a tiny negative number. The Fractals project probably has the same fault; nothing was changed there
- **Fix:** `Write.Fixed`, with four test cases. Two of them fail with the old slider
- **Commit:** this plan's commit

**5. [Rule 2 - Missing Critical] Typing was tested by nothing in the repository**
- **Found during:** planted faults
- **Issue:** Exchanged columns or a missing message would only have been found by scripts outside of it
- **Fix:** `LiveRenderer` and six more tests
- **Commit:** this plan's commit

More files than planned: `NumberEntry`, `NumberField` and `Columns`, so that both boxes share everything.

### Deferred Enhancements

None.

---

**Total deviations:** 5 auto-fixed (4 bugs, 1 missing critical), 0 deferred
**Impact on plan:** None on structure or scope.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test -c Release` | 328 passed (65 library, 263 web), 0 failed |
| Probe, published build in Production, both languages at the same time | Passed, 1.9 and 1.7 s, 52 requests each |
| "-1,5", "-1.5" and "−1,5" letter by letter, German and English page | The ring follows from "-1" on, the cursor stays at the end, afterwards the field says −1,5 or −1.5 |
| Tab | Both rings, first column, second column, slider, buttons |
| Dragging while a field is in use | The other numbers follow, the field and its focus stay |
| 375 x 553 and 320 x 553 px | The plane is completely visible at all 7 controls and covers none, nothing scrolls sideways |
| Height while loading, and with the longest sentence and message | Never changes, at 1280, 375 and 320 px |
| Reduced motion | "Show the way" is one single step |
| Leaving the page at 12 moments during the test | No error |
| Screenshots at 1280, 375 and 320 px, both languages, light and dark | All twelve looked at, nothing sticks out. The controls below the plane were looked at closely in six of them |
| Start page | The same as in the last commit, byte by byte, in 8 screenshots |
| `ColumnBox`, `RunButton`, `Portions`, `Turn`, a matrix in a formula | Work on a throwaway page, which is not in the commit. No page of the site uses them yet |

### Planted faults

33 faults, one at a time, each in a copy with its own published build. The unchanged copy passed in every round. Small fixes were still made between the rounds.

| Found by | Faults |
|----------|--------|
| The probe, in both languages | Rows and columns mixed up in C#, and in JavaScript; grid upside down, mirrored, missing, with too many lines; experiment never ready; request to another server; 404; far too slow; server and browser from different builds; wrong inverse |
| `dotnet test` | All 6 for typing (one of them also by the probe in German, one in both languages), all 3 for the matrix box, all 4 for writing, "−0.00" beside the slider |
| **Only my browser scripts, which are not in the repository** | Rings mixed up in `TwoArrows`; slider changes the wrong number; plane not pinned; no room for the message; too little room for the sentence on a phone |
| Nothing, because nothing changes in this experiment | `DemoLoading` without its invisible sentence, and `.reading` without its three lines below 22rem: each makes up for the other here. With a short sentence, the second one is needed: 62 instead of 94 px at 320 px |

## Issues Encountered
- **A planted fault has to be checked itself.** One of mine changed nothing that can be seen, and two did not compile, so that they proved nothing. All three were repeated
- **Nothing in the repository tries the rings and the slider of an experiment, or its layout on a phone.** The probe only sees that an experiment gets ready. Try the rings, fields, slider and buttons of every new experiment in a browser, also at 375 px

## Next Phase Readiness
- Ready for 01-05. The probe is what its script needs. `scripts/publish.sh` should run it in both languages
- Chapter 1 can be written with existing parts
- Not tested: Firefox, Safari, Windows, a real phone (above all: is there a minus sign on its keyboard?), a real screen reader. Without JavaScript, the self-check page says "running" for ever; its text explains that

---
*Phase: 01-foundation*
*Completed: 2026-12-28*
