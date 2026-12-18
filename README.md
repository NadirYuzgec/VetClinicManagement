# VetClinic — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

ASP.NET Core MVC (**.NET 10 LTS**), Entity Framework Core (Code First + SQLite), ASP.NET Core Identity, Bootstrap 5, OpenAPI/Swagger, **Model Context Protocol (MCP — JSON-RPC 2.0)** ve opsiyonel **yerel LLM (Ollama)** destekli uçtan uca veteriner kliniği yönetim uygulaması.

---

## Proje ve Geliştirici Bilgileri

* **Geliştirici:** Ahmet Nadir Yüzgeç
* **No:** B211210050_1A
* **Teknoloji Yığını:** `.NET 10 LTS`, `ASP.NET Core MVC`, `Entity Framework Core 10`, `SQLite`, `ASP.NET Core Identity`, `JWT Bearer`, `Bootstrap 5`, `OpenAPI / Swagger UI`, `MCP (JSON-RPC 2.0 Streamable HTTP)`, `Ollama (Opsiyonel Yerel LLM)`

---

## Sistem Mimarisi

MVC ekranları, REST API uç noktaları (`/api/*`), MCP sunucusu (`/mcp`) ve Klinik Asistanı (`/Assistant`) iş kurallarını yinelemez; tamamı tek bir **Ortak Servis Katmanı** üzerinden aynı yetkilendirme, IDOR ve çakışma kurallarını yürütür.

```mermaid
flowchart TB
    subgraph Clients["İstemci & Arayüz Katmanı"]
        MVC["ASP.NET Core MVC (Razor + Bootstrap 5 + Gündüz/Gece Tema)"]
        API["REST API (/api/*) + Swagger UI (/swagger)"]
        CHAT["Klinik Asistanı (/Assistant — Sohbet Arayüzü)"]
    end

    subgraph AI["Hibrit AI & MCP Katmanı"]
        ACS["AssistantChatService (Canlı Oturum Bağlamı + Fallback)"]
        OLLAMA["Yerel LLM — Ollama (Opsiyonel: qwen2.5:3b)"]
        MCP["MCP Sunucusu (POST /mcp — JSON-RPC 2.0 · 9 Araç)"]
    end

    subgraph Auth["Kimlik Doğrulama & Yetkilendirme"]
        Cookie["Identity Cookie (Admin / Veteriner / Uye)"]
        JWT["JWT Bearer (HMAC-SHA256)"]
    end

    subgraph Services["Ortak İş Kuralları & Servis Katmanı"]
        S1["IClinicService & IServiceItemService"]
        S2["IVeterinarianService"]
        S3["IPetService & IVaccinationService"]
        S4["IAppointmentService (Dinamik Slot + Serializable Tx)"]
        S5["IReportService (LINQ İstatistik & İş Yükü)"]
    end

    subgraph Data["Veri Erişim Katmanı"]
        EF["ApplicationDbContext (EF Core Code First + Fluent API)"]
        DB[("SQLite (vetclinic.db)")]
    end

    MVC --> Cookie
    API --> Cookie
    API --> JWT
    CHAT --> Cookie
    MCP --> Cookie
    MCP --> JWT

    CHAT --> ACS
    ACS -. "Aktifse Tool-Calling" .-> OLLAMA
    ACS --> MCP

    MVC --> Services
    API --> Services
    MCP --> Services

    Services --> EF --> DB
```

---

