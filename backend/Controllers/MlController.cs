using Microsoft.AspNetCore.Mvc;
using ScorePrediction.API.ML;

namespace ScorePrediction.API.Controllers;

[ApiController]
[Route("api/ml")]
public class MlController : ControllerBase
{
    private readonly MlService _mlService;

    public MlController(MlService mlService)
    {
        _mlService = mlService;
    }

    /// <summary>
    /// POST /api/ml/train
    /// Trains the FastTree regression model on 2022–2024 data and returns evaluation metrics.
    /// </summary>
    [HttpPost("train")]
    public async Task<IActionResult> Train(CancellationToken ct)
    {
        try
        {
            var info = await _mlService.TrainAsync(ct);
            return Ok(new
            {
                message = "Huấn luyện mô hình thành công.",
                rmse = info.Rmse,
                rSquared = info.RSquared,
                trainingSamples = info.TrainingSamples,
                trainedAt = info.TrainedAt
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Lỗi huấn luyện: {ex.Message}" });
        }
    }

    /// <summary>
    /// POST /api/ml/predict
    /// Runs batch prediction for all 2025 records and persists DiemDuBao to the DB.
    /// </summary>
    [HttpPost("predict")]
    public async Task<IActionResult> Predict(CancellationToken ct)
    {
        try
        {
            var rowsPredicted = await _mlService.PredictAndSaveAsync(ct);
            return Ok(new
            {
                message = "Dự báo điểm cuối năm 2025 hoàn tất.",
                rowsPredicted
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Lỗi dự báo: {ex.Message}" });
        }
    }

    /// <summary>
    /// GET /api/ml/model-info
    /// Returns metadata of the currently loaded model (RMSE, R², trained-at timestamp).
    /// </summary>
    [HttpGet("model-info")]
    public IActionResult GetModelInfo()
    {
        var info = _mlService.GetModelInfo();
        if (info is null)
            return Ok(new { message = "Chưa có model được huấn luyện." });

        return Ok(new
        {
            rmse = info.Rmse,
            rSquared = info.RSquared,
            trainingSamples = info.TrainingSamples,
            trainedAt = info.TrainedAt
        });
    }
}
