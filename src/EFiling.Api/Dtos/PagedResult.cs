namespace EFiling.Api.Dtos;

/// <summary>
/// Một trang kết quả trong danh sách.
/// </summary>
/// <typeparam name="T">Kiểu của mỗi phần tử.</typeparam>
public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = [];

    /// <summary>Số thứ tự trang, bắt đầu từ 1.</summary>
    public int Page { get; set; }

    /// <summary>Số phần tử tối đa mỗi trang.</summary>
    public int Size { get; set; }

    /// <summary>Tổng số phần tử thỏa điều kiện lọc, trên tất cả các trang.</summary>
    public long TotalCount { get; set; }

    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)Size);
}