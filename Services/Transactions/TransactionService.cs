using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using UT_WMSDotnet.Data;
using UT_WMSDotnet.Models;
using UT_WMSDotnet.ViewModels;
using WMS_UnitedTracors_Blazor.Helpers;

namespace WMS_UnitedTracors_Blazor.Services;

public class TransactionService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private readonly IWebHostEnvironment _env;
    private readonly TransactionNotificationService _notifications;
    private readonly DashboardStateService _dashboardState;

    public TransactionService(IDbContextFactory<ApplicationDbContext> factory, IWebHostEnvironment env, TransactionNotificationService notifications, DashboardStateService dashboardState)
    {
        _factory = factory;
        _env = env;
        _notifications = notifications;
        _dashboardState = dashboardState;
    }

    // Shared upload constraints for proof photos/PDFs (handover & return).
    public const long MaxUploadBytes = 4 * 1024 * 1024; // 4 MB
    private static readonly string[] AllowedUploadTypes =
    {
        "image/jpg", "image/jpeg", "image/png", "image/webp", "application/pdf"
    };

    private static string? ValidateUploadFile(Microsoft.AspNetCore.Components.Forms.IBrowserFile file)
    {
        if (!AllowedUploadTypes.Contains(file.ContentType))
            return "Format file tidak didukung. Gunakan JPG, PNG, WEBP, atau PDF.";
        if (file.Size > MaxUploadBytes)
            return $"Ukuran file terlalu besar ({file.Size / 1024.0 / 1024.0:0.#} MB). Maksimal 4 MB.";
        return null;
    }

    public static List<string> ParseStoredFiles(string? storedValue)
    {
        if (string.IsNullOrWhiteSpace(storedValue)) return new List<string>();

        var trimmed = storedValue.Trim();
        if (!trimmed.StartsWith("["))
        {
            return new List<string> { trimmed };
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(trimmed)?
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToList() ?? new List<string>();
        }
        catch
        {
            return new List<string> { trimmed };
        }
    }

    public static bool HasStoredFiles(string? storedValue) => ParseStoredFiles(storedValue).Any();

    public async Task<string?> StoreTransactionAsync(TransactionRequestViewModel model, int currentUserId)
    {
        using var _context = _factory.CreateDbContext();
        var items = new List<TransactionItemViewModel>();
        if (model.items != null && model.items.Any())
        {
            items = model.items;
        }
        else if (!string.IsNullOrEmpty(model.sku) && model.quantity.HasValue)
        {
            items.Add(new TransactionItemViewModel
            {
                sku = model.sku,
                quantity = model.quantity.Value,
                request_type = model.request_type ?? "BORROW"
            });
        }
        else
        {
            return "Item transaksi harus diisi.";
        }

        bool hasBorrowItems = items.Any(i => (i.request_type ?? "BORROW") == "BORROW");
        bool hasGiveawayItems = items.Any(i => (i.request_type ?? "BORROW") == "GIVEAWAY");

        if (model.type == "OUT")
        {
            if (string.IsNullOrEmpty(model.event_name) || !model.event_date.HasValue ||
                string.IsNullOrEmpty(model.applicant_name) || !model.division_id.HasValue || model.division_id.Value <= 0)
            {
                return "Detail event, pemohon, dan divisi wajib diisi untuk transaksi OUT.";
            }

            if (model.event_date.Value.Date < WibHelper.Today)
            {
                return "Tanggal event tidak boleh sebelum hari ini.";
            }

            if (model.event_end_date.HasValue && model.event_end_date.Value.Date < model.event_date.Value.Date)
            {
                return "Tanggal akhir event tidak boleh sebelum tanggal mulai event.";
            }

            if (hasBorrowItems)
            {
                if (!model.borrow_start_date.HasValue || !model.borrow_end_date.HasValue)
                {
                    return "Tanggal pinjam dan tanggal kembali wajib diisi untuk item pinjaman.";
                }
                if (model.borrow_start_date.Value.Date < WibHelper.Today)
                {
                    return "Tanggal pinjam tidak boleh sebelum hari ini.";
                }
                if (model.borrow_end_date.Value.Date <= model.borrow_start_date.Value.Date)
                {
                    return "Tanggal kembali harus lebih besar dari tanggal pinjam.";
                }

                // Durasi peminjaman maksimal 10 hari
                var borrowDays = (model.borrow_end_date.Value.Date - model.borrow_start_date.Value.Date).Days;
                if (borrowDays > 10)
                {
                    return "Durasi peminjaman maksimal adalah 10 hari.";
                }

                // Tanggal event harus berada di dalam rentang tanggal peminjaman
                if (model.event_date.HasValue)
                {
                    if (model.borrow_start_date.Value.Date > model.event_date.Value.Date ||
                        (model.event_end_date.HasValue 
                            ? model.event_end_date.Value.Date > model.borrow_end_date.Value.Date 
                            : model.event_date.Value.Date > model.borrow_end_date.Value.Date))
                    {
                        return "Tanggal event (mulai dan selesai) harus berada di dalam rentang tanggal peminjaman.";
                    }
                }
            }

            if (hasGiveawayItems && model.giveaway_pickup_date.HasValue)
            {
                if (model.giveaway_pickup_date.Value.Date < WibHelper.Today)
                {
                    return "Tanggal pengambilan tidak boleh sebelum hari ini.";
                }
            }
        }

        foreach (var item in items)
        {
            if (string.IsNullOrEmpty(item.sku))
            {
                return "SKU item tidak boleh kosong.";
            }

            if (item.quantity <= 0)
            {
                return $"Kuantitas untuk SKU {item.sku} harus lebih besar dari 0.";
            }

            var reqType = item.request_type ?? "BORROW";
            if (reqType == "BORROW")
            {
                var borrowStart = item.borrow_start_date ?? model.borrow_start_date;
                var borrowEnd = item.expected_return_date ?? model.borrow_end_date;

                if (!borrowStart.HasValue || !borrowEnd.HasValue)
                {
                    return $"Tanggal pinjam dan tanggal kembali wajib diisi untuk SKU: {item.sku}.";
                }

                var duration = (int)(borrowEnd.Value.Date - borrowStart.Value.Date).TotalDays;
                if (duration <= 0) duration = 1;
                item.borrow_duration_days = duration;
                item.borrow_start_date = borrowStart;
                item.expected_return_date = borrowEnd;
            }
            else if (reqType == "GIVEAWAY")
            {
                var pickupDate = item.pickup_date ?? model.giveaway_pickup_date;
                item.pickup_date = pickupDate;
            }
        }

        var user = await _context.Users.FindAsync(currentUserId);
        if (user == null) return "Unauthorized.";


        var strategy = _context.Database.CreateExecutionStrategy();
        var checkoutTransactions = new List<Transaction>();
        var groupIds = items.Select(i => model.type == "OUT" ? i.request_type ?? "BORROW" : "BORROW")
            .Distinct().ToDictionary(type => type, _ => Guid.NewGuid().ToString("N"));
        
        var result = await strategy.ExecuteAsync(async () =>
        {
            using var dbTransaction = await _context.Database.BeginTransactionAsync();
            try
            {
                if (model.type == "OUT")
                {
                    int totalPointsRequired = 0;
                    foreach (var item in items)
                    {
                        var product = await _context.Products.FirstOrDefaultAsync(p => p.sku == item.sku);
                        if (product == null) return $"Produk dengan SKU {item.sku} tidak ditemukan.";

                        var stockToCheck = product.current_stock;
                        if (item.product_variant_id.HasValue)
                        {
                            var variant = await _context.ProductVariants.FindAsync(item.product_variant_id.Value);
                            if (variant != null) stockToCheck = variant.stock;
                        }

                        if (stockToCheck < item.quantity)
                        {
                            return $"Stok tidak mencukupi untuk produk: {product.name}.";
                        }

                        // Hanya barang non-returnable (GIVEAWAY) yang memakai poin.
                        // Barang returnable (BORROW) dipinjam tanpa biaya poin.
                        var itemReqType = item.request_type ?? "BORROW";
                        if (itemReqType == "GIVEAWAY")
                        {
                            totalPointsRequired += (product.value * item.quantity);
                        }
                    }

                    if (totalPointsRequired > 0)
                    {
                        if (user.poin < totalPointsRequired)
                        {
                            return $"Poin Anda tidak mencukupi untuk request ini. Diperlukan {totalPointsRequired} poin, namun Anda hanya memiliki {user.poin} poin.";
                        }

                        user.poin -= totalPointsRequired;
                        _context.Users.Update(user);
                    }
                }

                var createdTransactions = new List<(Transaction t, Product p, int qty, int? variantId, int stockBefore)>();

                foreach (var item in items)
                {
                    var product = await _context.Products.FirstOrDefaultAsync(p => p.sku == item.sku);
                    if (product != null)
                    {
                        var reqType = item.request_type ?? "BORROW";

                        // Deduct stock immediately if type is OUT
                        int stockBefore = product.current_stock;
                        if (model.type == "OUT")
                        {
                            product.current_stock -= item.quantity;
                            _context.Products.Update(product);

                            if (item.product_variant_id.HasValue)
                            {
                                var variant = await _context.ProductVariants.FindAsync(item.product_variant_id.Value);
                                if (variant != null)
                                {
                                    variant.stock -= item.quantity;
                                    _context.ProductVariants.Update(variant);
                                }
                            }
                        }

                        var transaction = new Transaction
                        {
                            group_id = groupIds[model.type == "OUT" ? reqType : "BORROW"],
                            product_id = product.id,
                            product_variant_id = item.product_variant_id,
                            type = model.type,
                            request_type = model.type == "OUT" ? reqType : "BORROW",
                            quantity = item.quantity,
                            // Borrow & giveaway (OUT) sama-sama mulai dari tahap Staff Inventoris.
                            status = model.type == "OUT"
                                ? WorkflowStatuses.PendingStaffInventory
                                : WorkflowStatuses.Pending,
                            requester_id = currentUserId,
                            notes = model.notes,
                            applicant_name = model.applicant_name,
                            applicant_nrp = model.applicant_nrp,
                            event_name = model.event_name,
                            event_date = model.event_date,
                            event_end_date = model.event_end_date,
                            documentation_link = model.documentation_link,
                            borrow_duration_days = (reqType == "BORROW") ? (item.borrow_duration_days ?? 0) : 0,
                            borrow_start_date = item.borrow_start_date,
                            expected_return_date = item.expected_return_date,
                            pickup_date = item.pickup_date,
                            used_by = model.applicant_name,
                            division_id = model.division_id,
                            created_at = DateTime.UtcNow,
                            updated_at = DateTime.UtcNow
                        };

                        _context.Transactions.Add(transaction);
                        createdTransactions.Add((transaction, product, item.quantity, item.product_variant_id, stockBefore));
                    }
                }

                await _context.SaveChangesAsync();

                // Create stock logs for OUT transactions
                if (model.type == "OUT")
                {
                    foreach (var ct in createdTransactions)
                    {
                        var stockLog = new StockLog
                        {
                            transaction_id = ct.t.id,
                            product_id = ct.p.id,
                            stock_before = ct.stockBefore,
                            stock_after = ct.p.current_stock,
                            created_at = DateTime.UtcNow,
                            updated_at = DateTime.UtcNow
                        };
                        _context.StockLogs.Add(stockLog);
                    }
                    await _context.SaveChangesAsync();
                }

                checkoutTransactions = createdTransactions.Select(ct => ct.t).ToList();

                await dbTransaction.CommitAsync();
                return null;
            }
            catch (Exception ex)
            {
                await dbTransaction.RollbackAsync();
                return "Checkout failed: " + ex.Message;
            }
        });

        if (result != null)
        {
            return result;
        }

        _dashboardState.NotifyDashboardUpdated();

        if (model.type == "OUT" && checkoutTransactions.Any())
        {
            await _notifications.NotifyRequestCreatedAsync(checkoutTransactions, model, currentUserId);
        }

        return null;
    }


    public async Task<(List<Transaction> Transactions, int TotalItems, int TotalPages)> GetHistoryAsync(
        int currentUserId,
        string? userRole,
        string? type,
        DateTime? start_date,
        DateTime? end_date,
        int page,
        int pageSize = 15,
        string? requestType = null,
        bool? isReturned = null)
    {
        using var _context = _factory.CreateDbContext();
        var query = _context.Transactions
            .Include(t => t.Product)
            .Include(t => t.ProductVariant)
            .Include(t => t.Requester)
            .Include(t => t.Approver)
            .Include(t => t.StaffInventoryApprover)
            .Include(t => t.AdminApprover)
            .Include(t => t.ManagerApprover)
            .Include(t => t.Division)
            .Where(t =>
                t.status == WorkflowStatuses.Rejected ||
                t.status == WorkflowStatuses.Approved ||
                t.status == WorkflowStatuses.Completed)
            .AsQueryable();

        // Pemohon biasa (tanpa izin approval/kelola) hanya melihat riwayatnya sendiri.
        var actor = await _context.Users.FindAsync(currentUserId);
        var actorRole = actor != null ? await _context.AdminRoles.FirstOrDefaultAsync(r => r.RoleName == actor.role && r.IsActive) : null;
        var perms = WMS_UnitedTracors_Blazor.Helpers.Permissions.Resolve(actor?.role, actorRole?.Permissions);
        bool isApproverOrAdmin =
            perms.Contains(WMS_UnitedTracors_Blazor.Helpers.Permissions.ApprovalStage1) ||
            perms.Contains(WMS_UnitedTracors_Blazor.Helpers.Permissions.ApprovalStage2) ||
            perms.Contains(WMS_UnitedTracors_Blazor.Helpers.Permissions.ApprovalManager) ||
            perms.Contains(WMS_UnitedTracors_Blazor.Helpers.Permissions.ApprovalHandover) ||
            perms.Contains(WMS_UnitedTracors_Blazor.Helpers.Permissions.ProductsManage);

        if (!isApproverOrAdmin)
        {
            query = query.Where(t => t.requester_id == currentUserId);
        }

        if (string.Equals(userRole, "staff", StringComparison.OrdinalIgnoreCase) || string.Equals(userRole, "user", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(t => t.type == "OUT");
        }
        else if (!string.IsNullOrEmpty(type))
        {
            query = query.Where(t => t.type == type);
        }

        if (start_date.HasValue)
        {
            query = query.Where(t => t.created_at >= start_date.Value);
        }

        if (end_date.HasValue)
        {
            var endDateInclusive = end_date.Value.AddDays(1);
            query = query.Where(t => t.created_at < endDateInclusive);
        }

        if (!string.IsNullOrEmpty(requestType))
        {
            query = query.Where(t => t.request_type == requestType);
        }

        if (isReturned.HasValue)
        {
            if (isReturned.Value)
                query = query.Where(t => t.request_type == "BORROW" && t.returned_quantity >= t.quantity);
            else
                query = query.Where(t => t.request_type == "BORROW" && (t.returned_quantity == null || t.returned_quantity < t.quantity));
        }

        int totalItems = await query.CountAsync();
        int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

        var transactions = await query
            .OrderByDescending(t => t.created_at)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (transactions, totalItems, totalPages);
    }

    public async Task<List<Transaction>> GetProductRequestHistoryAsync(int productId)
    {
        using var _context = _factory.CreateDbContext();
        return await _context.Transactions
            .Include(t => t.Requester)
            .Include(t => t.Division)
            .Where(t => t.product_id == productId && t.type == "OUT")
            .OrderByDescending(t => t.created_at)
            .ToListAsync();
    }

    public async Task<(List<Transaction> Items, int TotalItems, int TotalPages)> GetProductRequestHistoryPagedAsync(
        int productId, int page = 1, int pageSize = 8)
    {
        using var _context = _factory.CreateDbContext();
        var query = _context.Transactions
            .Include(t => t.Requester)
            .Include(t => t.Division)
            .Where(t => t.product_id == productId && t.type == "OUT")
            .OrderByDescending(t => t.created_at);

        int totalItems = await query.CountAsync();
        int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, totalItems, totalPages);
    }


    public async Task<string?> ConfirmHandoverAsync(
        List<int> transactionIds,
        Microsoft.AspNetCore.Components.Forms.IBrowserFile? photo,
        string? notes,
        string? uploadedBy = null,
        string? recipientName = null,
        DateTime? handoverTimestamp = null)
    {
        var photos = photo == null
            ? new List<Microsoft.AspNetCore.Components.Forms.IBrowserFile>()
            : new List<Microsoft.AspNetCore.Components.Forms.IBrowserFile> { photo };
        return await ConfirmHandoverAsync(transactionIds, photos, notes, uploadedBy, recipientName, handoverTimestamp);
    }

    public async Task<string?> ConfirmHandoverAsync(
        List<int> transactionIds,
        IReadOnlyList<Microsoft.AspNetCore.Components.Forms.IBrowserFile> photos,
        string? notes,
        string? uploadedBy = null,
        string? recipientName = null,
        DateTime? handoverTimestamp = null,
        List<string>? existingPhotos = null)
    {
        using var _context = _factory.CreateDbContext();
        if (transactionIds == null || !transactionIds.Any())
            return "Tidak ada item yang menunggu serah terima.";

        var transactions = await _context.Transactions
            .Where(t => transactionIds.Contains(t.id))
            .ToListAsync();

        // Hanya item yang masih menunggu bukti (draft) yang bisa diunggah/diganti.
        var pending = transactions
            .Where(t =>
                t.status == WorkflowStatuses.WaitingHandover &&
                (t.request_type == "BORROW" || t.request_type == "GIVEAWAY"))
            .ToList();

        if (!pending.Any())
            return "Item ini tidak sedang menunggu bukti serah terima.";

        if ((photos == null || photos.Count == 0) && (existingPhotos == null || existingPhotos.Count == 0))
            return "Minimal satu foto bukti serah terima wajib diunggah.";

        if ((photos?.Count ?? 0) + (existingPhotos?.Count ?? 0) > 5)
            return "Maksimal 5 file bukti serah terima per upload.";

        if (photos != null && photos.Count > 0)
        {
            foreach (var photo in photos)
            {
                var uploadError = ValidateUploadFile(photo);
                if (uploadError != null) return uploadError;
            }
        }

        List<string> photoPaths = existingPhotos != null ? new List<string>(existingPhotos) : new List<string>();
        
        async Task<string> SavePhotoAsync(Microsoft.AspNetCore.Components.Forms.IBrowserFile photo, string uploadDir)
        {
            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(photo.Name);
            var filePath = Path.Combine(uploadDir, fileName);
            using var fileStream = new FileStream(filePath, FileMode.Create);
            await photo.OpenReadStream(MaxUploadBytes).CopyToAsync(fileStream);
            return "/storage/handovers/" + fileName;
        }

        try
        {
            var uploads = Path.Combine(_env.ContentRootPath, "Storage", "handovers");
            if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);
            if (photos != null && photos.Count > 0)
            {
                var tasks = photos.Select(p => SavePhotoAsync(p, uploads)).ToList();
                var uploadedPaths = await Task.WhenAll(tasks);
                photoPaths.AddRange(uploadedPaths);
            }
        }
        catch (Exception ex)
        {
            return "Gagal mengunggah foto: " + ex.Message;
        }

        foreach (var item in pending)
        {
            item.handover_photo = JsonSerializer.Serialize(photoPaths);
            item.handover_notes = notes;
            item.handover_recipient_name = string.IsNullOrWhiteSpace(recipientName) ? (item.applicant_name ?? item.Requester?.name) : recipientName;
            item.handover_timestamp = handoverTimestamp ?? DateTime.SpecifyKind(WibHelper.Now, DateTimeKind.Unspecified);
            item.handover_uploaded_by = uploadedBy;
            item.rejection_reason = null; // bersihkan alasan penolakan sebelumnya (jika re-upload)
            item.updated_at = DateTime.UtcNow;
            _context.Transactions.Update(item);
        }

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> SubmitHandoverAsync(List<int> transactionIds)
    {
        using var _context = _factory.CreateDbContext();
        if (transactionIds == null || !transactionIds.Any())
            return "Tidak ada item serah terima.";

        var pending = await _context.Transactions
            .Include(t => t.Product)
            .Where(t => transactionIds.Contains(t.id) && t.status == WorkflowStatuses.WaitingHandover)
            .ToListAsync();

        if (!pending.Any())
            return "Tidak ada draft serah terima yang bisa disubmit.";

        if (pending.Any(t => !HasStoredFiles(t.handover_photo)))
            return "Unggah bukti serah terima terlebih dahulu sebelum submit.";

        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            using var dbTransaction = await _context.Database.BeginTransactionAsync();
            try
            {
                foreach (var item in pending)
                {
                    if (item.request_type == "BORROW")
                    {
                        item.status = WorkflowStatuses.Approved;
                    }
                    else if (item.request_type == "GIVEAWAY")
                    {
                        item.status = WorkflowStatuses.WaitingDocumentation;
                    }

                    item.updated_at = DateTime.UtcNow;
                    _context.Transactions.Update(item);
                }

                await _context.SaveChangesAsync();
                await dbTransaction.CommitAsync();
                return (string?)null;
            }
            catch (Exception ex)
            {
                await dbTransaction.RollbackAsync();
                return "Gagal submit serah terima: " + ex.Message;
            }
        });
    }

    public async Task<string?> ConfirmHandoverReceiptByUserAsync(string groupId, int currentUserId, bool isApproved, string? rejectionReason)
    {
        using var _context = _factory.CreateDbContext();
        if (!isApproved && string.IsNullOrWhiteSpace(rejectionReason)) return "Alasan penolakan wajib diisi.";

        var query = await _context.Transactions
            .Where(t => t.group_id == groupId && (t.status == WorkflowStatuses.WaitingHandoverConfirm || t.status == WorkflowStatuses.Approved) &&
                        (t.handover_uploaded_by == "SI" || t.handover_uploaded_by == null) &&
                        t.type == "OUT" && t.request_type == "BORROW")
            .ToListAsync();

        var matched = query.Where(t =>
                                     (!t.handover_timestamp.HasValue || (WibHelper.Now - t.handover_timestamp.Value).TotalHours < 24))
                           .ToList();

        if (matched.Count == 0) return "Tidak ada transaksi serah terima yang menunggu konfirmasi Anda pada event ini.";

        if (matched.Any(t => t.requester_id != currentUserId))
            return "Unauthorized action.";

        foreach (var item in matched)
        {
            if (isApproved)
            {
                item.status = WorkflowStatuses.Approved;
                item.rejection_reason = null;
            }
            else
            {
                item.status = WorkflowStatuses.WaitingHandover;
                item.rejection_reason = rejectionReason;
            }
            item.updated_at = DateTime.UtcNow;
            _context.Transactions.Update(item);
        }

        await _context.SaveChangesAsync();
        return null;
    }


    public async Task<string?> RejectDisputedHandoverReportAsync(int transactionId, string reason, int currentUserId)
    {
        using var _context = _factory.CreateDbContext();
        var transaction = await _context.Transactions
            .FirstOrDefaultAsync(t => t.id == transactionId);
            
        if (transaction == null) return "Transaksi tidak ditemukan.";
        
        transaction.status = WorkflowStatuses.WaitingHandoverConfirm;
        transaction.rejection_reason = null; // Clear the dispute reason
        transaction.updated_at = DateTime.UtcNow; // Reset the 24-hour auto-confirm timer!
        
        _context.Transactions.Update(transaction);
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> SubmitGiveawayDocumentationAsync(
        List<int> transactionIds,
        Microsoft.AspNetCore.Components.Forms.IBrowserFile? photo,
        string? notes)
        => await SubmitGiveawayDocumentationAsync(
            transactionIds,
            photo == null ? Array.Empty<Microsoft.AspNetCore.Components.Forms.IBrowserFile>() : new[] { photo },
            notes);

    public async Task<string?> SubmitGiveawayDocumentationAsync(
        List<int> transactionIds,
        IReadOnlyList<Microsoft.AspNetCore.Components.Forms.IBrowserFile> photos,
        string? notes)
    {
        using var _context = _factory.CreateDbContext();
        if (transactionIds == null || !transactionIds.Any())
            return "Tidak ada item dokumentasi.";

        var transactions = await _context.Transactions
            .Where(t => transactionIds.Contains(t.id) && t.request_type == "GIVEAWAY" &&
                        (t.status == WorkflowStatuses.WaitingDocumentation || t.status == WorkflowStatuses.DocumentationOverdue))
            .ToListAsync();

        if (!transactions.Any())
            return "Tidak ada giveaway yang menunggu dokumentasi.";

        if (photos == null || photos.Count == 0)
            return "Foto dokumentasi wajib diunggah.";

        if (photos.Count > 5)
            return "Maksimal 5 file dokumentasi.";

        var photoPaths = new List<string>();
        
        async Task<string> SaveDocPhotoAsync(Microsoft.AspNetCore.Components.Forms.IBrowserFile photo, string uploadDir)
        {
            var fileName = Guid.NewGuid() + Path.GetExtension(photo.Name);
            var filePath = Path.Combine(uploadDir, fileName);
            using var fileStream = new FileStream(filePath, FileMode.Create);
            await photo.OpenReadStream(MaxUploadBytes).CopyToAsync(fileStream);
            return "/storage/documentation/" + fileName;
        }

        try
        {
            var uploads = Path.Combine(_env.ContentRootPath, "Storage", "documentation");
            if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);

            foreach (var photo in photos)
            {
                var uploadError = ValidateUploadFile(photo);
                if (uploadError != null) return uploadError;
            }

            var tasks = photos.Select(p => SaveDocPhotoAsync(p, uploads)).ToList();
            var uploadedPaths = await Task.WhenAll(tasks);
            photoPaths.AddRange(uploadedPaths);
        }
        catch (Exception ex)
        {
            return "Gagal mengunggah dokumentasi: " + ex.Message;
        }

        foreach (var item in transactions)
        {
            item.documentation_photo = JsonSerializer.Serialize(photoPaths);
            item.documentation_notes = notes;
            item.documentation_uploaded_at = DateTime.UtcNow;
            item.status = WorkflowStatuses.Completed; // Langsung COMPLETED tanpa perlu verifikasi admin lagi
            item.updated_at = DateTime.UtcNow;
            _context.Transactions.Update(item);
        }

        await _context.SaveChangesAsync();
        return null;
    }


    public async Task<string?> UpdateRevisionAsync(int id, TransactionRequestViewModel model)
    {
        using var _context = _factory.CreateDbContext();
        var transaction = await _context.Transactions.Include(t => t.Product).Include(t => t.Requester).FirstOrDefaultAsync(t => t.id == id);
        if (transaction == null || (!WorkflowStatuses.IsRevision(transaction.status) && !(transaction.status == "REJECTED" && !string.IsNullOrEmpty(transaction.last_revision_stage)))) 
            return "Request is not in revision state.";

        int newQty = model.quantity ?? transaction.quantity ?? 0;
        string newRequestType = model.request_type ?? transaction.request_type ?? "BORROW";
        var product = transaction.Product;

        if (transaction.type == "OUT" && product != null)
        {
            var stockToCheck = product.current_stock;
            if (transaction.product_variant_id.HasValue)
            {
                var variant = await _context.ProductVariants.FindAsync(transaction.product_variant_id.Value);
                if (variant != null) stockToCheck = variant.stock;
            }

            if (stockToCheck < newQty) return "Insufficient stock for this product.";

            // Deduct the new revised quantity from inventory
            int stockBefore = product.current_stock;
            product.current_stock -= newQty;
            _context.Products.Update(product);

            if (transaction.product_variant_id.HasValue)
            {
                var variant = await _context.ProductVariants.FindAsync(transaction.product_variant_id.Value);
                if (variant != null)
                {
                    variant.stock -= newQty;
                    _context.ProductVariants.Update(variant);
                }
            }

            _context.StockLogs.Add(new StockLog
            {
                transaction_id = transaction.id,
                product_id = product.id,
                stock_before = stockBefore,
                stock_after = product.current_stock,
                created_at = DateTime.UtcNow,
                updated_at = DateTime.UtcNow
            });
        }

        var requester = transaction.Requester;
        if (requester == null) return "User not found.";

        int oldPoints = transaction.request_type == "GIVEAWAY" ? (product?.value ?? 0) * (transaction.quantity ?? 0) : 0;
        int newPoints = newRequestType == "GIVEAWAY" ? (product?.value ?? 0) * newQty : 0;
        int pointsDifference = newPoints - oldPoints;

        if (pointsDifference > 0)
        {
            if (requester.poin < pointsDifference) return $"Insufficient credit points. You need {pointsDifference} more points.";
            requester.poin -= pointsDifference;
        }
        else if (pointsDifference < 0)
        {
            requester.poin += Math.Abs(pointsDifference);
        }

        _context.Users.Update(requester);

        string newResubmittedStatus = GetResubmittedStatus(transaction);
        transaction.quantity = newQty;
        transaction.request_type = newRequestType;
        transaction.status = newResubmittedStatus;
        transaction.updated_at = DateTime.UtcNow;
        transaction.rejection_reason = null;
        transaction.last_revision_stage = null;

        if (newRequestType == "BORROW")
        {
            transaction.borrow_start_date = model.items?.FirstOrDefault()?.borrow_start_date ?? transaction.borrow_start_date;
            transaction.expected_return_date = model.items?.FirstOrDefault()?.expected_return_date ?? transaction.expected_return_date;

            if (transaction.borrow_start_date.HasValue && transaction.expected_return_date.HasValue)
            {
                int duration = (int)(transaction.expected_return_date.Value.Date - transaction.borrow_start_date.Value.Date).TotalDays;
                transaction.borrow_duration_days = duration > 0 ? duration : 1;
            }
        }

        _context.Transactions.Update(transaction);

        // Update shared fields and status for all items in the same group
        string groupId = transaction.group_id;
        var groupItems = await _context.Transactions
            .Where(t => t.group_id == groupId && t.id != transaction.id)
            .ToListAsync();

        foreach (var item in groupItems)
        {
            item.applicant_name = model.applicant_name;
            item.applicant_nrp = model.applicant_nrp;
            item.event_name = model.event_name;
            item.event_date = model.event_date;
            item.division_id = model.division_id ?? item.division_id;
            item.documentation_link = model.documentation_link;

            if (WorkflowStatuses.IsRevision(item.status))
            {
                item.status = newResubmittedStatus;
                item.rejection_reason = null;
                item.last_revision_stage = null;
                item.updated_at = DateTime.UtcNow;
            }

            _context.Transactions.Update(item);
        }

        // Apply shared fields to the main transaction too
        transaction.applicant_name = model.applicant_name;
        transaction.applicant_nrp = model.applicant_nrp;
        transaction.event_name = model.event_name;
        transaction.event_date = model.event_date;
        transaction.division_id = model.division_id ?? transaction.division_id;
        transaction.documentation_link = model.documentation_link;
        transaction.notes = model.notes;

        _context.Transactions.Update(transaction);
        await _context.SaveChangesAsync();

        await _notifications.NotifyRequestResubmittedAsync(transaction, groupItems);

        return null;
    }

    public async Task<string?> CancelRevisionAsync(int id)
    {
        using var _context = _factory.CreateDbContext();
        var transaction = await _context.Transactions
            .Include(t => t.Product)
            .Include(t => t.Requester)
            .FirstOrDefaultAsync(t => t.id == id);
        if (transaction == null) return "Transaction not found.";

        if (transaction.status == WorkflowStatuses.Rejected && string.IsNullOrEmpty(transaction.last_revision_stage))
            return null;

        var product = transaction.Product;
        var requester = transaction.Requester;
        int qty = transaction.quantity ?? 0;

        if (product != null && qty > 0)
        {
            int stockBefore = product.current_stock;
            product.current_stock += qty;
            _context.Products.Update(product);

            _context.StockLogs.Add(new StockLog
            {
                transaction_id = transaction.id,
                product_id = product.id,
                stock_before = stockBefore,
                stock_after = product.current_stock,
                created_at = DateTime.UtcNow,
                updated_at = DateTime.UtcNow
            });

            if (transaction.product_variant_id.HasValue)
            {
                var variant = await _context.ProductVariants.FindAsync(transaction.product_variant_id.Value);
                if (variant != null)
                {
                    variant.stock += qty;
                    _context.ProductVariants.Update(variant);
                }
            }
        }

        if (transaction.request_type == "GIVEAWAY" && requester != null && product != null)
        {
            int pointsToRefund = product.value * qty;
            if (pointsToRefund > 0)
            {
                requester.poin += pointsToRefund;
                _context.Users.Update(requester);
            }
        }

        transaction.status = WorkflowStatuses.Rejected;
        transaction.rejection_reason = "Dibatalkan oleh pemohon";
        transaction.last_revision_stage = null;
        transaction.updated_at = DateTime.UtcNow;
        _context.Transactions.Update(transaction);

        await _context.SaveChangesAsync();
        return null;
    }


    private static string GetResubmittedStatus(Transaction transaction)
    {
        var stage = transaction.last_revision_stage ?? 
            (transaction.status switch {
                WorkflowStatuses.RevisionByStaffInventory => "STAFF_INVENTORY",
                WorkflowStatuses.RevisionByAdmin => "ADMIN",
                WorkflowStatuses.RevisionByManager => "MANAGER",
                _ => "STAFF_INVENTORY"
            });

        return stage switch
        {
            "MANAGER" => WorkflowStatuses.PendingManager,
            "ADMIN" => WorkflowStatuses.PendingAdmin,
            _ => WorkflowStatuses.PendingStaffInventory
        };
    }

    public async Task<string?> DeleteTransactionAsync(int id)
    {
        using var _context = _factory.CreateDbContext();
        var transaction = await _context.Transactions.Include(t => t.Product).Include(t => t.Requester).FirstOrDefaultAsync(t => t.id == id);
        if (transaction == null) return "Transaction not found.";

        var product = transaction.Product;
        var requester = transaction.Requester;

        if (transaction.request_type == "GIVEAWAY" && requester != null)
        {
            int pointsToRefund = (product?.value ?? 0) * (transaction.quantity ?? 0);
            if (pointsToRefund > 0)
            {
                requester.poin += pointsToRefund;
                _context.Users.Update(requester);
            }
        }

        _context.Transactions.Remove(transaction);
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<List<Transaction>> GetTransactionsByGroupIdAsync(string groupId)
    {
        using var _context = _factory.CreateDbContext();
        return await _context.Transactions
            .Include(t => t.Product)
            .ThenInclude(p => p!.Unit)
            .Include(t => t.Requester)
            .Include(t => t.Approver)
            .Include(t => t.StaffInventoryApprover)
            .Include(t => t.AdminApprover)
            .Include(t => t.ManagerApprover)
            .Include(t => t.Division)
            .Where(t => t.group_id == groupId)
            .ToListAsync();

    }


    public async Task ProcessScannerTransactionAsync(UT_WMSDotnet.ViewModels.ScannerTransactionViewModel model, int userId)
    {
        using var _context = _factory.CreateDbContext();
        if (model.Type == "OUT" && model.EventDate.HasValue && model.EventDate.Value.Date < WibHelper.Today)
            throw new Exception("Tanggal event tidak boleh sebelum hari ini.");

        var groupIds = new Dictionary<string, string>();
        foreach (var item in model.Items)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.sku == item.Sku);
            if (product == null)
                throw new Exception($"Produk dengan SKU {item.Sku} tidak ditemukan.");

            if (model.Type == "OUT")
            {
                if (product.current_stock < item.Quantity)
                    throw new Exception($"Stok produk {product.name} ({item.Sku}) tidak mencukupi. Stok: {product.current_stock}");

                product.current_stock -= item.Quantity;
            }
            else
            {
                product.current_stock += item.Quantity;
            }

            var requestType = model.Type == "OUT" && product.transaction_type == "REQUEST" ? "GIVEAWAY" : "BORROW";
            if (!groupIds.TryGetValue(requestType, out var groupId))
                groupIds[requestType] = groupId = Guid.NewGuid().ToString("N");
            var transaction = new Transaction
            {
                group_id = groupId,
                product_id = product.id,
                type = model.Type,
                quantity = item.Quantity,
                request_type = model.Type == "OUT" ? "BORROW" : null, // Default behavior
                status = "APPROVED",
                requester_id = userId,
                approver_id = userId,
                notes = model.Notes,
                created_at = DateTime.UtcNow,
                updated_at = DateTime.UtcNow
            };

            if (model.Type == "OUT")
            {
                transaction.applicant_name = model.ApplicantName;
                transaction.applicant_nrp = model.ApplicantNrp;
                transaction.event_name = model.EventName;
                transaction.event_date = model.EventDate;
                transaction.division_id = model.DivisionId;
                transaction.documentation_link = model.DocumentationLink;

                if (product.transaction_type == "REQUEST")
                {
                    transaction.request_type = "GIVEAWAY";
                }
            }

            _context.Transactions.Add(transaction);

            // Add stock log
            int stockBefore = model.Type == "OUT" ? product.current_stock + item.Quantity : product.current_stock - item.Quantity;
            _context.StockLogs.Add(new StockLog
            {
                product_id = product.id,
                Transaction = transaction,
                stock_before = stockBefore,
                stock_after = product.current_stock,
                created_at = DateTime.UtcNow,
                updated_at = DateTime.UtcNow
            });
        }

        await _context.SaveChangesAsync();
    }
    public async Task<(List<Transaction> items, int totalItems, int totalPages)> GetDamagedGoodsAsync(string? search, string? filterCategory = null, string? sortBy = "newest", int page = 1, int pageSize = 10)
    {
        using var _context = _factory.CreateDbContext();
        var query = _context.Transactions
            .Include(t => t.Product)
            .Include(t => t.Requester)
            .AsQueryable();

        if (filterCategory == "rusak")
        {
            query = query.Where(t => t.return_status == "rusak" || t.return_condition == "rusak");
        }
        else if (filterCategory == "hilang")
        {
            query = query.Where(t => t.return_status == "hilang" || t.return_condition == "hilang");
        }
        else
        {
            query = query.Where(t => t.return_status == "rusak" || t.return_status == "hilang" || t.return_condition == "rusak" || t.return_condition == "hilang");
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(t => 
                (t.Product != null && t.Product.name.ToLower().Contains(s)) ||
                (t.applicant_name != null && t.applicant_name.ToLower().Contains(s)) ||
                (t.return_reason != null && t.return_reason.ToLower().Contains(s)));
        }

        switch (sortBy)
        {
            case "oldest":
                query = query.OrderBy(t => t.returned_at ?? t.updated_at);
                break;
            case "name_asc":
                query = query.OrderBy(t => t.Product!.name);
                break;
            case "name_desc":
                query = query.OrderByDescending(t => t.Product!.name);
                break;
            case "newest":
            default:
                query = query.OrderByDescending(t => t.returned_at ?? t.updated_at);
                break;
        }

        var totalItems = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalItems, totalPages);
    }

}
