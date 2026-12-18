using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 3;
        options.Password.RequiredUniqueChars = 1;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
VeterinerKlinik.Services.ApiAyarlari.ApiCerezAyarlari(builder.Services);
builder.Services.AddScoped<VeterinerKlinik.Services.RandevuServisi>();
VeterinerKlinik.Services.McpAyarlari.McpHizmetleriniEkle(builder.Services);
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Uygulama açılırken: veritabanını güncelle, rolleri ve admin hesabını oluştur,
// veteriner kayıtlarını aynı e-postalı hesaplarla eşleştir
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

    foreach (var rol in new[] { "Admin", "Veteriner", "Uye" })
    {
        if (!await roleManager.RoleExistsAsync(rol))
        {
            await roleManager.CreateAsync(new IdentityRole(rol));
        }
    }

    const string adminEmail = "b241200019@sakarya.edu.tr";
    var admin = await userManager.FindByEmailAsync(adminEmail);
    if (admin == null)
    {
        admin = new IdentityUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true };
        var sonuc = await userManager.CreateAsync(admin, "sau");
        if (sonuc.Succeeded)
        {
            await userManager.AddToRoleAsync(admin, "Admin");
        }
    }

    foreach (var veteriner in await db.Veterinerler.ToListAsync())
    {
        if (string.IsNullOrWhiteSpace(veteriner.Eposta)) continue;
        var hesap = await userManager.FindByEmailAsync(veteriner.Eposta);
        if (hesap != null && !await userManager.IsInRoleAsync(hesap, "Veteriner"))
        {
            await userManager.AddToRoleAsync(hesap, "Veteriner");
        }
    }
}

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

app.UseStatusCodePages("text/plain; charset=utf-8", "Hata {0}: Kayıt bulunamadı veya bu kayda erişim yetkiniz yok.");
app.UseStatusCodePages("text/plain; charset=utf-8", "Hata {0}: Kayıt bulunamadı veya bu kayda erişim yetkiniz yok.");
app.UseHttpsRedirection();
app.UseRouting();
app.UseMiddleware<VeterinerKlinik.Services.RolAtamaMiddleware>();
app.UseMiddleware<VeterinerKlinik.Services.RolAtamaMiddleware>();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

VeterinerKlinik.Services.McpAyarlari.McpUcunuEslestir(app);
app.Run();
