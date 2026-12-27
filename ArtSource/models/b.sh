#!/bin/bash
# b.sh OUTDIR script args…   runs blender in the background quietly
cd "$(dirname "$0")"; "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P "$2" -- "$1" "${@:3}" 2>&1 | grep -E "SHAPE|DUMP|PACKED|FAILED|Error|error|Traceback|File \"|assert" | tail -${LINES_:-90}
