# Phase 1 Plan 03: The Plane that a Matrix Moves Summary

**`Plane`, `Track` and `Motion` from the Fractals project, now with a grid that follows two dragged arrows, lines without ends and the letter F; for 220 matrices, every crossing is at most 1.2 pixels off, a move usually takes less than 3 ms, and there are 78 new tests (241 in all)**

## Accomplishments
- Two arrows are dragged by mouse, finger or keys, and the whole grid follows in the same frame. Two fingers can hold both arrows at once
- The moved grid was read back from the pixels for 220 matrices in four window sizes and compared with `Matrix2D`: turned, mirrored, slanted, free, nearly flat, flat, shrunk to a tenth, enlarged five times. No line is missing, and no corner stays empty
- A flat matrix leaves one line, the one of zeros a dot. Shortly before, lines from far outside become paler, so one sees how the plane closes up
- The scrolling that the Fractals project could not explain has a very likely cause, and it is fixed here (see Issues Encountered)

## How to add a demo

This was tried out on the throwaway page. Put it into a page with `<Demo Lang="Lang"><MovingDemo Lang="Lang" @rendermode="InteractiveWebAssembly" /></Demo>`.

```razor
@implements IDisposable
@inject NavigationManager Navigation

<fieldset class="experiment" data-demo="moving" data-ready="@(_isReady ? "true" : "false")" disabled="@(!_isReady)" aria-label="@Lang.Pick("Experiment: ...", "Experiment: ...")">
    <div id="@PlaneId" class="plane"></div>
    <button type="button" @onclick="TurnAround">@Lang.Pick("Half turn", "Halbe Drehung")</button>
</fieldset>

@code {
    private const string PlaneId = "moving-plane";

    private Matrix2D _matrix = Matrix2D.FromRows(1.5, -0.5, 0.5, 1);
    private Plane? _plane;
    private Motion? _motion;
    private Handle? _first, _second;
    private bool _isReady;

    [Parameter, EditorRequired]
    public Lang Lang { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) { return; }
        _motion = await Motion.CreateAsync(Navigation);
        _plane = await Plane.CreateAsync(Navigation, PlaneId, new PlaneOptions(Lang, new Area(-4, -3, 4, 3), Lang.Pick("...", "...")));
        Show(_matrix);
        _first = _plane.AddHandle(Lang.Pick("first arrow", "erster Pfeil"), _matrix.First, Colour.First, Track.Free(snap: 0.01), place => Drag(_matrix with { First = place }));
        _second = _plane.AddHandle(Lang.Pick("second arrow", "zweiter Pfeil"), _matrix.Second, Colour.Second, Track.Free(snap: 0.01), place => Drag(_matrix with { Second = place }));
        _isReady = true;
        StateHasChanged();
    }

    private void Drag(Matrix2D matrix)
    {
        _motion?.Stop();
        _matrix = matrix;
        Show(matrix);
        StateHasChanged();
    }

    private void TurnAround()
    {
        _matrix = Matrix2D.Turn(180); // first the numbers, then the way there
        _motion?.Run(1.6, share => Show(_matrix.TurningWay(share)));
    }

    private void Show(Matrix2D matrix)
    {
        if (_plane is null) { return; }
        _plane.DrawMovedGrid("grid", matrix);
        _plane.DrawShape("area", [Vector2D.Zero, matrix.First, matrix.First + matrix.Second, matrix.Second], Colour.Result);
        _plane.DrawShape("figure", Figure.Moved(matrix, Figure.F), Colour.Chalk);
        NamedArrow.Draw(_plane, new("a", matrix.First, Colour.First), new("b", matrix.Second, Colour.Second));
        _first?.MoveTo(matrix.First); // both, because a drag may have stopped a movement halfway
        _second?.MoveTo(matrix.Second);
    }

    public void Dispose()
    {
        _motion?.Dispose();
        _plane?.Dispose();
    }
}
```

## What `Plane` can do

Everything has a name. Drawing the same name again replaces it, and it keeps its layer. What was drawn first lies at the bottom, but a moved grid always lies directly on the resting one, and names lie above all drawings.

