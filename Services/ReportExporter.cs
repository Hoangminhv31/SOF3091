using ClosedXML.Excel;
using DuanNet.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DuanNet.Services;

/// <summary>Xuất báo cáo doanh thu ra Excel (.xlsx) và PDF. Ảnh PNG được xuất phía trình duyệt từ biểu đồ.</summary>
public static class ReportExporter
{
    public static string GroupLabel(string groupBy) => groupBy switch
    {
        "product" => "Đồ uống", "staff" => "Nhân viên", "month" => "Tháng", _ => "Ngày"
    };

    public static string FileBaseName(ReportViewModel m) =>
        $"BaoCaoDoanhThu_{m.From:yyyyMMdd}_{m.To:yyyyMMdd}_{m.GroupBy}";

    public static byte[] ToExcel(ReportViewModel m)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Doanh thu");
        ws.Cell("A1").Value = "BÁO CÁO DOANH THU · MỘC MARKET";
        ws.Range("A1:D1").Merge().Style.Font.SetBold().Font.SetFontSize(16);
        ws.Cell("A2").Value = "Từ ngày"; ws.Cell("B2").Value = m.From.ToString("dd/MM/yyyy");
        ws.Cell("A3").Value = "Đến ngày"; ws.Cell("B3").Value = m.To.ToString("dd/MM/yyyy");
        ws.Cell("A4").Value = "Nhóm theo"; ws.Cell("B4").Value = GroupLabel(m.GroupBy);
        ws.Cell("A5").Value = "Tổng doanh thu"; ws.Cell("B5").Value = m.TotalRevenue;
        ws.Cell("A6").Value = "Hóa đơn hoàn tất"; ws.Cell("B6").Value = m.OrderCount;
        ws.Range("A2:A6").Style.Font.SetBold();
        ws.Cell("B5").Style.NumberFormat.Format = "#,##0 \"₫\"";
        ws.Range("B2:B6").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);

        var hasQty = m.GroupBy == "product";
        var headers = hasQty
            ? new[] { GroupLabel(m.GroupBy), "Số lượng bán", "Số hóa đơn", "Doanh thu" }
            : new[] { GroupLabel(m.GroupBy), "Số hóa đơn", "Doanh thu" };
        const int headerRow = 8;
        for (var i = 0; i < headers.Length; i++) ws.Cell(headerRow, i + 1).Value = headers[i];
        var head = ws.Range(headerRow, 1, headerRow, headers.Length);
        head.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(XLColor.FromHtml("#6D3FCB"));

        var r = headerRow + 1;
        foreach (var row in m.Rows)
        {
            var c = 1;
            ws.Cell(r, c++).Value = row.Label;
            if (hasQty) ws.Cell(r, c++).Value = row.Quantity;
            ws.Cell(r, c++).Value = row.OrderCount;
            ws.Cell(r, c).Value = row.Revenue;
            ws.Cell(r, c).Style.NumberFormat.Format = "#,##0";
            r++;
        }
        if (m.Rows.Count > 0)
        {
            var revCol = headers.Length;
            ws.Cell(r, 1).Value = "TỔNG";
            ws.Cell(r, revCol).FormulaA1 = $"SUM({ws.Cell(headerRow + 1, revCol).Address}:{ws.Cell(r - 1, revCol).Address})";
            ws.Cell(r, revCol).Style.NumberFormat.Format = "#,##0";
            ws.Range(r, 1, r, headers.Length).Style.Font.SetBold();
        }
        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public static byte[] ToPdf(ReportViewModel m)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var hasQty = m.GroupBy == "product";
        var doc = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(30);
            page.DefaultTextStyle(t => t.FontSize(10).FontFamily("Arial"));
            page.Header().Column(col =>
            {
                col.Item().Text("BÁO CÁO DOANH THU · MỘC MARKET").FontSize(16).Bold().FontColor("#6D3FCB");
                col.Item().Text($"Từ {m.From:dd/MM/yyyy} đến {m.To:dd/MM/yyyy} · Nhóm theo: {GroupLabel(m.GroupBy)}").FontColor("#555555");
                col.Item().PaddingTop(4).Text($"Tổng doanh thu: {m.TotalRevenue:N0} ₫   |   Hóa đơn hoàn tất: {m.OrderCount}").Bold();
            });
            page.Content().PaddingVertical(12).Table(t =>
            {
                t.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(3);
                    if (hasQty) c.RelativeColumn(1);
                    c.RelativeColumn(1);
                    c.RelativeColumn(2);
                });
                static IContainer Head(IContainer c) => c.Background("#6D3FCB").Padding(5);
                static IContainer Cell(IContainer c) => c.BorderBottom(0.5f).BorderColor("#DDDDDD").Padding(5);
                t.Header(h =>
                {
                    h.Cell().Element(Head).Text(GroupLabel(m.GroupBy)).FontColor("#FFFFFF").Bold();
                    if (hasQty) h.Cell().Element(Head).AlignRight().Text("Số lượng").FontColor("#FFFFFF").Bold();
                    h.Cell().Element(Head).AlignRight().Text("Số HĐ").FontColor("#FFFFFF").Bold();
                    h.Cell().Element(Head).AlignRight().Text("Doanh thu (₫)").FontColor("#FFFFFF").Bold();
                });
                foreach (var row in m.Rows)
                {
                    t.Cell().Element(Cell).Text(row.Label);
                    if (hasQty) t.Cell().Element(Cell).AlignRight().Text(row.Quantity.ToString());
                    t.Cell().Element(Cell).AlignRight().Text(row.OrderCount.ToString());
                    t.Cell().Element(Cell).AlignRight().Text(row.Revenue.ToString("N0"));
                }
                if (m.Rows.Count == 0)
                    t.Cell().ColumnSpan((uint)(hasQty ? 4 : 3)).Padding(8).Text("Không có dữ liệu hoàn tất trong khoảng thời gian này.").Italic();
            });
            page.Footer().AlignCenter().Text(x =>
            {
                x.Span($"Xuất lúc {StoreClock.ToVietnamTime(DateTime.UtcNow):dd/MM/yyyy HH:mm} · Trang ");
                x.CurrentPageNumber();
                x.Span(" / ");
                x.TotalPages();
            });
        }));
        return doc.GeneratePdf();
    }
}
