using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using EFiling.Api.Data;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using EFiling.Api.Exceptions;
using EFiling.Api.Signing;

using Microsoft.EntityFrameworkCore;

namespace EFiling.Api.Services;

/// <summary>
/// Lập, đọc và kiểm tra quyết định cấp văn bằng. <c>Issue</c> chỉ thêm vào DbContext, người gọi tự lưu.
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

    public async Task<(byte[] Content, string FileName)> GetPdfAsync(string applicationNumber)
    {
        var decision = await FindAsync(applicationNumber);
        return (decision.PdfContent, $"{decision.DecisionNumber}.pdf");
    }

    public async Task<DecisionVerificationResponse> VerifyAsync(string applicationNumber)
    {
        var decision = await FindAsync(applicationNumber);
        var problems = new List<string>();

        // Hai kiểm tra độc lập: sửa file và sửa luôn mã băm vẫn bị chữ ký phát hiện.
        var hash = Convert.ToHexStringLower(SHA256.HashData(decision.PdfContent));
        if (!string.Equals(hash, decision.FileHash, StringComparison.Ordinal))
        {
            problems.Add("Nội dung file không khớp mã băm đã lưu.");
        }

        var subject = string.Empty;
        try
        {
            using var certificate =
                X509CertificateLoader.LoadCertificate(Convert.FromBase64String(decision.Certificate));
            subject = certificate.Subject;
            if (!_signer.Verify(decision.PdfContent, Convert.FromBase64String(decision.Signature), certificate))
            {
                problems.Add("Chữ ký không khớp với nội dung file.");
            }
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            problems.Add("Chữ ký hoặc chứng thư không đọc được.");
        }

        return new DecisionVerificationResponse
        {
            Valid = problems.Count == 0,
            FileHash = hash,
            SignedAt = decision.SignedAt,
            CertificateThumbprint = decision.CertificateThumbprint,
            CertificateSubject = subject,
            Message = problems.Count == 0
                ? "Chữ ký hợp lệ và nội dung file chưa bị thay đổi."
                : string.Join(" ", problems)
        };
    }

    private async Task<Decision> FindAsync(string applicationNumber)
    {
        return await _db.Decisions.AsNoTracking()
                   .FirstOrDefaultAsync(d => d.Application.ApplicationNumber == applicationNumber)
               ?? throw new NotFoundException($"Không tìm thấy quyết định của đơn {applicationNumber}.");
    }
}