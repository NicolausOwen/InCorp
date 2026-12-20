using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using UT_WMSDotnet.Data;
using WMS_UnitedTracors_Blazor.Helpers;

namespace WMS_UnitedTracors_Blazor.Services;

/// <summary>
/// Pengingat pengembalian bagi pengguna yang sedang meminjam barang.
/// Memakai jalur notifikasi surel yang sama dengan notifikasi transaksi
/// (IEmailService dan template TransactionNotificationService.GetEmailTemplate).
///
/// Aturan:
///  - H-1  : surel pengingat sehari sebelum tanggal kembali.
///  - Hari H: surel pengingat pada tanggal kembali.
///  - Terlambat: satu surel per hari, paling banyak 7 hari setelah tanggal kembali.
/// Satu surel per pengguna per tanggal kembali per hari, memuat semua barang yang belum kembali.
/// Surel yang sudah terkirim dicatat di tabel session_caches (IDistributedCache),
/// sehingga tidak ada perubahan skema basis data dan tidak terkirim dua kali pada hari yang sama,
/// termasuk setelah aplikasi dimulai ulang.
///
/// Konfigurasi (opsional) di appsettings.json, bagian "BorrowReminder":
///  Enabled (default true), SendHourWib (default 8), IntervalMinutes (default 30).
/// </summary>
public class BorrowReminderService : BackgroundService
{
    private const int MaxOverdueReminderDays = 7;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<BorrowReminderService> _logger;

    public BorrowReminderService(IServiceScopeFactory scopeFactory, IConfiguration configuration,
        ILogger<BorrowReminderService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_configuration.GetValue("BorrowReminder:Enabled", true))
        {
            _logger.LogInformation("Pengingat pengembalian dimatikan lewat konfigurasi BorrowReminder:Enabled.");
            return;
        }

        var interval = TimeSpan.FromMinutes(Math.Max(1, _configuration.GetValue("BorrowReminder:IntervalMinutes", 30)));

        try
        {
            // Beri waktu aplikasi selesai start sebelum pemeriksaan pertama.
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var sent = await RunOnceAsync(stoppingToken);
                    if (sent > 0)
                        _logger.LogInformation("Pengingat pengembalian terkirim: {Count} surel.", sent);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // Kegagalan pengingat tidak boleh menghentikan aplikasi.
                    _logger.LogError(ex, "Pemeriksaan pengingat pengembalian gagal.");
                }

