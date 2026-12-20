using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using UT_WMSDotnet.Data;
using WMS_UnitedTracors_Blazor.Components;

// Trigger watch restart

UT_WMSDotnet.Helpers.LocalEnvironment.Load(Path.Combine(Directory.GetCurrentDirectory(), ".env"));
var builder = WebApplication.CreateBuilder(args);

// Format tanggal berbahasa Indonesia (nama hari/bulan), angka tetap format invariant
var idDate = (System.Globalization.DateTimeFormatInfo)System.Globalization.CultureInfo.GetCultureInfo("id-ID").DateTimeFormat.Clone();
idDate.TimeSeparator = ":";
var appCulture = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
appCulture.DateTimeFormat = idDate;
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = appCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = appCulture;

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(10);
        options.DisconnectedCircuitMaxRetained = 200;
    })
    .AddHubOptions(options =>
    {
        options.MaximumReceiveMessageSize = 10 * 1024 * 1024; // 10MB
        options.ClientTimeoutInterval = TimeSpan.FromSeconds(60);
        options.KeepAliveInterval = TimeSpan.FromSeconds(15);
        options.HandshakeTimeout = TimeSpan.FromSeconds(30);
    });

builder.Services.AddCascadingAuthenticationState();

builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.CategoryService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.ProductService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.TransactionService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.ApprovalService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.ReturnService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.TransactionNotificationService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.DashboardService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.AuthService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.DivisionService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.LocationService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.UnitService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.UserService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.CartService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.ProfileService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.ReportService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.TrackingService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.PdfReportService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.PdfReceiptService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.AdminRoleService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.CorpuAssetService>();
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.PasswordResetService>();
builder.Services.AddSingleton<WMS_UnitedTracors_Blazor.Services.DashboardStateService>();

builder.Services.Configure<WMS_UnitedTracors_Blazor.Services.SmtpSettings>(builder.Configuration.GetSection("SmtpSettings"));
builder.Services.AddScoped<WMS_UnitedTracors_Blazor.Services.IEmailService, WMS_UnitedTracors_Blazor.Services.EmailService>();
builder.Services.AddHostedService<WMS_UnitedTracors_Blazor.Services.BorrowReminderService>();

// Database setup
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    options.UseMySql(connectionString, ServerVersion.Parse("8.0.30-mysql"),
        mySqlOptions => mySqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null));
});

// Data Protection setup
builder.Services.AddDataProtection()
       .SetApplicationName("UT_WMS_App");

// Distributed Cache & Session setup
builder.Services.AddSingleton<Microsoft.Extensions.Caching.Distributed.IDistributedCache, WMS_UnitedTracors_Blazor.Services.EfDistributedCache>();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(1);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

// Authentication setup
var authentication = builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.LogoutPath = "/logout";
        options.AccessDeniedPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(1);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });

var microsoftLoginEnabled = builder.Configuration.GetValue<bool>("AzureAd:Enabled", false);
if (microsoftLoginEnabled)
{
    var tenantId = builder.Configuration["AzureAd:TenantId"];
    var clientId = builder.Configuration["AzureAd:ClientId"];
    var clientSecret = builder.Configuration["AzureAd:ClientSecret"];
    if (!Guid.TryParse(tenantId, out _) || !Guid.TryParse(clientId, out _) || string.IsNullOrWhiteSpace(clientSecret))
        throw new InvalidOperationException("Microsoft login requires AzureAd:TenantId (directory GUID), ClientId, and ClientSecret.");

    authentication.AddOpenIdConnect("Microsoft", options =>
    {
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.Authority = $"https://login.microsoftonline.com/{tenantId}/v2.0";
        options.ClientId = clientId;
        options.ClientSecret = clientSecret;
        options.CallbackPath = "/auth/microsoft/callback";
        options.ResponseType = "code";
        options.UsePkce = true;
        options.SaveTokens = false;
        options.MapInboundClaims = false;
        options.Scope.Add("email");
        options.Events = new OpenIdConnectEvents
        {
            OnTicketReceived = async context =>
            {
                var email = context.Principal?.FindFirst("email")?.Value
                    ?? context.Principal?.FindFirst("preferred_username")?.Value;
                var name = context.Principal?.FindFirst("name")?.Value;
                var authService = context.HttpContext.RequestServices.GetRequiredService<WMS_UnitedTracors_Blazor.Services.AuthService>();
                var (principal, error) = await authService.MicrosoftLoginAsync(email, name);
                if (principal == null)
                {
                    context.HandleResponse();
                    context.Response.Redirect("/login?errorMessage=" + Uri.EscapeDataString(error ?? "Login Microsoft gagal."));
                    return;
                }

                // Application roles and permissions come from our database, never the provider token.
                context.Principal = principal;
            },
            OnRemoteFailure = context =>
            {
                context.HandleResponse();
                context.Response.Redirect("/login?errorMessage=" + Uri.EscapeDataString("Login Microsoft gagal atau dibatalkan. Silakan coba lagi."));
                return Task.CompletedTask;
            }
        };
    });
}

