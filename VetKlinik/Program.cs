using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Altyapi;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Models;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı: SQL Server (bağlantı dizesi appsettings.json'da, parola içermez)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity: kullanıcı + rol yönetimi
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Ödevde admin şifresi "sau" istendiği için şifre kurallarını gevşetiyoruz.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Giriş yapılmamışsa / yetki yoksa yönlendirilecek sayfalar
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";

    // REST API isteklerinde giriş sayfasına yönlendirmek yerine doğru HTTP kodunu döndür:
    // giriş yapılmamış -> 401 Unauthorized, yetki yok -> 403 Forbidden
    options.Events.OnRedirectToLogin = baglam =>
    {
        if (baglam.Request.Path.StartsWithSegments("/api")) baglam.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else baglam.Response.Redirect(baglam.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = baglam =>
    {
        if (baglam.Request.Path.StartsWithSegments("/api")) baglam.Response.StatusCode = StatusCodes.Status403Forbidden;
        else baglam.Response.Redirect(baglam.RedirectUri);
        return Task.CompletedTask;
    };
});

// Servis katmanı: iş kuralları burada; MVC, API ve MCP aynı servisleri kullanır
builder.Services.AddScoped<EvcilHayvanServisi>();
builder.Services.AddScoped<RandevuServisi>(); 

// MCP ucu için kişisel anahtar (Bearer) ile kimlik doğrulama şeması
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarKimlikDogrulama>(McpAnahtarKimlikDogrulama.SemaAdi, null);

// CORS: tarayıcıda çalışan MCP istemcilerinin (ör. MCP Inspector) /mcp ucuna istek atabilmesi için
builder.Services.AddCors(options => options.AddPolicy("Mcp", politika => politika
    .AllowAnyOrigin()
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders("Mcp-Session-Id", "WWW-Authenticate")));

// MCP sunucusu: araçlar VetKlinikMcpAraclari sınıfında, Streamable HTTP üzerinden /mcp adresinde
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .AddAuthorizationFilters()
    .WithTools<VetKlinikMcpAraclari>();

builder.Services.AddControllersWithViews(options =>
{
    // Ücret ve kilo gibi ondalık alanları "60.50" ve "60,50" biçiminde doğru okumak için
    options.ModelBinderProviders.Insert(0, new OndalikModelBinderSaglayici());
})
.AddJsonOptions(options =>
{
    // API cevaplarında Türkçe karakterler (ş, ğ, ü...) kaçış kodu olmadan okunabilir görünsün
    options.JsonSerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
});

var app = builder.Build();

// Uygulama açılırken bekleyen migration'ları uygula ve rolleri/admini oluştur
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    await SeedData.BaslatAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Türkçe kültür: tarih ve ondalık sayılar (750,50) Türkçe biçimde okunur/gösterilir
var trKultur = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trKultur),
    SupportedCultures = new[] { trKultur },
    SupportedUICultures = new[] { trKultur }
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseCors();

app.UseAuthentication();   // sen kimsin? kimlik doğrulama. her istek SIRAYLA bu kapılardan geçer.
app.UseAuthorization();    // buna iznin var mı? yetkilendirme.

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// MCP ucu: sadece geçerli MCP anahtarı olan (giriş yapmış) kullanıcılar erişebilir
app.MapMcp("/mcp").RequireAuthorization(new AuthorizationPolicyBuilder(McpAnahtarKimlikDogrulama.SemaAdi)
    .RequireAuthenticatedUser()
    .Build())
    .RequireCors("Mcp");

app.Run();
