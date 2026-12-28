#!/usr/bin/env bash
#
# Builds the package for the Windows server: a self-contained win-x64 folder with the instructions for IIS
# in it (DEPLOY.txt), and a zip of this folder. It never touches the server and never pushes.
#
#   scripts/publish.sh                    test, build, zip, check, and try in a browser
#   scripts/publish.sh --check <folder>   only check a package that already exists, and the zip beside it
#
# Result: publish/linear-algebra-win-x64 and publish/linear-algebra-win-x64.zip. They get these names when
# everything has worked, not before. The package of an earlier run is moved to publish/previous first, so
# that nobody takes it for the new one.
#
# Needs the .NET SDK in ~/.dotnet, Node 22 and Chrome. Runs with the bash and the tools of macOS.

set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd -P)"
NAME="linear-algebra-win-x64"
OUT="$ROOT/publish/$NAME"
WORK="$ROOT/publish/unfinished"
APP="LinearAlgebraForBeginners"
PATH_BASE="/LinearAlgebra"
OLDEST_RUNTIME="10.0.16" # older ones have known security holes; raise this after a .NET update

export DOTNET_ROOT="$HOME/.dotnet" PATH="$HOME/.dotnet:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

IS_CHECK_ONLY=false
SERVER="" # process id of the web server that this script has started
TEMP="$(mktemp -d "${TMPDIR:-/tmp}/linear-algebra-publish.XXXXXX")"

fail() {
    echo "FAILED: $*" >&2
    exit 1
}

# Runs at every end, also after an error or Ctrl+C.
clean_up() {
    local code=$?
    stop_server
    rm -rf "$TEMP"
    if ! $IS_CHECK_ONLY; then
        rm -rf "$WORK"
        if [ "$code" -ne 0 ]; then
            echo "There is no new package. If there is an older one, it is in publish/previous." >&2
        fi
    fi
}
trap clean_up EXIT
trap 'echo "Interrupted." >&2; exit 1' INT TERM HUP # waits until the program that is running has ended

stop_server() {
    if [ -n "$SERVER" ]; then
        kill "$SERVER" 2> /dev/null || true
        wait "$SERVER" 2> /dev/null || true
        SERVER=""
    fi
}

# ---- Checking a package ----

# The versions of .NET inside the package, one per line.
bundled_runtimes() {
    sed -n '/"includedFrameworks"/,/\]/s/.*"version": *"\([^"]*\)".*/\1/p' "$1/$APP.runtimeconfig.json"
}

# The kind of processor a Windows program was made for, as the program itself says it. 8664 is x64.
processor_of() {
    [ "$(head -c 2 "$1" | tr -d '\0')" = "MZ" ] || return 0
    local start
    start="$(od -An -tu4 -j60 -N4 "$1" | tr -d ' ')"
    od -An -tx2 -j"$((start + 4))" -N2 "$1" | tr -d ' '
}

# Compares the web files with the list by which the app sends them. The app tells the browser the length from
# the list, so a file with another length ends in status 500. That happens when files of two builds are mixed.
wrong_web_files() {
    sed -e 's/{"Route":/\
&/g' "$1/$APP.staticwebassets.endpoints.json" |
        sed -n 's/.*"AssetFile":"\([^"]*\)".*{"Name":"Content-Length","Value":"\([0-9]*\)"}.*/\2 \1/p' |
        LC_ALL=C sort -u > "$TEMP/listed"
    (cd "$1/wwwroot" && find . -type f ! -name .DS_Store -exec wc -c {} +) |
        sed -n 's|^ *\([0-9]*\) \./|\1 |p' > "$TEMP/there"
    LC_ALL=C awk '
        { name = substr($0, length($1) + 2) }
        FILENAME == ARGV[1] { there[name] = $1; next }
        { listed[name] = 1 }
        !(name in there) { print "wwwroot/" name " is missing, but the app would send it"; next }
        there[name] != $1 { print "wwwroot/" name " has " there[name] " bytes, but the list of web files says " $1 ". The file was changed, or files of two builds are mixed" }
        END {
            for (name in there) if (!(name in listed)) print "wwwroot/" name " is not in the list of web files, so the app would never send it"
            for (name in listed) if (name ~ /\.(wasm|js|css|dat)$/ && !((name ".br") in listed)) print "wwwroot/" name " has no compressed copy (.br), so visitors would load several times as much"
        }' "$TEMP/there" "$TEMP/listed" | LC_ALL=C sort
}

