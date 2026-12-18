using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinik.Data;

namespace VeterinerKlinik.Services;

public static class AnahtarUretici
{
    public static string Uret()
    {
        var bayt = RandomNumberGenerator.GetBytes(32);
        return "vk_" + Convert.ToBase64String(bayt).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    public static string Hashle(string anahtar)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
    }
}

// "Authorization: Bearer <anahtar>" başlığındaki kişisel anahtarı doğrular ve kullanıcının rollerini yükler
public class McpAnahtarHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "McpAnahtar";

    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public McpAnahtarHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ApplicationDbContext db,
        UserManager<IdentityUser> userManager)
        : base(options, logger, encoder)
    {
        _db = db;
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var anahtar = baslik.Substring("Bearer ".Length).Trim();
        var hash = AnahtarUretici.Hashle(anahtar);
        var kayit = await _db.McpAnahtarlari.FirstOrDefaultAsync(a => a.AnahtarHash == hash);
        if (kayit == null)
        {
            return AuthenticateResult.Fail("Geçersiz MCP anahtarı.");
        }

        var kullanici = await _userManager.FindByIdAsync(kayit.KullaniciId);
        if (kullanici == null)
        {
            return AuthenticateResult.Fail("Anahtarın sahibi bulunamadı.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id),
            new(ClaimTypes.Name, kullanici.UserName ?? string.Empty),
            new(ClaimTypes.Email, kullanici.Email ?? string.Empty)
        };
        foreach (var rol in await _userManager.GetRolesAsync(kullanici))
        {
            claims.Add(new Claim(ClaimTypes.Role, rol));
        }

        var kimlik = new ClaimsIdentity(claims, Scheme.Name);
        var bilet = new AuthenticationTicket(new ClaimsPrincipal(kimlik), Scheme.Name);
        return AuthenticateResult.Success(bilet);
    }
}
