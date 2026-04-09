namespace EFiling.Api.Entities;

/// <summary>
/// Bộ đếm số đơn, mỗi năm một dòng.
/// </summary>
public class ApplicationCounter
{
    /// <summary>Năm (UTC).</summary>
    public int Year { get; set; }

    /// <summary>Số thứ tự đã cấp gần nhất; 0 là chưa cấp số nào.</summary>
    public int LastNumber { get; set; }
}