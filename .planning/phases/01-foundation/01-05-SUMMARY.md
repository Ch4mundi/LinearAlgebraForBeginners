# Phase 1 Plan 05: Publish Script Summary

**`scripts/publish.sh` tests, builds, zips and checks a self-contained win-x64 package in about 25 seconds, and opens its web files in a browser in both languages. The first package, 0.1.0, exists and could be installed**

## Accomplishments
- One command produces `publish/linear-algebra-win-x64` (131 MB, 508 files) and its zip (59 MB), with .NET 10.0.16 inside
- The names appear only when everything has worked. Before that, the script works in `publish/unfinished`, and it moves an older package to `publish/previous`, so that nobody takes it for the new one
- `--check <folder>` finds every planted fault, also in the zip beside the folder, and says in one sentence what is wrong
- `DEPLOY.txt` is part of every package: first installation, update, going back, check, and what to look at if it does not work

## Which commit the package shows

The first package was built from **`9294c0c`**, the commit with script and guide. The self-check page and `DEPLOY.txt` both say `0.1.0 (9294c0c)`. This summary comes in a second commit, because no commit can name itself. The script does not look at `.planning`, so a summary can be written after its package.

## Files Created/Modified
- `scripts/publish.sh` - Test, clean build, publish, zip, check, try in a browser. `--check <folder>` only checks
- `scripts/DEPLOY.template.txt` - Becomes `DEPLOY.txt`, with version, commit, date and runtime filled in

## What differs from the Fractals project

Both files come from its commit c598005. They have not been changed there since (looked at up to 281fd62), and the script of the Fourier project differs only in names. So there was no later correction to take over.

| | Fractals | Here |
|---|---|---|
| Length of the web files | not checked | compared with `LinearAlgebraForBeginners.staticwebassets.endpoints.json`. Also found: listed but missing, there but not listed |
| Zip | not checked | unpacked and compared with the folder, file by file |
| System | the .exe has to exist | the programs have to be for 64-bit Windows (x64) |
| Commit | `DEPLOY.txt` says it | it has to be the one inside the app and on the self-check page |
| Browser | by hand | part of the script, as 01-04 asked for |
| Not committed | `src` and two files | everything except `.planning`, and files in `src` that git ignores but the build would use |
| Running development server | not noticed | the script stops, names the process and leaves it alone |
| After an error | the old package stays where it was | it is in `publish/previous` |
| Update on the server | `app_offline.htm`, then delete and copy by hand | the pool is stopped, and the folders change their names. The old version stays as it is |

## Decisions Made
- **The commands of the guide are blocks that stop at the first error.** Pasted line by line, PowerShell goes on after an error, and the next line may then do harm
- **If an update fails, the version before runs again.** The block also refuses to work with a wrong folder, for example the one that contains all apps
- Bin and obj are deleted twice, before the tests and before the package. The tests run as Release, like the package

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing Critical] The script would have damaged a running development server**
- **Found during:** Task 1
- **Issue:** It deletes `bin` and `obj`
- **Fix:** It looks for programs that were started from the build folders, and stops with their names
- **Verification:** With `dotnet run` in a clone: refused, and the server still answered afterwards
- **Commit:** 9294c0c

**2. [Rule 2 - Missing Critical] An older package looked like the new one after an error**
- **Found during:** Task 1
- **Fix:** `publish/unfinished` and `publish/previous`, see above. Also after Ctrl+C
- **Commit:** 9294c0c

**3. [Rule 2 - Missing Critical] Unclear places in the guide**
- **Found during:** Task 1, reading it as somebody who does not know it
- **Issue:** Later sections used `$site` and `$folder`, which a new window does not know. Nothing said what to do if a block stops in the middle. A repeated update could have overwritten the backup
- **Fix:** Rewritten, with one part PREPARE for everything
- **Commit:** 9294c0c

More than planned, too: the browser test in the script, and the checks of zip, system and commit.

### Deferred Enhancements

None.

---

**Total deviations:** 3 auto-fixed (3 missing critical), 0 deferred
**Impact on plan:** None on structure or scope.

