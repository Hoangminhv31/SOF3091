## Assignment – Y6: Test Runner, báo cáo, logging & song song

| Yêu cầu | Nằm ở đâu |
|---|---|
| Song song theo class (`ParallelScope.Fixtures`) | `AssemblyInfo.cs` (+ `LevelOfParallelism(4)`) |
| Log tiến trình từng test | `Utilities/Log.cs` + `Core/BaseTest.cs` (bắt đầu / kết thúc / thời gian từng test) |
| Chụp ảnh khi rớt | `BaseTest.BaseTearDown` → `ScreenshotHelper` (chỉ khi `Failed`; `Quit()` nằm trong `finally`) |
| Báo cáo `.trx` | lệnh bên dưới |
| So sánh tuần tự vs song song | `scripts/so-sanh-tuan-tu-song-song.ps1` (hoặc `.sh`) |

```bash
dotnet test --logger "console;verbosity=detailed" --logger "trx;LogFileName=ketqua.trx" --results-directory TestResults
```
Song song an toàn vì: mỗi test tự tạo driver riêng trong `BaseSetup`; `ConfigReader` dùng `Lazy` (thread-safe); tên file ảnh có giờ-phút-giây và tên ca test. Test **trong cùng class** vẫn chạy tuần tự nên muốn tăng tốc cần nhiều class (đã có 6 class).

**Số liệu so sánh** — chạy script rồi điền (không có số liệu tự bịa; mỗi máy một khác):

| Chế độ | Số test | Thời gian | Ghi chú |
|---|---|---|---|
| Tuần tự (`NumberOfTestWorkers=1`) | … | … s | |
| Song song (`NumberOfTestWorkers=4`) | … | … s | tăng tốc ≈ … lần |

📸 Chụp: console có log từng test · file `.trx` · bảng thời gian · một ảnh lỗi được tự chụp (làm 1 test rớt cố ý bằng cách sửa Assert rồi sửa lại).
