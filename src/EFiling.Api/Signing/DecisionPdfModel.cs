namespace EFiling.Api.Signing;

public record DecisionPdfModel(
    string DecisionNumber,
    string ApplicationNumber,
    string TrademarkName,
    string NiceClasses,
    string ApplicantName,
    DateTime IssuedAt,
    string OfficerName);