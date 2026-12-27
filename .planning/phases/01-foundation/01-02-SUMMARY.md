# Phase 1 Plan 02: Bilingual Web Shell Summary

**ASP.NET Core 10 host with a Blazor WebAssembly client under `/LinearAlgebra`, taken over from the Fractals project, with a blueprint as its board, a start page on which two arrows take a whole plane with them, all thirteen chapters announced in English and German, and 111 tests**

## Accomplishments
- The published app works at `/LinearAlgebra` in Production and at the root in Development (port 5255). All 15 addresses that the pages load (styles, scripts, import map) answer 200, and nothing comes from another server
- Every page has an address per language. A missing German text stops the build with RZ2012, and a test finds texts that are the same in both languages
- The start page shows the idea of the whole course: a grid at rest with a house on it, the matrix, and the same grid where the matrix has taken it. The two unit arrows have the colours of the two columns. Calculated on the server with `Matrix2D`, no WebAssembly
- A throwaway copy with two published chapters, a word in the glossary and a WebAssembly part showed what the empty shell cannot show: start button, previous and next, a glossary link that opens the fold, closing the menu with Escape, and `Matrix2D` calculating in the browser with German numbers

## How to write a page

```razor
@page "/{LangCode:regex(^(en|de)$)}/arrows"
@inherits LocalizedPage

<PageHead Lang="Lang" Title="@Lang.Pick("Arrows", "Pfeile")" Description="@Lang.Pick("...", "...")" />
<h1>@Lang.Pick("Arrows", "Pfeile")</h1>
<p><L Lang="Lang"><En>...</En><De>...</De></L></p>
<Demo Lang="Lang"><WalkDemo Lang="Lang" @rendermode="InteractiveWebAssembly" /></Demo>
<Fold Title="@Lang.Pick("Formula", "Formel")">...</Fold>
<ChapterPager Lang="Lang" Slug="arrows" />
```

- `Lang.Format(0.5, "0.0")` for every number, `Lang.Count` for whole ones, `Lang.Rough` and `Lang.Duration` for measured ones. Only `Format` is used so far, the others wait for the self-check page (01-04)
- Direct children of the page are as wide as the text; `wide` uses the full column, `full` the whole window
- A chapter goes online with `IsPublished: true` in `Chapters.cs`. Chapter 1 brings the button "Start with chapter 1" with it, the lab the link next to it
- The first entry in `Glossary.All` switches on all links to the glossary
- With the first demo, add `@using LinearAlgebra.Web.Client.Demos` to `Components/_Imports.razor`
- The tests expect of every published chapter: a demo as `<fieldset data-demo data-ready disabled>`, three questions in `<ol class="questions">`, a closed formula, and "In short" / "Kurz gesagt" at the end

## The colours

| | Colour | Contrast on the board, light / dark scheme |
|---|---|---|
| `--first` yellow: first unit arrow, first column | `#ffc62a` | 9.0 / 8.2 |
| `--second` red: second unit arrow, second column | `#ff6976` | 5.1 / 4.6 |
| `--result` turquoise: what comes out | `#2fcbf0` | 7.4 / 6.7 |
| `--chalk`: the arrow of the visitor | `#f6f8fd` | 13.3 / 12.1 |

Smallest distance of any two (OKLab x 100, asked for: 15):

| Normal vision | No red | No green | No blue |
|---|---|---|---|
| 21.3 | 16.5 | 16.9 | 17.1 |

- Calculated with the model of Machado and others (2009). With a second model (Viénot, Brettel) the smallest distance is 15.3
- The board is `#112a54` in the light scheme and `#16315d` in the dark one. On a lighter blue (`#1d3f7c`), the search found four colours that are far enough apart, but none of the sets had four clear names
- `--board-grid` is the grid at rest, `--board-grid-moved` the moved one. 01-03 can use both
- `ColourTests` reads `app.css` and calculates all of this again, so nobody can change a colour by mistake

## What differs from the Fractals shell

| | Fractals | Here |
|---|---|---|
| Board | slate | blueprint: deep blue with fine pale lines |
| Links, marks | deep blue, amber | blue, the red of a correcting pencil |
| First screen | text left, picture right | heading and text side by side, below them the grid from one side of the window to the other |
| Name in the header | always the same | "Linear Algebra" / "Lineare Algebra" up to 480 px, with "for Beginners" / "für Einsteiger" above that |
| `Lang` | with `Times`, `Large`, hours and days | without |
| Styles for controls, planes and finds | in `app.css` | left out until 01-03 and 01-04 bring what they need |
| Self-check page | yes | 01-04 |
| Development port | 5245 | 5255 |

## Files Created/Modified
- `src/LinearAlgebra.Web/` - Host: `Program.cs`, `SiteOptions.cs`, settings, `Components/` (frame, layout, pages, `Demo`, `Fold`, `ChapterPager`, `ChapterLink`, `PageHead`, `MovedPlane`), `Content/` (`Chapters.cs`, `Glossary.cs`), `Localization/`, `wwwroot/` (`app.css`, `favicon.svg`, `menu.js`, `fold.js`)
- `src/LinearAlgebra.Web.Client/` - Client: `Lang.cs`, `L.razor`, `AppVersion.cs`
- `tests/LinearAlgebra.Web.Tests/` - `ShellTests.cs`, `ColourTests.cs`
- `LinearAlgebraForBeginners.slnx` - Three new projects

