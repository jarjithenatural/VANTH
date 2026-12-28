#!/bin/bash
# health_signs.sh <project root> <empty work folder> : signs, papers, carried plan and marks as pictures (twice the CSS size: real 4K)
R=$(cygpath -m "$1"); T=$(cygpath -m "$2"); H=$(cygpath -m "$(dirname "$0")"); O="$R/Assets/HealthOffice/Textures"; mkdir -p "$2"
"/c/Program Files/Blender Foundation/Blender 5.3/5.3/python/bin/python.exe" -I "$H/health_signs.py" "$R" "$T" || exit 1
shot() { "/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --hide-scrollbars --force-device-scale-factor=2 --default-background-color=$5 --user-data-dir="$T/edge_$1" --screenshot="$T/$2.png" --window-size=$3,$4 "file:///$T/$1.html" >/dev/null 2>&1; cp "$T/$2.png" "$O/$2.png"; }
shot signs Hea_Signs 2048 2048 FFFFFFFF & shot papers Hea_Papers 2048 2048 FFFFFFFF & shot carry Hea_Carry 1900 1000 FFFFFFFF & shot marks Hea_Marks 2048 1548 00000000 & wait; ls -la "$O" | grep "Signs\|Papers\|Carry\|Marks"
