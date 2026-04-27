using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using EFiling.Api.Data;
using EFiling.Api.Entities;
using EFiling.Api.Signing;

namespace EFiling.Api.Services;

/// <summary>
/// Lập quyết định cấp văn bằng: dựng PDF, ký, rồi thêm bản ghi vào DbContext. Người gọi tự lưu.
/// </summary>
public class DecisionService
{
    private readonly AppDbContext _db;
    private readonly DecisionPdfGenerator _pdfGenerator;
    private readonly IDigitalSigner _signer;
    private readonly SigningCertificateProvider _certificates;

    public DecisionService(
        AppDbContext db,
        DecisionPdfGenerator pdfGenerator,
        IDigitalSigner signer,
        SigningCertificateProvider certificates)
    {
        _db = db;
        _pdfGenerator = pdfGenerator;
        _signer = signer;
        _certificates = certificates;
    }

    public Decision Issue(TrademarkApplication application, string officerName)
    {
        var applicationNumber = application.ApplicationNumber
                                ?? throw new InvalidOperationException("Đơn chưa có số đơn.");
        var now = DateTime.UtcNow;
        var number = $"QD-{applicationNumber}";

        // PDF chỉ sinh một lần: từng byte của nó là thứ được ký và được lưu.
        var pdf = _pdfGenerator.Generate(new DecisionPdfModel(
            number, applicationNumber, application.TrademarkName, application.NiceClasses,
            application.ApplicantName, now, officerName));

        var certificate = _certificates.Certificate;
        var signature = _signer.Sign(pdf, certificate);

        var decision = new Decision
        {
            ApplicationId = application.Id,
            DecisionNumber = number,
            PdfContent = pdf,
            FileHash = Convert.ToHexStringLower(SHA256.HashData(pdf)),
            Signature = Convert.ToBase64String(signature),
            CertificateThumbprint = certificate.Thumbprint,
            Certificate = Convert.ToBase64String(certificate.Export(X509ContentType.Cert)),
            SignedAt = now,
            CreatedAt = now
        };
        _db.Decisions.Add(decision);
        return decision;
    }
}
