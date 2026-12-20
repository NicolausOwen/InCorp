using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using UT_WMSDotnet.Data;
using UT_WMSDotnet.Models;
using WMS_UnitedTracors_Blazor.Helpers;

namespace WMS_UnitedTracors_Blazor.Services;

public class PasswordResetService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PasswordResetService> _logger;

    public PasswordResetService(
        IDbContextFactory<ApplicationDbContext> factory,
        IEmailService emailService,
        IConfiguration configuration,
        ILogger<PasswordResetService> logger)
    {
        _factory = factory;
        _emailService = emailService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<(bool Success, string? ErrorMessage)> RequestPasswordResetAsync(string email, string? baseUri = null)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return (false, "Silakan masukkan alamat email.");
        }

        string trimmedEmail = email.Trim().ToLowerInvariant();

        using var context = _factory.CreateDbContext();
        var user = await context.Users.FirstOrDefaultAsync(u => u.email != null && u.email.Trim().ToLower() == trimmedEmail);
        if (user == null)
        {
            return (false, "Alamat email tidak terdaftar di database. Pastikan Anda memasukkan email yang sudah terdaftar pada akun WMS.");
        }

        // Invalidate any existing unused tokens for this email
        var existingTokens = await context.PasswordResetTokens
            .Where(t => t.Email.ToLower() == trimmedEmail && !t.IsUsed)
            .ToListAsync();

        foreach (var existing in existingTokens)
        {
            existing.IsUsed = true;
        }

        // Generate secure 64-character URL-safe cryptographic token
        string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

        var now = WibHelper.Now;
        var resetToken = new PasswordResetToken
        {
            Email = user.email,
            Token = token,
            Expiration = now.AddMinutes(15),
            IsUsed = false,
            CreatedAt = now
        };

        context.PasswordResetTokens.Add(resetToken);
        await context.SaveChangesAsync();

        // Determine base URL
        string effectiveBaseUrl = !string.IsNullOrWhiteSpace(baseUri) 
            ? baseUri.TrimEnd('/') 
            : (_configuration["AppUrl"]?.TrimEnd('/') ?? "https://incorp.elomate.com");

        string resetLink = $"{effectiveBaseUrl}/reset-password?token={token}";

        // Prepare email HTML template with United Tractors InCorp WMS branding
        string emailSubject = "Atur Ulang Password Akun - WMS InCorp United Tractors";
        string emailBody = $@"
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset='utf-8'>
            <meta name='viewport' content='width=device-width, initial-scale=1.0'>
            <title>Reset Password - WMS InCorp</title>
        </head>
        <body style='margin: 0; padding: 0; background-color: #faf9f5; font-family: ""DM Sans"", -apple-system, BlinkMacSystemFont, ""Segoe UI"", Roboto, Helvetica, Arial, sans-serif; color: #1a1a1a;'>
            <table role='presentation' width='100%' cellspacing='0' cellpadding='0' style='background-color: #faf9f5; padding: 40px 15px;'>
                <tr>
                    <td align='center'>
                        <table role='presentation' width='100%' style='max-width: 560px; background-color: #ffffff; border-radius: 16px; border: 1px solid #e5e3dc; overflow: hidden; box-shadow: 0 4px 20px rgba(0, 0, 0, 0.04);'>
                            <!-- Header -->
                            <tr>
                                <td style='background-color: #1a1a1a; padding: 28px 24px; text-align: center;'>
                                    <h1 style='margin: 0; color: #ffcc00; font-size: 22px; font-weight: 800; letter-spacing: -0.02em;'>UNITED TRACTORS</h1>
                                    <p style='margin: 4px 0 0 0; color: #a09e99; font-size: 13px; font-weight: 500;'>Corporate University (CorpU) &bull; InCorp WMS</p>
                                </td>
                            </tr>
                            <!-- Content -->
                            <tr>
                                <td style='padding: 36px 32px;'>
                                    <h2 style='margin: 0 0 12px 0; color: #1a1a1a; font-size: 20px; font-weight: 700;'>Permintaan Reset Password</h2>
                                    <p style='margin: 0 0 20px 0; color: #52525b; font-size: 14px; line-height: 1.6;'>
                                        Halo <strong>{user.name}</strong>,<br>
                                        Kami menerima permintaan untuk mengatur ulang password akun WMS InCorp Anda. Klik tombol di bawah ini untuk langsung membuat password baru:
                                    </p>

                                    <!-- Direct Action Button -->
                                    <div style='text-align: center; margin: 32px 0;'>
                                        <a href='{resetLink}' target='_blank' style='display: inline-block; background-color: #ffcc00; color: #1a1a1a; font-size: 14px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.05em; padding: 14px 32px; border-radius: 10px; text-decoration: none; box-shadow: 0 4px 12px rgba(255, 204, 0, 0.35);'>
                                            Atur Ulang Password Sekarang &rarr;
                                        </a>
                                    </div>

                                    <p style='margin: 0 0 10px 0; color: #71717a; font-size: 12px; text-align: center;'>
                                        Jika tombol di atas tidak dapat diklik, salin dan buka tautan berikut di browser Anda:
                                    </p>
                                    <p style='margin: 0 0 20px 0; font-size: 11px; text-align: center; word-break: break-all;'>
                                        <a href='{resetLink}' style='color: #d97706; text-decoration: underline;'>{resetLink}</a>
                                    </p>

                                    <div style='background-color: #fffbeb; border: 1px solid #fde68a; border-radius: 8px; padding: 12px 16px; text-align: center; margin-bottom: 24px;'>
                                        <p style='margin: 0; color: #92400e; font-size: 12px; font-weight: 500;'>
                                            ⏰ Tautan ini hanya berlaku selama <strong>15 menit</strong>.
                                        </p>
                                    </div>

                                    <div style='border-top: 1px solid #f4f4f5; padding-top: 18px; margin-top: 18px;'>
                                        <p style='margin: 0; color: #a1a1aa; font-size: 12px; line-height: 1.5;'>
                                            * Jika Anda tidak merasa melakukan permintaan ini, abaikan email ini. Password akun Anda tetap aman dan tidak akan berubah.
                                        </p>
                                    </div>
                                </td>
                            </tr>
                            <!-- Footer -->
                            <tr>
                                <td style='background-color: #f4f4f5; padding: 16px 24px; text-align: center; border-top: 1px solid #e4e4e7;'>
                                    <p style='margin: 0; font-size: 11px; color: #71717a; font-weight: 500;'>
                                        &copy; 2026 United Tractors Corporate University (CorpU) &bull; InCorp WMS
                                    </p>
                                </td>
                            </tr>
                        </table>
                    </td>
                </tr>
            </table>
        </body>
        </html>
        ";

        try
        {
            await _emailService.SendEmailAsync(user.email, emailSubject, emailBody);
            _logger.LogInformation("Password reset link generated and dispatched to {Email}", user.email);
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send password reset email to {Email}", user.email);
            return (false, "Gagal mengirim email reset password. Silakan coba lagi beberapa saat lagi.");
        }
    }

    public async Task<(bool IsValid, string? ErrorMessage, string? Email, string? UserName)> ValidateTokenAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return (false, "Tautan reset password tidak valid atau tidak lengkap.", null, null);
        }

        string trimmedToken = token.Trim();

        using var context = _factory.CreateDbContext();
        var record = await context.PasswordResetTokens
            .Where(t => t.Token == trimmedToken)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync();

        if (record == null)
        {
            return (false, "Tautan reset password tidak valid atau tidak ditemukan. Silakan minta tautan baru.", null, null);
        }

        if (record.IsUsed)
        {
            return (false, "Tautan reset password ini sudah pernah digunakan. Silakan minta tautan baru.", null, null);
        }

        if (record.Expiration <= WibHelper.Now)
        {
            return (false, "Tautan reset password telah kedaluwarsa (berlaku 15 menit). Silakan minta tautan baru.", null, null);
        }

        var user = await context.Users.FirstOrDefaultAsync(u => u.email != null && u.email.Trim().ToLower() == record.Email.Trim().ToLower());
        if (user == null)
        {
            return (false, "Akun pengguna tidak terdaftar di database.", null, null);
        }

        return (true, null, user.email, user.name);
    }

    public async Task<(bool Success, string? ErrorMessage)> ResetPasswordWithTokenAsync(string token, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
        {
            return (false, "Password baru minimal 6 karakter.");
        }

        var (isValid, errorMessage, email, _) = await ValidateTokenAsync(token);
        if (!isValid || string.IsNullOrEmpty(email))
        {
            return (false, errorMessage ?? "Tautan reset password tidak valid.");
        }

        string trimmedEmail = email.Trim().ToLowerInvariant();

        using var context = _factory.CreateDbContext();
        var user = await context.Users.FirstOrDefaultAsync(u => u.email != null && u.email.Trim().ToLower() == trimmedEmail);
        if (user == null)
        {
            return (false, "Akun pengguna dengan email tersebut tidak ditemukan di database.");
        }

        // Update password with BCrypt hash
        user.password = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.updated_at = DateTime.UtcNow;

        // Invalidate all tokens for this email
        var tokens = await context.PasswordResetTokens
            .Where(t => t.Email.ToLower() == trimmedEmail && !t.IsUsed)
            .ToListAsync();

        foreach (var t in tokens)
        {
            t.IsUsed = true;
        }

        await context.SaveChangesAsync();
        _logger.LogInformation("Password successfully reset via link for user {Email}", user.email);

        return (true, null);
    }
}
