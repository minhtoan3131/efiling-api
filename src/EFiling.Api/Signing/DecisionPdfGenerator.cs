using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EFiling.Api.Signing;

public class DecisionPdfGenerator
{
    static DecisionPdfGenerator()
    {
        // Bản Community miễn phí cho cá nhân, học tập và tổ chức nhỏ; cơ quan nhà nước phải mua giấy phép khác.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Generate(DecisionPdfModel model)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2.5f, Unit.Centimetre);
                page.DefaultTextStyle(style => style.FontSize(12));

                page.Header().AlignCenter().Text("CƠ QUAN ĐĂNG KÝ NHÃN HIỆU (MÔ PHỎNG)").Bold();

                page.Content().PaddingVertical(1, Unit.Centimetre).Column(column =>
                {
                    column.Spacing(14);

                    column.Item().AlignCenter().Text("QUYẾT ĐỊNH").FontSize(18).Bold();
                    column.Item().AlignCenter().Text("Cấp văn bằng bảo hộ nhãn hiệu").FontSize(14).Bold();
                    column.Item().AlignCenter().Text($"Số: {model.DecisionNumber}");

                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(130);
                            columns.RelativeColumn();
                        });

                        AddRow(table, "Số đơn", model.ApplicationNumber);
                        AddRow(table, "Nhãn hiệu", model.TrademarkName);
                        AddRow(table, "Nhóm Nice", model.NiceClasses);
                        AddRow(table, "Chủ đơn", model.ApplicantName);
                    });

                    column.Item().Text(
                        $"Căn cứ kết quả thẩm định, nhãn hiệu \"{model.TrademarkName}\" của {model.ApplicantName} " +
                        "đáp ứng các điều kiện bảo hộ và được cấp văn bằng bảo hộ theo quyết định này.")
                        .Justify();

                    column.Item().AlignRight().Column(sign =>
                    {
                        sign.Item().AlignCenter().Text($"Ngày {model.IssuedAt:dd/MM/yyyy}");
                        sign.Item().AlignCenter().Text("Chuyên viên thẩm định").Bold();
                        sign.Item().AlignCenter().Text(model.OfficerName);
                    });
                });
            });
        });

        return document.GeneratePdf();
    }

    private static void AddRow(TableDescriptor table, string label, string value)
    {
        table.Cell().BorderBottom(0.5f).PaddingVertical(4).Text(label).Bold();
        table.Cell().BorderBottom(0.5f).PaddingVertical(4).Text(value);
    }
}