## Veritabanı Tasarımı (3NF — ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser {
        string Id PK
        string FullName
        string Email UK
        string UserName UK
        string PasswordHash
        string PhoneNumber
    }

    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        TimeOnly OpeningTime
        TimeOnly ClosingTime
        bool IsActive
    }

    ServiceItem {
        int Id PK
        int ClinicId FK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        bool IsActive
    }

    Veterinarian {
        int Id PK
        int ClinicId FK
        string UserId FK,UK
        string FullName
        string Specialty
        string Bio
        bool IsActive
    }

    VeterinarianService {
        int VeterinarianId PK,FK
        int ServiceItemId PK,FK
    }

    VetAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        TimeOnly StartTime
        TimeOnly EndTime
        bool IsAvailable
    }

    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        DateOnly BirthDate
        decimal WeightKg
        string PhotoUrl
    }

    VaccinationRecord {
        int Id PK
        int PetId FK
        int AdministeredByVetId FK
        string VaccineName
        DateOnly AdministeredDate
        DateOnly NextDueDate
        string Notes
    }

    Appointment {
        int Id PK
        int ClinicId FK
        int PetId FK
        int VeterinarianId FK
        int ServiceItemId FK
        DateTime StartTime
        DateTime EndTime
        decimal Price
        int Status
        string OwnerNotes
        string ExaminationNotes
        string RejectionReason
    }

    ApplicationUser ||--o{ Pet : "sahip olur (OwnerId)"
    ApplicationUser ||--o| Veterinarian : "hekim hesabi (UserId)"
    Clinic ||--o{ ServiceItem : "sunar (ClinicId)"
    Clinic ||--o{ Veterinarian : "calistirir (ClinicId)"
    Clinic ||--o{ Appointment : "ev sahipligi yapar (ClinicId)"
    Veterinarian ||--o{ VeterinarianService : "verebilir (VeterinarianId)"
    ServiceItem ||--o{ VeterinarianService : "atanir (ServiceItemId)"
    Veterinarian ||--o{ VetAvailability : "haftalik program (VeterinarianId)"
    Veterinarian ||--o{ Appointment : "muayene eder (VeterinarianId)"
    Veterinarian ||--o{ VaccinationRecord : "uygular (AdministeredByVetId)"
    Pet ||--o{ VaccinationRecord : "asi karnesi (PetId)"
    Pet ||--o{ Appointment : "randevu alir (PetId)"
    ServiceItem ||--o{ Appointment : "secilen hizmet (ServiceItemId)"
```

> **Not:** EF Core SQLite sağlayıcısı `int` / `bool` / `enum` (`Status`, `DayOfWeek`) alanlarını `INTEGER`, `string` / `DateTime` / `DateOnly` / `TimeOnly` / `decimal` alanlarını `TEXT` olarak depolar. `Veterinarian` ve `ServiceItem` arasındaki çoka-çok (N:M) ilişki, bileşik birincil anahtarlı (`VeterinarianId + ServiceItemId`) `VeterinarianService` ara tablosuyla 3NF'e uygun biçimde çözülmüştür.

---

## Temel Özellikler

* **Rol Tabanlı Yetkilendirme ve Canlı Kontrol Panelleri:**
  * **Ziyaretçi:** Klinik vitrini, çalışma saatleri, hizmet/ücret tarifesi ve veteriner hekim kadrosu. Teknik geliştirici linkleri son kullanıcı arayüzünden gizlidir.
  * **Yönetici (Admin):** KPI kartları (randevu dağılımı, tamamlanan ciro, yaklaşan aşılar), hekim iş yükü dağılımı, Klinikler / Hizmetler / Veteriner Hekimler + Haftalık Müsaitlik için tam CRUD yönetimi ve **Geliştirici Araçları** (`REST API / Swagger`, `MCP Sunucu Bilgisi`, canlı `JSON-RPC 2.0` izleyici).
  * **Veteriner Hekim:** Günlük/yaklaşan randevular, randevu onaylama/reddetme, muayene notu girerek tamamlama ve hasta aşı karnesi takibi.
  * **Üye (Hayvan Sahibi):** Çoklu evcil hayvan profili (güvenli fotoğraf yükleme veya türe özel vektör portre), aşı karnesi ile 30 günlük yaklaşan/gecikmiş doz hatırlatmaları, dinamik slot seçimiyle randevu alma ve iptal etme.
* **Hibrit Klinik Asistanı (Yerel LLM + MCP + Çevrimdışı Fallback):**
  * `/Assistant` ekranı doğal sohbet baloncukları, hızlı soru çipleri ve role duyarlı sadeleştirilmiş son kullanıcı dili sunar.
  * Sistem her konuşmada oturumdaki kullanıcının canlı evcil hayvan/randevu özetini ve uygulama rehberini bağlam olarak besler (Live Grounding).
  * Yerel **Ollama** servisi açıksa model (varsayılan `qwen2.5:3b`) 9 MCP aracını `tool_calls` üzerinden otomatik çağırır; Ollama kurulu değilse veya kapalıysa uygulama hata vermeden **Çevrimdışı Akıllı MCP Modu** ile çalışmaya devam eder.
  * Yalnızca **Admin** oturumunda açılabilen **Geliştirici Paneli (MCP)** üzerinden canlı `Request / Response` JSON-RPC 2.0 trafiği ve manuel `tools/call` testleri izlenebilir.
* **Dinamik Slot ve Çakışma Önleme Motoru:** Hekimin haftalık `VetAvailability` dilimleri ile seçilen hizmetin süresine (`DurationMinutes`) göre 15 dakikalık adımlarla uygun saatler dinamik üretilir; oluşturma sırasında `IsolationLevel.Serializable` transaction ile hem hekim hem de aynı evcil hayvan için eşzamanlı çift rezervasyon engellenir.
* **Modern Geometrik Çift Tema (Gündüz / Gece):**
  * Navbar üzerindeki **Gündüz / Gece** anahtarı ile `localStorage` kalıcılığında ve FOIT (beyaz parıltı) korumalı anlık tema geçişi.
  * İmleç takipli ışık halesi (spotlight), hafif 3D yaylı eğim (spring tilt), etkileşimli SVG hayvan illüstrasyonları (kedi, köpek, kuş, tavşan), animasyonlu KPI sayaçları ve `prefers-reduced-motion` erişilebilirlik desteği.
* **Güvenlik ve IDOR Koruması:** Tüm kaynak erişimlerinde sahiplik kontrolü (`403 Forbidden`), MVC ve sohbet isteklerinde anti-forgery token (`[ValidateAntiForgeryToken]`), fotoğraf yüklemede uzantı/boyut/MIME doğrulaması + `Guid` dosya adlandırması, `/api/*` ve `/mcp` yollarında 302 yerine saf `401/403` yanıtı, geçişli bağımlılık güvenlik yaması (`Microsoft.Bcl.Cryptography 10.0.16`, 0 `NU1903` uyarısı).

---

## Ekran Görüntüleri

### Ziyaretçi Ana Sayfası & Klinik Vitrini
![Ziyaretçi Ana Sayfası](docs/screenshots/01-ana-sayfa.png)

### Rol Bazlı Kontrol Panelleri ve Klinik Asistanı

| Yönetici Kontrol Paneli (Admin) | Veteriner Hekim Çalışma Alanı |
| :---: | :---: |
| ![Yönetici Kontrol Paneli](docs/screenshots/02-yonetici-paneli.png) | ![Veteriner Hekim Paneli](docs/screenshots/03-veteriner-paneli.png) |

| Hayvan Sahibi Paneli (Üye) | Klinik Asistanı (Hibrit AI + MCP) |
| :---: | :---: |
| ![Hayvan Sahibi Paneli](docs/screenshots/04-uye-paneli.png) | ![Klinik Asistanı](docs/screenshots/05-klinik-asistani.png) |

---

## Kurulum ve Çalıştırma (Sıfır Bağımlılık)

Veritabanı olarak **SQLite** kullanıldığı için harici veritabanı kurulumu gerekmez. Uygulama ilk açılışta EF Core migration'larını otomatik uygular ve örnek verileri (`DbSeeder`) idempotent olarak yükler.

### Gereksinimler
* [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
* *(Opsiyonel — Yerel AI Modu için)* [Ollama](https://ollama.com/) ve `qwen2.5:3b` modeli

### Adımlar

```bash
git clone <repo-url>
cd VetClinicManagement
dotnet build
dotnet run --project VetClinic.Web
```

### Opsiyonel: Yerel AI (Ollama) Aktivasyonu

Ollama kurulu değilse Klinik Asistanı otomatik olarak **Çevrimdışı Akıllı MCP Modu**nda sorunsuz çalışır. Yerel LLM destekli serbest sohbet ve otomatik araç çağırma için:

```bash
ollama pull qwen2.5:3b
```

Uygulama `appsettings.json` içindeki `Ollama` bloğu (`http://localhost:11434`, `qwen2.5:3b`) üzerinden çalışan yerel servisi otomatik algılar.

---

## Uygulama Arayüzleri

Terminalde görünen adres (varsayılan `http://localhost:5166` veya `https://localhost:7xxx`) üzerinden şu arayüzlere erişilebilir:

| Arayüz | Yol | Erişim / Açıklama |
| :--- | :--- | :--- |
| Web Uygulaması | `/` | Rol duyarlı ana sayfa ve kontrol panelleri |
| Klinik Asistanı | `/Assistant` | Giriş yapmış kullanıcılar için hibrit AI/MCP sohbet ekranı (Admin için geliştirici paneli dahil) |
| Gizlilik & Güvenlik | `/Home/Privacy` | Mimari güvenlik ve veri koruma özeti |
| OpenAPI / Swagger UI | `/swagger` | Cookie + JWT Bearer destekli etkileşimli REST API testi |
| OpenAPI JSON Şeması | `/openapi/v1.json` | .NET 10 yerleşik OpenAPI belgesi |
| MCP Sunucu Özeti | `/mcp/info` | Sunucu sürümü, protokol bilgisi ve kayıtlı 9 aracın listesi |

---

## Hazır Test Hesapları (`DbSeeder`)

| Rol | E-posta | Şifre | Erişim Kapsamı |
| :--- | :--- | :--- | :--- |
| **Veteriner** | `selin.kaya@vetclinic.local` | `vet123` | Kendi randevularını onay/red/tamamlama, hasta ve aşı takibi |
| **Veteriner** | `kerem.demir@vetclinic.local` | `vet123` | Kendi randevularını onay/red/tamamlama, hasta ve aşı takibi |
| **Üye** | `/Account/Register` üzerinden kayıt | Kullanıcı seçimi | Kendi evcil hayvanları, aşı karnesi, randevu oluşturma/iptal ve Klinik Asistanı |

---

## REST API Uç Noktaları (`/api/*`)

| Metot | Uç Nokta | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/token` | Anonim | E-posta/şifre ile JWT Bearer üretir |
| `GET` | `/api/auth/me` | Cookie / JWT | Aktif kullanıcı kimliği ve rollerini döner |
| `GET` | `/api/clinics` | Anonim | Aktif klinikleri ve çalışma saatlerini listeler |
| `GET` | `/api/clinics/{id}/services` | Anonim | Kliniğe ait hizmetleri (`maxPrice`, `maxDurationMinutes` filtreli) listeler |
| `GET` | `/api/clinics/stats` | Admin | LINQ tabanlı ciro, randevu dağılımı ve hekim iş yükü istatistikleri |
| `GET` | `/api/veterinarians` | Anonim | Uzmanlık, hizmet ve tarihe göre hekim araması |
| `GET` | `/api/veterinarians/{id}/available-slots` | Anonim | Hekim, hizmet ve tarih için dinamik boş randevu slotları |
| `GET` | `/api/pets` | Cookie / JWT | Kullanıcının (veya personelin) evcil hayvan listesi |
| `GET` | `/api/pets/{id}/vaccinations` | Cookie / JWT (IDOR) | Belirli evcil hayvanın aşı geçmişi |
| `GET` | `/api/pets/vaccinations/upcoming` | Cookie / JWT | Önümüzdeki `withinDays` gün içindeki yaklaşan/gecikmiş aşılar |
| `GET` | `/api/appointments` | Cookie / JWT | Role göre filtrelenmiş randevu listesi (`status`, `date`) |
| `POST` | `/api/appointments` | Üye / Admin | Çakışma kontrollü yeni randevu oluşturur |
| `PATCH` | `/api/appointments/{id}/approve` | Veteriner / Admin | Bekleyen randevuyu onaylar |
| `PATCH` | `/api/appointments/{id}/reject` | Veteriner / Admin | Randevuyu reddeder |
| `PATCH` | `/api/appointments/{id}/complete` | Veteriner / Admin | Muayene notuyla randevuyu tamamlar |
| `PATCH` | `/api/appointments/{id}/cancel` | Sahip / Admin | Randevuyu iptal eder |

---

## MCP (Model Context Protocol) Sunucusu (`POST /mcp`)

### MCP İstemcisi Üzerinden Araç Listeleme ve Çağrı Örneği
![MCP İstemci Çağrısı](docs/screenshots/06-mcp-istemci-cagrisi.png)
Protokol sürümü `2025-03-26` ile uyumlu Streamable HTTP JSON-RPC 2.0 sunucusu `initialize`, `ping`, `tools/list` ve `tools/call` metodlarını destekler. Kayıtlı **9 araç**:

1. `klinikleri_listele` — Aktif klinikleri, adreslerini ve çalışma saatlerini getirir.
2. `hizmetleri_listele` — Klinik ve üst fiyat filtresiyle hizmet tarifesini döner.
3. `uygun_veteriner_bul` — Uzmanlık, hizmet ve tarih bazlı hekim + boş slot araması yapar.
4. `evcil_hayvanlari_listele` — Oturumdaki kullanıcının (veya personelin) kayıtlı evcil hayvanlarını listeler.
5. `randevulari_listele` — Role göre filtrelenmiş randevu listesini (`status` opsiyonel) getirir.
6. `asi_takvimi` — IDOR korumalı olarak yaklaşan/gecikmiş dozları veya belirli hayvanın aşı geçmişini listeler.
7. `randevu_olustur` — Ortak çakışma motoru üzerinden yeni randevu kaydı açar.
8. `randevu_durum_guncelle` — Yetkiye göre `approve`, `reject`, `complete`, `cancel` işlemlerini yürütür.
9. `klinik_istatistikleri` — Yalnızca `Admin` rolü için KPI ve hekim iş yükü raporunu üretir.

---

## Proje Klasör Yapısı

```text
VetClinicManagement/
├── VetClinicManagement.sln
├── README.md
├── docs/
│   └── screenshots/          # Uygulama arayüz ekran görüntüleri
└── VetClinic.Web/
    ├── Controllers/
    │   ├── Api/              # REST API ve MCP (McpController) uç noktaları
    │   └── *.cs              # MVC ve Klinik Asistanı Controller'ları
    ├── Data/                 # ApplicationDbContext, DbSeeder, Roles, Migrations
    ├── Mcp/                  # JSON-RPC 2.0 protokol modelleri, McpServerService, AssistantChatService
    ├── Models/
    │   ├── Dtos/             # REST API DTO record'ları
    │   └── Entities/         # 3NF Domain Entity sınıfları
    ├── Services/             # Ortak İş Katmanı (7 servis + ServiceResult)
    ├── ViewModels/           # Form ve Dashboard ViewModel'leri
    ├── Views/                # Bootstrap 5 + Çift Tema Razor View'ları
    └── wwwroot/
        ├── css/site.css      # Gündüz/Gece çift temalı geometrik tasarım sistemi
        └── js/site.js        # Tema yöneticisi, spotlight, spring tilt, parallax ve sayaçlar
```