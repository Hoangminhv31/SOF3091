using ClosedXML.Excel;

namespace DuanNet.Tests.Reporting;

public static class ExcelReportWriter
{
    private const string Purple = "#6B3FC9";
    private const string Green = "#C6EFCE";
    private const string Red = "#FFC7CE";
    private const string Yellow = "#FFEB9C";
    private const int MaxCell = 32000; // giới hạn 32.767 ký tự của Excel

    public static void Write(string path, IReadOnlyList<TestResultRecord> results, DateTime startedAt)
    {
        using var wb = new XLWorkbook();
        WriteSummary(wb.Worksheets.Add("Tổng quan"), results, startedAt);
        WriteDetails(wb.Worksheets.Add("Chi tiết"), results);
        WriteFailures(wb.Worksheets.Add("Lỗi + ảnh chụp"), results);
        wb.SaveAs(path);
    }

    private static void WriteSummary(IXLWorksheet ws, IReadOnlyList<TestResultRecord> results, DateTime startedAt)
    {
        var total = results.Count;
        var passed = results.Count(r => r.Outcome == TestOutcome.Passed);
        var failed = results.Count(r => r.Outcome == TestOutcome.Failed);
        var skipped = results.Count(r => r.Outcome == TestOutcome.Skipped);

        ws.Cell(1, 1).Value = "BÁO CÁO KIỂM THỬ · DUANNET (MỘC MARKET)";
        ws.Range(1, 1, 1, 5).Merge().Style.Font.SetBold().Font.SetFontSize(16).Font.SetFontColor(XLColor.White)
            .Fill.SetBackgroundColor(XLColor.FromHtml(Purple));
        ws.Row(1).Height = 30;

        var info = new (string, XLCellValue)[]
        {
            ("Thời điểm chạy", startedAt.ToString("dd/MM/yyyy HH:mm:ss")),
            ("Máy chạy", Environment.MachineName),
            ("Tổng số test", total),
            ("Đạt", passed),
            ("Lỗi", failed),
            ("Bỏ qua", skipped),
            ("Tỉ lệ đạt (%)", total == 0 ? 0 : Math.Round(passed * 100.0 / total, 1)),
            ("Tổng thời gian (giây)", Math.Round(results.Sum(r => r.DurationMs) / 1000.0, 2)),
            ("Kết luận", failed > 0 ? $"CÓ {failed} TEST LỖI" : "TẤT CẢ ĐỀU ĐẠT")
        };
        var row = 3;
        foreach (var (label, value) in info)
        {
            ws.Cell(row, 1).Value = label;
            ws.Cell(row, 1).Style.Font.SetBold();
            ws.Cell(row, 2).Value = value;
            ws.Cell(row, 2).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);
            row++;
        }
        var verdict = ws.Cell(row - 1, 2);
        verdict.Style.Font.SetBold();
        verdict.Style.Fill.SetBackgroundColor(XLColor.FromHtml(failed > 0 ? Red : Green));

        row++;
        string[] headers = ["Nhóm", "Tổng", "Đạt", "Lỗi", "Bỏ qua"];
        for (var c = 0; c < headers.Length; c++)
        {
            var cell = ws.Cell(row, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(XLColor.FromHtml(Purple));
        }
        foreach (var group in new[] { "Unit", "UI" })
        {
            row++;
            var g = results.Where(r => r.Group == group).ToList();
            ws.Cell(row, 1).Value = group;
            ws.Cell(row, 2).Value = g.Count;
            ws.Cell(row, 3).Value = g.Count(r => r.Outcome == TestOutcome.Passed);
            ws.Cell(row, 4).Value = g.Count(r => r.Outcome == TestOutcome.Failed);
            ws.Cell(row, 5).Value = g.Count(r => r.Outcome == TestOutcome.Skipped);
        }

        ws.Column(1).Width = 26;
        ws.Column(2).Width = 30;
        ws.Columns(3, 5).Width = 12;
    }

