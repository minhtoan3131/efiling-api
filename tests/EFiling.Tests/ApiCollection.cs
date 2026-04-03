namespace EFiling.Tests;

/// <summary>
/// Các lớp kiểm thử dùng chung một <see cref="ApiFactory"/> (cùng một database kiểm thử)
/// nên phải chạy lần lượt, không chạy song song.
/// </summary>
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}