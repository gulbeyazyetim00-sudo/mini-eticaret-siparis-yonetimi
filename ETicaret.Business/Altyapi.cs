using System.Security.Claims;
using ETicaret.DataAccess.Interfaces;
using ETicaret.Data.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace ETicaret.Business;

/// <summary>FR-23/30: E-posta gönderimi. Demo için e-postalar gerçek SMTP yerine "logs/emails" klasörüne yazılır.</summary>
public interface IEmailService
{
    Task SendAsync(string to, string subject, string htmlBody);
}

public class FileEmailService : IEmailService
{
    private readonly ILogger<FileEmailService> _log;
    public FileEmailService(ILogger<FileEmailService> log) => _log = log;

    public async Task SendAsync(string to, string subject, string htmlBody)
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "logs", "emails");
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, $"{DateTime.Now:yyyyMMdd_HHmmss_fff}_{Sanitize(to)}.html");
        await File.WriteAllTextAsync(file, $"<p><b>Kime:</b> {to}<br/><b>Konu:</b> {subject}</p><hr/>{htmlBody}");
        _log.LogInformation("E-posta gönderildi (simülasyon): {To} - {Subject}", to, subject);
    }

    private static string Sanitize(string s) => string.Concat(s.Where(char.IsLetterOrDigit));
}

/// <summary>NFR-24: Kritik işlem logu</summary>
public interface IAuditService
{
    Task LogAsync(string islem, string tablo, string kayitId, string? eski, string? yeni);
}

public class AuditService : IAuditService
{
    private readonly IUnitOfWork _uow;
    private readonly IHttpContextAccessor _http;

    public AuditService(IUnitOfWork uow, IHttpContextAccessor http)
    {
        _uow = uow;
        _http = http;
    }

    public async Task LogAsync(string islem, string tablo, string kayitId, string? eski, string? yeni)
    {
        var user = _http.HttpContext?.User;
        await _uow.AuditLogs.AddAsync(new AuditLog
        {
            UserId = user?.FindFirstValue(ClaimTypes.NameIdentifier),
            KullaniciAdi = user?.Identity?.Name ?? "sistem",
            Islem = islem,
            Tablo = tablo,
            KayitId = kayitId,
            EskiDeger = eski,
            YeniDeger = yeni
        });
        await _uow.SaveAsync();
    }
}
