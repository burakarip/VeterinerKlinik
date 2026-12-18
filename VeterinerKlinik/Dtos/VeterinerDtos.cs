namespace VeterinerKlinik.Dtos;

// API'nin döndürdüğü veteriner bilgisi (e-posta gibi özel alanlar dışarı verilmez)
public record VeterinerDto(
    int Id,
    string AdSoyad,
    string UzmanlikAlani,
    string MesaiBaslangic,
    string MesaiBitis,
    List<string> Hizmetler);
