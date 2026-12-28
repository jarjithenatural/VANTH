#!/bin/bash
# plant_labels.sh <project root> <empty work folder> : the label sheet as a picture (twice the CSS size: real 4K)
R=$(cygpath -m "$1"); mkdir -p "$2"; T=$(cygpath -m "$2"); H=$(cygpath -m "$(cd "$(dirname "$0")"; pwd)")
"/c/Program Files/Blender Foundation/Blender 5.3/5.3/python/bin/python.exe" -I "$H/plant_labels.py" "$R" "$T" || exit 1
"/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --hide-scrollbars --force-device-scale-factor=2 --user-data-dir="$T/edge" --screenshot="$T/Pla_Labels.png" --window-size=2048,2048 "file:///$T/labels.html" >/dev/null 2>&1; cp "$T/Pla_Labels.png" "$R/Assets/Facility/Plant/Textures/Pla_Labels.png"; ls -la "$R/Assets/Facility/Plant/Textures" | grep Labels
