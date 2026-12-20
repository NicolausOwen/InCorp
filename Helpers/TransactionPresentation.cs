using UT_WMSDotnet.Models;
using WMS_UnitedTracors_Blazor.Services;

namespace WMS_UnitedTracors_Blazor.Helpers;

public enum TimelineContext { TrackingDetail, History, Approval }

public sealed class TrackingStep
{
    public string Name { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime? CompletedAt { get; set; }
    public string? ApproverName { get; set; }
    public string? SubLabel { get; set; }
}

public readonly record struct TransactionBadge(string Text, string CssClass, string? Actor = null, string? Reason = null);

public static class TransactionPresentation
{
    private const string Pending = "bg-[#fef3c7] text-[#92400e] border-[#fde68a]";
    private const string Purple = "bg-[#ede9fe] text-[#6d28d9] border-[#c4b5fd]";
    private const string Blue = "bg-[#e0f2fe] text-[#1a6b8a] border-[#bae6fd]";
    private const string Green = "bg-[#eef9f0] text-[#1a7a30] border-[#b8e8c0]";
    private const string Red = "bg-[#fef0f0] text-[#d94040] border-[#f8c0c0]";
    private static readonly (string Name, int Rank, string Actor)[] BorrowApprovalStages =
        { ("Persetujuan Staf Inventaris", 1, "Staf Inventaris"), ("Persetujuan Admin", 2, "Admin") };
    private static readonly (string Name, int Rank, string Actor)[] GiveawayApprovalStages =
        { ("Persetujuan Staf Inventaris", 1, "Staf Inventaris"), ("Persetujuan Admin", 2, "Admin"), ("Persetujuan Manajer", 3, "Manajer") };

    public static string GetEffectiveStatus(Transaction item)
    {
        if (item.status == WorkflowStatuses.Rejected && !string.IsNullOrEmpty(item.last_revision_stage))
        {
            var stage = item.last_revision_stage.ToUpperInvariant();
            if (stage.Contains("STAFF")) return WorkflowStatuses.RevisionByStaffInventory;
            if (stage.Contains("ADMIN")) return WorkflowStatuses.RevisionByAdmin;
            if (stage.Contains("MANAGER")) return WorkflowStatuses.RevisionByManager;
            return WorkflowStatuses.Revision;
        }
        return item.status ?? "";
    }

    public static int GetStatusPriority(string? status) => status switch
    {
        WorkflowStatuses.PendingStaffInventory or WorkflowStatuses.RevisionByStaffInventory => 1,
        WorkflowStatuses.Pending or WorkflowStatuses.PendingAdmin or WorkflowStatuses.RevisionByAdmin => 2,
        WorkflowStatuses.PendingManager or WorkflowStatuses.RevisionByManager or WorkflowStatuses.Revision => 3,
        WorkflowStatuses.WaitingHandover or WorkflowStatuses.WaitingAdminHandover or WorkflowStatuses.WaitingHandoverConfirm => 4,
        WorkflowStatuses.WaitingDocumentation or WorkflowStatuses.WaitingAdminDocumentation or WorkflowStatuses.DocumentationOverdue or WorkflowStatuses.Approved or "RETURN_DRAFT" or "WAITING_RETURN_CONFIRM" => 5,
        WorkflowStatuses.Completed => 6,
        WorkflowStatuses.Rejected => 99,
        _ => 1
    };

    private static int GetItemPriority(Transaction item)
    {
        var status = GetEffectiveStatus(item);
        // Legacy general BORROW revision belongs to Admin, not the GIVEAWAY manager stage.
        return item.request_type == "BORROW" && status == WorkflowStatuses.Revision ? 2 : GetStatusPriority(status);
    }