builder.Services.Configure<CookiePolicyOptions>(options =>
{
    options.MinimumSameSitePolicy = SameSiteMode.None;
    options.Secure = CookieSecurePolicy.Always;
});

builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCookiePolicy();

app.UseSession();

app.UseAntiforgery();

app.UseAuthentication();
app.UseAuthorization();

// Map Storage folder
var storagePath = Path.Combine(app.Environment.ContentRootPath, "Storage");
if (!Directory.Exists(storagePath))
{
    Directory.CreateDirectory(storagePath);
}
app.UseStaticFiles();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(storagePath),
    RequestPath = "/storage"
});

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Auth Endpoints
app.MapPost("/api/auth/login", async (HttpContext context, [Microsoft.AspNetCore.Mvc.FromForm] string email, [Microsoft.AspNetCore.Mvc.FromForm] string password, [Microsoft.AspNetCore.Mvc.FromForm] string? remember_me, WMS_UnitedTracors_Blazor.Services.AuthService authService) =>
{
    var (principal, error) = await authService.LoginAsync(email, password);
    if (principal != null)
    {
        var authProperties = new Microsoft.AspNetCore.Authentication.AuthenticationProperties
        {
            IsPersistent = remember_me == "true",
            ExpiresUtc = remember_me == "true" ? DateTimeOffset.UtcNow.AddDays(30) : null
        };
        await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignInAsync(context, Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme, principal, authProperties);
        return Results.Redirect("/");
    }
    return Results.Redirect("/login?error=1");
}).AllowAnonymous().DisableAntiforgery();

app.MapPost("/Logout", async (HttpContext context) =>
{
    await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignOutAsync(context, Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
}).AllowAnonymous().DisableAntiforgery();

app.MapGet("/auth/microsoft", () => microsoftLoginEnabled
    ? Results.Challenge(new AuthenticationProperties { RedirectUri = "/" }, new[] { "Microsoft" })
    : Results.Redirect("/login?errorMessage=" + Uri.EscapeDataString("Login Microsoft saat ini belum aktif.")))
    .AllowAnonymous();

// The OIDC handler consumes this path while enabled; keep a clear disabled response otherwise.
app.MapMethods("/auth/microsoft/callback", new[] { "GET", "POST" }, () =>
    Results.Redirect("/login?errorMessage=" + Uri.EscapeDataString("Login Microsoft saat ini belum aktif.")))
    .AllowAnonymous().DisableAntiforgery();


// =======================
// Migration & Seeder
// =======================
if (builder.Configuration.GetValue<bool>("RunMigrations", false))
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;

    try
    {
        var dbFactory = services.GetRequiredService<IDbContextFactory<ApplicationDbContext>>();
        var context = dbFactory.CreateDbContext();

        // 1. Cek apakah ada command flag --reset-db
        var isResetRequested = args.Contains("--reset-db");
        var logger = services.GetRequiredService<ILogger<Program>>();

        if (isResetRequested)
        {
            logger.LogWarning("Menghapus database (FRESH REWRITE) karena flag --reset-db aktif...");
            await context.Database.EnsureDeletedAsync();
            logger.LogInformation("Menjalankan migrasi database baru...");
            await context.Database.MigrateAsync();
        }
        else
        {
            logger.LogInformation("Memeriksa status database existing...");
            
            // Pengamanan agar EF Core tidak menabrak tabel yang sudah ada (karena file migrasi baru saja disquash)
            try
            {
                var tablesExist = false;
                try
                {
                    await context.Database.ExecuteSqlRawAsync("SELECT 1 FROM `categories` LIMIT 1;");
                    tablesExist = true;
                }
                catch { }

                if (tablesExist)
                {
                    await context.Database.ExecuteSqlRawAsync(@"
                        CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
                            `MigrationId` varchar(150) CHARACTER SET utf8mb4 NOT NULL,
                            `ProductVersion` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
                            CONSTRAINT `PK___EFMigrationsHistory` PRIMARY KEY (`MigrationId`)
                        ) CHARACTER SET=utf8mb4;
                    ");
                    // Insert file migrasi terbaru agar EF Core tahu DB sudah up-to-date dengan InitialCreate
                    await context.Database.ExecuteSqlRawAsync(@"
                        INSERT IGNORE INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) 
                        VALUES ('20260713032839_InitialCreate', '9.0.0');
                    ");
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Gagal mensinkronisasi riwayat migrasi.");
            }

            logger.LogInformation("Menjalankan migrasi database...");
            await context.Database.MigrateAsync();
        }

        // 2. Run the C# Seeder to populate the database
        logger.LogInformation("Menjalankan database seeder...");
        var seeder = new UT_WMSDotnet.Data.DbSeeder(
            context,
            services.GetRequiredService<ILogger<UT_WMSDotnet.Data.DbSeeder>>());

        await seeder.SeedAsync();
        
        logger.LogInformation("Setup database dan seeding selesai.");
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "FAILED STARTUP: Migration or Seeding failed.");
    }
}