# Unpacks the zip and compares every file.
wrong_files_in_zip() {
    rm -rf "$TEMP/zip"
    mkdir "$TEMP/zip"
    if ! unzip -q "$2" -d "$TEMP/zip" > /dev/null 2>&1 < /dev/null; then
        echo "the zip is damaged and cannot be unpacked"
        return
    fi
    (cd "$1" && find . -type f ! -name .DS_Store -exec cksum {} +) | sed "s|\./|$NAME/|" > "$TEMP/in-folder"
    (cd "$TEMP/zip" && find . -type f -exec cksum {} +) | sed 's|\./||' > "$TEMP/in-zip"
    LC_ALL=C awk '
        { name = substr($0, length($1 " " $2) + 2) }
        FILENAME == ARGV[1] { folder[name] = $1 " " $2; next }
        { zip[name] = 1 }
        !(name in folder) { print "only in the zip, not in the folder: " name; next }
        folder[name] != $1 " " $2 { print "not the same in the zip and in the folder: " name }
        END { for (name in folder) if (!(name in zip)) print "only in the folder, not in the zip: " name }
    ' "$TEMP/in-folder" "$TEMP/in-zip" | LC_ALL=C sort
}

# Reports every problem, not only the first one. Returns 1 if there is any.
check_package() {
    local folder="$1" problems=0 file version target build
    problem() {
        echo "  - $*" >&2
        problems=$((problems + 1))
    }
    # One problem per line. Ten of a kind are enough to understand what is wrong.
    problems_from() {
        local line count=0
        while IFS= read -r line; do
            count=$((count + 1))
            [ "$count" -gt 10 ] || problem "$line"
        done
        [ "$count" -le 10 ] || problem "... and $((count - 10)) more of this kind"
    }

    [ -d "$folder" ] || fail "there is no folder $folder"

    if [ -f "$folder/$APP.deps.json" ]; then
        target="$(sed -n '/"runtimeTarget"/,/}/s/.*"name": *"[^"\/]*\/*\([^"]*\)".*/\1/p' "$folder/$APP.deps.json")"
        [ "$target" = "win-x64" ] || problem "the package was built for ${target:-no particular system}, not for win-x64"
    fi
    for file in "$APP.exe" "$APP.dll" "$APP.deps.json" "$APP.runtimeconfig.json" "$APP.staticwebassets.endpoints.json" \
                coreclr.dll aspnetcorev2_inprocess.dll web.config appsettings.json DEPLOY.txt; do
        [ -f "$folder/$file" ] || problem "$file is missing"
    done
    for file in "$APP.exe" coreclr.dll aspnetcorev2_inprocess.dll; do
        [ ! -f "$folder/$file" ] || [ "$(processor_of "$folder/$file")" = "8664" ] || problem "$file is not a program for 64-bit Windows (x64)"
    done

    if [ -f "$folder/web.config" ]; then
        grep -qi 'hostingModel="inprocess"' "$folder/web.config" || problem "web.config does not say hostingModel=\"inprocess\", so IIS would not run the app the way it was built for"
        grep -qF "processPath=\".\\$APP.exe\"" "$folder/web.config" || problem "web.config does not start $APP.exe"
        ! grep -q '_ENVIRONMENT' "$folder/web.config" || problem "web.config sets an environment. Without that line the app runs in Production, as it should"
    fi
    if [ -f "$folder/appsettings.json" ]; then
        grep -qE "\"PathBase\": *\"$PATH_BASE\"" "$folder/appsettings.json" || problem "PathBase in appsettings.json is not \"$PATH_BASE\""
    fi
    # The Development settings would switch the base path off on the server.
    [ ! -e "$folder/appsettings.Development.json" ] || problem "appsettings.Development.json must not be in the package"
    while IFS= read -r file; do
        problem "debug symbols must not be in the package: ${file#"$folder"/}"
    done < <(find "$folder" -name '*.pdb')

    if [ -f "$folder/$APP.runtimeconfig.json" ]; then
        [ -n "$(bundled_runtimes "$folder")" ] || problem "the package does not bring its own .NET runtime"
        while IFS= read -r version; do
            [ "$(printf '%s\n%s\n' "$OLDEST_RUNTIME" "$version" | sort -V | head -n 1)" = "$OLDEST_RUNTIME" ] ||
                problem "the .NET runtime $version is older than $OLDEST_RUNTIME. Update the SDK in ~/.dotnet"
        done < <(bundled_runtimes "$folder" | sort -u)
    fi

    # What the browser loads.
    if [ -d "$folder/wwwroot/_framework" ]; then
        [ -n "$(find "$folder/wwwroot/_framework" -name '*.wasm')" ] || problem "there are no .wasm files, so no experiment would start"
        [ -n "$(find "$folder/wwwroot/_framework" -name 'icudt_EFIGS*.dat')" ] ||
            problem "the language data is missing (icudt_EFIGS...dat), so German numbers would be written the English way"
        [ ! -f "$folder/$APP.staticwebassets.endpoints.json" ] || problems_from < <(wrong_web_files "$folder")
    else
        problem "the folder wwwroot/_framework is missing, so no experiment would start"
    fi

    # DEPLOY.txt tells the owner which version the self-check page has to show.
    if [ -f "$folder/DEPLOY.txt" ] && [ -f "$folder/$APP.dll" ]; then
        build="$(sed -n '1s/.* \([^ ]*\) (\([0-9a-f]\{7\}\)).*/\1+\2/p' "$folder/DEPLOY.txt")"
        LC_ALL=C grep -qaF "${build:-no version}" "$folder/$APP.dll" ||
            problem "the first line of DEPLOY.txt names another version or commit than the app itself"
    fi

    [ ! -f "$folder.zip" ] || problems_from < <(wrong_files_in_zip "$folder" "$folder.zip")

    [ "$problems" -eq 0 ]
}

