using DuanNet.Models;
using DuanNet.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DuanNet.Controllers;

[Authorize(Roles = "Admin")]
public class ReportsController(ReportQueryService reports) : Controller
{
    public async Task<IActionResult> Index(DateTime? from, DateTime? to, string groupBy = "day", CancellationToken ct = default)
    {
        var model = await reports.BuildAsync(from, to, groupBy, ct);
        if (model.From > model.To)
            ModelState.AddModelError("", "Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc.");
        return View(model);
    }

    /// <summary>Tải báo cáo Excel (.xlsx).</summary>
    public async Task<IActionResult> ExportExcel(DateTime? from, DateTime? to, string groupBy = "day", CancellationToken ct = default)
    {
        var model = await reports.BuildAsync(from, to, groupBy, ct);
        if (model.From > model.To) return BadRequest("Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc.");
        return File(ReportExporter.ToExcel(model),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ReportExporter.FileBaseName(model) + ".xlsx");
    }

    /// <summary>Tải báo cáo PDF.</summary>
    public async Task<IActionResult> ExportPdf(DateTime? from, DateTime? to, string groupBy = "day", CancellationToken ct = default)
    {
        var model = await reports.BuildAsync(from, to, groupBy, ct);
        if (model.From > model.To) return BadRequest("Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc.");
        return File(ReportExporter.ToPdf(model), "application/pdf", ReportExporter.FileBaseName(model) + ".pdf");
    }
}
