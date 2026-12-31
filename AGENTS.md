# Yemek Sitesi Projesi - Orkestrasyon ve Mimari Rehberi

## 1. Mimari Yapı
Bu proje C# / ASP.NET Core teknolojisiyle **N-Tier (Katmanlı Mimari)** standartlarında geliştirilmektedir:
- **Entity Katmanı:** Veritabanı varlıkları (Yemek, Kategori, Malzeme, Kullanıcı, Not Defteri vb.).
- **DataAccess Katmanı:** EF Core `DbContext`, Generic Repository ve Code-First Migrations.
- **Business Katmanı:** İş mantığı servisleri, DTO dönüşümleri ve doğrulama kuralları.
- **API Katmanı:** RESTful Controller'lar, ASP.NET Core Identity, rol tabanlı yetkilendirme (Admin/User), Global Exception Handling ve Swagger/OpenAPI.
- **Frontend/UI Katmanı:** Yalnızca RESTful API üzerinden haberleşen, masaüstü ve mobil uyumlu (responsive) arayüz.

## 2. Derleme ve Çalıştırma Komutları
- Derleme: `dotnet build`
- Migration oluşturma: `dotnet ef migrations add InitialCreate --project DataAccess --startup-project API`
- Veritabanı güncelleme: `dotnet ef database update --project DataAccess --startup-project API`
- API çalıştırma: `dotnet run --project API`
- Testleri çalıştırma: `dotnet test`

## 3. Ajan Orkestrasyon İşleyişi
1. Gelen her istek önce **sefler-basi** tarafından analiz edilir ve görevlere ayrılır.
2. Backend, veritabanı, API ve güvenlik görevleri **backend-asci** ajanına atanır.
3. Ekran, responsive tasarım ve API tüketimi görevleri **sunum-ustasi** ajanına atanır.
4. İş bitiminde salt okunur (read-only) **kalite-tadimcisi** ajanı kodu SOLID, güvenlik ve DTO ihlalleri açısından denetleyip raporlar.