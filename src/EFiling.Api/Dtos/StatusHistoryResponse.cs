using EFiling.Api.Entities;

namespace EFiling.Api.Dtos;

public class StatusHistoryResponse
{
    public ApplicationStatus? FromStatus { get; set; }

    public ApplicationStatus ToStatus { get; set; }

    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }

    public static StatusHistoryResponse From(StatusHistory history) => new()
    {
        FromStatus = history.FromStatus,
        ToStatus = history.ToStatus,
        Note = history.Note,
        CreatedAt = history.CreatedAt
    };
}