#!/usr/bin/env bash
# shard.sh JOB JOBS LANES: this machine's part of the full gate, LANES processes side by side.
# Every process has a folder of its own, because the checks write their logs under Logs/.
set -uo pipefail
job=$1 jobs=$2 lanes=$3 root=$PWD status=0 pids=()
for ((lane=0; lane<lanes; lane++)); do
  at="$root/lanes/$((job + lane * jobs))"
  mkdir -p "$at"
  for part in Assets tools docs; do ln -sfn "$root/$part" "$at/$part"; done
  (cd "$at" && dotnet "$root/harness/ResearchHarness.dll" --shard "$((job + lane * jobs))/$((jobs * lanes))" > run.log 2>&1) &
  pids+=($!)
done
for lane in "${!pids[@]}"; do
  wait "${pids[$lane]}" || status=1
  at="$root/lanes/$((job + lane * jobs))"
  echo "::group::Share $((job + lane * jobs))"; cat "$at/run.log"; echo "::endgroup::"
  grep -hE '^FAIL ' "$at/run.log" | cut -c1-600 | sed 's/^/::error::/'
done
exit $status
