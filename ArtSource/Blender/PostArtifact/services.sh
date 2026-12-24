#!/bin/bash
# the pipework, three Blender processes side by side (about 12 s instead of 30)
cd "$(dirname "$0")"; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
for i in 1 2 3; do "$B" -b --factory-startup --python station_services.py -- C:/Unity/Editors/VANTH --part $i 2>&1 | grep -i "error\|done\|line \|CLASH\|^   (" | { [ $i = 1 ] && cat || grep -v "CLASH\|^   ("; } & done; wait