// =======================
// API PDF Endpoints
// =======================
var pdfGroup = app.MapGroup("/api/pdf").RequireAuthorization();

pdfGroup.MapGet("/peminjaman", async (string start, string end, WMS_UnitedTracors_Blazor.Services.ReportService reportService, WMS_UnitedTracors_Blazor.Services.PdfReportService pdfService, IWebHostEnvironment env) =>
{
    var startDate = DateTime.Parse(start);
    var endDate = DateTime.Parse(end);
    var transactions = await reportService.GetTransactionsForReportAsync(startDate, endDate, "BORROW");
    var pdf = pdfService.GeneratePeminjamanReport(transactions, startDate, endDate, env.WebRootPath);
    return Results.File(pdf, "application/pdf", $"Laporan_Peminjaman_{DateTime.Now:yyyyMMdd}.pdf");
});

pdfGroup.MapGet("/request", async (string start, string end, WMS_UnitedTracors_Blazor.Services.ReportService reportService, WMS_UnitedTracors_Blazor.Services.PdfReportService pdfService, IWebHostEnvironment env) =>
{
    var startDate = DateTime.Parse(start);
    var endDate = DateTime.Parse(end);
    var transactions = await reportService.GetTransactionsForReportAsync(startDate, endDate, "GIVEAWAY");
    var pdf = pdfService.GenerateRequestReport(transactions, startDate, endDate, env.WebRootPath);
    return Results.File(pdf, "application/pdf", $"Laporan_Request_{DateTime.Now:yyyyMMdd}.pdf");
});

pdfGroup.MapGet("/adjust", async (string start, string end, WMS_UnitedTracors_Blazor.Services.ReportService reportService, WMS_UnitedTracors_Blazor.Services.PdfReportService pdfService, IWebHostEnvironment env) =>
{
    var startDate = DateTime.Parse(start);
    var endDate = DateTime.Parse(end);
    var transactions = await reportService.GetTransactionsForReportAsync(startDate, endDate, "ADJUST");
    var pdf = pdfService.GenerateAdjustReport(transactions, startDate, endDate, env.WebRootPath);
    return Results.File(pdf, "application/pdf", $"Laporan_UpdateStok_{DateTime.Now:yyyyMMdd}.pdf");
});

