# Altın Kaşık — Türk Mutfağı Tarif, Kalori Takip ve Akıllı Mutfak Asistanı

- **Canlı Demo (Frontend):** [https://altin-kasik.onrender.com](https://altin-kasik.onrender.com)
- **Canlı API / Swagger:** [https://altin-kasik.onrender.com/swagger](https://altin-kasik.onrender.com/swagger)

> *Not: Ücretsiz sunucu ilk açılışta uyku modundan 30–60 saniye içinde uyanır.*

**Altın Kaşık**, C# / ASP.NET Core **N-Tier (Katmanlı Mimari)** ve saf **HTML / CSS / JavaScript** arayüzü ile geliştirilmiş, şampanya/krem pastel temalı modern bir Türk mutfağı tarif, kalori takip ve akıllı mutfak asistanı web uygulamasıdır.

---

## Mimari Yapı

- **`Entity/`**: Veritabanı varlık modelleri (`AppUser`, `Category`, `Ingredient`, `Recipe`, `RecipeApprovalStatus`, `RecipeIngredient`, `RecipeReview`, `FavoriteRecipe`, `ShoppingNotebookItem`, `CalorieLogEntry`).
- **`DataAccess/`**: EF Core `AppDbContext`, `AppDbContextFactory`, Generic Repository (`IRepository<T>`, `Repository<T>`), SQLite yapılandırması, Code-First Migrations ve idempotent `DbSeeder`.
- **`Business/`**: DTO modelleri (`DTOs/`), FluentValidation doğrulayıcıları (`Validators/`), özel istisna sınıfları (`Exceptions/`) ve iş mantığı servisleri (`Services/`).
- **`API/`**: RESTful Controller'lar, ASP.NET Core Identity + JWT Bearer (`SecurityStamp` tabanlı çıkış iptali), rol tabanlı yetkilendirme (`Admin` / `User`), `GlobalExceptionMiddleware`, `ValidationFilter`, CORS, Swagger/OpenAPI ve `Frontend/` statik dosya sunumu.
- **`Frontend/`**: Doğrudan veritabanına bağlanmadan yalnızca RESTful API (`Frontend/js/api.js`) üzerinden haberleşen, masaüstü ve mobil uyumlu saf HTML / CSS / JavaScript arayüzü.
- **`Business.Tests/`**: Business katmanını kapsayan xUnit birim testleri.
- **`docs/`**: Veritabanı ilişki şeması ([ER Diyagramı — `docs/er-diagram.md`](docs/er-diagram.md)).

Veritabanı varlık modelleri ve ilişkiler için [Mermaid ER Diyagramına (`docs/er-diagram.md`)](docs/er-diagram.md) göz atabilirsiniz.

---

## Öne Çıkan Özellikler

- **Tarif Kataloğu & Arama:** 6 kategori (`Çorbalar`, `Ana Yemekler`, `Zeytinyağlılar`, `Mezeler`, `Hamur İşleri`, `Tatlılar`), 56 kiler malzemesi, 23 Türk mutfağı tarifi, gerçek yemek fotoğrafları (`Frontend/assets/` + `fallback-recipe.svg`), canlı yemek/malzeme arama, dinamik porsiyon ölçekleme ve kişi başı kalori hesabı.
- **Adım Adım Pişirme Sayfası (`cook.html`):** Tarif detayındaki **"Adım Adım Pişirmeye Başla ↗"** butonuyla yeni sayfada açılan; büyük aktif adım kartı, ilerleme çubuğu, tıklanabilir adım noktaları, **Önceki Adım / Sonraki Adım**, klavye yön tuşu desteği, canlı ölçeklenen malzemeler ve zamanlayıcı içeren pişirme ekranı.
- **Pişirme Sonrası Yorum & Puanlama:** Son adımda **Tarifi Tamamla** butonuna basıldığında açılan *"Elinize sağlık!"* modalı üzerinden 1–5 yıldız ve yorum gönderme.
- **Dolabımda Ne Var?:** Evdeki malzemeleri seçerek eşleşme yüzdesine (`%`) göre tarif önerme ve eksik malzemeleri listeleme.
- **Alışveriş Not Defteri:** Manuel veya tarif/eşleştirme ekranından tek tıkla eksik malzeme ekleme, *"alındı"* olarak işaretleme ve silme.
- **Mutfak Ölçü Dönüştürücü:** Bardak, yemek kaşığı, tatlı kaşığı, gram, mililitre ve litre arasında yoğunluk destekli dönüşüm (`un`, `su`, `süt`, `sıvı yağ`, `toz şeker`).
- **Mutfak Zamanlayıcısı:** Tarif detayına gömülü Başlat / Duraklat / Sıfırla özellikli zamanlayıcı.
- **Günlük Kalori Takipçisi:** Tariften veya özel yiyecek olarak öğün ekleme ve tarih bazlı günlük toplam kalori takibi.
- **Favorilerim:** Beğenilen tarifleri kaydetme ve tek tıkla erişme.
- **Kullanıcı Tarif Önerme, Otomatik İnceleme ve Düzenleme:** Giriş yapmış kullanıcılar **"Tariflerim"** sekmesinden serbest metin malzeme girişi ve bilgisayardan dosya/URL görsel yükleme desteğiyle tarif önerebilir (`Pending / Beklemede`). Tarif ~1 dakika içinde otomatik incelenir (uygun tarif yayınlanır, anlamsız içerik gerekçesiyle reddedilir); kullanıcı tarifini inceleme sonrasında **Düzenle** butonuyla güncelleyip yeniden incelemeye gönderebilir.
- **Admin Yönetim Paneli:** Yalnızca `Admin` rolüne açık tarif, kategori, malzeme CRUD ve **"Onay Bekleyen Tarifler"** üzerinden manuel onaylama/reddetme/silme yönetimi.

---

## Kurulum ve Çalıştırma

### 1. Yapılandırma
Proje kökünde hassas bilgiler kaynak koda gömülmez. Yeni bir ortamda `API/appsettings.example.json` şablonunu kopyalayıp `API/appsettings.Development.json` (veya ortam değişkenleri) olarak oluşturun ve `CHANGE_ME*` alanlarını gerçek değerlerle doldurun:

- `ConnectionStrings:DefaultConnection` (varsayılan yerelde SQLite: `Data Source=yemeksitesi.db`)
- `Jwt:Key` (en az 32 baytlık güçlü gizli anahtar)
- `SeedData:AdminEmail`, `SeedData:AdminPassword`, `SeedData:UserEmail`, `SeedData:UserPassword`

*(Yerel geliştirme dosyası olan `API/appsettings.Development.json` `.gitignore` kapsamındadır.)*

### 2. Derleme ve Testler
```powershell
dotnet build yemeksitesiprojem.sln
dotnet test yemeksitesiprojem.sln
```

### 3. Veritabanı ve Uygulamayı Başlatma
Uygulama ilk açılışta EF Core migration'larını ve idempotent `DbSeeder` verilerini otomatik çalıştırır:
```powershell
dotnet run --project API
```

İsterseniz migration komutlarını manuel de çalıştırabilirsiniz:
```powershell
dotnet ef migrations add <MigrationAdi> --project DataAccess --startup-project API
dotnet ef database update --project DataAccess --startup-project API
```

### 4. Adresler
- **Web Arayüzü (Altın Kaşık):** http://localhost:5080
- **Swagger / OpenAPI:** http://localhost:5080/swagger

---

## Görsel Varlıklar Notu
Tarif fotoğrafları `Frontend/assets/` altında yerel olarak sunulur. Görsel yüklenemezse `Frontend/assets/fallback-recipe.svg` yedek görseli otomatik gösterilir.

---

## Ekran Görüntüleri

### Masaüstü Görünüm

#### Ana Sayfa ve Tarif Kataloğu
![Altın Kaşık Ana Sayfa ve Tarif Kataloğu](docs/screenshots/yemeksitesi1.png)

#### Tarif Kartları
![Altın Kaşık Tarif Kartları](docs/screenshots/yemeksitesi2.png)

#### Dolabımda Ne Var? (Malzeme Seçici)
![Dolabımda Ne Var Malzeme Seçici](docs/screenshots/yemeksitesi3.png)

#### Mutfak Ölçü Dönüştürücü
![Mutfak Ölçü Dönüştürücü](docs/screenshots/yemeksitesi4.png)

#### Günlük Kalori Takipçisi
![Günlük Kalori Takipçisi](docs/screenshots/yemeksitesi5.png)

#### Tarif Öner / Kendi Tarifini Ekle (Üst Bölüm)
![Tarif Öner Formu ve Dosyadan Görsel Seçme](docs/screenshots/yemeksitesi6.png)

#### Tarif Malzemeleri ve Eklediğim Tarifler
![Tarif Malzemeleri ve Eklediğim Tarifler](docs/screenshots/yemeksitesi7.png)

### Mobil Görünüm
> *Mobil (`375px`) ekran görüntüsü henüz `docs/screenshots/` klasörüne eklenmemiştir; eklendiğinde burada görüntülenecektir.*

---

## Demo Video (60–90 sn)

- **Video Bağlantısı:** [Altın Kaşık Demo Videosu (Google Drive)](https://drive.google.com/file/d/16ljslziuPpd_YYPHBsTZilD8MsZXuiD0/view?usp=sharing)

---

## Lisans

Bu proje [MIT Lisansı](LICENSE) kapsamında **Demet Varhan** tarafından 2026 yılında lisanslanmıştır.

---

## Yapay Zeka Kullanım Beyanı

Bu projenin mimari planlanması, C# / ASP.NET Core katmanlı kod iskeleti, HTML/CSS/JS arayüz bileşenleri, dokümantasyon ve birim testi yazımında yapay zeka destekli geliştirme araçlarından yararlanılmıştır. Üretilen tüm kodlar, güvenlik kuralları (DTO kullanımı, rol tabanlı yetkilendirme, gizli anahtar şablonu) ve uygulama akışları geliştirici tarafından gözden geçirilmiş, yerel ortamda derlenip test edilerek doğrulanmıştır. Nihai tasarım tercihleri, özellik kararları ve teslim sorumluluğu proje sahibine aittir.
