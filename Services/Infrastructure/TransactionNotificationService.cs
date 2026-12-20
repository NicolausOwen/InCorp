using Microsoft.EntityFrameworkCore;
using System.Text;
using UT_WMSDotnet.Data;
using UT_WMSDotnet.Models;
using UT_WMSDotnet.ViewModels;
using WMS_UnitedTracors_Blazor.Helpers;

namespace WMS_UnitedTracors_Blazor.Services;

public class TransactionNotificationService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<TransactionNotificationService> _logger;

    public TransactionNotificationService(IDbContextFactory<ApplicationDbContext> factory, IEmailService emailService,
        IConfiguration configuration, ILogger<TransactionNotificationService> logger)
    {
        _factory = factory;
        _emailService = emailService;
        _configuration = configuration;
        _logger = logger;
    }

    // Inventory has already committed; notification failures must not report the action as failed.
    private async Task BestEffortAsync(string operation, Func<Task> notify)
    {
        try
        {
            await notify();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Inventory notification failed: {Operation}", operation);
        }
    }

    public Task SendEmailAsync(string toEmail, string subject, string body) =>
        BestEffortAsync(subject, () => _emailService.SendEmailAsync(toEmail, subject, body));

    public Task SendEmailToMultipleAsync(IEnumerable<string> toEmails, string subject, string body) =>
        BestEffortAsync(subject, () => _emailService.SendEmailToMultipleAsync(toEmails, subject, body));

    public Task NotifyUserAsync(Transaction transaction, string subject, string message) =>
        BestEffortAsync(nameof(NotifyUserAsync), async () =>
        {
            var requesterEmail = transaction.Requester?.email;
            if (string.IsNullOrWhiteSpace(requesterEmail))
            {
                using var context = _factory.CreateDbContext();
                var user = await context.Users.FindAsync(transaction.requester_id);
                requesterEmail = user?.email;
            }

            if (!string.IsNullOrWhiteSpace(requesterEmail))
                await SendEmailAsync(requesterEmail, subject, GetEmailTemplate(subject, message));
        });

    public Task NotifyRequestResubmittedAsync(Transaction transaction, List<Transaction> groupItems) =>
        BestEffortAsync(nameof(NotifyRequestResubmittedAsync), async () =>
        {
            using var context = _factory.CreateDbContext();
            var categoryIds = new List<int?>();
            foreach (var item in groupItems.Append(transaction))
            {
                var categoryId = item.Product?.category_id;
                if (!categoryId.HasValue && item.product_id > 0)
                {
                    var product = await context.Products.FindAsync(item.product_id);
                    categoryId = product?.category_id;
                }
                if (categoryId.HasValue)
                    categoryIds.Add(categoryId);
            }

            var staffEmails = await GetApproverEmailsForCategoryAndPermissionAsync(
                context, Permissions.ApprovalStage1, categoryIds);
            if (staffEmails.Count == 0) return;

            string message = $"Terdapat request InCorp (Event: {transaction.event_name ?? "-"}) yang telah <strong>direvisi dan disubmit ulang</strong> oleh pemohon <strong>{transaction.applicant_name ?? transaction.Requester?.name ?? "-"}</strong>. Silakan login ke sistem InCorp untuk meninjau kembali.";
            string html = GetEmailTemplate("Revisi Request Disubmit Ulang", message);
            await SendEmailToMultipleAsync(staffEmails, "Revisi Request (InCorp)", html);
        });

    public Task NotifyNextApproversAsync(ApplicationDbContext context, List<Transaction> transactions, string nextStage) =>
        BestEffortAsync(nameof(NotifyNextApproversAsync), async () =>
        {
            if (transactions.Count == 0) return;

            var categoryIds = new List<int?>();
            foreach (var transaction in transactions)
            {
                var categoryId = transaction.Product?.category_id;
                if (!categoryId.HasValue && transaction.product_id > 0)
                {
                    var product = await context.Products.FindAsync(transaction.product_id);
                    categoryId = product?.category_id;
                }
                categoryIds.Add(categoryId);
            }

            string requiredPermission = nextStage switch
            {
                WorkflowStatuses.PendingStaffInventory => Permissions.ApprovalStage1,
                WorkflowStatuses.PendingAdmin => Permissions.ApprovalStage2,
                WorkflowStatuses.PendingManager => Permissions.ApprovalManager,
                WorkflowStatuses.WaitingHandover => Permissions.ApprovalHandover,
                WorkflowStatuses.WaitingHandoverConfirm => Permissions.ApprovalHandoverFinal,
                WorkflowStatuses.WaitingAdminHandover => Permissions.ApprovalHandover,
                _ => Permissions.ApprovalStage2
            };

            var emails = await GetApproverEmailsForCategoryAndPermissionAsync(context, requiredPermission, categoryIds);
            if (emails.Count == 0) return;

            var firstTx = transactions[0];
            var eventName = firstTx.event_name ?? "Tanpa Nama Event";
            var applicant = firstTx.applicant_name;
            if (string.IsNullOrEmpty(applicant) && firstTx.requester_id > 0)
            {
                var user = await context.Users.FindAsync(firstTx.requester_id);
                applicant = user?.name;
            }
            applicant ??= "User";

            string stageName = nextStage switch
            {
                WorkflowStatuses.PendingStaffInventory => "Staff Inventaris",
                WorkflowStatuses.PendingAdmin => "Admin / PIC",
                WorkflowStatuses.PendingManager => "Manager",
                WorkflowStatuses.WaitingHandover => "Handover (Staff Inventaris)",
                _ => "Approver"
            };

            var sb = new StringBuilder();
            sb.AppendLine($"Ada request baru yang <strong>membutuhkan persetujuan Anda (sebagai {stageName})</strong>.<br/><br/>");
            sb.AppendLine($"<strong>Event:</strong> {eventName}<br/>");
            sb.AppendLine($"<strong>Pemohon:</strong> {applicant}<br/>");
            sb.AppendLine("<strong>Daftar Barang:</strong><br/>");
            sb.AppendLine("<ul style='padding-left: 20px;'>");
            foreach (var transaction in transactions)
            {
                var productName = transaction.Product?.name;
                if (string.IsNullOrEmpty(productName) && transaction.product_id > 0)
                {
                    var product = await context.Products.FindAsync(transaction.product_id);
                    productName = product?.name;
                }
                productName ??= "Barang";
                sb.AppendLine($"<li>{productName} ({transaction.quantity} unit)</li>");
            }
            sb.AppendLine("</ul><br/>");

            string baseUrl = _configuration["AppUrl"]?.TrimEnd('/') ?? "https://localhost:7100";
            sb.AppendLine($"Silakan login ke sistem InCorp (<a href='{baseUrl}'>Dashboard Approval</a>) untuk meninjau detail dan melakukan persetujuan.");
            const string title = "Tindakan Diperlukan: Request InCorp Menunggu Persetujuan Anda";
            await SendEmailToMultipleAsync(emails, title, GetEmailTemplate(title, sb.ToString()));
        });

    /// <summary>Category-restricted approvers receive only matching inventory notifications.</summary>
    public static async Task<List<string>> GetApproverEmailsForCategoryAndPermissionAsync(
        ApplicationDbContext context, string requiredPermission, IEnumerable<int?> categoryIds)
    {
        var validCategoryIds = categoryIds.Where(c => c.HasValue).Select(c => c!.Value).Distinct().ToList();
        var allUsers = await context.Users.Where(u => !string.IsNullOrEmpty(u.email)).ToListAsync();
        var adminRolesList = await context.AdminRoles.Where(r => r.IsActive).ToListAsync();
        var allAdminRoles = new Dictionary<string, AdminRole>(StringComparer.OrdinalIgnoreCase);
        foreach (var role in adminRolesList)
        {
            if (!string.IsNullOrEmpty(role.RoleName))
                allAdminRoles[role.RoleName] = role;
        }

        var allUserAdminRoles = await context.UserAdminRoles.ToListAsync();
        var userAdminRolesGrouped = allUserAdminRoles.GroupBy(uar => uar.UserId)
            .ToDictionary(g => g.Key, g => g.ToList());
        var resultEmails = new List<string>();
        foreach (var user in allUsers)
        {
            if (string.IsNullOrWhiteSpace(user.email)) continue;
            allAdminRoles.TryGetValue(user.role ?? "", out var roleModel);
            var userPerms = Permissions.Resolve(user.role, roleModel?.Permissions);
            if (!userPerms.Contains(requiredPermission)) continue;

            bool isSuperAdmin = Permissions.All.All(p => userPerms.Contains(p));
            userAdminRolesGrouped.TryGetValue(user.id, out var userRoles);
            userRoles ??= new List<UserAdminRole>();
            bool isGlobalAdmin = isSuperAdmin || !userRoles.Any() || userRoles.Any(uar => uar.CategoryId == null);
            // Stage 1 staff receive all categories, just as in the existing routing policy.
            if (isGlobalAdmin || requiredPermission == Permissions.ApprovalStage1 ||
                validCategoryIds.Any(categoryId => userRoles.Any(uar => uar.CategoryId == categoryId)))
                resultEmails.Add(user.email);
        }
        return resultEmails.Distinct().ToList();
    }

    public Task NotifyBatchResultAsync(List<(Transaction item, string action, string? reason)> itemsProcessed) =>
        BestEffortAsync(nameof(NotifyBatchResultAsync), async () =>
        {
            if (itemsProcessed == null || itemsProcessed.Count == 0) return;
            using var context = _factory.CreateDbContext();
            var txIds = itemsProcessed.Select(x => x.item.id).Distinct().ToList();
            var latestTransactions = await context.Transactions.Include(t => t.Product).Include(t => t.Requester)
                .Where(t => txIds.Contains(t.id)).ToDictionaryAsync(t => t.id);
            foreach (var tuple in itemsProcessed)
            {
                if (latestTransactions.TryGetValue(tuple.item.id, out var latestTx))
                {
                    tuple.item.status = latestTx.status;
                    if (latestTx.Product != null) tuple.item.Product = latestTx.Product;
                    if (latestTx.Requester != null) tuple.item.Requester = latestTx.Requester;
                }
            }

            var grouped = itemsProcessed.GroupBy(x => new { x.item.requester_id, x.item.event_name, x.item.group_id });
            foreach (var group in grouped)
            {
                var firstItem = group.First().item;
                var requesterEmail = firstItem.Requester?.email;
                if (string.IsNullOrWhiteSpace(requesterEmail))
                {
                    var user = await context.Users.FindAsync(firstItem.requester_id);
                    requesterEmail = user?.email;
                }
                if (string.IsNullOrWhiteSpace(requesterEmail)) continue;

                string eventName = firstItem.event_name ?? "Tanpa Nama Event";
                var sb = new StringBuilder();
                sb.AppendLine($"<p>Berikut adalah hasil proses persetujuan untuk request Event: <strong>{eventName}</strong></p>");
                sb.AppendLine("<ul style='list-style-type: none; padding-left: 0;'>");
                foreach (var (item, action, reason) in group)
                {
                    string? productName = item.Product?.name;
                    if (string.IsNullOrEmpty(productName) && item.product_id > 0)
                    {
                        var product = await context.Products.FindAsync(item.product_id);
                        productName = product?.name;
                    }
                    productName ??= "Barang";

                    string statusText;
                    if (action == "APPROVE")
                    {
                        statusText = item.status == WorkflowStatuses.PendingAdmin || item.status == WorkflowStatuses.PendingManager
                            ? "<span style='color: #1a6b8a; font-weight: bold;'>DISETUJUI (Menunggu Tahap Selanjutnya)</span>"
                            : "<span style='color: #1a7a30; font-weight: bold;'>DISETUJUI FINAL</span>";
                    }
                    else if (action == "REJECT")
                        statusText = $"<span style='color: #d94040; font-weight: bold;'>DITOLAK</span> (Alasan: {reason})";
                    else if (action == "REVISE")
                        statusText = $"<span style='color: #e8a000; font-weight: bold;'>DIREVISI</span> (Catatan: {reason})";
                    else
                        statusText = action;

                    sb.AppendLine("<li style='margin-bottom: 8px; border-bottom: 1px solid #eee; padding-bottom: 8px;'>");
                    sb.AppendLine($"<strong>{productName}</strong> ({item.quantity} unit)<br/>Status: {statusText}");
                    sb.AppendLine("</li>");
                }
                sb.AppendLine("</ul>");
                await SendEmailAsync(requesterEmail, "Update Request InCorp", GetEmailTemplate("Update Status Request InCorp", sb.ToString()));
            }

            var approvedItemsPendingNextStage = itemsProcessed.Where(x => x.action == "APPROVE" && (
                x.item.status == WorkflowStatuses.PendingAdmin || x.item.status == WorkflowStatuses.PendingManager ||
                x.item.status == WorkflowStatuses.WaitingHandover || x.item.status == WorkflowStatuses.WaitingHandoverConfirm ||
                x.item.status == WorkflowStatuses.WaitingAdminHandover)).Select(x => x.item);
            var pendingGrouped = approvedItemsPendingNextStage.GroupBy(x => new { x.status, x.requester_id, x.event_name, x.group_id });
            foreach (var group in pendingGrouped)
                await NotifyNextApproversAsync(context, group.ToList(), group.Key.status!);
        });

    public Task NotifyRequestCreatedAsync(List<Transaction> checkoutTransactions, TransactionRequestViewModel model, int requesterId) =>
        BestEffortAsync(nameof(NotifyRequestCreatedAsync), async () =>
        {
            if (model.type != "OUT" || checkoutTransactions.Count == 0) return;
            using var context = _factory.CreateDbContext();
            var requester = await context.Users.Include(u => u.Division).FirstOrDefaultAsync(u => u.id == requesterId);
            var categoryIds = new List<int?>();
            foreach (var transaction in checkoutTransactions)
            {
                if (transaction.Product == null && transaction.product_id > 0)
                    transaction.Product = await context.Products.FindAsync(transaction.product_id);
                categoryIds.Add(transaction.Product?.category_id);
            }

            var firstTx = checkoutTransactions[0];
            var orderCode = $"{(firstTx.request_type == "BORROW" ? "BRW" : "GWY")}-{firstTx.id:D3}";
            var applicantName = model.applicant_name ?? requester?.name ?? "User";
            var applicantNrp = model.applicant_nrp ?? requester?.nrp;
            var divisionName = requester?.Division?.name;
            var rowsHtml = string.Join("", checkoutTransactions.Select((tx, idx) => $@"
                <tr>
                    <td style='padding: 8px; border-bottom: 1px solid #eee; text-align: center;'>{idx + 1}</td>
                    <td style='padding: 8px; border-bottom: 1px solid #eee;'>
                        <strong>{tx.Product?.name ?? "Barang"}</strong>
                        <div style='font-size: 11px; color: #666;'>SKU: {tx.Product?.sku ?? "-"}</div>
                    </td>
                    <td style='padding: 8px; border-bottom: 1px solid #eee; text-align: center;'>{tx.quantity}</td>
                    <td style='padding: 8px; border-bottom: 1px solid #eee; text-align: center;'>{tx.request_type}</td>
                </tr>
            "));

            var orderDetailsHtml = $@"
            <div style='font-family: ""Segoe UI"", Arial, sans-serif; background-color: #f4f4f5; padding: 30px 15px;'>
                <div style='max-width: 600px; margin: 0 auto; background-color: #ffffff; border-radius: 12px; overflow: hidden; border: 1px solid #e4e4e7;'>
                    <div style='background-color: #1a1a1a; padding: 20px; text-align: center;'>
                        <h1 style='color: #e8a000; margin: 0; font-size: 22px; font-weight: 800;'>InCorp WMS</h1>
                        <p style='color: #a09e99; margin: 5px 0 0 0; font-size: 12px;'>Sistem Management Inventaris</p>
                    </div>
                    <div style='padding: 25px 20px; color: #333;'>
                        <h2 style='color: #1a1a1a; margin-top: 0; font-size: 18px;'>Request Baru ({orderCode})</h2>
                        <div style='background-[#faf9f5]; padding: 15px; border-radius: 8px; border: 1px solid #e5e3dc; margin-bottom: 20px;'>
                            <table style='width: 100%; font-size: 13px; color: #444;'>
                                <tr><td style='font-weight: bold; width: 130px;'>Kode Transaksi:</td><td><strong style='color: #e8a000;'>{orderCode}</strong></td></tr>
                                <tr><td style='font-weight: bold;'>Nama Event:</td><td>{model.event_name ?? "-"}</td></tr>
                                <tr><td style='font-weight: bold;'>Pemohon:</td><td>{applicantName} (NRP: {applicantNrp ?? "-"})</td></tr>
                                <tr><td style='font-weight: bold;'>Divisi:</td><td>{divisionName ?? "-"}</td></tr>
                                {(firstTx.request_type == "BORROW" ? $"<tr><td style='font-weight: bold;'>Tgl Pinjam:</td><td>{model.borrow_start_date:dd MMM yyyy} s/d {model.borrow_end_date:dd MMM yyyy}</td></tr>" : $"<tr><td style='font-weight: bold;'>Tgl Pengambilan:</td><td>{model.giveaway_pickup_date:dd MMM yyyy}</td></tr>")}
                            </table>
                        </div>
                        <h3 style='font-size: 14px; color: #1a1a1a; margin-bottom: 10px;'>Rincian Barang Dipinjam / Diminta:</h3>
                        <table style='width: 100%; border-collapse: collapse; font-size: 13px; margin-bottom: 20px;'>
                            <thead>
                                <tr style='background-color: #f5f4f0; text-align: left; font-size: 11px; color: #666; text-transform: uppercase;'>
                                    <th style='padding: 8px; text-align: center; width: 30px;'>No</th>
                                    <th style='padding: 8px;'>Barang</th>
                                    <th style='padding: 8px; text-align: center;'>Qty</th>
                                    <th style='padding: 8px; text-align: center;'>Tipe</th>
                                </tr>
                            </thead>
                            <tbody>
                                {rowsHtml}
                            </tbody>
                        </table>
                        <p style='font-size: 13px; color: #555;'>Silakan login ke sistem WMS InCorp untuk meninjau dan memproses transaksi ini.</p>
                    </div>
                </div>
            </div>";

            if (requester != null && !string.IsNullOrWhiteSpace(requester.email))
                await SendEmailAsync(requester.email, $"Request {orderCode} Berhasil Dibuat", orderDetailsHtml);

            var staffEmails = await GetApproverEmailsForCategoryAndPermissionAsync(context, Permissions.ApprovalStage1, categoryIds);
            var adminEmails = await GetApproverEmailsForCategoryAndPermissionAsync(context, Permissions.ApprovalStage2, categoryIds);
            var managerEmails = await GetApproverEmailsForCategoryAndPermissionAsync(context, Permissions.ApprovalManager, categoryIds);
            var recipientEmails = staffEmails.Union(adminEmails).Union(managerEmails).Distinct().ToList();
            if (recipientEmails.Count > 0)
                await SendEmailToMultipleAsync(recipientEmails, $"Request Baru {orderCode} - {model.event_name}", orderDetailsHtml);
        });

    public static string GetEmailTemplate(string title, string message)
    {
        return $@"
        <div style='font-family: ""Segoe UI"", Arial, sans-serif; background-color: #f4f4f5; padding: 40px 20px;'>
            <div style='max-width: 600px; margin: 0 auto; background-color: #ffffff; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 15px rgba(0,0,0,0.05); border: 1px solid #e4e4e7;'>
                <div style='background-color: #fdc300; padding: 25px; text-align: center; border-bottom: 4px solid #e8a000;'>
                    <h1 style='color: #18181b; margin: 0; font-size: 24px; font-weight: 800; letter-spacing: 0.5px;'>InCorp</h1>
                </div>
                <div style='padding: 35px 30px; color: #3f3f46; line-height: 1.6;'>
                    <h2 style='color: #18181b; margin-top: 0; font-size: 20px; font-weight: 600;'>{title}</h2>
                    <p style='font-size: 16px; margin-bottom: 0;'>{message}</p>
                </div>
                <div style='background-color: #fafafa; padding: 20px; text-align: center; font-size: 13px; color: #71717a; border-top: 1px solid #e4e4e7;'>
                    <p style='margin: 0;'>Pesan ini dikirim secara otomatis oleh Sistem Manajemen Inventaris United Tractors.</p>
                    <p style='margin: 5px 0 0 0;'>Mohon tidak membalas email ini.</p>
                </div>
            </div>
        </div>";
    }
}
