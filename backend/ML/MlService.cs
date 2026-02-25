using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using ScorePrediction.API.Data;

namespace ScorePrediction.API.ML;

/// <summary>
/// Singleton ML service. Owns the MLContext and the loaded/trained ITransformer.
/// Uses IServiceScopeFactory to safely access the scoped AppDbContext.
/// </summary>
public class MlService
{
    private readonly MLContext _mlContext = new(seed: 42);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly string _modelPath;
    private readonly string _modelInfoPath;
    private readonly ILogger<MlService> _logger;

    // Guarded by _lock for thread safety
    private readonly SemaphoreSlim _lock = new(1, 1);
    private ITransformer? _model;
    private ModelInfo? _modelInfo;

    public MlService(IServiceScopeFactory scopeFactory, IConfiguration config, ILogger<MlService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _modelPath = config["ModelPath"] ?? "/app/mlmodel/score_model.zip";
        _modelInfoPath = Path.ChangeExtension(_modelPath, ".json");

        // Attempt to reload a previously saved model on startup
        if (File.Exists(_modelPath))
        {
            try
            {
                _model = _mlContext.Model.Load(_modelPath, out _);
                if (File.Exists(_modelInfoPath))
                    _modelInfo = JsonSerializer.Deserialize<ModelInfo>(File.ReadAllText(_modelInfoPath));

                _logger.LogInformation("ML model loaded from {path}", _modelPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Could not load existing model: {msg}", ex.Message);
            }
        }
    }

    // ────────────────────────────── TRAIN ────────────────────────────────────

    public async Task<ModelInfo> TrainAsync(CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // Load historical data (years 2022–2024) with known DiemCuoiNam
            _logger.LogInformation("Loading training data from DB...");
            var rawData = await db.HocSinh
                .Where(h => h.NamHoc >= 2022 && h.NamHoc <= 2024 && h.DiemCuoiNam.HasValue)
                .Select(h => new TrainingData
                {
                    DiemHK1 = (float)h.DiemHK1,
                    MonHoc = h.MonHoc,
                    DiemCuoiNam = (float)h.DiemCuoiNam!.Value
                })
                .ToListAsync(ct);

            if (rawData.Count == 0)
                throw new InvalidOperationException(
                    "Không có dữ liệu huấn luyện. Hãy import CSV trước (POST /api/data/import).");

            _logger.LogInformation("Training on {n} samples...", rawData.Count);

            var dataView = _mlContext.Data.LoadFromEnumerable(rawData);

            // 80 / 20 train-test split
            var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: 0.2, seed: 42);

            // Pipeline:
            //   1. OneHotEncoding: "MonHoc" (3 categories) → "MonHocEncoded" (float[3])
            //   2. Concatenate:   ["DiemHK1"(scalar), "MonHocEncoded"(vec3)] → "Features"(float[4])
            //   3. FastTree Regression trainer
            var pipeline = _mlContext.Transforms.Categorical
                .OneHotEncoding(outputColumnName: "MonHocEncoded", inputColumnName: "MonHoc")
                .Append(_mlContext.Transforms.Concatenate("Features", "DiemHK1", "MonHocEncoded"))
                .Append(_mlContext.Regression.Trainers.FastTree(
                    labelColumnName: "Label",
                    featureColumnName: "Features",
                    numberOfLeaves: 20,
                    numberOfTrees: 100,
                    minimumExampleCountPerLeaf: 5,
                    learningRate: 0.2));

            _model = pipeline.Fit(split.TrainSet);

            // Evaluate on test set
            var testPredictions = _model.Transform(split.TestSet);
            var metrics = _mlContext.Regression.Evaluate(testPredictions, labelColumnName: "Label");

            _logger.LogInformation(
                "Training complete — RMSE: {rmse:F4}, R²: {r2:F4}",
                metrics.RootMeanSquaredError, metrics.RSquared);

            // Persist model + metadata
            Directory.CreateDirectory(Path.GetDirectoryName(_modelPath)!);
            _mlContext.Model.Save(_model, split.TrainSet.Schema, _modelPath);

            _modelInfo = new ModelInfo
            {
                Rmse = Math.Round(metrics.RootMeanSquaredError, 4),
                RSquared = Math.Round(metrics.RSquared, 4),
                TrainedAt = DateTime.UtcNow,
                TrainingSamples = rawData.Count
            };
            File.WriteAllText(_modelInfoPath, JsonSerializer.Serialize(_modelInfo));

            return _modelInfo;
        }
        finally
        {
            _lock.Release();
        }
    }

    // ────────────────────────────── PREDICT ──────────────────────────────────

    public async Task<int> PredictAndSaveAsync(CancellationToken ct = default)
    {
        if (_model is null)
            throw new InvalidOperationException(
                "Model chưa được huấn luyện. Hãy gọi POST /api/ml/train trước.");

        await _lock.WaitAsync(ct);
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // Load all 2025 records (Id + features only)
            _logger.LogInformation("Loading 2025 records for prediction...");
            var records = await db.HocSinh
                .Where(h => h.NamHoc == 2025)
                .OrderBy(h => h.Id)
                .Select(h => new { h.Id, h.DiemHK1, h.MonHoc })
                .ToListAsync(ct);

            if (records.Count == 0) return 0;

            // Build input IDataView (dummy Label = 0, not used during Transform)
            var inputs = records.Select(r => new TrainingData
            {
                DiemHK1 = (float)r.DiemHK1,
                MonHoc = r.MonHoc,
                DiemCuoiNam = 0f
            }).ToList();

            var dataView = _mlContext.Data.LoadFromEnumerable(inputs);
            var scoreView = _model.Transform(dataView);

            var scores = _mlContext.Data
                .CreateEnumerable<PredictionOutput>(scoreView, reuseRowObject: false)
                .ToArray();

            // Map Id → predicted score
            var idToScore = new Dictionary<int, double>(records.Count);
            for (int i = 0; i < records.Count; i++)
            {
                var clamped = Math.Round(Math.Clamp((double)scores[i].Score, 0.0, 10.0), 1);
                idToScore[records[i].Id] = clamped;
            }

            // Batch update: 500 entities per SaveChanges to keep memory bounded
            const int batchSize = 500;
            var allIds = records.Select(r => r.Id).ToList();

            for (int i = 0; i < allIds.Count; i += batchSize)
            {
                var batchIds = allIds.Skip(i).Take(batchSize).ToList();
                var entities = await db.HocSinh
                    .Where(h => batchIds.Contains(h.Id))
                    .ToListAsync(ct);

                foreach (var entity in entities)
                    entity.DiemDuBao = idToScore[entity.Id];

                await db.SaveChangesAsync(ct);
                db.ChangeTracker.Clear(); // prevent memory accumulation across batches
            }

            _logger.LogInformation("Predicted and saved {n} rows.", records.Count);
            return records.Count;
        }
        finally
        {
            _lock.Release();
        }
    }

    // ─────────────────────────────────────────────────────────────────────────

    public ModelInfo? GetModelInfo() => _modelInfo;
}