    public static Transaction GetEffectiveGroupItem(IReadOnlyList<Transaction> items)
    {
        Transaction? selected = null;
        var selectedPriority = int.MaxValue;
        var selectedRevision = false;
        foreach (var item in items)
        {
            var revision = WorkflowStatuses.IsRevision(GetEffectiveStatus(item));
            var priority = GetItemPriority(item);
            if (selected == null || priority < selectedPriority || (priority == selectedPriority && revision && !selectedRevision))
            {
                selected = item;
                selectedPriority = priority;
                selectedRevision = revision;
            }
        }
        return selected ?? new Transaction();
    }

    public static bool IsWaitingForOtherItems(Transaction item, IReadOnlyList<Transaction> items)
    {
        if (items.Count <= 1 || TransactionService.HasStoredFiles(item.handover_photo) || item.handover_timestamp.HasValue)
            return false;
        var status = GetEffectiveStatus(item);
        if (status is WorkflowStatuses.Approved or WorkflowStatuses.Completed or WorkflowStatuses.WaitingAdminHandover or WorkflowStatuses.Rejected || WorkflowStatuses.IsRevision(status))
            return false;
        return GetItemPriority(item) > GetItemPriority(GetEffectiveGroupItem(items));
    }

    public static TransactionBadge GetBadge(Transaction item, IReadOnlyList<Transaction> items)
    {
        if (IsWaitingForOtherItems(item, items)) return new("Menunggu barang lain", Pending);
        var status = GetEffectiveStatus(item);
        if (WorkflowStatuses.IsRevision(status))
            return new("Butuh Revisi", "bg-[#fffbeb] text-[#d97706] border-[#fde68a]", GetRevisionActorLabel(item));
        switch (status)
        {
            case WorkflowStatuses.Pending:
            case WorkflowStatuses.PendingAdmin: return new("Menunggu Admin", Pending);
            case WorkflowStatuses.PendingStaffInventory: return new("Menunggu Staf Inventaris", Pending);
            case WorkflowStatuses.PendingManager: return new("Menunggu Manager", Purple);
            case WorkflowStatuses.WaitingHandover:
                return TransactionService.HasStoredFiles(item.handover_photo)
                    ? new("DRAFT - Belum Dikirim", Purple)
                    : new("Menunggu Bukti Serah Terima", Pending);
            case WorkflowStatuses.WaitingAdminHandover: return new("Menunggu Verifikasi Admin", Blue);
            case WorkflowStatuses.WaitingHandoverConfirm: return new("Menunggu Konfirmasi User", Blue);
            case WorkflowStatuses.WaitingDocumentation: return new("Menunggu Dokumentasi User", "bg-[#e8f5e9] text-[#2e7d32] border-[#c8e6c9]");
            case WorkflowStatuses.WaitingAdminDocumentation: return new("Menunggu Verifikasi Dokumentasi", Blue);
            case WorkflowStatuses.DocumentationOverdue: return new("Dokumentasi Overdue", Red);
            case WorkflowStatuses.Approved:
            case WorkflowStatuses.Completed:
            case "RETURN_DRAFT":
            case "WAITING_RETURN_CONFIRM":
                if (item.request_type != "BORROW") return new("Selesai / Diterima", Green);
                var condition = string.IsNullOrEmpty(item.return_status) ? "" : $" - {item.return_status.ToUpperInvariant()}";
                if ((item.quantity ?? 0) > 0 && (item.returned_quantity ?? 0) >= item.quantity)
                    return new($"Sudah Kembali ({item.returned_quantity}/{item.quantity}){condition}", GetReturnBadgeClass(item.return_status));
                if (item.pending_return_quantity > 0)
                    return item.is_return_draft == 1
                        ? new($"DRAFT ({item.pending_return_quantity} {item.Product?.Unit?.name ?? "unit"}){condition}", Purple)
                        : new($"Menunggu Persetujuan ({item.pending_return_quantity}){condition}", Blue);
                return new($"Belum Kembali ({item.returned_quantity}/{item.quantity})", Pending);
            default:
                return status.StartsWith("REJECTED", StringComparison.Ordinal)
                    ? new("Ditolak", Red, Reason: item.rejection_reason)
                    : new(status, Pending);
        }
    }

