namespace EFiling.Api.Services;

public static class AuditActions
{
    public const string UserRegistered = "UserRegistered";
    public const string LoginSucceeded = "LoginSucceeded";
    public const string LoginFailed = "LoginFailed";
    public const string ApplicationCreated = "ApplicationCreated";
    public const string ApplicationUpdated = "ApplicationUpdated";
    public const string ApplicationDeleted = "ApplicationDeleted";
    public const string ApplicationSubmitted = "ApplicationSubmitted";
    public const string ReviewStarted = "ReviewStarted";
    public const string ApplicationApproved = "ApplicationApproved";
    public const string ApplicationRejected = "ApplicationRejected";
    public const string PaymentReceived = "PaymentReceived";
}