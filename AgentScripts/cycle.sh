#!/bin/bash
# Stop play, recompile (waiting for the new code to load), rebuild the map, enter play and start the journey.
U="--caller plugin --skill unity-pipeline"
unity command editor.playmode stop $U >/dev/null 2>&1; sleep 2
before=$(unity command editor status $U 2>&1 | grep codeLoadCount | awk '{print $2}')
unity command script recompile $U >/dev/null 2>&1
for i in $(seq 1 90); do
  sleep 2
  st=$(unity command editor status $U 2>&1)
  now=$(echo "$st" | grep codeLoadCount | awk '{print $2}')
  if echo "$st" | grep -q "compiling: false" && echo "$st" | grep -q "domainReloadInProgress: false" && [ -n "$now" ] && [ "$now" != "$before" ]; then break; fi
  if [ $i -ge 15 ] && echo "$st" | grep -q "compiling: false" && echo "$st" | grep -q "domainReloadInProgress: false"; then break; fi  # nothing changed
done
unity status --until-ready >/dev/null 2>&1
echo "code loads: $before -> $now"
unity command console get --level error $U 2>&1 | grep -o '"message":"[^"]*' | head -5
unity command script eval --timeout 300 $U --code 'return Vanth.EditorTools.VanthMapBuilder.Build();' 2>&1 | grep -o "\[VANTH\] Built[^\"]*"
./AgentScripts/play.sh
sleep 3
unity command script eval $U --code 'var g = Vanth.Flow.GameFlow.Instance; g.BeginJourney(); if (Vanth.Flow.Questionnaire.Instance != null) Vanth.Flow.Questionnaire.Instance.Skip(); return g.Current.ToString();' 2>&1 | grep result
sleep 2
unity command script eval $U --code 'var g = Vanth.Flow.GameFlow.Instance; g.SkipIntro(); return g.Current.ToString();' 2>&1 | grep result
sleep 6
