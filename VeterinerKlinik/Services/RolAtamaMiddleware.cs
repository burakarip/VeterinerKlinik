using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;

namespace VeterinerKlinik.Services;

// Giriş yapmış ama rolü olmayan kullanıcıya rol verir:
// e-postası bir veteriner kaydıyla eşleşirse "Veteriner", değilse "Uye"
public class RolAtamaMiddleware
{
    private readonly RequestDelegate _next;

    public RolAtamaMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        ApplicationDbContext db)
    {
        var kullanici = context.User;
        if (kullanici.Identity?.IsAuthenticated == true
            && !kullanici.IsInRole("Admin")
            && !kullanici.IsInRole("Veteriner")
            && !kullanici.IsInRole("Uye"))
        {
            var hesap = await userManager.GetUserAsync(kullanici);
            if (hesap != null)
            {
                var eposta = (hesap.Email ?? string.Empty).ToLower();
                var veterinerMi = await db.Veterinerler.AnyAsync(v => v.Eposta.ToLower() == eposta);
                var rol = veterinerMi ? "Veteriner" : "Uye";

                if (!await userManager.IsInRoleAsync(hesap, rol))
                {
                    await userManager.AddToRoleAsync(hesap, rol);
                }

                // Rol bilgisi giriş çerezine yeniden yazılır, sonraki istekte geçerli olur
                await signInManager.RefreshSignInAsync(hesap);
            }
        }

        await _next(context);
    }
}
