using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DuanNet.Tests.Reporting;

/// <summary>Xuất báo cáo kiểm thử ra PDF (A4 ngang): tổng quan, các bước workflow (mong đợi – thực tế + ảnh), bảng toàn bộ test.</summary>
public static class PdfReportWriter
{
    private const string Green = "#1F9D55", Red = "#D64545", Amber = "#C98A00", Purple = "#6B3FC9", Grey = "#6B6880";

    public static void Write(string path, IReadOnlyList<TestResultRecord> results, DateTime startedAt)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var total = results.Count;
        var passed = results.Count(r => r.Outcome == TestOutcome.Passed);
        var failed = results.Count(r => r.Outcome == TestOutcome.Failed);
        var skipped = results.Count(r => r.Outcome == TestOutcome.Skipped);
        var rate = total == 0 ? 0 : Math.Round(passed * 100.0 / total, 1);
        var ordered = results
            .OrderBy(r => r.Outcome == TestOutcome.Failed ? 0 : r.Outcome == TestOutcome.Skipped ? 1 : 2)
            .ThenBy(r => r.Group).ThenBy(r => r.ClassName).ThenBy(r => r.TestName).ToList();
        var workflows = ordered.Where(r => r.Steps.Count > 0).ToList();

        Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(28);
            page.DefaultTextStyle(t => t.FontSize(9).FontFamily("Arial"));

            page.Header().PaddingBottom(6).Column(h =>
            {
                h.Item().Text("BÁO CÁO KIỂM THỬ · DUANNET (MỘC MARKET)").FontSize(16).Bold().FontColor(Purple);
                h.Item().Text($"Chạy lúc {startedAt:dd/MM/yyyy HH:mm:ss} · Máy: {Environment.MachineName} · .NET {Environment.Version}").FontColor(Grey);
            });

