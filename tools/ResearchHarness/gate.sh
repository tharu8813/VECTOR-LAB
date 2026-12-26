#!/usr/bin/env bash
# gate.sh FOLDER: all shares together must have run every check exactly once, and all must have passed.
set -euo pipefail
export LC_ALL=C
mapfile -t lists < <(find "$1" -name all-checks.txt)
mapfile -t results < <(find "$1" -name shard-results.csv)
test "${#lists[@]}" -gt 0
sort "${lists[0]}" > expected.txt
for list in "${lists[@]}"; do sort "$list" | cmp - expected.txt; done
grep -hv '^fixture,' "${results[@]}" > all-results.csv
cut -d, -f1 all-results.csv | sort > ran.txt
if ! diff expected.txt ran.txt; then echo "::error::Checks were left out or ran twice"; exit 1; fi
if grep ',FAIL,' all-results.csv; then echo "::error::Checks failed"; exit 1; fi
echo "$(wc -l < ran.txt) checks, all passed"
echo "Slowest:"; sort -t, -k3 -nr all-results.csv | head -12 || true
