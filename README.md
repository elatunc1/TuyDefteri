# TüyDefteri: Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci Numarası** | b241200003 |
| **Adı Soyadı** | Ela Tunç |
| **Ders Grubu** | A |
| **Ders / Öğretim Üyesi** | Web Programlama, Dr. Öğr. Üyesi Baran Kaynak |
| **GitHub** | https://github.com/elatunc1/TuyDefteri |

## 1. Proje Hakkında

TüyDefteri, ASP.NET Core MVC (.NET 10) ile geliştirilmiş bir veteriner kliniği randevu ve hasta takip sistemidir.

- **Bakıcı** (hayvan sahibi) üye olur, birden fazla patili (evcil hayvan) kaydeder, fotoğraf yükler, aşı karnesini tutar ve randevu alır.
- **Veteriner** kendi randevularını onaylar veya reddeder, tamamlanan randevuya muayene notu (hekim gözlemi) yazar.
- **Admin** klinikleri, bakım hizmetlerini (süre, ücret), branşları, veterinerleri ve nöbet (müsaitlik) saatlerini yönetir; tüm randevuları görür.

Uygulama ayrıca bir **REST API** ve bir yapay zekâ asistanının çağırabileceği bir **MCP sunucusu** içerir. Bakıcı, asistana "Pamuk'un bir sonraki aşısı ne zaman?" diye sorduğunda cevap doğrudan bu uygulamadan gelir.

### Kullanılan teknolojiler
- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core 10 (Code First, Migration), LINQ, SQLite
- ASP.NET Core Identity (3 rol: Admin, Veteriner, Bakici)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, jQuery, jQuery Validation (istemci doğrulaması)

### Proje terimleri
| Projede | Anlamı |
|---|---|
| Bakım | Hizmet (muayene, aşı, kısırlaştırma, diş temizliği, tıraş) |
| Branş | Veterinerin uzmanlık alanı |
| Nöbet saati | Veterinerin müsaitlik saati |
| Patili | Evcil hayvan |
| Bakıcı | Üye, hayvan sahibi |
| Aşı karnesi | Aşı kaydı |
| Hekim gözlemi | Muayene notu |

## 2. Kurulum ve Çalıştırma

```bash
git clone https://github.com/elatunc1/TuyDefteri.git
cd TuyDefteri
dotnet run
```

Uygulama `http://localhost:5267` adresinde açılır. Veritabanı (SQLite, `tuydefteri.db`) ilk çalıştırmada migration'larla oluşturulur; roller, admin hesabı ve örnek veriler otomatik eklenir. Bağlantı dizesinde parola yoktur; veritabanı dosyası depoya konmaz (`.gitignore`).

