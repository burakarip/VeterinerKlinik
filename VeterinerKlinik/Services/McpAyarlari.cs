using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace VeterinerKlinik.Services;

public static class McpAyarlari
{
    public static IServiceCollection McpHizmetleriniEkle(IServiceCollection services)
    {
        services.AddScoped<AsiServisi>();

        // Çerez girişine ek olarak, yalnızca /mcp ucunda kullanılacak anahtar tabanlı kimlik doğrulama
        services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, McpAnahtarHandler>(McpAnahtarHandler.SemaAdi, options => { });

        services.AddMcpServer()
            .WithHttpTransport(options => options.Stateless = true)
            .WithToolsFromAssembly();

        return services;
    }

    public static void McpUcunuEslestir(WebApplication app)
    {
        app.MapMcp("/mcp")
            .RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = McpAnahtarHandler.SemaAdi });
    }
}
