using EFiling.Api.Entities;
using EFiling.Api.Exceptions;

namespace EFiling.Api.Workflow;

/// <summary>
/// Quy tắc chuyển trạng thái của đơn.
/// </summary>
public static class ApplicationWorkflow
{
    // Approved và Rejected là trạng thái cuối nên không có mục đi tiếp.
    private static readonly Dictionary<ApplicationStatus, ApplicationStatus[]> AllowedTransitions = new()
    {
        [ApplicationStatus.Draft] = [ApplicationStatus.PendingPayment],
        [ApplicationStatus.PendingPayment] = [ApplicationStatus.Paid],
        [ApplicationStatus.Paid] = [ApplicationStatus.UnderReview],
        [ApplicationStatus.UnderReview] = [ApplicationStatus.Approved, ApplicationStatus.Rejected]
    };

    /// <summary>Cho biết có được chuyển từ trạng thái <paramref name="from"/> sang <paramref name="to"/> hay không.</summary>
    public static bool CanTransition(ApplicationStatus from, ApplicationStatus to)
    {
        return AllowedTransitions.TryGetValue(from, out var targets) && targets.Contains(to);
    }

    /// <summary>Báo lỗi xung đột (HTTP 409) nếu việc chuyển trạng thái không hợp lệ.</summary>
    public static void EnsureCanTransition(ApplicationStatus from, ApplicationStatus to)
    {
        if (!CanTransition(from, to))
        {
            throw new ConflictException($"Không thể chuyển đơn từ trạng thái {from} sang {to}.");
        }
    }
}