using EFiling.Api.Payments;

namespace EFiling.Tests;

/// <summary>
/// Kiểm thử chuỗi nội dung VietQR.
/// </summary>
public class VietQrBuilderTests
{
    private const string BankBin = "123456";
    private const string AccountNumber = "0123456789";
    private const string PaymentCode = "4-2026-00001";

    [Fact]
    public void Crc16_StandardCheckValue()
    {
        // Giá trị chuẩn của CRC-16/CCITT-FALSE với chuỗi "123456789".
        Assert.Equal("29B1", VietQrBuilder.Crc16("123456789"));
    }

    [Fact]
    public void Build_PutsEveryFieldInPlace()
    {
        var content = VietQrBuilder.Build(BankBin, AccountNumber, 1_000_000, PaymentCode);

        var expectedWithoutCrc =
            "000201" +                       // 00: phiên bản
            "010212" +                       // 01: mã QR động (có số tiền)
            "3854" +                         // 38: thông tin tài khoản thụ hưởng, dài 54
            "0010A000000727" +               //   00: mã dịch vụ chuyển nhanh
            "0124" +                         //   01: ngân hàng và tài khoản, dài 24
            "0006123456" +                   //     00: mã ngân hàng
            "01100123456789" +               //     01: số tài khoản
            "0208QRIBFTTA" +                 //   02: chuyển nhanh đến tài khoản
            "5303704" +                      // 53: tiền tệ VND
            "54071000000" +                  // 54: số tiền
            "5802VN" +                       // 58: quốc gia
            "62160812" + PaymentCode +       // 62: nội dung chuyển khoản
            "6304";                          // 63: CRC, 4 ký tự theo sau

        Assert.StartsWith(expectedWithoutCrc, content);
        Assert.Equal(expectedWithoutCrc.Length + 4, content.Length);
    }

    [Fact]
    public void Build_EndsWithValidCrc()
    {
        var content = VietQrBuilder.Build(BankBin, AccountNumber, 1_000_000, PaymentCode);

        var body = content[..^4];
        Assert.Equal(VietQrBuilder.Crc16(body), content[^4..]);
    }

    [Fact]
    public void Build_ChangingAmount_ChangesContentAndCrc()
    {
        var a = VietQrBuilder.Build(BankBin, AccountNumber, 1_000_000, PaymentCode);
        var b = VietQrBuilder.Build(BankBin, AccountNumber, 1_000_001, PaymentCode);

        Assert.NotEqual(a, b);
        Assert.NotEqual(a[^4..], b[^4..]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Build_NonPositiveAmount_Throws(long amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => VietQrBuilder.Build(BankBin, AccountNumber, amount, PaymentCode));
    }

    [Fact]
    public void Build_ValueLongerThan99Characters_Throws()
    {
        var tooLong = new string('9', 100);

        Assert.Throws<ArgumentException>(
            () => VietQrBuilder.Build(BankBin, AccountNumber, 1_000_000, tooLong));
    }
}
