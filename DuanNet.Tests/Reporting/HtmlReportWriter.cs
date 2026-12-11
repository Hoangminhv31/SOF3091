using System.Net;
using System.Text;

namespace DuanNet.Tests.Reporting;

public static class HtmlReportWriter
{
    public static void Write(string path, IReadOnlyList<TestResultRecord> results, DateTime startedAt)
    {
        var total = results.Count;
        var passed = results.Count(r => r.Outcome == TestOutcome.Passed);
        var failed = results.Count(r => r.Outcome == TestOutcome.Failed);
        var skipped = results.Count(r => r.Outcome == TestOutcome.Skipped);
        var rate = total == 0 ? 0 : Math.Round(passed * 100.0 / total, 1);
        var totalSec = results.Sum(r => r.DurationMs) / 1000.0;
        var overallClass = failed > 0 ? "bad" : "good";
        var overallText = failed > 0 ? $"CÓ {failed} TEST LỖI" : "TẤT CẢ ĐỀU ĐẠT";

        var sb = new StringBuilder();
        sb.Append($$"""
<!DOCTYPE html>
<html lang="vi">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Báo cáo kiểm thử · DuanNet</title>
<style>
:root { --bg:#f5f3fb; --card:#fff; --text:#1f1b2e; --muted:#6b6880; --line:#e4e0f0;
        --good:#1f9d55; --bad:#d64545; --skip:#c98a00; --accent:#6b3fc9; }
@media (prefers-color-scheme: dark) {
  :root { --bg:#17141f; --card:#211d2d; --text:#ece9f6; --muted:#a29fb8; --line:#34304a; --accent:#a98bff; }
}
* { box-sizing: border-box; }
body { margin:0; font-family:"Segoe UI",system-ui,sans-serif; background:var(--bg); color:var(--text); }
header { background:linear-gradient(135deg,#5c2db8,#8a5cf0); color:#fff; padding:28px 32px; }
header h1 { margin:0 0 6px; font-size:24px; }
header p { margin:0; opacity:.9; font-size:14px; }
main { max-width:1200px; margin:0 auto; padding:24px 20px 60px; }
.banner { padding:14px 18px; border-radius:10px; font-weight:700; margin-bottom:18px; color:#fff; }
.banner.good { background:var(--good); } .banner.bad { background:var(--bad); }
.cards { display:grid; grid-template-columns:repeat(auto-fit,minmax(150px,1fr)); gap:12px; margin-bottom:22px; }
.card { background:var(--card); border:1px solid var(--line); border-radius:12px; padding:14px 16px; }
.card b { display:block; font-size:28px; }
.card span { color:var(--muted); font-size:13px; }
.card.good b { color:var(--good); } .card.bad b { color:var(--bad); } .card.skip b { color:var(--skip); }
.bar { height:10px; border-radius:6px; background:var(--line); overflow:hidden; margin:-6px 0 22px; }
.bar i { display:block; height:100%; background:var(--good); }
.filters { display:flex; gap:8px; flex-wrap:wrap; margin-bottom:14px; }
.filters button { border:1px solid var(--line); background:var(--card); color:var(--text); padding:7px 14px;
  border-radius:999px; cursor:pointer; font-size:13px; }
.filters button.active { background:var(--accent); color:#fff; border-color:var(--accent); }
table { width:100%; border-collapse:collapse; background:var(--card); border:1px solid var(--line); border-radius:12px; overflow:hidden; }
th, td { padding:10px 12px; text-align:left; font-size:13.5px; border-bottom:1px solid var(--line); vertical-align:top; }
th { background:rgba(107,63,201,.1); font-size:12px; text-transform:uppercase; letter-spacing:.04em; }
tr.row-failed td:first-child { border-left:4px solid var(--bad); }
tr.row-passed td:first-child { border-left:4px solid var(--good); }
tr.row-skipped td:first-child { border-left:4px solid var(--skip); }
.badge { display:inline-block; padding:2px 10px; border-radius:999px; font-size:12px; font-weight:700; color:#fff; }
.badge.passed { background:var(--good); } .badge.failed { background:var(--bad); } .badge.skipped { background:var(--skip); }
.tag { font-size:11px; padding:1px 8px; border-radius:6px; border:1px solid var(--line); color:var(--muted); }
.muted { color:var(--muted); }
details { margin-top:6px; }
summary { cursor:pointer; color:var(--accent); font-size:13px; }
pre { white-space:pre-wrap; word-break:break-word; background:rgba(214,69,69,.08); padding:10px; border-radius:8px;
      font-size:12px; margin:8px 0; max-height:260px; overflow:auto; }
.shot { max-width:100%; border:1px solid var(--line); border-radius:8px; margin-top:8px; cursor:zoom-in; }
.shot.zoom { cursor:zoom-out; max-width:none; width:100%; }
.hidden { display:none; }
.steps { margin-top:8px; }
.steps-table { margin-top:6px; font-size:12.5px; }
.steps-table th, .steps-table td { padding:6px 8px; }
td.pre { white-space:pre-line; word-break:break-word; min-width:190px; }
td.act-passed { color:var(--good); }
td.act-failed { color:var(--bad); font-weight:600; }
td.act-skipped { color:var(--skip); }
</style>
</head>
<body>
<header>
  <h1>Báo cáo kiểm thử · DuanNet (Mộc Market)</h1>
  <p>Chạy lúc {{startedAt:dd/MM/yyyy HH:mm:ss}} · Máy: {{E(Environment.MachineName)}} · .NET {{E(Environment.Version.ToString())}}</p>
</header>
<main>
<div class="banner {{overallClass}}">{{overallText}} — {{passed}}/{{total}} đạt ({{rate}}%)</div>
<div class="cards">
  <div class="card"><b>{{total}}</b><span>Tổng số test</span></div>
  <div class="card good"><b>{{passed}}</b><span>Đạt</span></div>
  <div class="card bad"><b>{{failed}}</b><span>Lỗi</span></div>
  <div class="card skip"><b>{{skipped}}</b><span>Bỏ qua</span></div>
  <div class="card"><b>{{totalSec:0.0}}s</b><span>Tổng thời gian</span></div>
</div>
<div class="bar"><i style="width:{{rate.ToString(System.Globalization.CultureInfo.InvariantCulture)}}%"></i></div>
<div class="filters">
  <button class="active" data-f="all">Tất cả ({{total}})</button>
  <button data-f="failed">Lỗi ({{failed}})</button>
  <button data-f="passed">Đạt ({{passed}})</button>
  <button data-f="skipped">Bỏ qua ({{skipped}})</button>
  <button data-g="Unit">Unit ({{results.Count(r => r.Group == "Unit")}})</button>
  <button data-g="UI">UI ({{results.Count(r => r.Group == "UI")}})</button>
</div>
<table>
<thead><tr><th>#</th><th>Nhóm</th><th>Lớp</th><th>Test</th><th>Kết quả mong đợi</th><th>Kết quả thực tế</th><th>Kết quả</th><th>Thời gian</th></tr></thead>
<tbody>
""");

        var i = 0;
        foreach (var r in results.OrderBy(r => r.Outcome == TestOutcome.Failed ? 0 : r.Outcome == TestOutcome.Skipped ? 1 : 2)
                                 .ThenBy(r => r.Group).ThenBy(r => r.ClassName).ThenBy(r => r.TestName))
        {
            i++;
            var cls = r.Outcome.ToString().ToLowerInvariant();
            var label = r.Outcome switch { TestOutcome.Passed => "ĐẠT", TestOutcome.Failed => "LỖI", _ => "BỎ QUA" };

            sb.Append($"<tr class=\"row row-{cls}\" data-o=\"{cls}\" data-group=\"{E(r.Group)}\">");
            sb.Append($"<td>{i}</td><td><span class=\"tag\">{E(r.Group)}</span></td><td>{E(r.ClassName)}</td>");
            sb.Append("<td><b>").Append(E(r.TestName)).Append("</b>");
            if (!string.IsNullOrWhiteSpace(r.Description))
                sb.Append("<div class=\"muted\">").Append(E(r.Description)).Append("</div>");

            if (r.Steps.Count > 0)
            {
                sb.Append("<details class=\"steps\" open><summary>Workflow: ").Append(r.Steps.Count).Append(" bước (mong đợi – thực tế)</summary>");
                sb.Append("<table class=\"steps-table\"><thead><tr><th>Bước</th><th>Kết quả mong đợi</th><th>Kết quả thực tế</th><th>KQ</th></tr></thead><tbody>");
                foreach (var st in r.Steps)
                {
                    var sc = st.Passed ? "passed" : "failed";
                    sb.Append("<tr><td><b>").Append(E(st.Name)).Append("</b></td>");
                    sb.Append("<td class=\"pre\">").Append(E(st.Expected)).Append("</td>");
                    sb.Append($"<td class=\"pre act-{sc}\">").Append(E(st.Actual)).Append("</td>");
                    sb.Append($"<td><span class=\"badge {sc}\">{(st.Passed ? "ĐẠT" : "LỖI")}</span></td></tr>");
                    if (!string.IsNullOrEmpty(st.ScreenshotPath) && File.Exists(st.ScreenshotPath))
                    {
                        sb.Append("<tr><td colspan=\"4\"><details><summary>Ảnh chụp bước này</summary><img class=\"shot\" alt=\"").Append(E(st.Name))
                          .Append("\" src=\"data:image/png;base64,").Append(Convert.ToBase64String(File.ReadAllBytes(st.ScreenshotPath))).Append("\"></details></td></tr>");
                    }
                }
                sb.Append("</tbody></table></details>");
            }

            if (r.Outcome != TestOutcome.Passed)
            {
                sb.Append("<details").Append(r.Outcome == TestOutcome.Failed ? " open" : "").Append("><summary>Chi tiết</summary>");
                if (!string.IsNullOrWhiteSpace(r.Message)) sb.Append("<pre>").Append(E(r.Message)).Append("</pre>");
                if (r.Outcome == TestOutcome.Failed && !string.IsNullOrWhiteSpace(r.StackTrace))
                    sb.Append("<details><summary>Stack trace</summary><pre>").Append(E(r.StackTrace)).Append("</pre></details>");
                if (!string.IsNullOrEmpty(r.ScreenshotPath) && File.Exists(r.ScreenshotPath))
                {
                    var b64 = Convert.ToBase64String(File.ReadAllBytes(r.ScreenshotPath));
                    sb.Append("<div class=\"muted\">Ảnh chụp màn hình lúc lỗi: ").Append(E(Path.GetFileName(r.ScreenshotPath))).Append("</div>");
                    sb.Append("<img class=\"shot\" alt=\"Ảnh chụp lúc lỗi\" src=\"data:image/png;base64,").Append(b64).Append("\">");
                }
                sb.Append("</details>");
            }

            sb.Append("</td>");
            sb.Append("<td class=\"pre\">").Append(E(r.Expected)).Append("</td>");
            sb.Append($"<td class=\"pre act-{cls}\">").Append(E(r.Actual)).Append("</td>");
            sb.Append($"<td><span class=\"badge {cls}\">{label}</span></td>");
            sb.Append($"<td>{r.DurationMs:0} ms</td></tr>\n");
        }

        sb.Append("""
</tbody>
</table>
</main>
<script>
(function () {
  var rows = Array.prototype.slice.call(document.querySelectorAll('tbody tr[data-o]'));
  var buttons = Array.prototype.slice.call(document.querySelectorAll('.filters button'));
  buttons.forEach(function (btn) {
    btn.addEventListener('click', function () {
      buttons.forEach(function (b) { b.classList.remove('active'); });
      btn.classList.add('active');
      var f = btn.getAttribute('data-f'), g = btn.getAttribute('data-g');
      rows.forEach(function (row) {
        var show = true;
        if (f && f !== 'all') show = row.getAttribute('data-o') === f;
        if (g) show = row.getAttribute('data-group') === g;
        row.classList.toggle('hidden', !show);
      });
    });
  });
  document.addEventListener('click', function (e) {
    if (e.target.classList && e.target.classList.contains('shot')) e.target.classList.toggle('zoom');
  });
})();
</script>
</body>
</html>
""");

        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static string E(string? s) => WebUtility.HtmlEncode(s ?? "");
}