## Verification

| Check | Result |
|-------|--------|
| `scripts/publish.sh`, started from another folder | "Done", 328 tests passed (65 library, 263 web), 0 build warnings |
| Zip, unpacked into a new folder | 508 files, exactly those of the folder, no macOS files |
| Web files from the zip, served by a local build of the same commit in Production | Probe passed for `/en/check` and `/de/check`, both at the same time |
| Styles, scripts, `.wasm` | Arrive with Brotli, the right type, and may be kept for a year |
| `git status` after the run | `publish/` is ignored, folder and zip |
| The commands of the guide | Run with PowerShell 7 on this Mac, with stand-ins for the commands of IIS: 21 steps, also with mistakes and with files in use |

### Planted faults

48 faults, one at a time, each in a copy of the package. All were found. The unchanged package passed: with zip, without zip, and after Finder had left its files in it.

| Kind | Faults |
|------|--------|
| web.config | missing; hosting model wrong, or not there; starts another program; sets the Development environment |
| Settings | Development settings in the package; wrong base path, no base path; no appsettings.json |
| Web files | missing .br or .gz file; no compressed copy listed; `plane.js` and `blazor.web.js` one byte longer; a shorter style sheet; a file that is not listed; empty list, no list; no language data; no .wasm files; no `_framework`, no `wwwroot` |
| Programs | each of the needed files missing; debug symbols; old runtime; no runtime of its own; .exe or `coreclr.dll` for another processor; .exe is no program |
| Real packages for other systems | linux-x64, win-arm64, win-x86, and one that is not self-contained |
| `DEPLOY.txt` | missing; another commit; another version |
| Zip | a file missing, one too many, one with other content; cut off; made from another package; a file only in the folder |
| Folder | does not exist |

25 runs of the whole script that must not succeed, in clones. All ended with an exit code other than 0, and `publish/` contained only `previous`, with the older package in it:

| Stopped by | Faults |
|------------|--------|
| The first look at the source | a change that is not committed, in the source or in the guide; an untracked file, in `src`, at the root, and with git told to keep quiet about it; a `.csproj.user`, which git ignores; a development server that is running; the needed SDK is missing |
| Tests and build | a failing test, twice in a row; no tests at all; a build error, and one that only the Windows build has; a broken project file |
| Check of the package | Development settings that get into the package; an unknown placeholder in the guide |
| The browser | an error in `plane.js` that no test sees |
| The last look at the source | a file changed, or something committed, while the package was built |
| Me | Ctrl+C, end and closed window, each after 3 and after 14 seconds. No program was left behind |

## Issues Encountered
- **A planted fault has to be checked itself**, once more: two of mine changed nothing at first, and were repeated
- The mixture of two SDKs did not come back when I tried to provoke it with `dotnet publish`: the lengths were right each time. Publishing twice into the same folder with two SDKs did leave files that nobody lists, and the check found those
- Bash does not wait for a running program when it is told to stop. `dotnet` went on and wrote into `publish/unfinished` again. The script now waits for it

## What this cannot prove
- That the app starts under IIS. The Windows program does not run on this Mac, only its web files were tested
- That files with a fingerprint in their name arrive below an IIS sub-application. `/Fourier` and `/Fractals` still answered 404 on 2026-12-28. Whichever app is installed first answers this for all three
- That the commands of the guide work with the real IIS and with Windows PowerShell 5.1

## Next Phase Readiness
- Phase 1 is complete: library, shell, plane, matrix box and package work together
- Open question from 01-02: two other apps on the server deliver their pages without compression, so ours will probably do the same. The start page has 22,000 characters, which is no problem. Styles, scripts and `.wasm` are compressed by the app itself
- 0.1.0 contains no chapter yet. The Fourier project waited with its first installation until there was one; the owner decides
- `OLDEST_RUNTIME` in the script is 10.0.16, the newest on this day. Raise it after a .NET update
- Next: plan phase 2. Chapter 1 sets the pattern for all others, so its plan contains the rules for the text

---
*Phase: 01-foundation*
*Completed: 2026-12-28*
