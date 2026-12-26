#!/bin/zsh
# ./build.sh        Mac app -> Build/Mac      ./build.sh win   Windows too     Prints compile errors.
cd "${0:A:h}"; [[ -z $GOT ]] && { export GOT=1; exec ./lock.py shared "${0:A}" "$@"; }; U=/Applications/Unity/Hub/Editor/6000.6.5f1/Unity.app/Contents/MacOS/Unity
for M in Mac ${1:+Windows}; do nice -n 15 $U -batchmode -nographics -projectPath "$PWD" -executeMethod Builder.$M -logFile "$PWD/build.log"; grep -E "error CS|BUILD FAILED|BUILD OK|another Unity instance" build.log | sort -u | head -30; grep -q "BUILD OK" build.log || exit 1; done