## Decisions Made
- The figure on the start page is a house and not an F: it stands on the two arrows, one along the floor, one at the wall, and everybody sees that it leans. The chapters can still use the F of 01-03
- The matrix is (1.5, -0.5 / 0.5, 1). Larger whole numbers were tried, and the house could not be recognised any more
- The right-hand picture starts at rest and moves once to its place, 1.6 seconds, and not at all for visitors who prefer reduced motion. The plan asked for a still picture; it is one afterwards, and the movement is the message
- The sentence below the picture is made from the matrix, and a test compares matrix, drawing and sentence
- The headings of parts 3 and 4 are "Going further" / "Und noch weiter" and "Your own pictures" / "Deine eigenen Bilder". "Weiter" alone reads like a button

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The picture did not fit medium and very wide windows**
- **Found during:** Task 3 (screenshots)
- **Issue:** At 768 px, the fading edge covered a part of the house. At 2560 px, both houses stood far outside the column of the text
- **Fix:** The edge is narrower in narrow pictures, and the houses stay beside the matrix
- **Files modified:** MovedPlane.razor.css
- **Verification:** Screenshots at 719, 721, 768, 1920 and 2560 px
- **Commit:** this plan's commit

**2. [Rule 2 - Missing Critical] The picture with colours forced by the visitor**
- **Found during:** Task 3
- **Issue:** Windows can replace all colours by a few strong ones. The board would have become white, with pale lines and white walls on it
- **Fix:** The picture keeps its own board and colours, as the planes of the Fractals project do
- **Files modified:** MovedPlane.razor.css
- **Verification:** Chrome with forced colours, light and dark
- **Commit:** this plan's commit

**3. [Rule 2 - Missing Critical] Tests for what nobody checked**
- **Found during:** Task 3
- **Issue:** No test noticed a wrong `PathBase`, wrong colours, or a technical word in the description of a chapter
- **Fix:** Three tests, and `ColourTests.cs`
- **Files modified:** ShellTests.cs, ColourTests.cs
- **Verification:** Planted faults, see below
- **Commit:** this plan's commit

### Not used from the skill

`aspnetcore-baseline` asks for health check endpoints and a default sign-in policy. As in the sibling projects, there is no database, no account and no load balancer, so both were left out.

### Deferred Enhancements

None.

---

**Total deviations:** 3 auto-fixed (1 bug, 2 missing critical), 0 deferred
**Impact on plan:** None on structure or scope.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 163 passed (52 library, 111 web), 0 failed |
| Published app, Production, `/LinearAlgebra/` | 302 to `/LinearAlgebra/de` with `Vary: Accept-Language`, then 200, `<base href="/LinearAlgebra/" />`, all 15 addresses 200 |
| `PathBase=/LinearAlgebra/` | Stops: "PathBase must be empty or look like "/LinearAlgebra", without a slash at the end" |
| Development | Runs at the root on port 5255 |
| One `<De>` removed (in a copy) | Build fails with RZ2012 |
| Package | `icudt_EFIGS` is the only culture data, no Development settings |
| Start page at 1280, 375 and 320 px, both languages, light and dark | No horizontal scrolling and nothing outside the window: measured for all twelve. Looked at: most of them, not every one |
| The movement | Begins exactly at rest, ends exactly at the matrix, never flat in between; with reduced motion there is none |
| Next to the start pages of the two siblings | Same frame, another board, another first screen |
| `grep -riE "fractal\|fourier\|mandelbrot" src tests` | nothing |
| Fourier project | `git status` unchanged |
| Fractals project | only read, from its commit c598005. Another session was working there, so its status says nothing |

38 copies with one deliberate fault each were tested, and an unchanged copy, which passed. All 38 were caught:

| Fault | Failing tests |
|-------|---------------|
| Language switch with a leading slash, without a full page load | 11, 5 |
| `Vary` missing, redirect without the base path | 9, 10 |
| Base address without the slash, settings not checked at startup | 3, 2 |
| Language constraint removed, capital letters rejected | 1, 1 |
| Stylesheet from another server, menu script missing | 4, 4 |
| Unpublished chapters linked in the menu, on the start page | 6, 4 |
| Empty glossary linked, no page for unknown addresses | 4, 8 |
| A sentence forgotten in German, a description in English | 1, 1 |
| Preview in the wrong language | 4 |
| Chapter lost, chapter in the wrong part | 1, 1 |
| "Easy" on the start page, a technical word in a description | 1, 1 |
| Rows and columns of the matrix mixed up | 3 |
| Picture upside down, grid does not move, grid moved by rows, house does not move, colours swapped, frame too small | 2 each |
| Wrong word for a direction, arrows named the wrong way round, movement starts elsewhere | 1 each |
| Red too close to yellow, chalk too close to yellow, board too light, soft ink too pale | 8, 6, 1, 1 |
| Hyphen instead of a minus sign, comma and point swapped | 1, 12 |
| Start page needs WebAssembly | 3 |

## Issues Encountered
- **`dotnet` chooses the SDK by the folder it is started in, not by the project.** Started elsewhere, it does not see `global.json` and takes SDK 11. That happened once during the tests: two generations of files were mixed in `obj`, and `blazor.web.js` answered with status 500, although the build had reported nothing. After deleting `bin` and `obj`, everything was right. The publish script of 01-05 has to change into the repository first, start with empty `obj` folders, and should compare the lengths in `LinearAlgebraForBeginners.staticwebassets.endpoints.json` with the files
- Framework files and scoped styles are only served from a published build in Production. The tests cannot check them

## Next Phase Readiness
- Ready for 01-03: colours are CSS variables, demos go into `<Demo>`
- `app.css` puts the cells of tables in formulas on the left, for calculations in several lines. The columns of a matrix need the middle; 01-04 has to decide that
- The start page has 22,000 characters, compressed 7 KB. The app does not compress pages itself. Whether the server does is to be seen in 01-05
- Only looked at in Chrome on this Mac, phones only emulated. Firefox, Safari, Windows, a screen reader and a real phone follow in 06-01
- The owner has not read the texts yet

---
*Phase: 01-foundation*
*Completed: 2026-12-27*
