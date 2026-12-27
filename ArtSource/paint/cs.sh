#!/bin/bash
# compiles and runs a C# file with Unity's own dotnet:  cs.sh Name.cs args...
D="D:/Unity/6000.7.1f1/Editor/Data/DotNetSdk"; S="$(cd "$(dirname "$0")" && (pwd -W 2>/dev/null || pwd))"; V=$(ls "$D/shared/Microsoft.NETCore.App" | tail -1); R=$(ls -d "$D"/packs/Microsoft.NETCore.App.Ref/*/ref/net10.0)
n=$1; shift
new=0; for f in "$S/$n"/*.cs; do [ "$f" -nt "$S/$n.dll" ] && new=1; done
if [ ! -f "$S/$n.dll" ] || [ $new = 1 ]; then
  { echo "-nostdlib -optimize+ -unsafe+ -nologo -nowarn:8632,0168,0219,0649,0169,0414,0162"; for f in "$R"/*.dll; do echo "-r:\"$f\""; done; echo "-out:\"$S/$n.dll\""; for f in "$S/$n"/*.cs; do echo "\"$f\""; done; } > "$S/$n.rsp"
  "$D/dotnet.exe" exec "$(ls -d $D/sdk/*/Roslyn/bincore/csc.dll | tail -1)" "@$S/$n.rsp" | grep -v "^$" | sed 's/.*src.//' | head -40
  [ ${PIPESTATUS[0]} -eq 0 ] || exit 1
  echo "{\"runtimeOptions\":{\"tfm\":\"net10.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$V\"},\"configProperties\":{\"System.GC.Server\":false,\"System.GC.Concurrent\":false,\"System.Runtime.TieredPGO\":true}}}" > "$S/$n.runtimeconfig.json"
fi
"$D/dotnet.exe" exec --runtimeconfig "$S/$n.runtimeconfig.json" "$S/$n.dll" "$@"