    private static void WriteDetails(IXLWorksheet ws, IReadOnlyList<TestResultRecord> results)
    {
        string[] headers = ["STT", "Nhóm", "Lớp test", "Tên test", "Mô tả", "Kết quả", "Thời gian (ms)", "Thông báo lỗi", "Ảnh chụp"];
        for (var c = 0; c < headers.Length; c++)
        {
            var cell = ws.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(XLColor.FromHtml(Purple));
        }

        var row = 1;
        var index = 0;
        foreach (var r in results.OrderBy(r => r.Group).ThenBy(r => r.ClassName).ThenBy(r => r.TestName))
        {
            row++; index++;
            ws.Cell(row, 1).Value = index;
            ws.Cell(row, 2).Value = r.Group;
            ws.Cell(row, 3).Value = r.ClassName;
            ws.Cell(row, 4).Value = r.TestName;
            ws.Cell(row, 5).Value = r.Description;
            ws.Cell(row, 6).Value = Label(r.Outcome);
            ws.Cell(row, 7).Value = Math.Round(r.DurationMs, 0);
            ws.Cell(row, 8).Value = Cut(r.Message);

            if (!string.IsNullOrEmpty(r.ScreenshotPath) && File.Exists(r.ScreenshotPath))
            {
                var link = ws.Cell(row, 9);
                link.Value = Path.GetFileName(r.ScreenshotPath);
                try { link.SetHyperlink(new XLHyperlink(new Uri(r.ScreenshotPath).AbsoluteUri)); }
                catch { /* giữ nguyên tên tệp nếu không tạo được liên kết */ }
            }

            ws.Cell(row, 6).Style.Fill.SetBackgroundColor(XLColor.FromHtml(Color(r.Outcome)));
            ws.Cell(row, 6).Style.Font.SetBold();
        }

        ws.Column(1).Width = 6;
        ws.Column(2).Width = 8;
        ws.Column(3).Width = 28;
        ws.Column(4).Width = 48;
        ws.Column(5).Width = 48;
        ws.Column(6).Width = 12;
        ws.Column(7).Width = 14;
        ws.Column(8).Width = 70;
        ws.Column(9).Width = 36;
        ws.Range(2, 1, Math.Max(row, 2), 9).Style.Alignment.SetWrapText().Alignment.SetVertical(XLAlignmentVerticalValues.Top);
        ws.SheetView.FreezeRows(1);
        if (row > 1) ws.Range(1, 1, row, 9).SetAutoFilter();
    }

    private static void WriteFailures(IXLWorksheet ws, IReadOnlyList<TestResultRecord> results)
    {
        var failures = results.Where(r => r.Outcome == TestOutcome.Failed).OrderBy(r => r.Group).ThenBy(r => r.TestName).ToList();

        string[] headers = ["Test", "Thông báo lỗi", "Ảnh chụp màn hình lúc lỗi"];
        for (var c = 0; c < headers.Length; c++)
        {
            var cell = ws.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(XLColor.FromHtml(Purple));
        }
        ws.Column(1).Width = 40;
        ws.Column(2).Width = 60;
        ws.Column(3).Width = 70;

        if (failures.Count == 0)
        {
            ws.Cell(2, 1).Value = "Không có test nào lỗi 🎉";
            return;
        }

        var row = 1;
        foreach (var r in failures)
        {
            row++;
            ws.Cell(row, 1).Value = $"[{r.Group}] {r.ClassName}.{r.TestName}";
            ws.Cell(row, 2).Value = Cut(r.Message);
            ws.Range(row, 1, row, 2).Style.Alignment.SetWrapText().Alignment.SetVertical(XLAlignmentVerticalValues.Top);
            ws.Cell(row, 1).Style.Fill.SetBackgroundColor(XLColor.FromHtml(Red));

            if (!string.IsNullOrEmpty(r.ScreenshotPath) && File.Exists(r.ScreenshotPath))
            {
                try
                {
                    var pic = ws.AddPicture(r.ScreenshotPath).MoveTo(ws.Cell(row, 3), 4, 4);
                    const int targetWidth = 480;
                    var scale = pic.Width > 0 ? (double)targetWidth / pic.Width : 0.4;
                    pic.Scale(scale);
                    ws.Row(row).Height = Math.Max(120, pic.Height * 0.75 + 8); // pixel → point
                }
                catch (Exception ex)
                {
                    ws.Cell(row, 3).Value = $"(Không nhúng được ảnh: {ex.Message}) {r.ScreenshotPath}";
                }
            }
            else
            {
                ws.Cell(row, 3).Value = "(Test không có giao diện nên không có ảnh chụp)";
                ws.Cell(row, 3).Style.Font.SetItalic();
            }
        }
    }

    private static string Label(TestOutcome o) => o switch
    {
        TestOutcome.Passed => "ĐẠT",
        TestOutcome.Failed => "LỖI",
        _ => "BỎ QUA"
    };

    private static string Color(TestOutcome o) => o switch
    {
        TestOutcome.Passed => Green,
        TestOutcome.Failed => Red,
        _ => Yellow
    };

    private static string Cut(string s) => s.Length > MaxCell ? s[..MaxCell] : s;
}
