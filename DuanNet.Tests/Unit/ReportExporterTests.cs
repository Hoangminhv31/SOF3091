using ClosedXML.Excel;
using DuanNet.Models;
using DuanNet.Services;

namespace DuanNet.Tests.Unit;

/// <summary>Kiểm thử xuất báo cáo doanh thu ra Excel và PDF.</summary>
[TestFixture]
public class ReportExporterTests
{
    private static ReportViewModel Sample(string groupBy = "day") => new()
    {
        From = new DateTime(2026, 12, 1), To = new DateTime(2026, 12, 7), GroupBy = groupBy,
        OrderCount = 3, TotalRevenue = 280000,
        Rows =
        [
            new ReportRowViewModel { Label = "01/12/2026", OrderCount = 2, Quantity = 4, Revenue = 190000 },
            new ReportRowViewModel { Label = "02/12/2026", OrderCount = 1, Quantity = 2, Revenue = 90000 }
        ]
    };

    [Test, Description("Excel: mở lại được, có tiêu đề, tổng doanh thu và các dòng dữ liệu")]
    public void Excel_ContainsSummaryAndRows()
    {
        using var wb = new XLWorkbook(new MemoryStream(ReportExporter.ToExcel(Sample())));
        var ws = wb.Worksheet("Doanh thu");
        Assert.Multiple(() =>
        {
            Assert.That(ws.Cell("A1").GetString(), Does.Contain("BÁO CÁO DOANH THU"));
            Assert.That(ws.Cell("B5").GetDouble(), Is.EqualTo(280000));
            Assert.That(ws.Cell("A9").GetString(), Is.EqualTo("01/12/2026"));
            Assert.That(ws.Cell("C10").GetDouble(), Is.EqualTo(90000));
        });
    }

    [Test, Description("Excel nhóm theo đồ uống có thêm cột 'Số lượng bán'")]
    public void Excel_ProductGrouping_HasQuantityColumn()
    {
        using var wb = new XLWorkbook(new MemoryStream(ReportExporter.ToExcel(Sample("product"))));
        var ws = wb.Worksheet("Doanh thu");
        Assert.Multiple(() =>
        {
            Assert.That(ws.Cell("A8").GetString(), Is.EqualTo("Đồ uống"));
            Assert.That(ws.Cell("B8").GetString(), Is.EqualTo("Số lượng bán"));
            Assert.That(ws.Cell("D9").GetDouble(), Is.EqualTo(190000));
        });
    }

    [Test, Description("Excel: báo cáo rỗng vẫn xuất được, không lỗi")]
    public void Excel_EmptyReport_DoesNotThrow()
    {
        var m = Sample(); m.Rows = []; m.OrderCount = 0; m.TotalRevenue = 0;
        Assert.That(ReportExporter.ToExcel(m), Is.Not.Empty);
    }

    [Test, Description("PDF: file hợp lệ (bắt đầu bằng %PDF) và có nội dung")]
    public void Pdf_IsValidPdfFile()
    {
        var bytes = ReportExporter.ToPdf(Sample());
        Assert.Multiple(() =>
        {
            Assert.That(bytes.Length, Is.GreaterThan(1000));
            Assert.That(System.Text.Encoding.ASCII.GetString(bytes, 0, 5), Is.EqualTo("%PDF-"));
        });
    }

    [Test, Description("PDF: báo cáo rỗng và nhóm theo đồ uống đều xuất được")]
    public void Pdf_EmptyAndProductReports_DoNotThrow()
    {
        var empty = Sample(); empty.Rows = [];
        Assert.Multiple(() =>
        {
            Assert.That(ReportExporter.ToPdf(empty), Is.Not.Empty);
            Assert.That(ReportExporter.ToPdf(Sample("product")), Is.Not.Empty);
        });
    }

    [Test, Description("Tên file xuất chứa khoảng ngày và kiểu nhóm")]
    public void FileBaseName_ContainsRangeAndGroup()
        => Assert.That(ReportExporter.FileBaseName(Sample("month")), Is.EqualTo("BaoCaoDoanhThu_20261201_20261207_month"));
}
