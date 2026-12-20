using Microsoft.EntityFrameworkCore;
using UT_WMSDotnet.Data;
using UT_WMSDotnet.Models;
using WMS_UnitedTracors_Blazor.Helpers;

namespace WMS_UnitedTracors_Blazor.Services;

public class CorpuAssetService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private readonly TransactionNotificationService _notifications;
    private readonly ILogger<CorpuAssetService> _logger;

    public CorpuAssetService(IDbContextFactory<ApplicationDbContext> factory, TransactionNotificationService notifications, ILogger<CorpuAssetService> logger)
    {
        _factory = factory;
        _notifications = notifications;
        _logger = logger;
    }

    public async Task<List<Category>> GetAllCategoriesAsync()
    {
        using var context = _factory.CreateDbContext();
        return await context.Categories.OrderBy(c => c.name).ToListAsync();
    }

    public async Task<List<Location>> GetAllLocationsAsync()
    {
        using var context = _factory.CreateDbContext();
        return await context.Locations.OrderBy(l => l.name).ToListAsync();
    }

    public async Task<List<User>> GetAllUsersAsync()
    {
        using var context = _factory.CreateDbContext();
        return await context.Users.OrderBy(u => u.name).ToListAsync();
    }

    public async Task<(int ImportedCount, int SkippedCount, string? Error)> ImportAssetsFromCsvAsync(System.IO.Stream csvStream)
    {
        using var context = _factory.CreateDbContext();
        using var reader = new System.IO.StreamReader(csvStream, System.Text.Encoding.UTF8);

        string? headerLine = await reader.ReadLineAsync();
        if (string.IsNullOrWhiteSpace(headerLine))
        {
            return (0, 0, "File CSV kosong.");
        }

        char delimiter = headerLine.Contains('\t') ? '\t' : (headerLine.Contains(';') ? ';' : ',');
        var headers = ParseCsvLine(headerLine, delimiter).Select(h => h.Trim().ToLower()).ToList();

        int colAssetNo = headers.FindIndex(h => h.Contains("asset no") || h.Contains("kode"));
        int colSerial = headers.FindIndex(h => h.Contains("serial"));
        int colName = headers.FindIndex(h => h.Contains("nama barang") || h.Contains("nama asset") || h.Contains("nama"));
        int colCategory = headers.FindIndex(h => h.Contains("kategori"));
        int colLocation = headers.FindIndex(h => h.Contains("lokasi"));
        int colStatus = headers.FindIndex(h => h.Contains("status"));
        int colNotes = headers.FindIndex(h => h.Contains("notes") || h.Contains("catatan"));

        if (colName < 0)
        {
            return (0, 0, "Header CSV tidak memiliki kolom 'Nama Barang'.");
        }

        var existingCategories = await context.Categories.ToListAsync();
        var existingLocations = await context.Locations.ToListAsync();
        var existingAssets = await context.CorpuAssets.Select(a => a.asset_code.ToLower()).ToListAsync();
        var existingAssetSet = new HashSet<string>(existingAssets);

        int importedCount = 0;
        int skippedCount = 0;
        int autoCodeIndex = 1;

        string? line;
        while ((line = await reader.ReadLineAsync()) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var fields = ParseCsvLine(line, delimiter);
            if (fields.Count == 0) continue;

            string name = colName < fields.Count ? fields[colName].Trim() : "";
            if (string.IsNullOrWhiteSpace(name))
            {
                skippedCount++;
                continue;
            }

            string assetCode = "";
            if (colAssetNo >= 0 && colAssetNo < fields.Count && !string.IsNullOrWhiteSpace(fields[colAssetNo]))
            {
                assetCode = fields[colAssetNo].Trim();
            }
            else if (colSerial >= 0 && colSerial < fields.Count && !string.IsNullOrWhiteSpace(fields[colSerial]))
            {
                assetCode = fields[colSerial].Trim();
            }

            if (string.IsNullOrWhiteSpace(assetCode))
            {
                long maxNum = 40040000;
                foreach (var code in existingAssetSet)
                {
                    if (long.TryParse(code, out long num) && num > maxNum)
                    {
                        maxNum = num;
                    }
                }
                assetCode = (maxNum + autoCodeIndex++).ToString();
            }

            if (existingAssetSet.Contains(assetCode.ToLower()))
            {
                skippedCount++;
                continue;
            }

            int? categoryId = null;
            if (colCategory >= 0 && colCategory < fields.Count && !string.IsNullOrWhiteSpace(fields[colCategory]))
            {
                string catName = fields[colCategory].Trim();
                var matchedCat = existingCategories.FirstOrDefault(c => string.Equals(c.name, catName, StringComparison.OrdinalIgnoreCase));
                if (matchedCat == null)
                {
                    matchedCat = new Category { name = catName, description = "Diimpor dari CSV", created_at = DateTime.UtcNow, updated_at = DateTime.UtcNow };
                    context.Categories.Add(matchedCat);
                    await context.SaveChangesAsync();
                    existingCategories.Add(matchedCat);
                }
                categoryId = matchedCat.id;
            }

            int? locationId = null;
            if (colLocation >= 0 && colLocation < fields.Count && !string.IsNullOrWhiteSpace(fields[colLocation]))
            {
                string locName = fields[colLocation].Trim();
                var matchedLoc = existingLocations.FirstOrDefault(l => string.Equals(l.name, locName, StringComparison.OrdinalIgnoreCase));
                if (matchedLoc == null)
                {
                    matchedLoc = new Location { name = locName, description = "Diimpor dari CSV", created_at = DateTime.UtcNow, updated_at = DateTime.UtcNow };
                    context.Locations.Add(matchedLoc);
                    await context.SaveChangesAsync();
                    existingLocations.Add(matchedLoc);
                }
                locationId = matchedLoc.id;
            }

            string statusStr = "TERSEDIA";
            if (colStatus >= 0 && colStatus < fields.Count && !string.IsNullOrWhiteSpace(fields[colStatus]))
            {
                string statusVal = fields[colStatus].Trim().ToLower();
                if (statusVal.Contains("tidak tersedia") || statusVal.Contains("dipinjam"))
                {
                    statusStr = "DIPINJAMKAN";
                }
                else if (statusVal.Contains("rusak") || statusVal.Contains("maintenance"))
                {
                    statusStr = "MAINTENANCE";
                }
            }

            string notesStr = colNotes >= 0 && colNotes < fields.Count ? fields[colNotes].Trim() : "";

            var newAsset = new CorpuAsset
            {
                asset_code = assetCode,
                name = name,
                description = string.IsNullOrWhiteSpace(notesStr) ? null : notesStr,
                category_id = categoryId,
                location_id = locationId,
                condition = "BAIK",
                status = statusStr,
                created_at = DateTime.UtcNow,
                updated_at = DateTime.UtcNow
            };

            context.CorpuAssets.Add(newAsset);
            existingAssetSet.Add(assetCode.ToLower());
            importedCount++;
        }

        await context.SaveChangesAsync();
        return (importedCount, skippedCount, null);
    }

    private List<string> ParseCsvLine(string line, char delimiter)
    {
        var result = new List<string>();
        bool inQuotes = false;
        var currentField = new System.Text.StringBuilder();

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (c == delimiter && !inQuotes)
            {
                result.Add(currentField.ToString());
                currentField.Clear();
            }
            else
            {
                currentField.Append(c);
            }
        }
        result.Add(currentField.ToString());
        return result;
    }

    public async Task<List<CorpuAsset>> GetAssetsAsync(string? search = null, string? status = null, int? categoryId = null)
    {
        using var context = _factory.CreateDbContext();
        var query = context.CorpuAssets
            .Include(a => a.Category)
            .Include(a => a.Location)
            .Include(a => a.Assignments)
                .ThenInclude(asgn => asgn.User)
            .Include(a => a.Assignments)
                .ThenInclude(asgn => asgn.AssignedBy)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchLower = search.Trim().ToLower();
            query = query.Where(a => a.name.ToLower().Contains(searchLower) ||
                                     a.asset_code.ToLower().Contains(searchLower) ||
                                     a.Assignments.Any(asgn => asgn.status == "ACTIVE" && ((asgn.User != null && asgn.User.name.ToLower().Contains(searchLower)) || (asgn.custom_user_name != null && asgn.custom_user_name.ToLower().Contains(searchLower)))));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(a => a.status == status);
        }

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(a => a.category_id == categoryId.Value);
        }

        return await query.OrderByDescending(a => a.updated_at).ToListAsync();
    }

    public async Task<CorpuAsset?> GetAssetByIdAsync(int id)
    {
        using var context = _factory.CreateDbContext();
        return await context.CorpuAssets
            .Include(a => a.Category)
            .Include(a => a.Location)
            .Include(a => a.Assignments)
                .ThenInclude(asgn => asgn.User)
            .FirstOrDefaultAsync(a => a.id == id);
    }

    public async Task<string?> CreateAssetAsync(CorpuAsset asset)
    {
        using var context = _factory.CreateDbContext();

        if (string.IsNullOrWhiteSpace(asset.asset_code))
        {
            var existingCodes = await context.CorpuAssets
                .Select(a => a.asset_code)
                .ToListAsync();

            long maxNum = 40040000;
            foreach (var code in existingCodes)
            {
                if (long.TryParse(code, out long num) && num > maxNum)
                {
                    maxNum = num;
                }
            }

            long nextNum = maxNum + 1;
            string generatedCode;
            do
            {
                generatedCode = nextNum.ToString();
                nextNum++;
            } while (await context.CorpuAssets.AnyAsync(a => a.asset_code == generatedCode));

            asset.asset_code = generatedCode;
        }
        else if (await context.CorpuAssets.AnyAsync(a => a.asset_code.ToLower() == asset.asset_code.Trim().ToLower()))
        {
            return "Kode asset sudah digunakan.";
        }
        else
        {
            asset.asset_code = asset.asset_code.Trim();
        }

        asset.created_at = DateTime.UtcNow;
        asset.updated_at = DateTime.UtcNow;
        context.CorpuAssets.Add(asset);
        await context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> UpdateAssetAsync(CorpuAsset asset)
    {
        using var context = _factory.CreateDbContext();
        var existing = await context.CorpuAssets.FindAsync(asset.id);
        if (existing == null) return "Aset tidak ditemukan.";

        if (await context.CorpuAssets.AnyAsync(a => a.id != asset.id && a.asset_code.ToLower() == asset.asset_code.ToLower()))
        {
            return "Kode asset sudah digunakan oleh aset lain.";
        }

        existing.asset_code = asset.asset_code;
        existing.name = asset.name;
        existing.description = asset.description;
        existing.category_id = asset.category_id;
        existing.location_id = asset.location_id;
        existing.condition = asset.condition;
        existing.image = asset.image;
        existing.updated_at = DateTime.UtcNow;

        context.CorpuAssets.Update(existing);
        await context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> AssignAssetAsync(int assetId, int? targetUserId, string? customUserName, int assignedByUserId, DateTime? assignedAt, DateTime? expectedReturnDate, string? notes)
    {
        using var context = _factory.CreateDbContext();
        var asset = await context.CorpuAssets.FindAsync(assetId);
        if (asset == null) return "Aset tidak ditemukan.";

        if (asset.status != "TERSEDIA")
        {
            return "Aset saat ini tidak tersedia untuk dipinjamkan.";
        }

        int? finalUserId = null;
        string? finalCustomName = null;

        if (targetUserId.HasValue && targetUserId.Value > 0)
        {
            var targetUser = await context.Users.FindAsync(targetUserId.Value);
            if (targetUser == null) return "User penerima tidak ditemukan.";
            finalUserId = targetUserId.Value;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(customUserName))
            {
                return "Silakan masukkan nama karyawan / penerima secara manual.";
            }
            finalCustomName = customUserName.Trim();
        }

        var assignedByUser = await context.Users.FindAsync(assignedByUserId);

        var assignment = new CorpuAssetAssignment
        {
            corpu_asset_id = assetId,
            user_id = finalUserId,
            custom_user_name = finalCustomName,
            assigned_by_user_id = assignedByUserId,
            assigned_at = assignedAt ?? DateTime.UtcNow,
            expected_return_date = expectedReturnDate,
            initial_condition = asset.condition,
            notes = notes,
            status = "ACTIVE"
        };

        asset.status = "DIPINJAMKAN";
        asset.updated_at = DateTime.UtcNow;

        context.CorpuAssetAssignments.Add(assignment);
        context.CorpuAssets.Update(asset);
        await context.SaveChangesAsync();

        // Send Notification Email to Admins & Managers
        try
        {
            using var notifyContext = _factory.CreateDbContext();
            var adminEmails = await notifyContext.Users
                .Where(u => u.role == "admin" || u.role == "manager" || u.role == "superadmin")
                .Select(u => u.email)
                .Where(e => !string.IsNullOrEmpty(e))
                .Distinct()
                .ToListAsync();

            string holderName = finalUserId.HasValue ? (await notifyContext.Users.FindAsync(finalUserId.Value))?.name ?? "Karyawan" : finalCustomName ?? "Karyawan";
            string subject = $"[CorpU Asset] Penyerahan Aset: {asset.name}";
            string body = $@"
                <h3>Penyerahan Aset CorpU Berhasil</h3>
                <p><strong>Aset:</strong> {asset.name} ({asset.asset_code})</p>
                <p><strong>Diberikan Kepada:</strong> {holderName}</p>
                <p><strong>Diberikan Oleh:</strong> {assignedByUser?.name ?? "Admin/Manager"}</p>
                <p><strong>Tanggal Penyerahan:</strong> {assignment.assigned_at:dd MMMM yyyy HH:mm} WIB</p>
                <p><strong>Catatan:</strong> {notes ?? "-"}</p>
            ";

            foreach (var email in adminEmails)
                await _notifications.SendEmailAsync(email, subject, body);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Asset assignment notification failed for asset {AssetId}", assetId);
        }

        return null;
    }

    public async Task<string?> ReturnAssetAsync(int assetId, string finalCondition, string? notes)
    {
        using var context = _factory.CreateDbContext();
        var asset = await context.CorpuAssets.FindAsync(assetId);
        if (asset == null) return "Aset tidak ditemukan.";

        if (asset.status != "DIPINJAMKAN")
        {
            return "Aset tidak sedang dipinjamkan.";
        }

        var activeAssignment = await context.CorpuAssetAssignments
            .Include(a => a.User)
            .Include(a => a.AssignedBy)
            .FirstOrDefaultAsync(a => a.corpu_asset_id == assetId && a.status == "ACTIVE");

        if (activeAssignment != null)
        {
            activeAssignment.returned_at = DateTime.UtcNow;
            activeAssignment.final_condition = finalCondition;
            activeAssignment.notes = string.IsNullOrWhiteSpace(notes) ? activeAssignment.notes : $"{activeAssignment.notes}\n[Pengembalian]: {notes}";
            activeAssignment.status = "RETURNED";
            context.CorpuAssetAssignments.Update(activeAssignment);
        }

        asset.condition = finalCondition;
        asset.status = finalCondition == "RUSAK_BERAT" ? "MAINTENANCE" : "TERSEDIA";
        asset.updated_at = DateTime.UtcNow;

        context.CorpuAssets.Update(asset);
        await context.SaveChangesAsync();

        // Send Notification Email to Admins & Managers
        try
        {
            using var notifyContext = _factory.CreateDbContext();
            var adminEmails = await notifyContext.Users
                .Where(u => u.role == "admin" || u.role == "manager" || u.role == "superadmin")
                .Select(u => u.email)
                .Where(e => !string.IsNullOrEmpty(e))
                .Distinct()
                .ToListAsync();

            string subject = $"[CorpU Asset] Pengembalian Aset: {asset.name}";
            string body = $@"
                <h3>Pengembalian Aset CorpU</h3>
                <p><strong>Aset:</strong> {asset.name} ({asset.asset_code})</p>
                <p><strong>Dikembalikan Oleh (Pemegang Terakhir):</strong> {activeAssignment?.User?.name ?? "-"}</p>
                <p><strong>Kondisi Akhir:</strong> {finalCondition}</p>
                <p><strong>Tanggal Pengembalian:</strong> {WibHelper.Now:dd MMMM yyyy HH:mm} WIB</p>
                <p><strong>Status Baru Aset:</strong> {asset.status}</p>
                <p><strong>Catatan:</strong> {notes ?? "-"}</p>
            ";

            foreach (var email in adminEmails)
                await _notifications.SendEmailAsync(email, subject, body);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Asset return notification failed for asset {AssetId}", assetId);
        }

        return null;
    }

    public async Task<List<CorpuAssetAssignment>> GetAssignmentHistoryAsync(int assetId)
    {
        using var context = _factory.CreateDbContext();
        return await context.CorpuAssetAssignments
            .Include(a => a.User)
            .Include(a => a.AssignedBy)
            .Where(a => a.corpu_asset_id == assetId)
            .OrderByDescending(a => a.assigned_at)
            .ToListAsync();
    }
}