| Call | What it does |
|------|--------------|
| `Plane.CreateAsync(navigation, id, new PlaneOptions(lang, area, description, grid))` | Fills `<div id class="plane">` **inside an element with the class `experiment`**. `area` can always be seen, usually there is more on two sides. `grid` is `Grid.Plane` (default) or `Grid.None` |
| `DrawMovedGrid(name, matrix)` | The grid where the matrix takes it. The resting grid becomes paler |
| `DrawLine(name, through, direction, colour)` | A line without ends. The length of `direction` does not matter; without a length there is only a dot |
| `DrawArrow(name, from, to, colour, label, isFaint, isLabelBeside)` | Faint is thin and dashed. The label is left out if the point cannot be seen |
| `DrawShape(name, corners, colour)` | Outline and pale filling: `Figure.Moved(matrix, Figure.F)`, or the parallelogram of two arrows |
| `DrawPath(name, points, colour, style, thickness)` | From point to point: `PathStyle.Line`, `Dots` or `LineAndDots` |
| `DrawAngle(name, centre, from, to, colour, label, radius)` | An arc with a point, **in degrees**. `to` larger than `from` is a turn to the left. `radius` is in pixels |
| `DrawLabel(name, place, label, colour, hasDot)` | A dot with a name, or only the name |
| `DrawGoal(name, place, label, isReached)` | A ring, filled when the visitor is there |
| `AddHandle(name, place, colour, track, moved, describe)` | Only a ring to drag: draw the arrow yourself, also in `moved`. `name` is what a screen reader says. Returns a `Handle` with `Place` and `MoveTo`, which does not call `moved` |
| `Remove(name)`, `Show(area)`, `ShowGrid(grid)`, `ShowUnitCircle(isShown)`, `Visible` | `Show` does not bring back a handle that is outside afterwards |
| `IsDrawn()` | True if everything is on the canvas, in its colour and at its place. For the self-check page |

`NamedArrow.Draw(plane, arrows)` draws one group of arrows from 0, with names that do not cover each other: "a = b" at one place, the shorter arrow on top. Once per plane, and always with the same number of arrows. It uses the names "arrow 0", "arrow 1" and so on.

## What `Track` can do

| Track | The pointer | One arrow key |
|-------|-------------|---------------|
| `Track.Free(snap, within)` | Anywhere that can be seen, or only `within` an area | 0.1 to the side or up, or one `snap` if that is larger |
| `Track.Circle(centre, radius, snapInDegrees)` | Only its direction counts | 1°, or one snap. Right and up turn to the left |
| `Track.Line(from, to, snap)` | The nearest place between the ends | 0.1 along the line, or one snap |
| `Track.Among(places)` | The nearest of the places | The next one in the list |

- With Shift ten steps. Page Up and Page Down ten steps up and down, End and Home ten steps to the right and left
- **Use `snap: 0.01` for arrows that make a matrix.** Then the numbers in the text are exact, the visitor can check a sum, and `IsFlat` finds the flat ones. With `snap: 0.5` it is easy to make a flat one by hand
- `Track.Describe(lang, place)` says "2 to the right, 1 up" / "2 nach rechts, 1 nach oben", on a circle "56°"

`Motion`: `Run(seconds, share => ...)` goes from 0 to exactly 1, gently at both ends. `Stop` gives up where it is, `Finish` jumps to the end. With reduced motion, or on a hidden page, there is one single step to the end. `Matrix2D.TurningWay(share)` and `StraightWay(share)` say what lies between.

`Colour`: `First`, `Second`, `Result`, `Chalk`, `ChalkSoft`.

## The moved grid

- C# sends the four numbers and whether the matrix is flat (`IsFlat`). JavaScript only calculates where a line enters and leaves the picture
- Lines closer than 6 pixels: only every 2nd, 5th, 10th, 20th, 50th and so on is drawn. The plan stopped at 10, but nearly flat matrices need more
- Lines through 0 are 2 pixels wide, the others 1.25. The line of a flat matrix has 3
- What was more than twice as far away as the edge before the movement is paler, down to 35 %

| Window | Crossings off, at most | Drawn beside a line, at most |
|---|---|---|
| 1280 px, one pixel per CSS pixel | 1.19 px (free matrices 0.38) | 1.04 px |
| 1280 px, two | 0.71 px (0.20) | 0.83 px |
| 768 px, one and a half | 0.55 px (0.26) | 0.91 px |
| 375 px, two | 0.60 px (0.38) | 0.75 px |

