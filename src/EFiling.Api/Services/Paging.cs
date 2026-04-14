namespace EFiling.Api.Services;

/// <summary>
/// Chuẩn hóa tham số phân trang dùng chung cho các danh sách.
/// </summary>
public static class Paging
{
    public const int MaxPageSize = 50;

    /// <summary>Đưa page và size về khoảng hợp lệ; page bị chặn trên để (page - 1) * size không tràn int.</summary>
    public static (int Page, int Size) Normalize(int page, int size) =>
        (Math.Clamp(page, 1, int.MaxValue / MaxPageSize), Math.Clamp(size, 1, MaxPageSize));
}
