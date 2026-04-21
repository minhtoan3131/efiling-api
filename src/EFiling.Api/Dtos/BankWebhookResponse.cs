namespace EFiling.Api.Dtos;

public class BankWebhookResponse
{
    public const string Confirmed = "Confirmed";

    public const string AlreadyProcessed = "AlreadyProcessed";

    /// <summary>Confirmed: ghi nhận lần này. AlreadyProcessed: đã ghi nhận từ trước, không đổi gì.</summary>
    public string Result { get; set; } = string.Empty;
}