pdfGroup.MapGet("/receipt/{groupId}", async (string groupId, WMS_UnitedTracors_Blazor.Services.TransactionService transactionService, WMS_UnitedTracors_Blazor.Services.PdfReceiptService pdfService, IWebHostEnvironment env) =>
{
    var transactions = await transactionService.GetTransactionsByGroupIdAsync(groupId);
    if (!transactions.Any()) return Results.NotFound();
    
    var pdfBytes = pdfService.GenerateReceipt(transactions, env.WebRootPath);
    return Results.File(pdfBytes, "application/pdf", enableRangeProcessing: true);
});

pdfGroup.MapGet("/receipt-request/{groupId}", async (string groupId, WMS_UnitedTracors_Blazor.Services.TransactionService transactionService, WMS_UnitedTracors_Blazor.Services.PdfReceiptService pdfService, IWebHostEnvironment env) =>
{
    try
    {
        var transactions = await transactionService.GetTransactionsByGroupIdAsync(groupId);
        if (!transactions.Any()) return Results.NotFound("Transaksi tidak ditemukan untuk group_id: " + groupId);
        
        var pdfBytes = pdfService.GenerateReceiptRequest(transactions, env.WebRootPath);
        if (pdfBytes.Length == 0) return Results.Problem("PDF Bytes bernilai 0 / data kosong.");
        return Results.File(pdfBytes, "application/pdf", enableRangeProcessing: true);
    }
    catch (Exception ex)
    {
        return Results.Text(ex.ToString(), contentType: "text/plain", statusCode: 500);
    }
});

pdfGroup.MapGet("/receipt-approval/{groupId}", async (string groupId, WMS_UnitedTracors_Blazor.Services.TransactionService transactionService, WMS_UnitedTracors_Blazor.Services.PdfReceiptService pdfService, IWebHostEnvironment env) =>
{
    try
    {
        var transactions = await transactionService.GetTransactionsByGroupIdAsync(groupId);
        if (!transactions.Any()) return Results.NotFound("Transaksi tidak ditemukan untuk group_id: " + groupId);
        
        var pdfBytes = pdfService.GenerateReceiptApproval(transactions, env.WebRootPath);
        if (pdfBytes.Length == 0) return Results.Problem("PDF Bytes bernilai 0 / data kosong.");
        return Results.File(pdfBytes, "application/pdf", enableRangeProcessing: true);
    }
    catch (Exception ex)
    {
        return Results.Text(ex.ToString(), contentType: "text/plain", statusCode: 500);
    }
});

pdfGroup.MapGet("/receipt-handover/{groupId}", async (string groupId, WMS_UnitedTracors_Blazor.Services.TransactionService transactionService, WMS_UnitedTracors_Blazor.Services.PdfReceiptService pdfService, IWebHostEnvironment env) =>
{
    try
    {
        var transactions = await transactionService.GetTransactionsByGroupIdAsync(groupId);
        if (!transactions.Any()) return Results.NotFound("Transaksi tidak ditemukan untuk group_id: " + groupId);
        
        var pdfBytes = pdfService.GenerateReceiptHandover(transactions, env.WebRootPath);
        if (pdfBytes.Length == 0) return Results.Problem("PDF Bytes bernilai 0 / data kosong.");
        return Results.File(pdfBytes, "application/pdf", enableRangeProcessing: true);
    }
    catch (Exception ex)
    {
        return Results.Text(ex.ToString(), contentType: "text/plain", statusCode: 500);
    }
});

pdfGroup.MapGet("/receipt-documentation/{groupId}", async (string groupId, WMS_UnitedTracors_Blazor.Services.TransactionService transactionService, WMS_UnitedTracors_Blazor.Services.PdfReceiptService pdfService, IWebHostEnvironment env) =>
{
    try
    {
        var transactions = await transactionService.GetTransactionsByGroupIdAsync(groupId);
        if (!transactions.Any()) return Results.NotFound("Transaksi tidak ditemukan untuk group_id: " + groupId);

        var pdfBytes = pdfService.GenerateReceiptDocumentation(transactions, env.WebRootPath);
        if (pdfBytes.Length == 0) return Results.Problem("PDF Bytes bernilai 0 / data kosong.");
        return Results.File(pdfBytes, "application/pdf", enableRangeProcessing: true);
    }
    catch (Exception ex)
    {
        return Results.Text(ex.ToString(), contentType: "text/plain", statusCode: 500);
    }
});

