#!/bin/zsh
# ./test.sh <name> [-level 3] [-bots 3] [-quit 20] [-shots 2] [-cam x,y,z,lookx,looky,lookz] [-friend]
# Speed: ./test.sh b1 -level 1 -bots 3 -bench 12 [-tier 1|2|3 = low|medium|high]  (waits until nothing else runs). Screens: -ui title|pause|tab
# Plays the last Mac build invisibly (no window, no mouse). Pictures + logs in Shots/<name>. -friend also joins a second real copy over the network.
cd "${0:A:h}"; [[ -z $GOT ]] && { export GOT=1; M=shared; [[ " $* " == *" -bench "* ]] && M=alone; exec ./lock.py $M "${0:A}" "$@"; }; N=$1; shift; O="$PWD/Shots/$N"; rm -rf "$O"; mkdir -p "$O/friend"; # Test copies must be silent: rebuild first if this build is from before the mute in Kit.cs.
DLL="Build/Mac/$(cat NAME).app/Contents/Resources/Data/Managed/Assembly-CSharp.dll"; [[ "$DLL" -nt .muted ]] || { echo "rebuilding with test sound muted"; ./build.sh || exit 1; }
# The user may be playing something: run a background-only clone (no Dock icon, can't take focus), at low priority. Never launch Build/Mac directly.
T=$(mktemp -d "${TMPDIR:-/tmp}/goofytest.XXXXXX"); trap 'rm -rf "$T"' EXIT; cp -cR "Build/Mac/$(cat NAME).app" "$T/Test.app" && plutil -replace LSBackgroundOnly -bool true "$T/Test.app/Contents/Info.plist" && plutil -replace CFBundleIdentifier -string com.goofy.hiddentest "$T/Test.app/Contents/Info.plist" && codesign -f -s - "$T/Test.app" 2>/dev/null || { echo "could not make hidden test copy"; exit 1; }
A="$T/Test.app/Contents/MacOS/$(cat NAME)"; FR=0; X=(); for a in "$@"; do [[ $a == -friend ]] && FR=1 || X+=("$a"); done; P=$((20000 + RANDOM % 20000)); ps=()
nice -n 15 "$A" -batchmode -test -port $P -out "$O" -logFile "$O/player.log" $X >/dev/null 2>&1 & ps+=($!); [[ $FR == 1 ]] && { nice -n 15 "$A" -batchmode -test -port $P -join 127.0.0.1 -out "$O/friend" -logFile "$O/friend/player.log" $X >/dev/null 2>&1 & ps+=($!) }
( sleep ${LIMIT:-150}; kill -9 $ps ) >/dev/null 2>&1 & K=$!; wait $ps; pkill -P $K 2>/dev/null; kill $K 2>/dev/null
for d in "$O" "$O/friend"; do [[ -f $d/log.txt ]] && { echo "== $d"; tail -40 $d/log.txt; }; [[ -f $d/errors.txt ]] && { echo "ERRORS:"; head -c 2500 $d/errors.txt; }; done; find "$O" -name "*.jpg" | sort
