#!/bin/bash
# Environment-art loop: stop play, recompile, apply the art pass to the scene, play, start, photograph.
# Usage: ./AgentScripts/art_cycle.sh <tag> [only, e.g. "cp0,cp4,"]   (shots go to $ART_SHOTS)
U="--caller plugin --skill unity-pipeline"
OUT="${ART_SHOTS:-C:/Users/Jarji/AppData/Local/Temp/claude/s/078266556248/scratchpad/art}"
unity command editor.playmode stop $U >/dev/null 2>&1; sleep 2
before=$(unity command editor status $U 2>&1 | grep codeLoadCount | awk '{print $2}')
unity command script recompile $U >/dev/null 2>&1
for i in $(seq 1 60); do
  sleep 2; st=$(unity command editor status $U 2>&1); now=$(echo "$st" | grep codeLoadCount | awk '{print $2}')
  if echo "$st" | grep -q "compiling: false" && echo "$st" | grep -q "domainReloadInProgress: false" && [ "$now" != "$before" ]; then break; fi
  if [ $i -ge 12 ] && echo "$st" | grep -q "compiling: false" && echo "$st" | grep -q "domainReloadInProgress: false"; then break; fi
done
unity status --until-ready >/dev/null 2>&1
unity command console get --level error $U 2>&1 | grep -o '"message":"[^"]*' | head -5
unity command script eval --timeout 300 $U --code 'return Vanth.EditorTools.VanthEnvironmentArt.Apply();' 2>&1 | grep "\[art\]\|rror"
./AgentScripts/play.sh >/dev/null; sleep 4
unity command script run --file AgentScripts/FlowTest.cs --entry FlowTest.QuickPlay --timeout 60 $U < /dev/null 2>&1 | grep -o "PASS playing[^;]*\|FAIL[^;]*"
unity command script run --file AgentScripts/ArtShots.cs --entry ArtShots.Run --args "[\"$OUT\",\"$1\",\"$2\"]" --timeout 240 $U < /dev/null 2>&1 | grep "STATS\|renderers\|rror"
