using System.Text.Json.Serialization;

namespace EFiling.Api.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<ApplicationStatus>))]
public enum ApplicationStatus
{
    Draft,
    PendingPayment,
    Paid,
    UnderReview,
    Approved,
    Rejected
}