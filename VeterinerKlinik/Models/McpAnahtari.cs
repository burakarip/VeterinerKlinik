namespace VeterinerKlinik.Models;

// Kullanıcının MCP istemcisiyle bağlanmak için kullandığı kişisel anahtar (yalnızca özeti saklanır)
public class McpAnahtari
{
    public int Id { get; set; }
    public string KullaniciId { get; set; } = string.Empty;
    public string AnahtarHash { get; set; } = string.Empty;
    public DateTime Olusturma { get; set; }
}
