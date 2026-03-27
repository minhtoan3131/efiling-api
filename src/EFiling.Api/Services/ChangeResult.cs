namespace EFiling.Api.Services;

/// <summary>
/// Kết quả của thao tác sửa hoặc xóa đơn.
/// </summary>
public enum ChangeResult
{
    Success,
    NotFound,
    NotDraft
}