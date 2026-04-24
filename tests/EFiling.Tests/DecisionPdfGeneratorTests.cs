using System.Text;
using EFiling.Api.Signing;

namespace EFiling.Tests;

public class DecisionPdfGeneratorTests
{
    private static readonly DecisionPdfModel Model = new(
        "QD-4-2026-00001",
        "4-2026-00001",
        "Cà phê Ánh Dương",
        "30, 43",
        "Nguyễn Thị Mai",
        new DateTime(2026, 4, 24, 0, 0, 0, DateTimeKind.Utc),
        "Trần Văn Bình");

    [Fact]
    public void Generate_ReturnsPdfDocument()
    {
        var pdf = new DecisionPdfGenerator().Generate(Model);

        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
        Assert.True(pdf.Length > 1_000, $"PDF chỉ có {pdf.Length} byte.");
    }

    [Fact]
    public async Task Generate_AtDifferentSeconds_ProducesDifferentBytes()
    {
        var generator = new DecisionPdfGenerator();

        var first = generator.Generate(Model);
        await Task.Delay(TimeSpan.FromMilliseconds(1100));
        var second = generator.Generate(Model);

        // Metadata ghi thời điểm tạo (chính xác tới giây), nên không thể sinh lại PDF để so sánh.
        Assert.NotEqual(first, second);
    }
}