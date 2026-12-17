using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Auth;
using VetKlinik.Web.Data;
using VetKlinik.Web.Mcp;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
        // Ödev gereği admin parolası "sau" olduğundan parola kuralları bilinçli olarak gevşetildi.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// API ve MCP isteklerinde giriş sayfasına yönlendirme yerine 401/403 dönülür (istemci tarayıcı değil).
builder.Services.ConfigureApplicationCookie(o =>
{
    static bool ApiMi(PathString yol) => yol.StartsWithSegments("/api") || yol.StartsWithSegments("/mcp");
    var yonlendirme = o.Events.OnRedirectToLogin;
    var yasak = o.Events.OnRedirectToAccessDenied;
    o.Events.OnRedirectToLogin = ctx =>
    {
        if (!ApiMi(ctx.Request.Path)) return yonlendirme(ctx);
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (!ApiMi(ctx.Request.Path)) return yasak(ctx);
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

// Çerez (tarayıcı) varsayılan şemadır; API ve MCP ayrıca Basic şemasını da kabul eder.
builder.Services.AddAuthentication()
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, BasicAuthenticationHandler>(
        BasicAuthenticationHandler.Sema, null);
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("ApiKullanicisi", p => p
        .AddAuthenticationSchemes(BasicAuthenticationHandler.Sema, IdentityConstants.ApplicationScheme)
        .RequireAuthenticatedUser());

// Tüm iş kuralları bu servislerde; MVC, REST API ve MCP bunları paylaşır.
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<IHayvanService, HayvanService>();
builder.Services.AddScoped<IRaporService, RaporService>();
builder.Services.AddHttpContextAccessor();

builder.Services.AddControllersWithViews();

builder.Services.AddMcpServer()
    .WithHttpTransport(o => o.Stateless = true) // her istek kendi kimliğiyle işlenir
    .WithTools<VetKlinikTools>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    await SeedData.UygulaAsync(scope.ServiceProvider);

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Sayfa isteklerinde 403/404 gibi boş yanıtlar yerine Türkçe bir bilgi sayfası gösterilir.
// API ve MCP yolları hariçtir: orada istemci JSON/durum kodunu bekler.
app.UseWhen(
    ctx => !ctx.Request.Path.StartsWithSegments("/api") && !ctx.Request.Path.StartsWithSegments("/mcp"),
    dal => dal.UseStatusCodePagesWithReExecute("/Home/Durum", "?kod={0}"));

app.UseRouting();

// Tüm isteklerde tek bir kültür (tr-TR) kullanılır: ondalık ayıracı ("1,8"), para ve tarih biçimleri
// sunucunun veya tarayıcının işletim sistemi diline bağlı olmadan her makinede aynı çalışır.
var kultur = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(kultur),
    SupportedCultures = [kultur],
    SupportedUICultures = [kultur],
    RequestCultureProviders = []
});

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// MCP ucu: yalnızca kimliği doğrulanmış kullanıcılar (Basic veya çerez).
app.MapMcp("/mcp").RequireAuthorization("ApiKullanicisi");

app.Run();
