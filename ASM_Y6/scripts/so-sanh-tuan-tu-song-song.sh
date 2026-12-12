#!/usr/bin/env bash
# Y6 (nâng cao): đo thời gian TUẦN TỰ vs SONG SONG. Chạy từ thư mục chứa FirstTests.csproj.
set -e
dotnet build -c Release > /dev/null
t() { local s=$(date +%s.%N); dotnet test -c Release --no-build -- NUnit.NumberOfTestWorkers=$1; echo "$(echo "$(date +%s.%N) - $s" | bc)"; }
SEQ=$(t 1 | tail -1); PAR=$(t 4 | tail -1)
echo "Tuan tu:   ${SEQ} s"; echo "Song song: ${PAR} s"
echo "Nhanh hon: $(echo "scale=2; $SEQ / $PAR" | bc) lan"
