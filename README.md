# VetClinicManagement

ASP.NET Core MVC (.NET 10 LTS) ile geliştirilen, ortak servis katmanı mimarisine sahip **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**.

## Proje Özeti
Bu uygulama; veteriner kliniklerinin çalışma saatlerini ve hizmet kalemlerini, veteriner hekimlerin uzmanlık alanları ile müsaitlik takvimlerini, evcil hayvanların muayene ve aşı geçmişini ve hizmet süresi dikkate alınarak çakışma kontrolü yapılan randevu süreçlerini yönetir.

Sistem, MVC arayüzüne ek olarak LINQ tabanlı filtreleme sunan bir **REST API** ve yapay zekâ asistanlarının (Claude Desktop, VS Code, MCP Inspector vb.) yetkilendirilmiş şekilde sorgulama ve randevu oluşturma yapabilmesi için **Model Context Protocol (MCP)** sunucusu barındırır. MVC, REST API ve MCP araçları tüm iş kurallarını tek bir ortak servis katmanı üzerinden paylaşır.

## Temel Özellikler
- **Klinik ve Hizmet Yönetimi:** Çalışma saatleri, muayene/aşı/operasyon hizmetleri, süre ve ücret tanımlamaları.
- **Veteriner Hekim Yönetimi:** Uzmanlık alanları, verilebilen hizmet eşleştirmeleri ve müsaitlik takvimi.
- **Hasta ve Aşı Takibi:** Hayvan sahibi başına çoklu evcil hayvan kaydı, aşı takvimi ve randevu sonrası muayene notları.
- **Çakışma Kontrollü Randevu Sistemi:** Hekim müsaitliği ve hizmet süresine göre otomatik çakışma engelleme ve onay/red akışı.
- **Rol Bazlı Yetkilendirme ve Güvenlik:** Admin, Veteriner ve Üye rolleri; kaynak sahipliği (IDOR) kontrolleri.
- **REST API:** DTO tabanlı, LINQ filtrelemeli raporlama ve uygunluk uç noktaları.
- **MCP Sunucusu:** Yetkilendirilmiş okuma ve yazma araçları (`uygun_saatler`, `asi_takvimi`, `randevu_olustur`).

## Teknoloji Yığını
- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **ORM & Veritabanı:** Entity Framework Core (Code First, Migration), LINQ
- **Kimlik & Yetkilendirme:** ASP.NET Core Identity
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore`
- **Frontend:** Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Geliştirme Durumu
- [x] Proje iskeleti ve depo yapılandırması
- [ ] Domain modelleri, EF Core yapılandırması ve ilk migration
- [ ] Identity, roller ve başlangıç verileri (Seed)
- [ ] Ortak servis katmanı ve Admin/Veteriner/Üye CRUD modülleri
- [ ] Çakışma kontrollü randevu motoru ve onay akışı
- [ ] REST API ve DTO katmanı
- [ ] Yetkilendirilmiş MCP sunucusu ve araç entegrasyonu
- [ ] Mimari dokümantasyon, ER diyagramı ve test ekran görüntüleri