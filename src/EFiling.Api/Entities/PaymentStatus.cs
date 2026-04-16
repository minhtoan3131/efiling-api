using System.Text.Json.Serialization;

namespace EFiling.Api.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<PaymentStatus>))]
public enum PaymentStatus
{
    Pending,
    Paid
}