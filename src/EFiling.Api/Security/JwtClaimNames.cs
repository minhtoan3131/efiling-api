namespace EFiling.Api.Security;

/// <summary>
/// Tên các claim trong token.
/// </summary>
public static class JwtClaimNames
{
    public const string Subject = "sub";
    public const string Email = "email";
    public const string Role = "role";
}