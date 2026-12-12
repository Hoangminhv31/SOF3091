# Y6 (nâng cao): đo thời gian chạy TUẦN TỰ vs SONG SONG. Chạy từ thư mục chứa FirstTests.csproj.
dotnet build -c Release | Out-Null

$tuanTu = Measure-Command { dotnet test -c Release --no-build -- NUnit.NumberOfTestWorkers=1 | Out-Host }
$songSong = Measure-Command { dotnet test -c Release --no-build -- NUnit.NumberOfTestWorkers=4 | Out-Host }

"{0,-12} {1,8:N1} s" -f "Tuan tu",   $tuanTu.TotalSeconds
"{0,-12} {1,8:N1} s" -f "Song song", $songSong.TotalSeconds
"Nhanh hon: {0:N2} lan" -f ($tuanTu.TotalSeconds / $songSong.TotalSeconds)