### Demo hesaplar
| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b241200003@sakarya.edu.tr | sau |
| Veteriner | deniz@tuydefteri.com | 123 |
| Veteriner | kerem@tuydefteri.com | 123 |
| Bakıcı | bakici@tuydefteri.com | 123 |

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KLINIK ||--o{ BAKIM : sunar
    KLINIK ||--o{ VETERINER : calistirir
    VETERINER }o--o{ BRANS : "uzmanligi (cok-cok)"
    VETERINER }o--o{ BAKIM : "verebildigi (cok-cok)"
    VETERINER ||--o{ NOBET_SAATI : sahiptir
    VETERINER ||--o{ RANDEVU : yapar
    KULLANICI ||--o| VETERINER : "hesabi"
    KULLANICI ||--o{ PATILI : "bakicisidir"
    PATILI ||--o{ ASI_KARNESI : sahiptir
    PATILI ||--o{ RANDEVU : alir
    BAKIM ||--o{ RANDEVU : "icin"
    RANDEVU ||--o| HEKIM_GOZLEMI : "muayene notu"

    KLINIK {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    BAKIM {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }
    BRANS {
        int Id PK
        string Ad
    }
    VETERINER {
        int Id PK
        string AdSoyad
        int KlinikId FK
        string KullaniciId FK
    }
    NOBET_SAATI {
        int Id PK
        int VeterinerId FK
        int Gun
        time Baslangic
        time Bitis
    }
    KULLANICI {
        string Id PK
        string AdSoyad
        string Email
    }
    PATILI {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        double Kilo
        string FotografYolu
        string BakiciId FK
    }
    ASI_KARNESI {
        int Id PK
        int PatiliId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    RANDEVU {
        int Id PK
        int PatiliId FK
        int VeterinerId FK
        int BakimId FK
        datetime Baslangic
        int SureDakika
        decimal Ucret
        int Durum
        datetime OlusturulmaZamani
    }
    HEKIM_GOZLEMI {
        int Id PK
        int RandevuId FK
        string Notlar
        datetime YazilmaZamani
    }
```

- **Kullanici**, Identity'nin `IdentityUser` sınıfından türetilmiştir; roller Identity tablolarında tutulur.
- Veteriner–Branş ve Veteriner–Bakım ilişkileri çoka-çoktur (ara tablolar EF Core tarafından oluşturulur).
- Randevu, oluşturulduğu andaki bakım süresini ve ücretini kendi üzerinde saklar; bakımın fiyatı sonradan değişse de eski randevu etkilenmez.
- Silme davranışları Fluent API ile ayarlanmıştır: patili silinince aşı kayıtları ve randevuları da silinir (Cascade); randevusu olan veteriner veya bakım silinemez (Restrict).

## 4. Özellikler ve İş Kuralları

### Randevu sistemi
1. Bakıcı patilisini, bakımı ve bakımı verebilen veterineri seçer; o günün boş saatleri AJAX ile listelenir.
2. Sunucu tarafında `RandevuServisi` şunları kontrol eder:
   - Saat veterinerin o günkü nöbet aralığına **bakım süresiyle birlikte** sığmalı.
   - Aynı veterinerin bekleyen/onaylı başka randevusuyla çakışmamalı (çakışma: `A.başlangıç < B.bitiş && B.başlangıç < A.bitiş`).
   - Aynı patilinin aynı saatte başka randevusu olmamalı; geçmiş bir saat seçilemez; veteriner o bakımı vermiyor olamaz.
3. Randevu **Bekliyor** durumunda oluşur. Admin veya ilgili veteriner **onaylar / reddeder**; reddedilen randevunun saati boşalır.
4. Onaylı randevu tamamlanınca veteriner **muayene notu** yazar; not, bakıcının patili detay sayfasında "Muayene Geçmişi" olarak görünür.

### Güvenlik önlemleri
| Önlem | Nasıl |
|---|---|
| Rol bazlı yetki | `[Authorize(Roles = ...)]`; yetkisiz kişi "Erişim yok" sayfasına, API'de 401/403 |
| Başkasının verisine erişim (IDOR) | Bakıcı sorguları her zaman giriş yapan kişinin Id'si ile süzülür; adres çubuğunda başka id yazılırsa **404** döner |
| Over-posting | Formlar entity değil ViewModel ile alınır; sahip Id'si formdan değil cookie'den okunur |
| CSRF | Tüm POST formlarında `[ValidateAntiForgeryToken]`; API'de `[Consumes("application/json")]` |
| Doğrulama | DataAnnotations + özel `[GecmisTarih]` + `IValidatableObject`; istemcide jQuery Validation |
| Dosya yükleme | Sadece .jpg/.jpeg/.png/.webp, en fazla 2 MB, GUID dosya adı |
| MCP anahtarı | Veritabanında anahtarın kendisi değil SHA-256 özeti tutulur |

## 5. Ekran Görüntüleri

| | |
|---|---|
| ![Ana sayfa](docs/ekranlar/01-ana-sayfa.png) Ana sayfa | ![Kayıt](docs/ekranlar/02-kayit.png) Üye olma |
| ![Patililerim](docs/ekranlar/03-patililerim.png) Patililerim | ![Patili detay](docs/ekranlar/04-patili-detay.png) Aşı karnesi ve muayene geçmişi |
| ![Randevu al](docs/ekranlar/05-randevu-al.png) Randevu alma (boş saatler) | ![Çakışma](docs/ekranlar/06-cakisma-uyarisi.png) Çakışma uyarısı |
| ![Randevu yönetimi](docs/ekranlar/07-randevu-yonetimi.png) Veterinerin onay/red ekranı | ![Admin](docs/ekranlar/08-admin-paneli.png) Admin paneli |

## 6. REST API

API, entity yerine **DTO** (`Dtos/ApiDtolari.cs`) döndürür. Filtreleme LINQ (`Where`, `Any`, `Select`, `GroupBy`) ile yapılır. Korumalı uçlar giriş cookie'si ister; giriş yoksa **401**, rol uygun değilse **403** döner.

| Yöntem | Adres | Yetki | Açıklama | Durum kodları |
|---|---|---|---|---|
| GET | `/api/veterinerler?brans=&bakimId=` | Herkes | Tüm veterinerler; branşa veya bakıma göre filtre | 200 |
| GET | `/api/veterinerler/{id}` | Herkes | Tek veteriner | 200, 404 |
| GET | `/api/uygun-saatler?bakimId=&tarih=` | Herkes | O gün bu bakım için boş veterinerler ve saatler | 200, 400, 404 |
| GET | `/api/patililer/{id}/asilar` | Bakıcı | Patilinin aşı geçmişi ve yaklaşan dozları (sadece kendi patilisi) | 200, 401, 403, 404 |
| POST | `/api/randevular` | Bakıcı | Randevu oluşturur ("Bekliyor") | 201, 400, 401, 415 |
| GET | `/api/randevular/{id}` | Bakıcı | Kendi randevusu | 200, 404 |
| GET | `/api/raporlar/ciro?baslangic=&bitis=` | Admin | Bakım türüne göre randevu sayısı ve ciro (onaylı + tamamlanan) | 200, 400, 403 |

### Örnek: Branşa göre veteriner filtreleme
```http
GET /api/veterinerler?brans=cerrahi
```
```json
200 OK
[
  {
    "id": 2,
    "adSoyad": "Dr. Kerem Yalın",
    "klinik": "Tüylü Dostlar Kliniği",
    "branslar": ["Cerrahi", "Egzotik hayvan"],
    "bakimlar": ["Genel muayene", "Diş temizliği", "Kısırlaştırma"]
  }
]
```

![API tarayıcıda](docs/ekranlar/12-api-veterinerler.png)

### Örnek: Randevu oluşturma
```http
POST /api/randevular
Content-Type: application/json

{ "patiliId": 1, "bakimId": 3, "veterinerId": 1, "baslangic": "2026-12-21T10:00:00" }
```
```json
201 Created
Location: /api/randevular/1

{ "id": 1, "patili": "Pamuk", "bakim": "Kuduz aşısı", "veteriner": "Dr. Deniz Aksoy",
  "baslangic": "2026-12-21T10:00:00", "bitis": "2026-12-21T10:15:00", "ucret": 400.0, "durum": "Bekliyor" }
```
Aynı saate ikinci bir randevu denenirse:
```json
400 Bad Request
{ "hata": "Dr. Deniz Aksoy 10:00 - 10:15 arasında dolu." }
```

### Örnek: Ciro raporu (Admin)
```http
GET /api/raporlar/ciro?baslangic=2026-12-01&bitis=2026-12-31
```
```json
200 OK
[ { "bakim": "Kuduz aşısı", "randevuSayisi": 1, "toplamCiro": 400.0 } ]
```

## 7. MCP Sunucusu (Yapay Zekâ Entegrasyonu)

Uygulama `/mcp` adresinde (Streamable HTTP) bir MCP sunucusu sunar. Araçlar `Mcp/TuyDefteriAraclari.cs` içindedir ve MVC sayfaları ile REST API'nin kullandığı **aynı servisleri** (`RandevuServisi`, `KarneServisi`) çağırır; iş kuralları tek yerdedir.

| Araç | Parametreler | Ne yapar | Veri |
|---|---|---|---|
| `bos_nobetler` | `bakimAdi`, `tarih` | O gün bakım için boş olan veterinerleri ve saatleri listeler | Okur |
| `karne_oku` | `patiliAdi` | Patilinin geçmiş ve yaklaşan aşılarını döner | Okur |
| `randevu_planla` | `patiliAdi`, `bakimId`, `veterinerId`, `baslangic` | "Bekliyor" durumunda randevu oluşturur; çakışma varsa nedenini açıklar | **Yazar** |

### Yetkilendirme
- Bakıcı, menüdeki **MCP Anahtarım** sayfasından kişisel bir anahtar üretir. Anahtar bir kez gösterilir, veritabanında SHA-256 özeti saklanır.
- MCP istemcisi her istekte `Authorization: Bearer <anahtar>` başlığı gönderir. `McpAnahtarDogrulayici` anahtarın sahibini bulur ve isteği o kullanıcı olarak işler.
- Anahtarsız veya geçersiz anahtarla **401**, bakıcı olmayan bir hesapla **403** döner.
- Araçlar kullanıcıyı parametreden değil kimlikten alır: Başka bakıcının patilisinin adı yazılsa bile "bulunamadı" cevabı döner.

### MCP Inspector ile bağlanma
```bash
dotnet run
npx @modelcontextprotocol/inspector
```
Inspector'da **Transport: Streamable HTTP**, **URL: `http://localhost:5267/mcp`**, **Authentication** bölümüne `Authorization` başlığı ve `Bearer <anahtar>` değeri girilir.

### Claude Desktop / VS Code yapılandırması
```json
{
  "servers": {
    "tuydefteri": {
      "type": "http",
      "url": "http://localhost:5267/mcp",
      "headers": { "Authorization": "Bearer <anahtar>" }
    }
  }
}
```

### Örnek çağrı: `karne_oku`
```json
{ "patiliAdi": "Pamuk" }
```
```text
Pamuk aşı karnesi
Yaklaşan dozlar:
- Kuduz: 15.01.2027
Geçmiş aşılar:
- Kuduz: 15.01.2026
```

![MCP Inspector araç listesi](docs/ekranlar/09-mcp-araclar.png)
![MCP Inspector karne_oku çağrısı](docs/ekranlar/10-mcp-karne-oku.png)
![MCP Inspector randevu_planla çağrısı](docs/ekranlar/11-mcp-randevu-planla.png)

Başka bir bakıcının anahtarıyla aynı patili sorulduğunda veri dönmez:

![Başka bakıcının patilisi](docs/ekranlar/13-mcp-baskasinin-patilisi.png)

## 8. Proje Yapısı

```text
TuyDefteri/
├── Controllers/        MVC controller'ları (Klinik, Bakim, Veteriner, Patili, Randevu, RandevuYonetimi...)
│   └── Api/            REST API controller'ları (VeterinerApi, BakiciApi, RaporApi)
├── Data/               KayitDeposu (DbContext), başlangıç ve örnek veriler
├── Dtos/               API'nin döndürdüğü DTO'lar
├── Mcp/                MCP araçları ve MCP anahtarı doğrulayıcı
├── Migrations/         EF Core migration'ları
├── Models/             Entity sınıfları
├── Services/           İş kuralları: RandevuServisi, KarneServisi, FotografServisi, McpAnahtarServisi
├── ViewComponents/     Menüdeki bekleyen randevu rozeti
├── ViewModels/         Form modelleri (over-posting önlemi)
├── Views/              Razor görünümleri
└── wwwroot/            CSS, JS (randevu formu AJAX, Türkçe doğrulama)
```
