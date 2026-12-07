#!/bin/bash
# Start Play Mode reliably (waits out domain reloads), then wait until the player exists.
U="--caller plugin --skill unity-pipeline"
for i in 1 2 3 4 5; do
  unity status --until-ready >/dev/null 2>&1
  st=$(unity command editor status $U 2>&1 | grep playMode)
  if echo "$st" | grep -q playing; then break; fi
  unity command editor.playmode start $U >/dev/null 2>&1
  sleep 8
done
unity command editor status $U 2>&1 | grep playMode
