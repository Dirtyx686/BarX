#!/usr/bin/env bash
# On Linux: bash tests/winmm/run.sh [path/to/BarX.exe]
# Requires Mono (including WinForms, System.Drawing and libgdiplus) and a C compiler.
set -euo pipefail
test_dir=$(cd -- "$(dirname -- "$0")" && pwd)
app=${1:-$test_dir/../../out/BarX.exe}
test_build=$(mktemp -d)
trap 'rm -rf -- "$test_build"' EXIT

cp -- "$app" "$test_build/BarX.exe"
"${CC:-cc}" -std=c99 -Wall -Wextra -Werror -fPIC -shared \
    "$test_dir/winmm.c" -o "$test_build/libfixture.so"
"${MCS:-mcs}" -r:"$test_build/BarX.exe" -r:System.Drawing -r:System.Windows.Forms \
    "$test_dir/PianoRouting.cs" -out:"$test_build/PianoRouting.exe"
for assembly in BarX PianoRouting; do
    printf '%s\n' '<configuration><dllmap dll="winmm.dll" target="libfixture.so"/></configuration>' \
        > "$test_build/$assembly.exe.config"
done
XDG_CONFIG_HOME="$test_build/config" XDG_DATA_HOME="$test_build/data" \
    LD_LIBRARY_PATH="$test_build${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}" \
    "${MONO:-mono}" "$test_build/PianoRouting.exe"
