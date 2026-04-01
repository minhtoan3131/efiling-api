using System.Text.Json.Serialization;

namespace EFiling.Api.Entities;

/// <summary>
/// Vai trò của người dùng trong hệ thống.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<UserRole>))]
public enum UserRole
{
    /// <summary>Công dân: tạo, nộp và theo dõi đơn của mình.</summary>
    Citizen,

    /// <summary>Chuyên viên: thẩm định đơn đã nộp phí.</summary>
    Officer
}