            page.Content().PaddingVertical(6).Column(col =>
            {
                col.Spacing(10);

                col.Item().Background(failed > 0 ? Red : Green).Padding(8)
                    .Text($"{(failed > 0 ? $"CÓ {failed} TEST LỖI" : "TẤT CẢ ĐỀU ĐẠT")} — {passed}/{total} đạt ({rate}%)")
                    .FontColor("#FFFFFF").Bold().FontSize(11);

                col.Item().Row(row =>
                {
                    row.Spacing(8);
                    Stat(row, "Tổng số test", total.ToString(), Purple);
                    Stat(row, "Đạt", passed.ToString(), Green);
                    Stat(row, "Lỗi", failed.ToString(), Red);
                    Stat(row, "Bỏ qua", skipped.ToString(), Amber);
                    Stat(row, "Tổng thời gian", $"{results.Sum(r => r.DurationMs) / 1000.0:0.0}s", Grey);
                });

                // ---------- Kịch bản workflow ----------
                if (workflows.Count > 0)
                {
                    col.Item().PaddingTop(4).Text("KỊCH BẢN WORKFLOW — từng bước: kết quả mong đợi và kết quả thực tế")
                        .FontSize(12).Bold().FontColor(Purple);

                    foreach (var w in workflows)
                    {
                        col.Item().Column(c =>
                        {
                            c.Item().Text($"{w.TestName} — {Label(w.Outcome)}").Bold().FontSize(10).FontColor(OutcomeColor(w.Outcome));
                            if (!string.IsNullOrWhiteSpace(w.Description)) c.Item().Text(w.Description).FontColor(Grey);

                            c.Item().PaddingTop(4).Table(t =>
                            {
                                t.ColumnsDefinition(cd =>
                                {
                                    cd.RelativeColumn(2.2f);   // Bước
                                    cd.RelativeColumn(3f);     // Mong đợi
                                    cd.RelativeColumn(3f);     // Thực tế
                                    cd.ConstantColumn(40);     // KQ
                                    cd.RelativeColumn(3f);     // Ảnh
                                });
                                t.Header(h =>
                                {
                                    h.Cell().Element(Head).Text("Bước").FontColor("#FFFFFF").Bold();
                                    h.Cell().Element(Head).Text("Kết quả mong đợi").FontColor("#FFFFFF").Bold();
                                    h.Cell().Element(Head).Text("Kết quả thực tế").FontColor("#FFFFFF").Bold();
                                    h.Cell().Element(Head).Text("KQ").FontColor("#FFFFFF").Bold();
                                    h.Cell().Element(Head).Text("Ảnh màn hình").FontColor("#FFFFFF").Bold();
                                });
                                foreach (var s in w.Steps)
                                {
                                    var color = s.Passed ? Green : Red;
                                    t.Cell().Element(Body).Text(s.Name).Bold();
                                    t.Cell().Element(Body).Text(Cut(s.Expected, 400));
                                    t.Cell().Element(Body).Text(Cut(s.Actual, 400)).FontColor(color);
                                    t.Cell().Element(Body).Text(s.Passed ? "ĐẠT" : "LỖI").Bold().FontColor(color);

                                    var shot = t.Cell().Element(Body);
                                    if (!string.IsNullOrEmpty(s.ScreenshotPath) && File.Exists(s.ScreenshotPath))
                                        shot.Image(File.ReadAllBytes(s.ScreenshotPath)).FitWidth();
                                    else
                                        shot.Text("—").FontColor(Grey);
                                }
                            });
                        });
                    }
                }

                // ---------- Toàn bộ test ----------
                col.Item().PaddingTop(8).Text("KẾT QUẢ TOÀN BỘ TEST").FontSize(12).Bold().FontColor(Purple);
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cd =>
                    {
                        cd.ConstantColumn(26);   // #
                        cd.ConstantColumn(34);   // Nhóm
                        cd.RelativeColumn(3f);   // Test
                        cd.RelativeColumn(3f);   // Mong đợi
                        cd.RelativeColumn(3f);   // Thực tế
                        cd.ConstantColumn(42);   // KQ
                        cd.ConstantColumn(46);   // Thời gian
                    });
                    t.Header(h =>
                    {
                        foreach (var title in new[] { "#", "Nhóm", "Test", "Kết quả mong đợi", "Kết quả thực tế", "KQ", "Thời gian" })
                            h.Cell().Element(Head).Text(title).FontColor("#FFFFFF").Bold();
                    });

                    var i = 0;
                    foreach (var r in ordered)
                    {
                        i++;
                        Func<IContainer, IContainer> cell = r.Outcome == TestOutcome.Failed ? FailBody : Body;
                        var color = OutcomeColor(r.Outcome);
                        t.Cell().Element(cell).Text(i.ToString());
                        t.Cell().Element(cell).Text(r.Group);
                        t.Cell().Element(cell).Column(c =>
                        {
                            c.Item().Text(r.TestName).Bold();
                            c.Item().Text(r.ClassName).FontSize(7.5f).FontColor(Grey);
                        });
                        t.Cell().Element(cell).Text(Cut(r.Expected, 300));
                        t.Cell().Element(cell).Text(Cut(r.Actual, 300)).FontColor(color);
                        t.Cell().Element(cell).Text(Label(r.Outcome)).Bold().FontColor(color);
                        t.Cell().Element(cell).Text($"{r.DurationMs:0} ms");
                    }
                });
            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.Span($"Báo cáo kiểm thử DuanNet · {startedAt:dd/MM/yyyy HH:mm} · Trang ");
                x.CurrentPageNumber();
                x.Span(" / ");
                x.TotalPages();
            });
        })).GeneratePdf(path);
    }

    private static void Stat(RowDescriptor row, string label, string value, string color) =>
        row.RelativeItem().Border(0.5f).BorderColor("#DDDDDD").Padding(6).Column(c =>
        {
            c.Item().Text(value).FontSize(18).Bold().FontColor(color);
            c.Item().Text(label).FontColor(Grey);
        });

    private static IContainer Head(IContainer c) => c.Background(Purple).Padding(4);
    private static IContainer Body(IContainer c) => c.BorderBottom(0.5f).BorderColor("#DDDDDD").Padding(4);
    private static IContainer FailBody(IContainer c) => c.Background("#FDECEC").BorderBottom(0.5f).BorderColor("#DDDDDD").Padding(4);

    private static string Label(TestOutcome o) => o switch { TestOutcome.Passed => "ĐẠT", TestOutcome.Failed => "LỖI", _ => "BỎ QUA" };
    private static string OutcomeColor(TestOutcome o) => o switch { TestOutcome.Passed => Green, TestOutcome.Failed => Red, _ => Amber };
    private static string Cut(string? s, int max) => string.IsNullOrEmpty(s) ? "—" : s.Length <= max ? s : s[..max] + "…";
}
