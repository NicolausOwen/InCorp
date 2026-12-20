using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.Json.Serialization;
using UT_WMSDotnet.Models;

namespace UT_WMSDotnet.Data;

public class DbSeeder
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<DbSeeder> _logger;

    public DbSeeder(ApplicationDbContext context, ILogger<DbSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        _logger.LogInformation("Memulai proses seeding database...");

        // Disable foreign key checks for MySQL during seeding if needed, but since we order them, it should be fine.

        // Seed order is critical to avoid FK constraints
        await SeedTableAsync<Category>("categories.json");
        await SeedTableAsync<Division>("divisions.json");
        await SeedTableAsync<Location>("locations.json");
        await SeedTableAsync<Unit>("units.json");

        await SeedTableAsync<AdminRole>("admin_roles.json");

        await SeedTableAsync<Product>("products.json");
        await SeedTableAsync<ProductVariant>("product_variants.json");

        await SeedTableAsync<User>("users.json");
        await SeedTableAsync<UserAdminRole>("user_admin_roles.json");

        // Clean up legacy "superadmin" role names to "Super Admin"
        var superadminUsers = await _context.Users.Where(u => u.role == "superadmin").ToListAsync();
        if (superadminUsers.Any())
        {
            foreach (var u in superadminUsers)
            {
                u.role = "Super Admin";
            }
            await _context.SaveChangesAsync();
            _logger.LogInformation($"Berhasil memperbarui {superadminUsers.Count} user dari 'superadmin' ke 'Super Admin'.");
        }

        // Make sure all "Super Admin" users have the corresponding entry in UserAdminRoles
        var superAdminRole = await _context.AdminRoles.FirstOrDefaultAsync(r => r.RoleName == "Super Admin");
        if (superAdminRole != null)
        {
            var superAdminUsersList = await _context.Users.Where(u => u.role == "Super Admin").ToListAsync();
            foreach (var u in superAdminUsersList)
            {
                bool hasRoleAssignment = await _context.UserAdminRoles.AnyAsync(uar => uar.UserId == u.id && uar.AdminRoleId == superAdminRole.Id);
                if (!hasRoleAssignment)
                {
                    _context.UserAdminRoles.Add(new UserAdminRole
                    {
                        Id = Guid.NewGuid(),
                        AdminRoleId = superAdminRole.Id,
                        UserId = u.id,
                        CategoryId = null,
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = "System"
                    });
                    _logger.LogInformation($"Menambahkan pemetaan UserAdminRole untuk user {u.email} ke role 'Super Admin'.");
                }
            }
            await _context.SaveChangesAsync();
        }

        _logger.LogInformation("Proses seeding selesai.");
    }

    private async Task SeedTableAsync<T>(string filename) where T : class
    {
        var dbSet = _context.Set<T>();

        if (await dbSet.AnyAsync()) return; // Skip if data exists

        var filePath = Path.Combine(Directory.GetCurrentDirectory(), "Data", "SeedData", filename);
        if (!File.Exists(filePath))
        {
            _logger.LogWarning($"File {filename} tidak ditemukan di {filePath}");
            return;
        }

        try
        {
            var json = await File.ReadAllTextAsync(filePath);
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                Converters = {
                    new BoolConverter(),
                    new CustomDateTimeConverter(),
                    new NullableCustomDateTimeConverter()
                }
            };
            var data = JsonSerializer.Deserialize<List<T>>(json, options);

            if (data != null && data.Any())
            {
                // Auto-hash plain text passwords for User model
                if (data is List<User> users)
                {
                    foreach (var u in users)
                    {
                        if (!string.IsNullOrEmpty(u.password) && !u.password.StartsWith("$2"))
                        {
                            u.password = BCrypt.Net.BCrypt.HashPassword(u.password);
                        }
                    }
                }


                _logger.LogInformation($"Menyisipkan {data.Count} baris dari {filename}...");

                // Allow explicit ID insert in EF Core for MySQL by just adding them.
                // MySQL EF provider usually handles this if Identity is not explicitly locked,
                // but if we encounter errors, we may need to adjust.
                await dbSet.AddRangeAsync(data);
                await _context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error saat menyisipkan data dari {filename}");
            throw; // Re-throw to stop seeding if one critical table fails
        }
    }
}

public class BoolConverter : JsonConverter<bool>
{
    public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
        {
            return reader.GetInt32() == 1;
        }
        if (reader.TokenType == JsonTokenType.True || reader.TokenType == JsonTokenType.False)
        {
            return reader.GetBoolean();
        }
        if (reader.TokenType == JsonTokenType.String)
        {
            return reader.GetString() == "1" || reader.GetString()?.ToLower() == "true";
        }
        return false;
    }

    public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options)
    {
        writer.WriteBooleanValue(value);
    }
}

public class CustomDateTimeConverter : JsonConverter<DateTime>
{
    private readonly string[] _formats = new[] {
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-dd HH:mm:ss.ffffff",
        "yyyy-MM-ddTHH:mm:ssZ",
        "yyyy-MM-dd"
    };

    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var stringValue = reader.GetString();
        if (string.IsNullOrWhiteSpace(stringValue))
        {
            return DateTime.MinValue;
        }

        if (DateTime.TryParseExact(stringValue, _formats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var date))
        {
            return date;
        }

        if (DateTime.TryParse(stringValue, out date))
        {
            return date;
        }

        return DateTime.MinValue;
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString("yyyy-MM-dd HH:mm:ss"));
    }
}

public class NullableCustomDateTimeConverter : JsonConverter<DateTime?>
{
    private readonly string[] _formats = new[] {
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-dd HH:mm:ss.ffffff",
        "yyyy-MM-ddTHH:mm:ssZ",
        "yyyy-MM-dd"
    };

    public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var stringValue = reader.GetString();
        if (string.IsNullOrWhiteSpace(stringValue))
        {
            return null;
        }

        if (DateTime.TryParseExact(stringValue, _formats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var date))
        {
            return date;
        }

        if (DateTime.TryParse(stringValue, out date))
        {
            return date;
        }

        return null;
    }

    public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
    {
        if (value.HasValue)
        {
            writer.WriteStringValue(value.Value.ToString("yyyy-MM-dd HH:mm:ss"));
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}
