using EFiling.Api.Entities;
using EFiling.Api.Exceptions;
using EFiling.Api.Workflow;

namespace EFiling.Tests;

/// <summary>
/// Kiểm thử quy tắc chuyển trạng thái. Không cần database nên chạy rất nhanh.
/// </summary>
public class ApplicationWorkflowTests
{
    // Đúng năm cách chuyển được phép; mọi cách khác đều bị chặn.
    private static readonly (ApplicationStatus From, ApplicationStatus To)[] ValidTransitions =
    [
        (ApplicationStatus.Draft, ApplicationStatus.PendingPayment),
        (ApplicationStatus.PendingPayment, ApplicationStatus.Paid),
        (ApplicationStatus.Paid, ApplicationStatus.UnderReview),
        (ApplicationStatus.UnderReview, ApplicationStatus.Approved),
        (ApplicationStatus.UnderReview, ApplicationStatus.Rejected)
    ];

    /// <summary>Mọi cặp (trạng thái hiện tại, trạng thái mới): 6 x 6 = 36 cặp.</summary>
    public static TheoryData<ApplicationStatus, ApplicationStatus> AllPairs()
    {
        var data = new TheoryData<ApplicationStatus, ApplicationStatus>();
        foreach (var from in Enum.GetValues<ApplicationStatus>())
        {
            foreach (var to in Enum.GetValues<ApplicationStatus>())
            {
                data.Add(from, to);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(AllPairs))]
    public void CanTransition_AllowsOnlyDefinedTransitions(ApplicationStatus from, ApplicationStatus to)
    {
        var expected = ValidTransitions.Contains((from, to));

        Assert.Equal(expected, ApplicationWorkflow.CanTransition(from, to));
    }

    [Theory]
    [MemberData(nameof(AllPairs))]
    public void EnsureCanTransition_ThrowsConflictOnlyForInvalidTransitions(ApplicationStatus from, ApplicationStatus to)
    {
        var attempt = () => ApplicationWorkflow.EnsureCanTransition(from, to);

        if (ValidTransitions.Contains((from, to)))
        {
            attempt();
        }
        else
        {
            Assert.Throws<ConflictException>(attempt);
        }
    }

    [Theory]
    [InlineData(ApplicationStatus.Approved)]
    [InlineData(ApplicationStatus.Rejected)]
    public void FinalStatuses_CannotMoveToAnyOtherStatus(ApplicationStatus finalStatus)
    {
        foreach (var to in Enum.GetValues<ApplicationStatus>())
        {
            Assert.False(ApplicationWorkflow.CanTransition(finalStatus, to));
        }
    }

    [Fact]
    public void EnsureCanTransition_InvalidTransition_MessageNamesBothStatuses()
    {
        var ex = Assert.Throws<ConflictException>(
            () => ApplicationWorkflow.EnsureCanTransition(ApplicationStatus.Draft, ApplicationStatus.Approved));

        Assert.Contains("Draft", ex.Message);
        Assert.Contains("Approved", ex.Message);
    }
}
