using System.Globalization;
using System.Text;

namespace EFiling.Api.Payments;

/// <summary>
/// Dựng chuỗi nội dung mã QR chuyển khoản theo cấu trúc VietQR (EMVCo).
/// </summary>
public static class VietQrBuilder
{
    public static string Build(string bankBin, string accountNumber, long amount, string paymentCode)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        var beneficiary = Field("00", bankBin) + Field("01", accountNumber);
        var accountInfo = Field("00", "A000000727")
                          + Field("01", beneficiary)
                          + Field("02", "QRIBFTTA");

        var payload = Field("00", "01")
                      + Field("01", "12")
                      + Field("38", accountInfo)
                      + Field("53", "704")
                      + Field("54", amount.ToString(CultureInfo.InvariantCulture))
                      + Field("58", "VN")
                      + Field("62", Field("08", paymentCode))
                      + "6304";

        return payload + Crc16(payload);
    }

    /// <summary>CRC16-CCITT (đa thức 0x1021, giá trị đầu 0xFFFF); trả về 4 chữ số hex in hoa.</summary>
    public static string Crc16(string text)
    {
        ushort crc = 0xFFFF;
        foreach (var b in Encoding.UTF8.GetBytes(text))
        {
            crc ^= (ushort)(b << 8);
            for (var i = 0; i < 8; i++)
            {
                crc = (crc & 0x8000) != 0
                    ? (ushort)((crc << 1) ^ 0x1021)
                    : (ushort)(crc << 1);
            }
        }

        return crc.ToString("X4");
    }

    // Một trường: mã 2 ký tự, độ dài 2 chữ số, rồi giá trị.
    private static string Field(string tag, string value)
    {
        if (value.Length > 99)
        {
            throw new ArgumentException($"Giá trị của trường {tag} dài quá 99 ký tự.");
        }

        return $"{tag}{value.Length:D2}{value}";
    }
}