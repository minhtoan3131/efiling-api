using EFiling.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class MigrateOnStartupTests
{
    private readonly ApiFactory _factory;

    public MigrateOnStartupTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Startup_WithFlagOnEmptyDatabase_AppliesMigrationsAndSeedsOfficer()
    {
        var connectionString = _factory.ConnectionStringFor($"efiling_test_startup_{Guid.NewGuid():N}");
        await using var db = CreateDbContext(connectionString);
        await db.Database.EnsureDeletedAsync();

        try
        {
            await using var app = _factory.WithWebHostBuilder(builder => builder
                .UseSetting("ConnectionStrings:Default", connectionString)
                .UseSetting("Database:MigrateOnStartup", "true"));
            app.CreateClient();

            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
            Assert.True(await db.Users.AnyAsync(u => u.Email == "officer@example.com"));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static AppDbContext CreateDbContext(string connectionString) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseMySQL(connectionString).Options);
}