Asked for: 1.5. The larger numbers come from grids with level or upright lines. Those are put on whole pixels on purpose, up to half a pixel away, because they would be blurred otherwise. The rest is probably the reading: it is largest where the pixels are largest.

## Times

For one move: C# and drawing in the same frame, 200 moves each, load average 3.9 to 6.3 on 10 cores. What the graphics card does afterwards is not included.

| | Middle | Worst | Asked for |
|---|---|---|---|
| Normal, 1280 px and 375 px | 0.6 to 2.7 ms | 8.9 ms | 8 / 16 ms |
| Four times slower | 1.2 to 3.0 ms | 16.3 ms | 50 ms |

Chrome's slowdown is not reliable for work this short: with the graphics card, some middle values are lower than without it. A real phone has not been measured.

## Files Created/Modified
- `src/LinearAlgebra.Web/wwwroot/js/` - `plane.js` adapted, `scale.js` and `motion.js` unchanged from commit c598005
- `src/LinearAlgebra.Web.Client/Interop/` - `Plane.cs`, `Track.cs`, `Motion.cs`, `Colour.cs`, `JsModules.cs`
- `src/LinearAlgebra.Web.Client/Demos/NamedArrow.cs` - Arrows with names that do not cover each other
- `src/LinearAlgebra.Core/Figure.cs` - The F, and `Moved`
- `src/LinearAlgebra.Web/wwwroot/app.css` - Styles for plane and rings
- `src/LinearAlgebra.Web.Client/_Imports.razor` - Two more namespaces
- `tests/` - `TrackTests.cs`, `InteropTests.cs`, `FigureTests.cs`

## Decisions Made
- The styles are for `.experiment .plane`, because the picture on the start page uses the class `plane`, too. That page looks the same as before, pixel by pixel
- `DrawAngle` takes degrees, like everything in `LinearAlgebra.Core`
- `IsFlat` of the tracks is now called `HasTwoDirections`. "Flat" has another meaning in this course
- The F stands a little away from both arrows. Otherwise they would cover its left side

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A ring stood at its old place until the next frame**
- **Found during:** Task 1 (a finger dragged a ring, and the page scrolled)
- **Issue:** Whoever touched a ring right after it was moved, or right after loading, touched the empty board
- **Fix:** `moveHandle` puts it in place at once
- **Files modified:** plane.js
- **Verification:** See Issues Encountered
- **Commit:** this plan's commit

**2. [Rule 1 - Bug] Crossings up to 2.4 pixels off in slanted grids**
- **Found during:** Task 2 (reading the pixels)
- **Issue:** Level lines were put on whole pixels one by one. In a slanted grid, that moves a crossing by several pixels
- **Fix:** Each line by itself only if all are level or upright. Otherwise 0 goes to a whole pixel and takes all lines along
- **Files modified:** plane.js
- **Verification:** 220 matrices, four windows
- **Commit:** this plan's commit

**3. [Rule 1 - Bug] `IsDrawn` was false for a parallelogram**
- **Found during:** Task 2
- **Issue:** It looked at the first side only, and that is covered by the first arrow
- **Fix:** It looks at all sides
- **Files modified:** plane.js
- **Commit:** this plan's commit

**4. [Rule 2 - Missing Critical] What could not be seen well**
- **Found during:** Task 2 (screenshots)
- **Issue:** Slanted lines of one pixel were too pale. Names were too far from their arrows in wide windows, and covered each other when two arrows ended close together. A plane that became flat jumped from a full picture to a single line
- **Fix:** 1.25 pixels; names are placed in JavaScript, where the pixels are known; paler lines from far outside
- **Files modified:** plane.js, NamedArrow.cs
- **Commit:** this plan's commit

**5. [Rule 2 - Missing Critical] Tests for the border between C# and JavaScript**
- **Found during:** Task 2
- **Issue:** Nothing would have noticed two exchanged parameters. The compiler does not know the other side
- **Fix:** `InteropTests` compares names and order of the parameters of every imported function, and the colours with `app.css`. `FigureTests` checks the F
- **Files modified:** InteropTests.cs, FigureTests.cs
- **Commit:** this plan's commit