pdfGroup.MapGet("/receipt-return/{groupId}", async (string groupId, WMS_UnitedTracors_Blazor.Services.TransactionService transactionService, WMS_UnitedTracors_Blazor.Services.PdfReceiptService pdfService, IWebHostEnvironment env) =>
{
    try
    {
        var transactions = await transactionService.GetTransactionsByGroupIdAsync(groupId);
        if (!transactions.Any()) return Results.NotFound("Transaksi tidak ditemukan untuk group_id: " + groupId);
        
        var pdfBytes = pdfService.GenerateReturnReceipt(transactions, env.WebRootPath);
        if (pdfBytes.Length == 0) return Results.Problem("PDF Bytes bernilai 0 / data kosong.");
        return Results.File(pdfBytes, "application/pdf", enableRangeProcessing: true);
    }
    catch (Exception ex)
    {
        return Results.Text(ex.ToString(), contentType: "text/plain", statusCode: 500);
    }
});

// =======================
// Admin Roles API
// =======================
var adminRolesGroup = app.MapGroup("/api/admin-roles").RequireAuthorization();

adminRolesGroup.MapGet("/", async (string? search, string? sortColumn, bool? sortDescending, int? page, int? pageSize, WMS_UnitedTracors_Blazor.Services.AdminRoleService service) =>
{
    var (roles, totalItems, totalPages) = await service.GetAdminRolesAsync(search, sortColumn ?? "RoleName", sortDescending ?? false, page ?? 1, pageSize ?? 10);
    return Results.Ok(new { roles, totalItems, totalPages });
});

adminRolesGroup.MapGet("/{id:guid}", async (Guid id, WMS_UnitedTracors_Blazor.Services.AdminRoleService service) =>
{
    var role = await service.GetAdminRoleByIdAsync(id);
    if (role == null) return Results.NotFound("Role tidak ditemukan.");
    var assignedUsers = await service.GetAssignedUsersAsync(id);
    return Results.Ok(new { role, assignedUsers });
});

adminRolesGroup.MapPost("/", async (UT_WMSDotnet.ViewModels.AdminRoleViewModel model, HttpContext context, WMS_UnitedTracors_Blazor.Services.AdminRoleService service) =>
{
    var username = context.User.Identity?.Name ?? "System";
    var error = await service.CreateAdminRoleAsync(model, username);
    if (error != null) return Results.BadRequest(error);
    return Results.Ok("Role berhasil ditambahkan.");
});

adminRolesGroup.MapPut("/{id:guid}", async (Guid id, UT_WMSDotnet.ViewModels.AdminRoleViewModel model, HttpContext context, WMS_UnitedTracors_Blazor.Services.AdminRoleService service) =>
{
    var username = context.User.Identity?.Name ?? "System";
    var error = await service.UpdateAdminRoleAsync(id, model, username);
    if (error != null) return Results.BadRequest(error);
    return Results.Ok("Role berhasil diupdate.");
});

adminRolesGroup.MapDelete("/{id:guid}", async (Guid id, WMS_UnitedTracors_Blazor.Services.AdminRoleService service) =>
{
    var error = await service.DeleteAdminRoleAsync(id);
    if (error != null) return Results.BadRequest(error);
    return Results.Ok("Role berhasil dihapus.");
});

adminRolesGroup.MapPost("/{id:guid}/assign", async (Guid id, [Microsoft.AspNetCore.Mvc.FromBody] int userId, HttpContext context, WMS_UnitedTracors_Blazor.Services.AdminRoleService service) =>
{
    var username = context.User.Identity?.Name ?? "System";
    var error = await service.AssignUserToRoleAsync(id, userId, null, username);
    if (error != null) return Results.BadRequest(error);
    return Results.Ok("User berhasil ditambahkan ke role.");
});

adminRolesGroup.MapDelete("/{id:guid}/assign/{userId:int}", async (Guid id, int userId, WMS_UnitedTracors_Blazor.Services.AdminRoleService service) =>
{
    var error = await service.RemoveUserFromRoleAsync(id, userId, null);
    if (error != null) return Results.BadRequest(error);
    return Results.Ok("User berhasil dihapus dari role.");
});

// =======================
// Start Application
// =======================
app.Run();
