using Microsoft.EntityFrameworkCore;
using UT_WMSDotnet.Data;
using UT_WMSDotnet.Models;
using UT_WMSDotnet.ViewModels;
using WMS_UnitedTracors_Blazor.Helpers;

namespace WMS_UnitedTracors_Blazor.Services;

public class ProfileService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private readonly DashboardStateService _dashboardState;

    public ProfileService(IDbContextFactory<ApplicationDbContext> factory, DashboardStateService dashboardState)
    {
        _factory = factory;
        _dashboardState = dashboardState;
    }

    public async Task<User?> GetUserProfileAsync(int userId)
    {
        using var _context = _factory.CreateDbContext();
        return await _context.Users.Include(u => u.Division).FirstOrDefaultAsync(u => u.id == userId);
    }

    public async Task<bool> HasPendingProfileRequestAsync(int userId)
    {
        using var _context = _factory.CreateDbContext();
        return await _context.ProfileRequests.AnyAsync(pr => pr.user_id == userId && pr.status == "PENDING");
    }

    public async Task<string?> SubmitProfileRequestAsync(int userId, ProfileViewModel model)
    {
        using var _context = _factory.CreateDbContext();
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return "User not found.";

        var existingPending = await _context.ProfileRequests
            .FirstOrDefaultAsync(pr => pr.user_id == userId && pr.status == "PENDING");

        if (existingPending != null)
        {
            return "Anda sudah memiliki pengajuan perubahan profil yang sedang menunggu persetujuan.";
        }

        var pr = new ProfileRequest
        {
            user_id = userId,
            name = model.name,
            email = model.email,
            nrp = model.nrp ?? "",
            division_id = model.division_id,
            status = "PENDING",
            created_at = DateTime.UtcNow,
            updated_at = DateTime.UtcNow
        };

        _context.ProfileRequests.Add(pr);
        await _context.SaveChangesAsync();

        return null;
    }

    public async Task<string?> ChangePasswordAsync(int userId, ChangePasswordViewModel model)
    {
        using var _context = _factory.CreateDbContext();
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return "User not found.";

        if (!BCrypt.Net.BCrypt.Verify(model.old_password, user.password))
        {
            return "Password lama tidak sesuai.";
        }

        user.password = BCrypt.Net.BCrypt.HashPassword(model.new_password);
        _context.Update(user);
        await _context.SaveChangesAsync();

        return null;
    }

    public async Task<string?> DeleteAccountAsync(int userId, string password)
    {
        using var _context = _factory.CreateDbContext();
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return "User not found.";

        if (!BCrypt.Net.BCrypt.Verify(password, user.password))
        {
            return "Password tidak valid.";
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> CompleteFirstLoginAsync(int userId, string name, string nrp, int? divisionId, string newPassword)
    {
        using var _context = _factory.CreateDbContext();
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return "User tidak ditemukan.";

        if (string.IsNullOrWhiteSpace(name)) return "Nama wajib diisi.";
        if (string.IsNullOrWhiteSpace(nrp)) return "NRP wajib diisi.";
        if (!divisionId.HasValue || divisionId == 0) return "Divisi wajib dipilih.";
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6) return "Password baru minimal 6 karakter.";

        user.name = name.Trim();
        user.nrp = nrp.Trim();
        user.division_id = divisionId;
        user.password = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.updated_at = DateTime.UtcNow;

        _context.Update(user);
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> ApproveProfileRequestAsync(int id, int currentUserId)
    {
        using var context = _factory.CreateDbContext();
        var request = await context.ProfileRequests.FindAsync(id);
        if (request == null) return "Profile request not found.";
        if (!await CanManageUsersAsync(context, currentUserId)) return "Unauthorized action.";
        if (request.status != WorkflowStatuses.Pending) return "Profile request is not pending.";

        var user = await context.Users.FindAsync(request.user_id);
        if (user == null) return "User not found.";

        user.name = request.name;
        user.email = request.email;
        user.nrp = request.nrp;
        user.division_id = request.division_id;
        user.updated_at = DateTime.UtcNow;
        request.status = WorkflowStatuses.Approved;
        request.updated_at = DateTime.UtcNow;

        await context.SaveChangesAsync();
        _dashboardState.NotifyDashboardUpdated();
        return null;
    }

    public async Task<string?> RejectProfileRequestAsync(int id, int currentUserId)
    {
        using var context = _factory.CreateDbContext();
        var request = await context.ProfileRequests.FindAsync(id);
        if (request == null) return "Profile request not found.";
        if (!await CanManageUsersAsync(context, currentUserId)) return "Unauthorized action.";
        if (request.status != WorkflowStatuses.Pending) return "Profile request is not pending.";

        request.status = WorkflowStatuses.Rejected;
        request.updated_at = DateTime.UtcNow;
        await context.SaveChangesAsync();
        _dashboardState.NotifyDashboardUpdated();
        return null;
    }

    private static async Task<bool> CanManageUsersAsync(ApplicationDbContext context, int userId)
    {
        var actor = await context.Users.FindAsync(userId);
        if (actor == null) return false;
        var role = await context.AdminRoles.FirstOrDefaultAsync(r => r.RoleName == actor.role && r.IsActive);
        return Permissions.Resolve(actor.role, role?.Permissions).Contains(Permissions.UsersManage);
    }
}

