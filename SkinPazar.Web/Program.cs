using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SkinPazar.Web.Data;
using SkinPazar.Web.Models;
using SkinPazar.Web.Services;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("SkinPazar")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:SkinPazar ayarını kullanıcı sırlarına veya ortam değişkenine ekleyin. README.md kurulum adımlarına bakın.");

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddDbContext<MarketDbContext>((services, options) =>
    options.UseNpgsql(services.GetRequiredService<NpgsqlDataSource>()));

builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
    })
    .AddErrorDescriber<TurkishIdentityErrors>()
    .AddEntityFrameworkStores<MarketDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "SkinPazar.Integration.Identity";
    options.LoginPath = "/hesap/giris";
    options.AccessDeniedPath = "/hesap/erisilemez";
});
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.ModelBinderProviders.Insert(0, new DecimalInputBinderProvider());
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Bir değer girin.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((_, _) => "Geçerli bir değer girin.");
});
builder.Services.AddScoped<DatabaseSetup>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<MarketService>();
builder.Services.AddScoped<TradeService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<WalletService>();
builder.Services.AddScoped<CaseService>();
builder.Services.AddScoped<AdminService>();
builder.Services.AddScoped<ManagementService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddHttpContextAccessor();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var seedDemo = app.Environment.IsDevelopment() && app.Configuration.GetValue("Demo:Enabled", true);
    await scope.ServiceProvider.GetRequiredService<DatabaseSetup>().InitializeAsync(seedDemo);
}

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/hata");

var turkish = CultureInfo.GetCultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions()
    .SetDefaultCulture(turkish.Name)
    .AddSupportedCultures(turkish.Name)
    .AddSupportedUICultures(turkish.Name));
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