if [ "${1:-}" = "--check" ]; then
    IS_CHECK_ONLY=true
    [ $# -eq 2 ] || fail "usage: scripts/publish.sh --check <folder>"
    FOLDER="${2%/}"
    check_package "$FOLDER" || fail "the package $FOLDER is not fit for the server"
    if [ -f "$FOLDER.zip" ]; then
        echo "OK: $FOLDER, and the zip beside it contains the same files"
    else
        echo "OK: $FOLDER (there is no zip beside it)"
    fi
    exit 0
fi
if [ $# -gt 0 ]; then
    IS_CHECK_ONLY=true
    fail "unknown option $1. Usage: scripts/publish.sh, or scripts/publish.sh --check <folder>"
fi

# ---- Building a package ----

# .planning is left out: those texts are not part of the app, and a summary is written after its package.
uncommitted_changes() {
    git status --porcelain --untracked-files=all -- . ':(exclude).planning'
}

# Files that git keeps quiet about, although the build would use them, for example a .csproj.user.
ignored_sources() {
    git ls-files --others --ignored --exclude-standard -- src | grep -vE '(^|/)(bin|obj)/|(^|/)\.' || true
}

# Programs that were started from the build folders of this repository, such as "dotnet run" in another window.
running_from_here() {
    lsof -nP -Fpcn 2> /dev/null | awk -v root="n$ROOT/" '
        /^p/ { process = substr($0, 2) }
        /^c/ { command = substr($0, 2) }
        index($0, root) == 1 && substr($0, length(root) + 1) ~ /^(src|tests)\/.*\/(bin|obj)\// && !seen[process]++ { print "  " command ", process " process }' || true
}

# Two rules that look unnecessary and are not:
# - "cd" into the repository before calling dotnet. dotnet picks the SDK by the folder it is started in, not
#   by the project. Elsewhere it does not see global.json and takes the newest SDK there is.
# - Delete bin and obj first. If another SDK has been at work there, its files get mixed into the build. That
#   happened once: the build reported nothing, and blazor.web.js answered with status 500.
#   (.planning/phases/01-foundation/01-02-SUMMARY.md, "Issues Encountered")
cd "$ROOT"
delete_build_folders() {
    local project
    for project in src/*/ tests/*/; do
        rm -rf "${project}bin" "${project}obj"
    done
}

# Serves the web files of the package on this computer, opens the self-check page in both languages, and then does
# in every published chapter what its text asks for (tools/try). The .exe runs only on Windows, so the server is the
# one that the tests have built from the same commit.
try_in_browser() {
    local address="" tries=0 language
    cp "$PACKAGE/$APP.staticwebassets.endpoints.json" "$WORK/server/"
    (cd "$PACKAGE" && ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS=http://127.0.0.1:0 exec dotnet "$WORK/server/$APP.dll") > "$WORK/server.log" 2>&1 &
    SERVER=$!
    while [ -z "$address" ]; do
        if [ "$tries" -ge 60 ] || ! kill -0 "$SERVER" 2> /dev/null; then
            cat "$WORK/server.log" >&2
            fail "the web files of the package cannot be served, see above"
        fi
        tries=$((tries + 1))
        sleep 0.5
        address="$(grep -o 'http://127\.0\.0\.1:[0-9]*' "$WORK/server.log" | head -n 1 || true)" # port 0 above means: any free one
    done
    for language in en de; do
        node tools/probe/probe.mjs "$address$PATH_BASE/$language/check" | tee "$WORK/probe.log" ||
            fail "the web files of the package do not work in a browser, see above"
        grep -qF "$VERSION ($COMMIT)" "$WORK/probe.log" || fail "the self-check page does not show $VERSION ($COMMIT)"
    done
    node tools/try/all.mjs "$address$PATH_BASE" || fail "an experiment does not do what its text promises, see above"
    stop_server
}

rm -rf "$WORK"
mkdir -p "$WORK"
if [ -e "$OUT" ] || [ -e "$OUT.zip" ]; then
    rm -rf "$ROOT/publish/previous"
    mkdir "$ROOT/publish/previous"
    for item in "$OUT" "$OUT.zip"; do
        [ ! -e "$item" ] || mv "$item" "$ROOT/publish/previous/"
    done
fi

[ -x "$HOME/.dotnet/dotnet" ] || fail "there is no .NET SDK in ~/.dotnet"
dotnet --version > /dev/null || fail "the SDK that global.json asks for is not in ~/.dotnet"
for tool in node zip unzip lsof; do
    command -v "$tool" > /dev/null || fail "the program $tool is needed and was not found"
done

CHANGES="$(uncommitted_changes)"
[ -z "$CHANGES" ] || fail "there are changes that are not committed. Commit them first, because the app shows its commit:
$CHANGES"
IGNORED="$(ignored_sources)"
[ -z "$IGNORED" ] || fail "git ignores these files, but the build would use them. Move them out of src:
$IGNORED"
RUNNING="$(running_from_here)"
[ -z "$RUNNING" ] || fail "a program is running from the build folders, which this script has to delete. Stop it first (Ctrl+C in its window):
$RUNNING"

HEAD="$(git rev-parse HEAD)"
COMMIT="$(printf '%s' "$HEAD" | cut -c1-7)" # the self-check page also shows seven characters
VERSION="$(sed -n 's/.*<Version>\(.*\)<\/Version>.*/\1/p' Directory.Build.props)"
PACKAGE="$WORK/$NAME"

echo "== Tests"
delete_build_folders
dotnet test -c Release --nologo -v quiet -- RunConfiguration.TreatNoTestsAsError=true ||
    fail "the build or a test has failed, see above"
mkdir "$WORK/server"
find "src/LinearAlgebra.Web/bin/Release/net10.0" -maxdepth 1 -type f \( -name '*.dll' -o -name '*.json' \) ! -name 'appsettings*' \
    -exec cp {} "$WORK/server/" \;

echo "== Build the package"
delete_build_folders
dotnet publish src/LinearAlgebra.Web/LinearAlgebra.Web.csproj --nologo -v quiet \
    -c Release -r win-x64 --self-contained true -o "$PACKAGE" \
    -p:DebugType=none -p:DebugSymbols=false || fail "the package cannot be built, see above"
RUNTIME="$(bundled_runtimes "$PACKAGE" | sort -u | tr '\n' ' ' | sed 's/ $//')"
sed -e "s/{{VERSION}}/$VERSION/g" -e "s/{{COMMIT}}/$COMMIT/g" -e "s/{{DATE}}/$(date +%Y-%m-%d)/g" \
    -e "s/{{RUNTIME}}/$RUNTIME/g" scripts/DEPLOY.template.txt > "$PACKAGE/DEPLOY.txt"
! grep '{{' "$PACKAGE/DEPLOY.txt" || fail "DEPLOY.txt still contains a placeholder, see above"
(cd "$WORK" && zip -qrX "$NAME.zip" "$NAME" -x '*.DS_Store')

echo "== Check the package"
check_package "$PACKAGE" || fail "the package has the problems above"

echo "== Try it in a browser"
try_in_browser

[ "$(git rev-parse HEAD)" = "$HEAD" ] && [ -z "$(uncommitted_changes)" ] ||
    fail "the source was changed while the package was built. Start again"
mv "$PACKAGE" "$OUT"
mv "$PACKAGE.zip" "$OUT.zip"

echo "== Done"
echo "Version  $VERSION ($COMMIT), .NET $RUNTIME"
echo "Folder   $OUT ($(du -sh "$OUT" | cut -f1 | tr -d ' '))"
echo "Zip      $OUT.zip ($(du -h "$OUT.zip" | cut -f1 | tr -d ' '))"
echo "Next     copy the zip to the server and follow DEPLOY.txt"
