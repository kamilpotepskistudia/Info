using InfoInfo.Data;
using InfoInfo.Extensions;
using InfoInfo.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<AppUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

// strony Razor (Areas/Identity)
builder.Services.AddRazorPages();

// zgoda użytkownika na pliki cookie (Moduł 7)
builder.Services.Configure<CookiePolicyOptions>(options =>
{
    options.CheckConsentNeeded = context => true;
    options.MinimumSameSitePolicy = SameSiteMode.None;
});

// Ciasteczko TempData przenosi tylko komunikaty po przekierowaniu (np. "Twój profil
// został uaktualniony"), więc jest niezbędne i działa także przed wyrażeniem zgody.
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ViewFeatures.CookieTempDataProviderOptions>(options =>
{
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseCookiePolicy();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Przyjazne adresy listy tekstów – od najbardziej szczegółowej trasy do domyślnej
app.MapControllerRoute(
    name: "pages",
    pattern: "Teksty informatyczne/Strona{PageNumber}",
    defaults: new { controller = "Texts", action = "Index" });

app.MapControllerRoute(
    name: "texts",
    pattern: "Teksty informatyczne",
    defaults: new { controller = "Texts", action = "Index" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

// Wypełnienie bazy danymi początkowymi
await app.SeedData();

app.Run();
