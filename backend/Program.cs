using Microsoft.EntityFrameworkCore;
using ScorePrediction.API.Data;
using ScorePrediction.API.ML;

var builder = WebApplication.CreateBuilder(args);

// ── Services ────────────────────────────────────────────────────────────────

builder.Services.AddControllers();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// CsvImportService is scoped (uses AppDbContext, which is scoped)
builder.Services.AddScoped<CsvImportService>();

// MlService is singleton — holds the loaded ITransformer in memory
builder.Services.AddSingleton<MlService>();

// CORS: allow the React frontend (port 3030 in Docker, port 5173 in dev)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// ── Build ────────────────────────────────────────────────────────────────────

var app = builder.Build();

// ── DB initialisation: EnsureCreated with retry for Docker startup race ──────

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    const int maxRetries = 12;
    for (int attempt = 1; attempt <= maxRetries; attempt++)
    {
        try
        {
            db.Database.EnsureCreated();
            logger.LogInformation("Database ready (attempt {attempt}).", attempt);
            break;
        }
        catch (Exception ex) when (attempt < maxRetries)
        {
            logger.LogWarning("DB not ready yet (attempt {attempt}/{max}): {msg}. Retrying in 5s...",
                attempt, maxRetries, ex.Message);
            Thread.Sleep(5_000);
        }
    }
}

// ── Middleware ────────────────────────────────────────────────────────────────

app.UseCors();
app.MapControllers();
app.Run();
