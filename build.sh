#!/usr/bin/env bash
set -eu
python3 pack.py
: "${NET48_REF:?Set NET48_REF to the Microsoft .NET Framework 4.8 reference DLL directory.}"
CSC="$(dotnet --list-sdks | tail -1 | awk '{gsub(/\[|\]/,"",$2);print $2"/"$1"/Roslyn/bincore/csc.dll"}')"
refs=()
for lib in mscorlib System System.Core System.Speech System.Security System.Web.Extensions System.Net.Http System.Xml; do
  refs+=("-r:$NET48_REF/$lib.dll")
done
target="out/PredictShift.Runtime.dll"
if [[ "${1:-}" = "--publisher" ]]; then
  mkdir -p out/publish
  refs+=("-resource:out/publisher.id,publisher.id")
  target="out/publish/PredictShift.Runtime.dll"
fi
dotnet "$CSC" -noconfig -nostdlib+ -langversion:latest -deterministic+ -nologo -optimize+ -target:library -platform:x64 -resource:out/Dock.html,Dock.html -resource:web/keys.json,keys.json -resource:web/speech.json,speech.json -out:"$target" "${refs[@]}" src/*.cs

