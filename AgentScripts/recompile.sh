#!/bin/bash
# Refresh assets, recompile, wait for the domain reload, print compile errors.
U="--caller plugin --skill unity-pipeline"
unity command editor.playmode stop $U >/dev/null 2>&1
unity command console clear $U >/dev/null 2>&1
before=$(unity command editor status $U 2>&1 | grep codeLoadCount | awk '{print $2}')
unity command script eval --timeout 300 $U --code 'UnityEditor.AssetDatabase.Refresh(); return "ok";' >/dev/null 2>&1
unity command script recompile $U >/dev/null 2>&1
for i in $(seq 1 80); do
  sleep 2; st=$(unity command editor status $U 2>&1); now=$(echo "$st" | grep codeLoadCount | awk '{print $2}')
  if echo "$st" | grep -q "compiling: false" && echo "$st" | grep -q "domainReloadInProgress: false" && [ "$now" != "$before" ]; then break; fi
  if [ $i -ge 15 ] && echo "$st" | grep -q "compiling: false" && echo "$st" | grep -q "domainReloadInProgress: false"; then break; fi
done
unity status --until-ready >/dev/null 2>&1
unity command console get --level error $U 2>&1 | grep -o '"message":"[^"]\{0,400\}' | sort -u | head -20
echo "codeLoad $before -> $(unity command editor status $U 2>&1 | grep codeLoadCount | awk '{print $2}')"
