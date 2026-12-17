using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Data.Entities;
using SportsFacilities.Web.Filters;
using SportsFacilities.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new RequirePasswordChangeFilter()));

if (builder.Configuration["DataProtection:KeyDirectory"] is { Length: > 0 } keyDirectory)
{
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keyDirectory));
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IPasswordHasher<AdminAccount>, PasswordHasher<AdminAccount>>();
builder.Services.AddScoped<IEmailSender, MockEmailSender>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<DocumentStorageService>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<PaymentGatewayService>();
builder.Services.AddScoped<AttendanceService>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AuthPolicies.Customer, policy => policy.RequireClaim("AccountType", "Customer"))
    .AddPolicy(AuthPolicies.Admin, policy => policy.RequireClaim("AccountType", "Admin"))
    .AddPolicy(AuthPolicies.SoSports, policy => policy.RequireClaim(System.Security.Claims.ClaimTypes.Role, nameof(AdminRole.SoSports)))
    .AddPolicy(AuthPolicies.Chief, policy => policy.RequireClaim(System.Security.Claims.ClaimTypes.Role, nameof(AdminRole.Chief)))
    .AddPolicy(AuthPolicies.Staff, policy => policy.RequireClaim(System.Security.Claims.ClaimTypes.Role, nameof(AdminRole.Staff)));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    db.Database.Migrate();
    var seedDemo = builder.Configuration.GetValue<bool>("Demo:Enabled");
    var useDevelopmentAccounts = app.Environment.IsDevelopment() && !seedDemo;
    using var seedTransaction = db.Database.BeginTransaction();
    // Multiple app instances can start against the same fresh database.
    db.Database.ExecuteSqlRaw("SELECT pg_advisory_xact_lock(2147051119)");

    if (useDevelopmentAccounts)
    {
        DbSeeder.SeedDefaultSoSports(db, logger);
    }
    else
    {
        DbSeeder.SeedBootstrapAdmin(db, builder.Configuration);
    }
    DbSeeder.SeedFacilitiesAndListings(db);
    DbSeeder.SeedDefaultTimeSlots(db);
    DbSeeder.SeedPlaceholderPricing(db);
    DbSeeder.SeedMembershipPlans(db);
    if (useDevelopmentAccounts)
    {
        DbSeeder.SeedDemoRelationships(db);
    }
    if (seedDemo)
    {
        DemoDataSeeder.Seed(db, builder.Configuration);
    }
    seedTransaction.Commit();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
