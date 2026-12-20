using Microsoft.EntityFrameworkCore;
using System.Data;
using UT_WMSDotnet.Data;
using UT_WMSDotnet.Models;
using UT_WMSDotnet.ViewModels;
using WMS_UnitedTracors_Blazor.Helpers;

namespace WMS_UnitedTracors_Blazor.Services;

public class ReturnService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private readonly IWebHostEnvironment _env;
    private readonly TransactionNotificationService _notifications;
    private readonly DashboardStateService _dashboardState;
    private readonly ILogger<ReturnService> _logger;

    public ReturnService(IDbContextFactory<ApplicationDbContext> factory, IWebHostEnvironment env, TransactionNotificationService notifications, DashboardStateService dashboardState, ILogger<ReturnService> logger)
    {
        _factory = factory;
        _env = env;
        _notifications = notifications;
        _dashboardState = dashboardState;
        _logger = logger;
    }
    public async Task<string?> ReturnItemAsync(ReturnItemViewModel model, bool asDraft = false)
    {
        (int? Quantity, int? Returned, int? Pending, int? Draft, DateTime UpdatedAt)? boundary = null;
        var result = await ExecuteMutationAsync(async context =>
        {
            var transaction = await context.Transactions.Include(t => t.Product)
                .FirstOrDefaultAsync(t => t.id == model.transaction_id);
            if (transaction == null) return "Transaction not found.";
            var current = (transaction.quantity, transaction.returned_quantity, transaction.pending_return_quantity,
                transaction.is_return_draft, transaction.updated_at);
            if (boundary.HasValue && boundary.Value != current)
                return "Pengembalian telah berubah. Muat ulang dan coba lagi.";
            boundary ??= current;
            return await SaveReturnAsync(context, transaction, model, asDraft);
        }, "Return failed: ");
        if (result == null) _dashboardState.NotifyDashboardUpdated();
        return result;
    }

    private async Task<string?> SaveReturnAsync(ApplicationDbContext _context, Transaction transaction, ReturnItemViewModel model, bool asDraft)
    {
        if (model.qty_baik < 0 || model.qty_rusak < 0 || model.qty_hilang < 0)
            return "Jumlah pengembalian tidak valid.";

        if (model.qty_rusak > 0 && string.IsNullOrWhiteSpace(model.reason_rusak))
            return "Alasan kerusakan wajib diisi jika mengembalikan barang rusak.";

        if (model.qty_hilang > 0 && string.IsNullOrWhiteSpace(model.reason_hilang))
            return "Alasan kehilangan wajib diisi jika barang hilang.";

        if (model.TotalQuantity <= 0)
            return "Total pengembalian harus lebih dari 0.";

        if (transaction.type != "OUT" || transaction.status != "APPROVED")
            return "This transaction is not eligible for return.";

        if (transaction.request_type == "GIVEAWAY")
            return "This item was given away and cannot be returned.";

        // Boleh menimpa draft sendiri (is_return_draft == 1) untuk re-upload,
        // tapi blokir jika sudah disubmit & menunggu persetujuan admin.
        if ((transaction.pending_return_quantity ?? 0) > 0 && transaction.is_return_draft == 0)
            return "Pengembalian sudah diajukan dan menunggu persetujuan admin.";

        var remainingToReturn = (transaction.quantity ?? 0) - (transaction.returned_quantity ?? 0);
        
        if (model.TotalQuantity > remainingToReturn)
            return $"You can only return up to {remainingToReturn} items.";
        // Lock/claim the row before splitting; stale drafts cannot overwrite another return.
        var claimed = await _context.Transactions
            .Where(t => t.id == transaction.id && t.status == WorkflowStatuses.Approved &&
                        t.quantity == transaction.quantity && t.returned_quantity == transaction.returned_quantity &&
                        t.pending_return_quantity == transaction.pending_return_quantity &&
                        t.is_return_draft == transaction.is_return_draft)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.updated_at, WibHelper.Now));
        if (claimed != 1) return "Pengembalian telah berubah. Muat ulang dan coba lagi.";

        string photoPath = transaction.return_photo ?? "";
        if (model.return_photo != null)
        {
            var uploads = Path.Combine(_env.ContentRootPath, "Storage", "returns");
            if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);
            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(model.return_photo.FileName);
            var filePath = Path.Combine(uploads, fileName);
            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await model.return_photo.CopyToAsync(fileStream);
            }
            photoPath = "/storage/returns/" + fileName;
        }
        else if (model.return_photo_browser != null)
        {
            var uploadError = ValidateUploadFile(model.return_photo_browser);
            if (uploadError != null) return uploadError;

            var uploads = Path.Combine(_env.ContentRootPath, "Storage", "returns");
            if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);
            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(model.return_photo_browser.Name);
            var filePath = Path.Combine(uploads, fileName);
            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await model.return_photo_browser.OpenReadStream(TransactionService.MaxUploadBytes).CopyToAsync(fileStream);
            }
            photoPath = "/storage/returns/" + fileName;
        }
        else if (string.IsNullOrEmpty(photoPath))
        {
            if (photoPath != "forced-by-admin")
            {
                return "Foto pengembalian wajib diunggah.";
            }
        }

        var conditions = new List<(int qty, string status, string? reason)>();
        if (model.qty_baik > 0) conditions.Add((model.qty_baik, "baik", null));
        if (model.qty_rusak > 0) conditions.Add((model.qty_rusak, "rusak", model.reason_rusak));
        if (model.qty_hilang > 0) conditions.Add((model.qty_hilang, "hilang", model.reason_hilang));

        bool preserveCompletedHistory = (transaction.returned_quantity ?? 0) > 0;
        if (preserveCompletedHistory)
        {
            transaction.quantity -= model.TotalQuantity;
            if (transaction.quantity == transaction.returned_quantity) transaction.returned_at = WibHelper.Now;
        }
        for (int i = 0; i < conditions.Count; i++)
        {
            var cond = conditions[i];
            Transaction targetTransaction;

            if (i == 0 && !preserveCompletedHistory)
            {
                targetTransaction = transaction;
                
                var movedQuantity = conditions.Skip(1).Sum(c => c.qty);
                if (movedQuantity > 0)
                {
                    targetTransaction.quantity -= movedQuantity;
                }
            }
            else
            {
                targetTransaction = CreateSplitTransaction(transaction, cond.qty);
                _context.Transactions.Add(targetTransaction);
            }

            targetTransaction.return_photo = photoPath;
            targetTransaction.return_status = cond.status;
            targetTransaction.return_condition = cond.status;
            targetTransaction.return_reason = cond.reason;
            targetTransaction.pending_return_quantity = cond.qty;
            targetTransaction.is_return_draft = asDraft ? 1 : 0;
            targetTransaction.updated_at = DateTime.UtcNow;
            
            if (i == 0 && !preserveCompletedHistory)
                _context.Transactions.Update(targetTransaction);
        }

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> ForceReturnTransactionAsync(int transactionId, int returnQty, string status, string? reason, int adminId)
    {
        if (status is not ("baik" or "rusak" or "hilang")) return "Kondisi pengembalian tidak valid.";
        if (returnQty <= 0) return "Jumlah pengembalian tidak valid.";
        if (status != "baik" && string.IsNullOrWhiteSpace(reason)) return "Alasan kerusakan atau kehilangan wajib diisi.";

        int? originalQuantity = null;
        int originalReturned = 0;
        int originalPending = 0;
        Transaction? completed = null;
        var result = await ExecuteMutationAsync(async context =>
        {
            completed = null;
            var item = await context.Transactions.Include(t => t.Product).FirstOrDefaultAsync(t => t.id == transactionId);
            if (item == null) return "Transaction not found.";
            if (item.Product == null) return "Associated product not found.";
            if (item.type != "OUT" || item.status != WorkflowStatuses.Approved)
                return "This transaction is not eligible for return.";
            if (item.request_type == "GIVEAWAY") return "This item was given away and cannot be returned.";
            // Keep the operation's first quantity boundary across retries, including an ambiguous commit.
            if (originalQuantity.HasValue &&
                (item.quantity != originalQuantity || (item.returned_quantity ?? 0) != originalReturned ||
                 (item.pending_return_quantity ?? 0) != originalPending))
                return "Pengembalian telah berubah. Muat ulang dan coba lagi.";
            originalQuantity ??= item.quantity ?? 0;
            originalReturned = item.returned_quantity ?? 0;
            originalPending = item.pending_return_quantity ?? 0;
            var remaining = (item.quantity ?? 0) - (item.returned_quantity ?? 0) - (item.pending_return_quantity ?? 0);
            if (returnQty > remaining) return $"You can only return up to {remaining} items.";

            var claim = await context.Transactions
                .Where(t => t.id == item.id && t.status == WorkflowStatuses.Approved &&
                            t.quantity == item.quantity && t.returned_quantity == item.returned_quantity &&
                            t.pending_return_quantity == item.pending_return_quantity)
                .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.updated_at, WibHelper.Now));
            if (claim != 1) return "Pengembalian telah berubah. Muat ulang dan coba lagi.";

            // Completed portions keep their own condition history without replacing an existing draft.
            bool split = returnQty != item.quantity || (item.returned_quantity ?? 0) > 0 || (item.pending_return_quantity ?? 0) > 0;
            var returned = split ? CreateSplitTransaction(item, returnQty) : item;
            returned.return_photo = "forced-by-admin";
            returned.return_status = status;
            returned.return_condition = status;
            returned.return_reason = status == "baik" ? null : reason;
            returned.returned_quantity = returnQty;
            returned.returned_at = WibHelper.Now;
            returned.approver_id = adminId;
            if (split)
            {
                item.quantity -= returnQty;
                if (item.quantity == item.returned_quantity && (item.returned_quantity ?? 0) > 0)
                    item.returned_at = WibHelper.Now;
                context.Transactions.Add(returned);
            }
            await context.SaveChangesAsync();
            if (status == "baik") await RestoreStockAsync(context, returned, returnQty);
            await context.SaveChangesAsync();
            completed = returned;
            return null;
        }, "Return failed: ");
        if (result != null) return result;
        _dashboardState.NotifyDashboardUpdated();
        await _notifications.NotifyUserAsync(completed!, "Pengembalian Barang Selesai",
            $"Pengembalian barang <strong>{completed!.Product?.name ?? "Barang"}</strong> sejumlah {returnQty} unit telah diproses secara manual oleh Admin (Force Return) dengan status: {status}.");
        return null;
    }
    /// <summary>Submit satu draft pengembalian ke admin: is_return_draft 1 -> 0 (menunggu ACC).</summary>
    public async Task<string?> SubmitReturnDraftAsync(int id)
    {
        using var _context = _factory.CreateDbContext();
        var transaction = await _context.Transactions.FindAsync(id);
        if (transaction == null) return "Transaction not found.";
        if (transaction.is_return_draft != 1 || (transaction.pending_return_quantity ?? 0) <= 0)
            return "Item ini bukan draft pengembalian.";

        if (string.IsNullOrEmpty(transaction.return_photo) || transaction.return_photo == "forced-by-admin")
            return "Unggah bukti pengembalian terlebih dahulu sebelum submit.";

        var changed = await _context.Transactions
            .Where(t => t.id == id && t.is_return_draft == 1 && t.pending_return_quantity == transaction.pending_return_quantity)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.is_return_draft, 0)
                .SetProperty(t => t.updated_at, WibHelper.Now));
        if (changed != 1) return "Item ini bukan draft pengembalian.";
        return null;
    }

    public async Task<string?> CancelReturnDraftAsync(int id)
    {
        using var _context = _factory.CreateDbContext();
        var changed = await _context.Transactions.Where(t => t.id == id && t.is_return_draft == 1)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(t => t.pending_return_quantity, 0)
                .SetProperty(t => t.return_photo, (string?)null)
                .SetProperty(t => t.return_status, (string?)null)
                .SetProperty(t => t.return_condition, (string?)null)
                .SetProperty(t => t.return_reason, (string?)null)
                .SetProperty(t => t.is_return_draft, 0)
                .SetProperty(t => t.updated_at, WibHelper.Now));
        return changed == 1 ? null : "Item is not in draft state.";
    }

    public async Task<string?> SubmitReturnBatchAsync(string groupId)
    {
        using var _context = _factory.CreateDbContext();
        var changed = await _context.Transactions
            .Where(t => t.group_id == groupId && t.status == WorkflowStatuses.Approved && t.type == "OUT" && t.request_type == "BORROW" &&
                        t.pending_return_quantity > 0 && t.is_return_draft == 1)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.is_return_draft, 0)
                .SetProperty(t => t.updated_at, WibHelper.Now));
        if (changed == 0) return "No draft returns found for this event.";
        return null;
    }
    public async Task<string?> ApproveReturnAsync(int id, int currentUserId, string? userRole)
    {
        Transaction? approved = null;
        int quantity = 0;
        var result = await ExecuteMutationAsync(async context =>
        {
            approved = null;
            var perms = await ResolvePermsAsync(context, currentUserId);
            if (!perms.Contains(Permissions.ApprovalHandover)) return "Unauthorized action.";
            var item = await context.Transactions.AsNoTracking().Include(t => t.Product).FirstOrDefaultAsync(t => t.id == id);
            if (item == null) return "Transaction not found.";
            if (item.Product == null) return "Associated product not found.";
            quantity = item.pending_return_quantity ?? 0;
            if (item.status != WorkflowStatuses.Approved || quantity <= 0 || item.is_return_draft != 0)
                return "Transaction is not pending return approval.";
            if (item.type != "OUT" || item.request_type != "BORROW" ||
                quantity > (item.quantity ?? 0) - (item.returned_quantity ?? 0))
                return "Jumlah pengembalian tidak valid.";

            var now = WibHelper.Now;
            var returnedQuantity = (item.returned_quantity ?? 0) + quantity;
            var returnedAt = returnedQuantity >= (item.quantity ?? 0) ? (DateTime?)now : item.returned_at;
            var consumed = await context.Transactions
                .Where(t => t.id == id && t.status == WorkflowStatuses.Approved && t.is_return_draft == 0 &&
                            t.pending_return_quantity == quantity && t.quantity == item.quantity &&
                            t.returned_quantity == item.returned_quantity)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(t => t.returned_quantity, returnedQuantity)
                    .SetProperty(t => t.pending_return_quantity, 0)
                    .SetProperty(t => t.approver_id, currentUserId)
                    .SetProperty(t => t.updated_at, now)
                    .SetProperty(t => t.returned_at, returnedAt));
            if (consumed != 1) return "Transaction is not pending return approval.";

            bool damagedOrLost = item.return_status is "rusak" or "hilang" || item.return_condition is "rusak" or "hilang";
            if (!damagedOrLost) await RestoreStockAsync(context, item, quantity);
            await context.SaveChangesAsync();
            approved = item;
            return null;
        }, "Approval failed: ");
        if (result != null) return result;
        _dashboardState.NotifyDashboardUpdated();
        await _notifications.NotifyUserAsync(approved!, "Pengembalian Barang Selesai",
            $"Pengembalian barang <strong>{approved!.Product?.name ?? "Barang"}</strong> sejumlah {quantity} unit telah disetujui dan diverifikasi. Terima kasih.");
        try
        {
            using var notificationContext = _factory.CreateDbContext();
            var admins = await TransactionNotificationService.GetApproverEmailsForCategoryAndPermissionAsync(
                notificationContext, Permissions.ApprovalHandover, new[] { approved!.Product?.category_id });
            var message = $"Barang <strong>{approved.Product?.name ?? "Barang"}</strong> sejumlah {quantity} unit yang dipinjam oleh {approved.applicant_name ?? "User"} telah dikembalikan dalam kondisi <strong>{approved.return_status ?? approved.return_condition ?? "baik"}</strong>. Pengembalian telah diverifikasi oleh Staff Inventoris.";
            await _notifications.SendEmailToMultipleAsync(admins, "Notifikasi Pengembalian Barang (InCorp)",
                TransactionNotificationService.GetEmailTemplate("Notifikasi Pengembalian Barang", message));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Return approval notification failed for transaction {TransactionId}", id);
        }
        return null;
    }
    public async Task<string?> RejectReturnAsync(int id, string? rejectionReason, int currentUserId, string? userRole)
    {
        using var _context = _factory.CreateDbContext();
        var transaction = await _context.Transactions.FirstOrDefaultAsync(t => t.id == id);
        if (transaction == null) return "Transaction not found.";

        var perms = await ResolvePermsAsync(_context, currentUserId);
        if (!perms.Contains(Permissions.ApprovalHandover)) return "Unauthorized action.";
        
        if (transaction.status != WorkflowStatuses.Approved || transaction.pending_return_quantity <= 0 || transaction.is_return_draft != 0)
            return "Transaction is not pending return approval.";

        var rejected = await _context.Transactions.Where(t => t.id == id && t.status == WorkflowStatuses.Approved &&
                t.pending_return_quantity == transaction.pending_return_quantity && t.is_return_draft == 0)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.is_return_draft, 1)
                .SetProperty(t => t.return_rejection_reason, rejectionReason)
                .SetProperty(t => t.updated_at, WibHelper.Now));
        if (rejected != 1) return "Transaction is not pending return approval.";

        await _notifications.NotifyUserAsync(transaction, "Pengembalian Barang Ditolak", $"Pengajuan pengembalian barang Anda ditolak oleh Admin. Alasan: {rejectionReason}");

        _dashboardState.NotifyDashboardUpdated();
        return null;
    }
    private static Transaction CreateSplitTransaction(Transaction transaction, int quantity)
    {
        return new Transaction
        {
                    group_id = transaction.group_id,
                    Product = transaction.Product,
                    product_id = transaction.product_id,
                    product_variant_id = transaction.product_variant_id,
                    type = transaction.type,
                    request_type = transaction.request_type,
                    quantity = quantity,
                    original_quantity = transaction.original_quantity,
                    returned_quantity = 0,
                    returned_at = null,
                    handover_photo = transaction.handover_photo,
                    handover_notes = transaction.handover_notes,
                    handover_recipient_name = transaction.handover_recipient_name,
                    handover_timestamp = transaction.handover_timestamp,
                    handover_uploaded_by = transaction.handover_uploaded_by,
                    handover_approved_at = transaction.handover_approved_at,
                    documentation_photo = transaction.documentation_photo,
                    documentation_notes = transaction.documentation_notes,
                    documentation_uploaded_at = transaction.documentation_uploaded_at,
                    status = transaction.status,
                    rejection_reason = transaction.rejection_reason,
                    return_rejection_reason = transaction.return_rejection_reason,
                    admin_notes = transaction.admin_notes,
                    manager_notes = transaction.manager_notes,
                    staff_inventory_notes = transaction.staff_inventory_notes,
                    last_revision_stage = transaction.last_revision_stage,
                    requester_id = transaction.requester_id,
                    approver_id = transaction.approver_id,
                    staff_inventory_approver_id = transaction.staff_inventory_approver_id,
                    admin_approver_id = transaction.admin_approver_id,
                    manager_approver_id = transaction.manager_approver_id,
                    notes = transaction.notes,
                    used_by = transaction.used_by,
                    division_id = transaction.division_id,
                    created_at = transaction.created_at,
                    updated_at = DateTime.UtcNow,
                    applicant_name = transaction.applicant_name,
                    applicant_nrp = transaction.applicant_nrp,
                    borrow_duration_days = transaction.borrow_duration_days,
                    borrow_start_date = transaction.borrow_start_date,
                    expected_return_date = transaction.expected_return_date,
                    pickup_date = transaction.pickup_date,
                    original_pickup_date = transaction.original_pickup_date,
                    event_name = transaction.event_name,
                    event_date = transaction.event_date,
                    event_end_date = transaction.event_end_date,
                    documentation_link = transaction.documentation_link
        };
    }

    private async Task<string?> ExecuteMutationAsync(Func<ApplicationDbContext, Task<string?>> mutate, string errorPrefix)
    {
        using var strategyContext = _factory.CreateDbContext();
        var strategy = strategyContext.Database.CreateExecutionStrategy();
        try
        {
            return await strategy.ExecuteAsync(async () =>
            {
                using var context = _factory.CreateDbContext();
                using var dbTransaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var result = await mutate(context);
                if (result != null) return result;
                await dbTransaction.CommitAsync();
                return (string?)null;
            });
        }
        catch (Exception ex)
        {
            return errorPrefix + ex.Message;
        }
    }

    private static async Task RestoreStockAsync(ApplicationDbContext context, Transaction item, int quantity)
    {
        // Atomic arithmetic holds the product lock through the log commit and avoids lost increments.
        if (await context.Products.Where(p => p.id == item.product_id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.current_stock, p => p.current_stock + quantity)) != 1)
            throw new InvalidOperationException("Associated product not found.");
        if (item.product_variant_id.HasValue &&
            await context.ProductVariants.Where(v => v.id == item.product_variant_id && v.product_id == item.product_id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(v => v.stock, v => v.stock + quantity)) != 1)
            throw new InvalidOperationException("Associated product variant not found.");
        var stockAfter = await context.Products.Where(p => p.id == item.product_id).Select(p => p.current_stock).SingleAsync();
        context.StockLogs.Add(new StockLog
        {
            transaction_id = item.id,
            product_id = item.product_id,
            stock_before = stockAfter - quantity,
            stock_after = stockAfter,
            created_at = WibHelper.Now,
            updated_at = WibHelper.Now
        });
    }

    private static async Task<HashSet<string>> ResolvePermsAsync(ApplicationDbContext context, int userId)
    {
        var user = await context.Users.FindAsync(userId);
        if (user == null) return new HashSet<string>();
        var role = await context.AdminRoles.FirstOrDefaultAsync(r => r.RoleName == user.role && r.IsActive);
        return Permissions.Resolve(user.role, role?.Permissions);
    }

    private static string? ValidateUploadFile(Microsoft.AspNetCore.Components.Forms.IBrowserFile file)
    {
        if (file.ContentType is not ("image/jpg" or "image/jpeg" or "image/png" or "image/webp" or "application/pdf"))
            return "Format file tidak didukung. Gunakan JPG, PNG, WEBP, atau PDF.";
        if (file.Size > TransactionService.MaxUploadBytes)
            return $"Ukuran file terlalu besar ({file.Size / 1024.0 / 1024.0:0.#} MB). Maksimal 4 MB.";
        return null;
    }
}
