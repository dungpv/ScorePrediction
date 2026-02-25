using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScorePrediction.API.Data;

namespace ScorePrediction.API.Controllers;

[ApiController]
[Route("api/hocsinh")]
public class HocSinhController : ControllerBase
{
    private readonly AppDbContext _db;

    public HocSinhController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// GET /api/hocsinh?page=1&pageSize=50&namHoc=2025&monHoc=Toán
    /// Server-side pagination with optional filters.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] int? namHoc = null,
        [FromQuery] string? monHoc = null,
        CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 200) pageSize = 50;

        var query = _db.HocSinh.AsNoTracking().AsQueryable();

        if (namHoc.HasValue)
            query = query.Where(h => h.NamHoc == namHoc.Value);

        if (!string.IsNullOrWhiteSpace(monHoc))
            query = query.Where(h => h.MonHoc == monHoc);

        var total = await query.CountAsync(ct);
        var data = await query
            .OrderBy(h => h.MaHocSinh)
            .ThenBy(h => h.NamHoc)
            .ThenBy(h => h.MonHoc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return Ok(new
        {
            data,
            total,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(total / (double)pageSize)
        });
    }

    /// <summary>
    /// GET /api/hocsinh/{maHocSinh}
    /// Returns all rows (4 years × 3 subjects = 12 records) for one student.
    /// </summary>
    [HttpGet("{maHocSinh}")]
    public async Task<IActionResult> GetByMaHocSinh(string maHocSinh, CancellationToken ct)
    {
        var data = await _db.HocSinh
            .AsNoTracking()
            .Where(h => h.MaHocSinh == maHocSinh)
            .OrderBy(h => h.NamHoc)
            .ThenBy(h => h.MonHoc)
            .ToListAsync(ct);

        if (data.Count == 0)
            return NotFound(new { message = $"Không tìm thấy học sinh: {maHocSinh}" });

        return Ok(data);
    }
}