Also small: a `Track.Line` without a length and "-0" as a place are handled.

### Deferred Enhancements

None.

---

**Total deviations:** 5 auto-fixed (3 bugs, 2 missing critical), 0 deferred
**Impact on plan:** None on structure or scope.

## Verification

| Check | Result |
|-------|--------|
| `dotnet build -c Release --no-incremental` | 0 warnings, 0 errors |
| `dotnet test` | 241 passed (65 library, 176 web), 0 failed |
| Dragging, place in C# compared with the pointer | Mouse 0.00 px, finger 0.17 px. In a matrix with `snap: 0.01` 0.56 px, which is the snap |
| A finger beside the rings | Scrolls the page. On a ring it does not |
| Keys | Tab reaches every ring in order, every key moves it as in the table above |
| 20 times there and back, without loading the page again | As many canvases, observers, nodes and listeners as before |
| Leaving at 15 moments while it loads | No error |
| Half turn with `Motion` | Turns, the determinant stays 1.0000, ends exactly |
| Mirror image with `Motion` | Changes its sign exactly once |
| Reduced motion | Nothing moves by itself, a button makes one single step |
| Screenshots at 1280 and 375 px, light and dark | Resting grid, moved grid, F, parallelogram, arrows and names can be told apart. If the plane is nearly flat, the F is only a streak, as it has to be. Dark was looked at for two matrices, light for eleven |
| Switching between light and dark | All planes follow, also after 20 times there and back |
| A plane on a picture (`class="plane above"`) | Path and ring can be seen on white, yellow, turquoise and black. Everything beside the ring reaches the picture |
| Throwaway page | Not in the commit |

49 deliberate faults were planted in copies, one at a time, and all were caught. An unchanged copy passed. Two browser checks missed their fault at first and were improved: names on top of each other, and planes that stay after leaving.

| Found by | Faults |
|----------|--------|
| The tests of the repository (15) | Parameters in the wrong order, colours exchanged, F mirrored or a square, movement not gentle, all rules of the tracks, words for places, names and order of arrows |
| **Only the browser scripts (34)** | Rows and columns mixed up (in C# or in JavaScript), grid upside down, lines cut off too early, lines missing at two corners, too many lines, flat planes on the wrong line, determinant compared with 0, wrong pixel rounding, line strengths, filling, endless lines, angle in degrees, pointer upside down, ring late or jumping, names on top of each other, planes that stay after leaving, reduced motion, hidden page, `touch-action` |

**The browser scripts are not part of the repository.** Nobody will notice a mistake of the second kind until 01-04 brings the self-check page.

## Issues Encountered
- **"A finger scrolled the page instead of the ring"** (open in the Fractals project). It has nothing to do with a busy Mac by itself: a ring was only put in place in the next frame. A script that asks for its place before that touches the empty board, and there a finger scrolls the page. A busy Mac makes the gap longer. Before the fix, 10 of 12 drags right after a move and 7 of 12 right after loading scrolled the page. Afterwards none of 540 did, 390 of them with 14 processes keeping the Mac busy. It is not proven that this was the cause over there, too. The fix is one line in `moveHandle`
- **`dotnet` does not notice when an older file comes back.** After a planted fault, the right file was copied back with its old time, and the next build still contained the fault. Twelve results were wrong and were repeated. Whoever plants faults has to give the restored files a new time
- Chrome moves a canvas from the graphics card to the processor after a few `getImageData`. The edges of lines change a little then. Do not compare such pictures pixel by pixel

## Next Phase Readiness
- Ready for 01-04. For the self-check page:
  - `IsDrawn()` finds a grid that is upside down or incomplete. **It cannot find mixed up rows and columns**, because it only knows what C# has sent. Compare with a place that `Matrix2D` calculates, and take a matrix that is not symmetric
  - It is false if one thing covers another one completely, for example both arrows of the matrix of zeros
- The matrix box can use `Track.Describe` for its words
- Not tested: Firefox, Safari, Windows, a real phone, a real screen reader (only its names and values were read), a window that moves to a screen with another resolution (Chrome's emulation does not report that; the next drawing is sharp)

---
*Phase: 01-foundation*
*Completed: 2026-12-27*
