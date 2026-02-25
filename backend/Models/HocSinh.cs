namespace ScorePrediction.API.Models;

public class HocSinh
{
    public int Id { get; set; }
    public string MaHocSinh { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public int NamHoc { get; set; }
    public string MonHoc { get; set; } = string.Empty;
    public double DiemHK1 { get; set; }
    public double? DiemCuoiNam { get; set; }

    /// <summary>Điểm dự báo từ ML.NET (chỉ có giá trị với NamHoc = 2025).</summary>
    public double? DiemDuBao { get; set; }
}
