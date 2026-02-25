using Microsoft.ML.Data;

namespace ScorePrediction.API.ML;

/// <summary>Input schema for training. [ColumnName("Label")] maps DiemCuoiNam to the default label slot.</summary>
public class TrainingData
{
    [ColumnName("DiemHK1")]
    public float DiemHK1 { get; set; }

    [ColumnName("MonHoc")]
    public string MonHoc { get; set; } = string.Empty;

    [ColumnName("Label")]
    public float DiemCuoiNam { get; set; }
}

/// <summary>Output schema — ML.NET regression trainers always write their output to "Score".</summary>
public class PredictionOutput
{
    [ColumnName("Score")]
    public float Score { get; set; }
}

/// <summary>Persisted model metadata (saved alongside score_model.zip).</summary>
public class ModelInfo
{
    public double Rmse { get; set; }
    public double RSquared { get; set; }
    public DateTime TrainedAt { get; set; }
    public int TrainingSamples { get; set; }
}
