using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScorePrediction.API.Data;

namespace ScorePrediction.API.Controllers;

[ApiController]
[Route("api/scores")]
public class ScoresController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<ScoresController> _logger;

    public ScoresController(AppDbContext db, ILogger<ScoresController> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// GET /api/scores/export-2025
    /// Generates and streams a formatted .xlsx file containing all 2025 student
    /// records with their ML-predicted DiemCuoiNam values.
    /// </summary>
    [HttpGet("export-2025")]
    public async Task<IActionResult> Export2025(CancellationToken ct)
    {
        // ── Fetch all 2025 records ───────────────────────────────────────────
        var records = await _db.HocSinh
            .AsNoTracking()
            .Where(h => h.NamHoc == 2025)
            .OrderBy(h => h.MaHocSinh)
            .ThenBy(h => h.MonHoc)
            .ToListAsync(ct);

        _logger.LogInformation("Exporting {count} records for 2025 to Excel.", records.Count);

        // ── Build workbook ───────────────────────────────────────────────────
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Dự báo 2025");

        // ── Column definitions ───────────────────────────────────────────────
        var columns = new[]
        {
            ("Mã Học Sinh",        14),
            ("Họ Tên",             30),
            ("Năm Học",            10),
            ("Môn Học",            14),
            ("Điểm HK1",           12),
            ("Điểm CN (Dự báo)",   18),
        };

        // ── Header row (row 1) ───────────────────────────────────────────────
        for (int c = 0; c < columns.Length; c++)
        {
            var cell = ws.Cell(1, c + 1);
            cell.Value = columns[c].Item1;
            ws.Column(c + 1).Width = columns[c].Item2;
        }

        // Style: dark blue background, white bold text, centred
        var headerRange = ws.Range(1, 1, 1, columns.Length);
        headerRange.Style.Font.Bold             = true;
        headerRange.Style.Font.FontSize         = 11;
        headerRange.Style.Font.FontColor        = XLColor.White;
        headerRange.Style.Fill.BackgroundColor  = XLColor.FromHtml("#1F4E79");
        headerRange.Style.Alignment.Horizontal  = XLAlignmentHorizontalValues.Center;
        headerRange.Style.Alignment.Vertical    = XLAlignmentVerticalValues.Center;
        ws.Row(1).Height = 22;

        // Freeze the header row so it stays visible while scrolling
        ws.SheetView.Freeze(1, 0);

        // ── Data rows ────────────────────────────────────────────────────────
        // Alternate row tint: light blue (#EBF3FB) on even rows
        var evenFill  = XLColor.FromHtml("#EBF3FB");
        var scoreFmt  = "0.0";

        for (int i = 0; i < records.Count; i++)
        {
            var r   = records[i];
            int row = i + 2;

            ws.Cell(row, 1).Value = r.MaHocSinh;
            ws.Cell(row, 2).Value = r.HoTen;
            ws.Cell(row, 3).Value = r.NamHoc;
            ws.Cell(row, 4).Value = r.MonHoc;
            ws.Cell(row, 5).Value = r.DiemHK1;
            ws.Cell(row, 5).Style.NumberFormat.Format = scoreFmt;

            if (r.DiemDuBao.HasValue)
            {
                ws.Cell(row, 6).Value = r.DiemDuBao.Value;
                ws.Cell(row, 6).Style.NumberFormat.Format = scoreFmt;
                // Colour-code the predicted score: red < 5, amber 5–6.4, green ≥ 6.5
                ws.Cell(row, 6).Style.Font.Bold      = true;
                ws.Cell(row, 6).Style.Font.FontColor =
                    r.DiemDuBao.Value < 5.0  ? XLColor.FromHtml("#C00000") :
                    r.DiemDuBao.Value < 6.5  ? XLColor.FromHtml("#9C5700") :
                                               XLColor.FromHtml("#375623");
            }
            else
            {
                ws.Cell(row, 6).Value = "Chưa dự báo";
                ws.Cell(row, 6).Style.Font.Italic     = true;
                ws.Cell(row, 6).Style.Font.FontColor  = XLColor.Gray;
            }

            // Alternate row fill (even rows → light blue tint)
            if (row % 2 == 0)
                ws.Row(row).Style.Fill.BackgroundColor = evenFill;
        }

        // ── Thin border around all data cells (header + data) ────────────────
        if (records.Count > 0)
        {
            var tableRange = ws.Range(1, 1, records.Count + 1, columns.Length);
            tableRange.Style.Border.InsideBorder      = XLBorderStyleValues.Thin;
            tableRange.Style.Border.OutsideBorder     = XLBorderStyleValues.Medium;
            tableRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#BDD7EE");
        }

        // ── Summary row ──────────────────────────────────────────────────────
        int summaryRow = records.Count + 2;
        ws.Cell(summaryRow, 1).Value = $"Tổng cộng: {records.Count:N0} học sinh · Năm 2025";
        ws.Cell(summaryRow, 1).Style.Font.Italic    = true;
        ws.Cell(summaryRow, 1).Style.Font.FontColor = XLColor.DimGray;
        ws.Range(summaryRow, 1, summaryRow, columns.Length).Merge();

        // ── Stream to response ───────────────────────────────────────────────
        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Seek(0, SeekOrigin.Begin);

        return File(
            stream,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "DuBaoDiem_2025.xlsx");
    }
}