    public static string GetReturnBadgeClass(string? status) => status?.ToUpperInvariant() switch
    {
        "RUSAK" => "bg-[#fff8e6] text-[#b37a00] border-[#ffe099]",
        "HILANG" => Red,
        _ => Green
    };

    public static string GetRevisionActorLabel(Transaction item) => GetEffectiveStatus(item) switch
    {
        WorkflowStatuses.RevisionByStaffInventory => "Staf Inventaris",
        WorkflowStatuses.RevisionByManager => "Manager",
        WorkflowStatuses.RevisionByAdmin => "Admin",
        WorkflowStatuses.Revision => item.last_revision_stage switch
        {
            "STAFF_INVENTORY" => "Staf Inventaris",
            "MANAGER" => "Manajer",
            "ADMIN" => "Admin",
            _ => "Admin"
        },
        _ => "Penyetuju"
    };

    public static List<TrackingStep> GetGroupSteps(IReadOnlyList<Transaction> items, TimelineContext context)
    {
        if (items.Count == 0) return new();
        var first = GetEffectiveGroupItem(items);
        var status = GetEffectiveStatus(first);
        var giveaway = first.request_type == "GIVEAWAY";
        var activeItems = items.Where(i => GetEffectiveStatus(i) != WorkflowStatuses.Rejected).ToList();
        if (activeItems.Count == 0) activeItems = items.ToList();
        var steps = new List<TrackingStep> { new() { Name = "Pengajuan", Status = "DONE", CompletedAt = first.created_at } };
        var approvalStages = giveaway ? GiveawayApprovalStages : BorrowApprovalStages;
        var rank = GetItemPriority(first);
        var rejectedRank = status == WorkflowStatuses.Rejected ? GetRejectionRank(first, giveaway) : 0;
        foreach (var stage in approvalStages)
        {
            var state = rejectedRank > 0
                ? stage.Rank < rejectedRank ? "DONE" : stage.Rank == rejectedRank ? "DANGER" : "PENDING"
                : rank > stage.Rank ? "DONE" : rank < stage.Rank ? "PENDING"
                : activeItems.Any(i => WorkflowStatuses.IsRevision(GetEffectiveStatus(i)) && GetItemPriority(i) == stage.Rank) ? "WARNING" : "ACTIVE";
            var completed = activeItems.Count(i => GetItemPriority(i) > stage.Rank);
            string? progress = null;
            if (activeItems.Count > 1 && completed > 0 && (state is "ACTIVE" or "WARNING"))
                progress = stage.Rank == 1
                    ? $"{completed}/{activeItems.Count} barang disetujui (Menunggu {activeItems.Count - completed} barang disetujui Staf Inventaris)"
                    : $"{completed}/{activeItems.Count} barang disetujui {stage.Actor} (Menunggu {activeItems.Count - completed} barang disetujui {stage.Actor})";
            steps.Add(new() { Name = stage.Name, Status = state, CompletedAt = state is "DONE" or "DANGER" or "WARNING" ? first.updated_at : null, ApproverName = GetApproverName(first, stage.Rank, state), SubLabel = progress });
        }
        var handedOver = activeItems.Count(i => GetItemPriority(i) > 4);
        steps.Add(new() { Name = "Berita Acara Serah Terima", Status = rejectedRank > 0 || rank < 4 ? "PENDING" : rank == 4 ? "ACTIVE" : "DONE", CompletedAt = rejectedRank == 0 && rank > 4 ? first.handover_timestamp ?? first.handover_approved_at ?? first.updated_at : null,
            SubLabel = rank == 4 && handedOver > 0 ? $"{handedOver}/{activeItems.Count} barang diserahterimakan" : null });
        if (giveaway)
        {
            var state = rejectedRank > 0 || rank < 5 ? "PENDING"
                : activeItems.Any(i => GetEffectiveStatus(i) == WorkflowStatuses.DocumentationOverdue) ? "WARNING"
                : status is WorkflowStatuses.Completed or WorkflowStatuses.Approved ? "DONE" : "ACTIVE";
            var documented = activeItems.Count(i => GetEffectiveStatus(i) is WorkflowStatuses.Completed or WorkflowStatuses.Approved);
            steps.Add(new() { Name = "Dokumentasi Pemohon", Status = state, CompletedAt = state == "DONE" ? first.documentation_uploaded_at ?? first.updated_at : null,
                SubLabel = (state is "ACTIVE" or "WARNING") && documented > 0 ? $"{documented}/{activeItems.Count} barang didokumentasikan" : null });
            return steps;
        }
        var qty = activeItems.Sum(i => i.quantity ?? 0);
        var returned = activeItems.Sum(i => i.returned_quantity ?? 0);
        var allReturned = qty > 0 && returned >= qty;
        var fullyReturned = activeItems.Count(i => (i.quantity ?? 0) > 0 && (i.returned_quantity ?? 0) >= i.quantity);
        var partiallyReturned = activeItems.Count(i => (i.returned_quantity ?? 0) > 0 && (i.returned_quantity ?? 0) < (i.quantity ?? 0));
        var returnReady = rejectedRank == 0 && rank >= 5;
        var returnState = !returnReady ? "PENDING" : allReturned ? "DONE"
            : returned > 0 || activeItems.Any(i => i.pending_return_quantity > 0) || context != TimelineContext.TrackingDetail ? "ACTIVE" : "PENDING";
        string? returnLabel = !returnReady ? null : allReturned ? $"Semua {returned}/{qty} unit dikembalikan"
            : returned > 0 ? fullyReturned > 0 && partiallyReturned > 0 ? $"{fullyReturned} produk selesai, {partiallyReturned} sebagian ({returned}/{qty} unit)"
                : partiallyReturned > 0 ? $"Sebagian dikembalikan ({returned}/{qty} unit)"
                : $"{fullyReturned}/{activeItems.Count} produk dikembalikan ({returned}/{qty} unit)"
            : activeItems.Any(i => i.pending_return_quantity > 0) ? "Menunggu konfirmasi pengembalian" : null;
        // History/approval intentionally omit the live loan-period stage; stage transitions remain shared.
        if (context == TimelineContext.TrackingDetail)
            steps.Add(new() { Name = "Masa Peminjaman", Status = !returnReady ? "PENDING" : allReturned ? "DONE" : "ACTIVE", CompletedAt = returnReady && allReturned ? first.returned_at ?? first.updated_at : null });
        steps.Add(new() { Name = "Pengembalian", Status = returnState, CompletedAt = returnState == "DONE" ? first.returned_at ?? first.updated_at : null, SubLabel = returnLabel });
        return steps;
    }

