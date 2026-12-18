# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- Öğrenci No: b241200019
- Ders Grubu: 1. Öğretim B
- Ad Soyad: Burak Eren Karip
- GitHub: https://github.com/burakarip/VeterinerKlinik

## Projenin Tanıtımı

Bu proje, bir veteriner kliniğinin hizmetlerini, veteriner hekimlerini, evcil hayvanlarını, aşı kayıtlarını ve randevularını yönetmek için ASP.NET Core MVC ile geliştirilmiş bir web uygulamasıdır. Uygulama ayrıca bir REST API ve bir MCP (Model Context Protocol) sunucusu içerir. Böylece hayvan sahibi bir yapay zekâ asistanına "Pamuk'un bir sonraki aşısı ne zaman?" diye sorduğunda asistan cevabı doğrudan bu uygulamadan alabilir.

Tek bir klinik üzerinde çalışacak şekilde tasarlanmıştır.

### Başlıca Özellikler

- **Hizmet yönetimi:** Muayene, aşı, kısırlaştırma gibi hizmetler; her birinin süresi ve ücreti tanımlanır (yalnızca Admin).
- **Veteriner hekim yönetimi:** Hekimin uzmanlık alanı, mesai saatleri (müsaitlik) ve verebildiği hizmetler tanımlanır (yalnızca Admin).
- **Hayvan sahibi ve evcil hayvan:** Kullanıcılar üye olur, birden fazla evcil hayvan ekler (tür, ırk, doğum tarihi, kilo). Bir üye başka bir üyenin hayvanını ve kayıtlarını göremez.
- **Aşı kayıtları:** Aşı adı, yapıldığı tarih ve sonraki doz tarihi tutulur.
- **Randevu sistemi:**
  - Üye; evcil hayvanını, hizmeti ve o hizmeti veren hekimi seçerek randevu alır.
  - Hekimin mesai saatleri ve önceki randevular kontrol edilir, hizmet süresi çakışma hesabına dahildir. Uygun değilse sebebi kullanıcıya açıklanır.
  - Randevu "Bekliyor" durumunda oluşur. Admin ya da ilgili veteriner onaylar veya reddeder.
  - Onaylanan randevu tamamlanırken veteriner muayene notu girer.
  - Randevu anındaki hizmet süresi ve ücreti randevuyla birlikte saklanır.
- **REST API:** DTO döndüren, doğru HTTP durum kodlarını kullanan uçlar ve LINQ ile filtreleme/raporlama.
- **MCP sunucusu:** Aynı iş kurallarını kullanan, kişisel anahtarla korunan yapay zekâ araçları.

### Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), Razor görünümleri
- Entity Framework Core (Code First, Migration) ve SQLite
- ASP.NET Core Identity (roller: Admin, Veteriner, Uye)
- ModelContextProtocol.AspNetCore (MCP C# SDK)

## Çalıştırma

Gereksinim: .NET 10 SDK.

```bash
git clone https://github.com/burakarip/VeterinerKlinik.git
cd VeterinerKlinik/VeterinerKlinik
dotnet run
```

Uygulama `http://localhost:5041` adresinde açılır. Veritabanı (SQLite) migration'larla uygulama açılırken otomatik oluşturulur, roller ve admin hesabı otomatik tanımlanır.

| Rol | Hesap | Açıklama |
|---|---|---|
| Admin | `b241200019@sakarya.edu.tr` / `sau` | Uygulama açılırken oluşturulur |
| Veteriner | Veteriner kaydındaki e-posta ile **Register** olan hesap | E-posta bir veteriner kaydıyla eşleşirse otomatik "Veteriner" rolü verilir |
| Üye | **Register** ile açılan her hesap | Otomatik "Uye" rolü verilir |

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KULLANICI ||--o{ EVCIL_HAYVAN : "sahiptir"
    KULLANICI ||--o| MCP_ANAHTARI : "sahiptir"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "aşı geçmişi"
    EVCIL_HAYVAN ||--o{ RANDEVU : "için alınır"
    HIZMET ||--o{ RANDEVU : "konusudur"
    VETERINER ||--o{ RANDEVU : "yapar"
    VETERINER }o--o{ HIZMET : "verir"

    KULLANICI {
        string Id PK
        string Email
        string Rol "Admin, Veteriner, Uye"
    }
    EVCIL_HAYVAN {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
    }
    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    HIZMET {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
    }
    VETERINER {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string Eposta
        time MesaiBaslangic
        time MesaiBitis
    }
    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime Baslangic
        int SureDakika
        decimal Ucret
        string Durum "Bekliyor, Onaylandi, Reddedildi, Tamamlandi"
        string MuayeneNotu
    }
    MCP_ANAHTARI {
        int Id PK
        string KullaniciId FK
        string AnahtarHash
        datetime Olusturma
    }
```

- Hekim ile hizmet arasındaki çoka çok ilişki, hekimin verebildiği hizmetleri gösterir.
- Randevu, hizmet süresini ve ücretini kendi içinde saklar. Hizmetin fiyatı sonradan değişse bile eski randevular etkilenmez.
- MCP anahtarının yalnızca özeti (SHA-256) saklanır, anahtarın kendisi saklanmaz.

## Mimari ve Güvenlik

Randevu iş kuralları (mesai, çakışma, hekimin hizmeti vermesi, onay akışı, yetki) `Services/RandevuServisi.cs` içinde tek yerde bulunur. MVC sayfaları, REST API ve MCP araçları aynı servisi kullanır. Aşı takvimi `Services/AsiServisi.cs` içindedir.

| Kullanıcı | Görebildiği veri |
|---|---|
| Admin | Tüm hayvanlar, aşılar ve randevular |
| Veteriner | Yalnızca kendi randevuları |
| Üye | Yalnızca kendi hayvanları, aşıları ve randevuları |

Başkasının kaydına adres çubuğunda numara değiştirerek erişmeye çalışan üye "bulunamadı" (404) yanıtı alır.

## Ekran Görüntüleri

Arayüz ve Yetkilendirme
<img width="1470" height="866" alt="Ekran Resmi 2026-12-17 23 29 42" src="https://github.com/user-attachments/assets/0b607637-c6a5-4030-b7ac-c0df44f5988d" />
<img width="1470" height="866" alt="Ekran Resmi 2026-12-17 23 27 46" src="https://github.com/user-attachments/assets/d7ca09c4-ab75-44f7-95ae-023ea4e2f0b9" />
<img width="572" height="160" alt="Ekran Resmi 2026-12-17 23 19 27" src="https://github.com/user-attachments/assets/a0b5d660-d55b-4522-9806-dbe6b40dc3da" />
<img width="1470" height="837" alt="Ekran Resmi 2026-12-17 23 16 03" src="https://github.com/user-attachments/assets/8c7f04bc-4da3-402a-83bc-e95270638467" />
<img width="1470" height="834" alt="Ekran Resmi 2026-12-17 23 15 38" src="https://github.com/user-attachments/assets/9fb963db-33a6-46b1-939d-d1a548dd5aa5" />
<img width="1470" height="837" alt="Ekran Resmi 2026-12-17 23 14 53" src="https://github.com/user-attachments/assets/079af56c-801c-42f2-9902-74d2ab549551" />

MCP Sunucusu
<img width="1470" height="830" alt="Ekran Resmi 2026-12-18 17 31 26" src="https://github.com/user-attachments/assets/0753c9c5-84d0-4cf0-b5f6-15282f51baad" />
<img width="1470" height="832" alt="Ekran Resmi 2026-12-18 17 30 44" src="https://github.com/user-attachments/assets/5ff05a4e-9e7a-4c79-b136-c2ce8b2f5bae" />
<img width="1470" height="831" alt="Ekran Resmi 2026-12-18 17 30 37" src="https://github.com/user-attachments/assets/f4cc163e-9e84-4add-8114-59e0c9cc3783" />
<img width="1470" height="832" alt="Ekran Resmi 2026-12-18 17 29 25" src="https://github.com/user-attachments/assets/ea2b2416-0f93-44d5-8c97-41be44b16ce4" />



## REST API

Tüm uçlar giriş gerektirir (oturum çerezi). Girişsiz istek `401`, yetkisiz istek `403` döner. Yanıtlar entity yerine DTO'dur.

| Uç | Açıklama | Durum kodları |
|---|---|---|
| `GET /api/randevular?durum=&veterinerId=&baslangic=&bitis=` | Kullanıcının görebildiği randevuları LINQ ile filtreler | 200 |
| `GET /api/randevular/{id}` | Tek randevu | 200, 404 |
| `POST /api/randevular` | Randevu oluşturur (bekliyor durumunda) | 201, 400, 404, 409 |
| `POST /api/randevular/{id}/onayla` | Admin/veteriner onaylar | 200, 400, 403, 404 |
| `POST /api/randevular/{id}/reddet` | Admin/veteriner reddeder | 200, 400, 403, 404 |
| `GET /api/veterinerler?hizmetId=` | Tüm veterinerler ya da yalnızca seçilen hizmeti verenler | 200 |
| `GET /api/veterinerler/uygun?hizmetId=&tarih=` | Seçilen gün ve hizmet için uygun hekimler ve boş saatler | 200, 400, 404 |
| `GET /api/raporlar/hizmet-ozeti?baslangic=&bitis=` | Hizmet türüne göre randevu sayısı ve ciro (Admin, Veteriner) | 200, 403 |

Durum kodları: `201` oluşturuldu, `400` geçersiz istek (örneğin mesai dışı saat), `404` kayıt yok ya da erişim yetkisi yok, `409` saat çakışması.

Örnek istek ve cevap:

```http
GET /api/randevular
```

```json
[
  {
    "id": 3,
    "evcilHayvanId": 1,
    "evcilHayvan": "daisy",
    "hizmet": "Muayene",
    "veteriner": "burak eren karip",
    "baslangic": "2026-12-21T11:00:00",
    "bitis": "2026-12-21T11:30:00",
    "sureDakika": 30,
    "ucret": 500.0,
    "durum": "Bekliyor",
    "muayeneNotu": null
  }
]
```

## MCP Sunucusu

Uygulama, `http://localhost:5041/mcp` adresinde Streamable HTTP (durumsuz) MCP sunucusu sunar.

**Yetkilendirme:** Giriş yapan kullanıcı `/McpAnahtari` sayfasından kişisel bir anahtar üretir. İstemci her istekte `Authorization: Bearer <anahtar>` başlığını gönderir. Araçlar anahtarın sahibinin yetkisiyle çalışır, kullanıcı yalnızca kendi verisini görür. Anahtar yalnızca bir kez gösterilir ve veritabanında özeti saklanır. Anahtarsız istek `401` alır.

| Araç | Açıklama |
|---|---|
| `hizmet_ve_veteriner_listesi` | Hizmetleri (numara, süre, ücret) ve hekimleri listeler |
| `uygun_saatler` | Seçilen hizmet ve gün için boş saatleri hekim bazında verir |
| `asi_takvimi` | Evcil hayvanın geçmiş ve yaklaşan aşılarını döner |
| `randevu_olustur` | Bekliyor durumunda randevu oluşturur (veri yazan araç), çakışmayı açıklar |
| `randevularim` | Kullanıcının randevularını listeler |

MCP istemcisi olarak MCP Inspector kullanılmıştır. Örnek soru: "Daisy'nin bir sonraki aşısı ne zaman?" sorusu `asi_takvimi` aracıyla cevaplanır.

<!-- MCP ekran görüntüleri buraya eklenecek -->
