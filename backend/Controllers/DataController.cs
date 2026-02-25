using Microsoft.AspNetCore.Mvc;
using ScorePrediction.API.Data;

namespace ScorePrediction.API.Controllers;

[ApiController]
[Route("api/data")]
public class DataController : ControllerBase
{
    private readonly CsvImportService _importService;

    public DataController(CsvImportService importService)
    {
        _importService = importService;
    }

    /// <summary>
    /// POST /api/data/import
    /// Clears the HocSinh table and re-imports all 180,000 rows from the CSV using SqlBulkCopy.
    /// Idempotent — safe to call multiple times.
    /// </summary>
    [HttpPost("import")]
    public async Task<IActionResult> Import(CancellationToken ct)
    {
        try
        {
            var rowsImported = await _importService.ImportAsync(ct);
            return Ok(new { message = "Import CSV thành công.", rowsImported });
        }
        catch (FileNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Lỗi import: {ex.Message}" });
        }
    }
}