    private static int GetRejectionRank(Transaction item, bool giveaway)
    {
        var staff = !string.IsNullOrEmpty(item.staff_inventory_notes) ||
            (item.staff_inventory_approver_id.HasValue && !item.admin_approver_id.HasValue && !item.manager_approver_id.HasValue) ||
            (item.Approver?.role?.Contains("staff") == true && string.IsNullOrEmpty(item.admin_notes) && string.IsNullOrEmpty(item.manager_notes));
        var manager = !string.IsNullOrEmpty(item.manager_notes) || item.manager_approver_id.HasValue ||
            (item.Approver?.role?.Contains("manager") == true && item.StaffInventoryApprover != null && item.AdminApprover != null);
        return giveaway && manager ? 3 : staff ? 1 : 2;
    }

    private static string? GetApproverName(Transaction item, int rank, string state)
    {
        if (state is not ("DONE" or "WARNING" or "DANGER")) return null;
        var reviewer = rank switch { 1 => item.StaffInventoryApprover, 2 => item.AdminApprover, _ => item.ManagerApprover };
        var role = rank switch { 1 => "staff", 2 => "admin", _ => "manager" };
        return reviewer?.name ?? (state == "DANGER" || item.Approver?.role?.Contains(role) == true ? item.Approver?.name : null);
    }
}
