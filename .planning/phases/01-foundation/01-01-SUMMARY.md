# Phase 1 Plan 01: Library for Arrows, Matrices and Solving Summary

**`LinearAlgebra.Core` without packages: arrows, 2 x 2 matrices that know every place on the way from the resting plane, one rule for "flat", matrices of any size, and elimination that records each step; 52 NUnit tests pass in about 3 seconds**

## Accomplishments
- All numbers of the plan and of 01-FINDINGS are confirmed by tests, among them 17,441 flat matrices with tenths, of which 1,440 have a determinant that is not 0 in doubles. `IsFlat` is right for all 2.8 million
- A plane on the turning way is never flat, unless it is flipped, and then exactly once: tested for all matrices with halves from -3 to 3
- `Elimination` and `Matrix2D.IsFlat` agree on 194,481 matrices about whether there is one solution
- Eight equations for four corners of a photo of 1600 x 1200 are solved, although their numbers reach from 1 to 2 million

## The public parts

| Part | Use it for |
|------|------------|
| `Vector2D(X, Y)` | An arrow: `+`, `-`, `2 * a`, `Length`, `Dot`, `Vector2D.At(degrees, length)` |
| `.Direction` | 0 to less than 360 degrees, never -0. **Null for the arrow without length**, so the text needs a sentence for it |
| `.ShadowOn(other)` | The shadow on the line of another arrow. Null if that one has no length |
| `Matrix2D(First, Second)` | A matrix from its columns: where the two unit arrows go. `Matrix2D.FromRows(a, b, c, d)` as written on paper. `Resting` changes nothing |
| `matrix * arrow`, `then * first` | Where an arrow goes; two movements, the right one first |
| `Turn`, `Stretch`, `Slant`, `Mirror`, `Shadow` | Named movements, angles in degrees. Exact for quarter turns, for mirrors and shadows also at 45° |
| `.Determinant`, `.IsFlat`, `.TryInvert(out back)` | Never compare the determinant with 0, always ask `IsFlat` |
| `.TurningWay(share)` | The plane on its way, for turns and for free matrices. Takes the shorter way around, a half turn goes to the left |
| `.StraightWay(share)` | The same for slanting and stretching |
| `Matrix` | Any size, never changes: `new Matrix(new double[,] { { 1, 2 }, { 3, 4 } })`, `then * first`, `Apply(numbers)`, `Transpose`, `Row(i)`, `ToArray` |
| `Elimination.Solve(matrix, rightSide)` | `Kind` (`One`, `None`, `Endless`), `Values`, `FreeUnknowns`, `Steps` |
| `SwapStep`, `SubtractStep`, `DivideStep` | One step each, with all equations `After` it, the right side as the last column. Rows count from 0 |

- **The second movement of two** (chapter 5) is animated as `then.TurningWay(share) * first`
- **A turn by 270° to the left** needs `Matrix2D.Turn(share * 270)`. `TurningWay` only knows the matrix, and that is the same as 90° to the right
- **Without a solution, the steps end** with the stairs. The last rows say "0 = something"

## Files Created/Modified
- `LinearAlgebraForBeginners.slnx`, `global.json`, `Directory.Build.props`, `.gitignore` - Solution and build settings, as in the Fractals project, version 0.1.0
- `src/LinearAlgebra.Core/` - `Vector2D.cs`, `Matrix2D.cs`, `Matrix.cs`, `Elimination.cs`
- `tests/LinearAlgebra.Core.Tests/` - `Vector2DTests.cs`, `Matrix2DTests.cs`, `MatrixTests.cs`, `EliminationTests.cs`

## Decisions Made
- Direction and shadow are null where there is none, instead of 0. The compiler then asks every experiment what it wants to say
- Elimination first makes stairs from top to bottom, then goes up again. This is what schools teach, and fractions appear late
- It always takes the largest number of a column, because small ones make rounding errors large. So it sometimes swaps rows where a person would not. Chapter 8 has to say why, or choose examples in which it does not happen
- What rounding leaves is set to exactly 0 in every step, so that no chapter shows "0 = 0.0000000000000004"
- Numbers in front of the unknowns and the right side have a tolerance each: they can be of very different size

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing Critical] Infinite numbers and "not a number" are refused**
- **Found during:** Task 3
- **Issue:** Every comparison with "not a number" is false, so it would have counted as 0, and the answer would have been "endlessly many solutions"
- **Fix:** An exception that names the value
- **Files modified:** src/LinearAlgebra.Core/Elimination.cs
- **Verification:** A test
- **Commit:** this plan's commit

### Different from the plan
- The plan was carried out in the main conversation and not by a subagent

### Deferred Enhancements

None.

---

**Total deviations:** 1 auto-fixed (1 missing critical), 0 deferred
**Impact on plan:** None on structure or scope.

## Verification

| Check | Result |
|-------|--------|
| `dotnet --version` in the folder | 10.0.405 |
| `dotnet build -c Release`, from scratch | 0 warnings, 0 errors |
| `dotnet test` | 52 passed, 0 failed, 2 to 3 seconds |
| `PackageReference` in `LinearAlgebra.Core.csproj` | none |
| XML comment on every public part | none missing (one-off build with `GenerateDocumentationFile`) |

33 copies of the code with one deliberate fault each were tested, among them the four from the plan: columns and rows mixed up (4 tests fail), order of a product reversed (3), tolerance removed (5), pivot not searched (1). 32 were caught at once. "-0" in an inverse was not, because in the example of the test two minus signs cancelled each other. The test now has four examples and catches it.

## Issues Encountered
- `.gitignore` is itself ignored by the owner's `~/.gitignore_global`. Added once with `git add -f`, as in the sibling projects
- This Mac writes numbers with a comma. Text made from numbers in tests needs `CultureInfo.InvariantCulture`

## Next Phase Readiness
- Ready for 01-02: the web project can calculate the picture of the start page with `Matrix2D`
- `Matrix * Matrix` has not been measured in the browser. 01-04 does that for the self-check page

---
*Phase: 01-foundation*
*Completed: 2026-12-27*
