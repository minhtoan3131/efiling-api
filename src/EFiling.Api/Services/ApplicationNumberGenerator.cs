using EFiling.Api.Data;
using EFiling.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace EFiling.Api.Services;

/// <summary>
/// Cấp số đơn dạng "4-{năm}-{số thứ tự 5 chữ số}".
/// </summary>
public class ApplicationNumberGenerator
{
    private readonly AppDbContext _db;

    public ApplicationNumberGenerator(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Tạo dòng bộ đếm của năm nếu chưa có. Phải gọi trước khi mở transaction: đặt trong transaction thì
    /// nhiều request cùng chạy sẽ deadlock.
    /// </summary>
    public async Task EnsureCounterAsync(int year)
    {
        if (_db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException("EnsureCounterAsync phải được gọi trước khi mở transaction.");
        }

        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT IGNORE INTO ApplicationCounters (`Year`, LastNumber) VALUES ({year}, 0)");
    }

    /// <summary>
    /// Khóa dòng bộ đếm, tăng một và trả số đơn mới. Phải gọi trong transaction; khóa giữ đến khi transaction kết thúc.
    /// </summary>
    public async Task<string> NextAsync(int year)
    {
        if (_db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("NextAsync phải được gọi trong một transaction.");
        }

        // Không nối thêm LINQ vào truy vấn này: EF có thể bọc thành truy vấn con và làm mất khóa.
        var rows = await _db.ApplicationCounters
            .FromSqlInterpolated($"SELECT `Year`, LastNumber FROM ApplicationCounters WHERE `Year` = {year} FOR UPDATE")
            .ToListAsync();
        var counter = rows.SingleOrDefault()
                      ?? throw new InvalidOperationException($"Chưa có bộ đếm cho năm {year}; hãy gọi EnsureCounterAsync trước.");

        counter.LastNumber++;
        await _db.SaveChangesAsync();

        return $"4-{year}-{counter.LastNumber:D5}";
    }
}