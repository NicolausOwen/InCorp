using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using UT_WMSDotnet.Data;
using UT_WMSDotnet.Models;

namespace WMS_UnitedTracors_Blazor.Services;

public class AuthService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;

    public AuthService(IDbContextFactory<ApplicationDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<(ClaimsPrincipal? Principal, string? ErrorMessage)> LoginAsync(string email, string password)
    {
        var normalizedEmail = email?.Trim();
        using var _context = _factory.CreateDbContext();
        var user = await _context.Users.Include(u => u.Division).FirstOrDefaultAsync(u => u.email == normalizedEmail);

        if (user != null && BCrypt.Net.BCrypt.Verify(password, user.password))
        {
            var principal = await CreateClaimsPrincipalAsync(_context, user);
            return (principal, null);
        }

        return (null, "Email atau password salah.");
    }

    public async Task<(ClaimsPrincipal? Principal, string? ErrorMessage)> MicrosoftLoginAsync(string? email, string? name)
    {
        var normalizedEmail = email?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedEmail)
            || !normalizedEmail.EndsWith("@unitedtractors.com", StringComparison.OrdinalIgnoreCase))
            return (null, "Login Microsoft hanya untuk akun @unitedtractors.com.");

        normalizedEmail = normalizedEmail.ToLowerInvariant();
        using var context = _factory.CreateDbContext();
        var user = await context.Users.Include(u => u.Division)
            .FirstOrDefaultAsync(u => u.email.ToLower() == normalizedEmail);
        if (user == null)
        {
            var displayName = string.IsNullOrWhiteSpace(name) ? normalizedEmail[..normalizedEmail.IndexOf('@')] : name.Trim();
            user = new User
            {
                email = normalizedEmail,
                name = displayName.Length > 100 ? displayName[..100] : displayName,
                password = BCrypt.Net.BCrypt.HashPassword(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))),
                role = "user",
                poin = 0,
                email_verified_at = DateTime.UtcNow
            };
            context.Users.Add(user);
            await context.SaveChangesAsync();
        }

        return (await CreateClaimsPrincipalAsync(context, user), null);
    }

    public async Task<ClaimsPrincipal> CreateClaimsPrincipalAsync(ApplicationDbContext _context, User user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.id.ToString()),
            new Claim(ClaimTypes.Name, user.name ?? ""),
            new Claim(ClaimTypes.Email, user.email ?? ""),
            new Claim(ClaimTypes.Role, user.role ?? ""),
            new Claim("nrp", user.nrp ?? ""),
            new Claim("poin", user.poin?.ToString() ?? "0"),
            new Claim("division", user.Division?.name ?? ""),
            new Claim("division_id", user.division_id?.ToString() ?? "")
        };

        // Permission claims: resolve dari role yang dimiliki user.
        var role = await _context.AdminRoles.FirstOrDefaultAsync(r => r.RoleName == user.role && r.IsActive);
        var perms = WMS_UnitedTracors_Blazor.Helpers.Permissions.Resolve(user.role, role?.Permissions);
        foreach (var p in perms)
        {
            claims.Add(new Claim("perm", p));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }
}