                await Task.Delay(interval, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // aplikasi berhenti
        }
    }

    /// <summary>Satu putaran pemeriksaan. Mengembalikan jumlah surel yang terkirim.</summary>
    public async Task<int> RunOnceAsync(CancellationToken ct = default)
    {
        var sendHour = _configuration.GetValue("BorrowReminder:SendHourWib", 8);
        var nowWib = WibHelper.Now;
        if (nowWib.Hour < sendHour) return 0;

        var today = nowWib.Date;
        var tomorrow = today.AddDays(1);
        var oldestDue = today.AddDays(-MaxOverdueReminderDays);

        using var scope = _scopeFactory.CreateScope();
        var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<ApplicationDbContext>>();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
        var cache = scope.ServiceProvider.GetRequiredService<IDistributedCache>();

        await using var context = await factory.CreateDbContextAsync(ct);

        // Barang pinjam yang sudah diserahterimakan (status Approved) dan belum kembali penuh.
        var items = await context.Transactions
            .AsNoTracking()
            .Include(t => t.Requester)
            .Include(t => t.Product)
            .Include(t => t.ProductVariant)
            .Where(t => t.request_type == "BORROW"
                        && t.type == "OUT"
                        && t.status == WorkflowStatuses.Approved
                        && t.expected_return_date != null
                        && t.expected_return_date >= oldestDue
                        && t.expected_return_date <= tomorrow
                        && (t.returned_quantity ?? 0) < (t.quantity ?? 0))
            .ToListAsync(ct);

        var baseUrl = (_configuration["AppUrl"] ?? "https://localhost:7100").TrimEnd('/');
        if (!baseUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            baseUrl = "http://" + baseUrl;

        var sent = 0;
        foreach (var group in items.GroupBy(t => new { t.requester_id, Due = t.expected_return_date!.Value.Date }))
        {
            ct.ThrowIfCancellationRequested();

            var recipient = group.First().Requester?.email;
            if (string.IsNullOrWhiteSpace(recipient)) continue;

            var cacheKey = $"borrow-reminder:{group.Key.requester_id}:{group.Key.Due:yyyyMMdd}:{today:yyyyMMdd}";
            if (await cache.GetStringAsync(cacheKey, ct) != null) continue;

            var daysLeft = (group.Key.Due - today).Days;
            var (subject, intro) = BuildHeadline(daysLeft, group.Key.Due);
            var body = BuildBody(group.ToList(), intro, baseUrl);

            try
            {
                await emailService.SendEmailAsync(recipient, subject,
                    TransactionNotificationService.GetEmailTemplate(subject, body));
                await cache.SetStringAsync(cacheKey, "1",
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(2) }, ct);
                sent++;
            }
            catch (Exception ex)
            {
                // Tidak dicatat sebagai terkirim, jadi dicoba lagi pada putaran berikutnya.
                _logger.LogError(ex, "Pengingat pengembalian ke {Email} gagal dikirim.", recipient);
            }
        }

        return sent;
    }

    private static (string Subject, string Intro) BuildHeadline(int daysLeft, DateTime due)
    {
        var dueText = due.ToString("dd MMM yyyy");
        return daysLeft switch
        {
            1 => ("Pengingat: barang dipinjam harus dikembalikan besok",
                  $"Barang yang Anda pinjam jatuh tempo <strong>besok ({dueText})</strong>."),
            0 => ("Pengingat: batas pengembalian barang hari ini",
                  $"Barang yang Anda pinjam jatuh tempo <strong>hari ini ({dueText})</strong>."),
            _ => ($"Peringatan: pengembalian barang terlambat {-daysLeft} hari",
                  $"Barang yang Anda pinjam sudah melewati batas pengembalian <strong>{dueText}</strong> " +
                  $"(terlambat {-daysLeft} hari).")
        };
    }

    private static string BuildBody(List<UT_WMSDotnet.Models.Transaction> items, string intro, string baseUrl)
    {
        var sb = new StringBuilder();
        sb.Append(intro);
        sb.Append(" Barang berikut belum dikembalikan:</p>");
        sb.Append("<table style='width: 100%; border-collapse: collapse; font-size: 14px;'>");
        sb.Append("<tr style='background-color: #fafafa;'>");
        sb.Append("<th style='padding: 8px; text-align: left; border-bottom: 1px solid #eee;'>Barang</th>");
        sb.Append("<th style='padding: 8px; text-align: center; border-bottom: 1px solid #eee;'>Belum kembali</th></tr>");

        foreach (var t in items)
        {
            var name = WebUtility.HtmlEncode(t.Product?.name ?? "Barang");
            var variant = new[] { t.ProductVariant?.color, t.ProductVariant?.size }
                .Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
            var variantText = variant.Count > 0 ? $" ({WebUtility.HtmlEncode(string.Join(", ", variant))})" : "";
            var outstanding = (t.quantity ?? 0) - (t.returned_quantity ?? 0);
            sb.Append("<tr>");
            sb.Append($"<td style='padding: 8px; border-bottom: 1px solid #eee;'><strong>{name}</strong>{variantText}</td>");
            sb.Append($"<td style='padding: 8px; border-bottom: 1px solid #eee; text-align: center;'>{outstanding}</td>");
            sb.Append("</tr>");
        }

        sb.Append("</table>");
        var link = $"{baseUrl}/tracking-detail/{Uri.EscapeDataString(items[0].group_id)}";
        sb.Append("<p style='font-size: 14px;'>Buka halaman pelacakan untuk mengajukan pengembalian: ");
        sb.Append($"<a href='{link}' style='color: #b37a00; font-weight: 600;'>Lihat detail peminjaman</a>.</p>");
        sb.Append("<p style='font-size: 14px; margin-bottom: 0;'>Abaikan pesan ini bila barang sudah diserahkan kembali kepada Staf Inventaris.");
        return sb.ToString();
    }
}
