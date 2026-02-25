using System.Data;
using System.Globalization;
using System.Text;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ScorePrediction.API.Data;

/// <summary>
/// Imports DuLieu_DuBaoDiem.csv into the HocSinh table using SqlBulkCopy.
/// Processes the file in batches of 10,000 rows to avoid excessive memory usage.
/// </summary>
public class CsvImportService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly ILogger<CsvImportService> _logger;

    public CsvImportService(AppDbContext db, IConfiguration config, ILogger<CsvImportService> logger)
    {
        _db = db;
        _config = config;
        _logger = logger;
    }

    public async Task<int> ImportAsync(CancellationToken ct = default)
    {
        var csvPath = _config["CsvFilePath"] ?? "/app/data/DuLieu_DuBaoDiem.csv";
        if (!File.Exists(csvPath))
            throw new FileNotFoundException($"CSV file not found: {csvPath}");

        var connStr = _config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is not configured.");

        // ── Idempotent: clear existing rows ────────────────────────────────────
        _logger.LogInformation("Truncating HocSinh table...");
        await _db.Database.ExecuteSqlRawAsync("TRUNCATE TABLE HocSinh", ct);

        // ── Open BulkCopy connection ────────────────────────────────────────────
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync(ct);

        using var bulkCopy = new SqlBulkCopy(conn)
        {
            DestinationTableName = "HocSinh",
            BatchSize = 10_000,
            BulkCopyTimeout = 300
        };

        // Map DataTable columns → SQL Server columns (Id is IDENTITY, skip it)
        bulkCopy.ColumnMappings.Add("MaHocSinh",   "MaHocSinh");
        bulkCopy.ColumnMappings.Add("HoTen",        "HoTen");
        bulkCopy.ColumnMappings.Add("NamHoc",       "NamHoc");
        bulkCopy.ColumnMappings.Add("MonHoc",       "MonHoc");
        bulkCopy.ColumnMappings.Add("DiemHK1",      "DiemHK1");
        bulkCopy.ColumnMappings.Add("DiemCuoiNam",  "DiemCuoiNam");
        // DiemDuBao starts as NULL — not included in CSV, SQL Server default handles it

        // ── Stream CSV in batches ────────────────────────────────────────────────
        using var reader = new StreamReader(csvPath, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        await reader.ReadLineAsync(); // skip header row (BOM + "MaHocSinh,HoTen,...")

        var dt = BuildDataTable();
        int totalImported = 0;
        string? line;

        while ((line = await reader.ReadLineAsync()) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            var parts = line.Split(',');
            if (parts.Length < 5) continue;

            var row = dt.NewRow();
            row["MaHocSinh"]  = parts[0].Trim();
            row["HoTen"]      = parts[1].Trim();
            row["NamHoc"]     = int.Parse(parts[2].Trim(), CultureInfo.InvariantCulture);
            row["MonHoc"]     = parts[3].Trim();
            row["DiemHK1"]    = double.Parse(parts[4].Trim(), CultureInfo.InvariantCulture);

            // DiemCuoiNam is empty for NamHoc = 2025
            var diemCNRaw = parts.Length > 5 ? parts[5].Trim() : string.Empty;
            row["DiemCuoiNam"] = string.IsNullOrEmpty(diemCNRaw)
                ? DBNull.Value
                : (object)double.Parse(diemCNRaw, CultureInfo.InvariantCulture);

            dt.Rows.Add(row);

            if (dt.Rows.Count >= 10_000)
            {
                await bulkCopy.WriteToServerAsync(dt, ct);
                totalImported += dt.Rows.Count;
                dt.Clear(); // release memory before next batch
                _logger.LogInformation("Imported {total} rows so far...", totalImported);
            }
        }

        // flush remaining rows
        if (dt.Rows.Count > 0)
        {
            await bulkCopy.WriteToServerAsync(dt, ct);
            totalImported += dt.Rows.Count;
        }

        _logger.LogInformation("Import complete. Total rows: {total}", totalImported);
        return totalImported;
    }

    private static DataTable BuildDataTable()
    {
        var dt = new DataTable();
        dt.Columns.Add("MaHocSinh",  typeof(string));
        dt.Columns.Add("HoTen",      typeof(string));
        dt.Columns.Add("NamHoc",     typeof(int));
        dt.Columns.Add("MonHoc",     typeof(string));
        dt.Columns.Add("DiemHK1",    typeof(double));
        dt.Columns.Add("DiemCuoiNam", typeof(double));
        return dt;
    }
}
