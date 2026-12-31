using System.Globalization;
using DataAccess.Context;
using Entity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DataAccess.Seed;

/// <summary>
/// İlk çalıştırmada roller, kullanıcılar ve Türk mutfağı başlangıç verilerini idempotent şekilde yükler.
/// </summary>
public static class DbSeeder
{
    private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");

    public static async Task SeedAsync(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var context = services.GetRequiredService<AppDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<AppUser>>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        await SeedRolesAsync(roleManager);
        await SeedUsersAsync(userManager, configuration, logger);
        await SeedCategoriesAsync(context);
        await SeedIngredientsAsync(context);
        await SeedRecipesAsync(context);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        string[] roles = ["Admin", "User"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task SeedUsersAsync(
        UserManager<AppUser> userManager,
        IConfiguration configuration,
        ILogger logger)
    {
        await EnsureSeedUserAsync(
            userManager,
            logger,
            configuration["SeedData:AdminEmail"],
            configuration["SeedData:AdminFullName"] ?? "Baş Şef Admin",
            configuration["SeedData:AdminPassword"],
            "Admin");

        await EnsureSeedUserAsync(
            userManager,
            logger,
            configuration["SeedData:UserEmail"],
            configuration["SeedData:UserFullName"] ?? "Mutfak Sever",
            configuration["SeedData:UserPassword"],
            "User");
    }

    private static async Task EnsureSeedUserAsync(
        UserManager<AppUser> userManager,
        ILogger logger,
        string? email,
        string fullName,
        string? password,
        string role)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password) ||
            password.StartsWith("CHANGE_ME", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("{Role} başlangıç kullanıcısı için yapılandırma eksik veya geçici değer içeriyor; kullanıcı oluşturma atlandı.", role);
            return;
        }

        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is null)
        {
            var user = new AppUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                logger.LogWarning("{Email} başlangıç kullanıcısı oluşturulamadı: {Errors}", email, errors);
                return;
            }

            await userManager.AddToRoleAsync(user, role);
        }
        else if (!await userManager.IsInRoleAsync(existingUser, role))
        {
            await userManager.AddToRoleAsync(existingUser, role);
        }
    }

    private static async Task SeedCategoriesAsync(AppDbContext context)
    {
        var categories = new List<Category>
        {
            new() { Name = "Çorbalar", Slug = "corbalar", Description = "Geleneksel Türk mutfağının sıcacık ve besleyici başlangıç çorbaları." },
            new() { Name = "Ana Yemekler", Slug = "ana-yemekler", Description = "Özenle hazırlanan etli, sebzeli ve tencere ana yemek tarifleri." },
            new() { Name = "Tatlılar", Slug = "tatlilar", Description = "Sütlü ve şerbetli klasik Türk tatlıları." },
            new() { Name = "Zeytinyağlılar", Slug = "zeytinyaglilar", Description = "Hafif, sağlıklı ve soğuk servis edilen Ege ve Anadolu zeytinyağlıları." },
            new() { Name = "Mezeler", Slug = "mezeler", Description = "Sofralara renk ve lezzet katan geleneksel soğuk ve sıcak Türk mezeleri." },
            new() { Name = "Hamur İşleri", Slug = "hamur-isleri", Description = "Kat kat börekler, fırından sıcak pideler ve klasik Türk hamur işleri." }
        };

        foreach (var category in categories)
        {
            var exists = await context.Categories.AnyAsync(c => c.Slug == category.Slug);
            if (!exists)
            {
                await context.Categories.AddAsync(category);
            }
        }

        await context.SaveChangesAsync();
    }

    private static async Task SeedIngredientsAsync(AppDbContext context)
    {
        var seedList = new (string Name, string Unit, decimal CaloriesPer100g)[]
        {
            ("Kırmızı Mercimek", "gram", 352m),
            ("Soğan", "adet", 40m),
            ("Havuç", "adet", 41m),
            ("Domates Salçası", "yemek kaşığı", 82m),
            ("Tereyağı", "yemek kaşığı", 717m),
            ("Zeytinyağı", "yemek kaşığı", 884m),
            ("Un", "yemek kaşığı", 364m),
            ("Su", "ml", 0m),
            ("Tuz", "tatlı kaşığı", 0m),
            ("Karabiber", "tatlı kaşığı", 251m),
            ("Kırmızı Pul Biber", "tatlı kaşığı", 282m),
            ("Kuru Nane", "tatlı kaşığı", 285m),
            ("Patlıcan", "adet", 25m),
            ("Dana Kıyma", "gram", 250m),
            ("Domates", "adet", 18m),
            ("Yeşil Biber", "adet", 20m),
            ("Sarımsak", "diş", 149m),
            ("Süt", "ml", 61m),
            ("Pirinç", "gram", 360m),
            ("Toz Şeker", "gram", 387m),
            ("Nişasta", "yemek kaşığı", 381m),
            ("Vanilin", "paket", 288m),
            ("İrmik", "gram", 360m),
            ("Bulgur", "gram", 342m),
            ("Taze Fasulye", "gram", 31m),
            ("Yoğurt", "yemek kaşığı", 61m),
            ("Süzme Yoğurt", "yemek kaşığı", 97m),
            ("Yumurta", "adet", 155m),
            ("Tarhana", "yemek kaşığı", 340m),
            ("Biber Salçası", "yemek kaşığı", 90m),
            ("Kuru Fasulye", "gram", 333m),
            ("Kuşbaşı Dana Eti", "gram", 250m),
            ("Patates", "adet", 77m),
            ("Galeta Unu", "yemek kaşığı", 395m),
            ("Kimyon", "tatlı kaşığı", 375m),
            ("Tavuk Göğsü", "gram", 165m),
            ("Kapya Biber", "adet", 31m),
            ("Kekik", "tatlı kaşığı", 276m),
            ("Asma Yaprağı", "gram", 93m),
            ("Çam Fıstığı", "yemek kaşığı", 673m),
            ("Kuş Üzümü", "yemek kaşığı", 299m),
            ("Tarçın", "tatlı kaşığı", 247m),
            ("Limon", "adet", 29m),
            ("Dereotu", "demet", 43m),
            ("Maydanoz", "demet", 36m),
            ("Yufka", "adet", 280m),
            ("Beyaz Peynir", "gram", 264m),
            ("Sıvı Yağ", "yemek kaşığı", 884m),
            ("Kuru Maya", "paket", 325m),
            ("Kabartma Tozu", "paket", 53m),
            ("Baklavalık Yufka", "adet", 290m),
            ("Ceviz İçi", "gram", 654m),
            ("Kakao", "yemek kaşığı", 228m),
            ("Nohut", "gram", 364m),
            ("Tahin", "yemek kaşığı", 595m),
            ("Sumak", "tatlı kaşığı", 235m)
        };

        foreach (var item in seedList)
        {
            var normalized = item.Name.Trim().ToLower(TrCulture);
            var exists = await context.Ingredients.AnyAsync(i => i.NormalizedName == normalized);
            if (!exists)
            {
                await context.Ingredients.AddAsync(new Ingredient
                {
                    Name = item.Name,
                    NormalizedName = normalized,
                    DefaultUnit = item.Unit,
                    CaloriesPer100g = item.CaloriesPer100g
                });
            }
        }

        await context.SaveChangesAsync();
    }

    private static async Task SeedRecipesAsync(AppDbContext context)
    {
        var categories = await context.Categories.ToDictionaryAsync(c => c.Slug, c => c.Id);
        var ingredients = await context.Ingredients.ToDictionaryAsync(i => i.NormalizedName, i => i.Id);

        int Cat(string slug) => categories[slug];
        int Ing(string name) => ingredients[name.Trim().ToLower(TrCulture)];

        var recipes = new List<(Recipe Recipe, (string IngredientName, decimal Quantity, string Unit, string? Notes)[] Items)>
        {
            (
                new Recipe
                {
                    Title = "Mercimek Çorbası",
                    Slug = "mercimek-corbasi",
                    Description = "İpeksi kıvamıyla sofraların vazgeçilmezi klasik süzme kırmızı mercimek çorbası.",
                    Instructions = "1. Kırmızı mercimekleri bol soğuk suda nişastası gidene kadar birkaç kez yıkayın ve süzgece alın.\n2. Soğanı ve kabuğu soyulmuş havucu küçük-orta boy iri küpler halinde doğrayın.\n3. Geniş bir tencerede tereyağını eritin; soğan ve havucu ekleyip kokusu çıkana kadar 4-5 dakika soteleyin.\n4. Unu tencereye ilave edip kokusu kaybolana kadar 1 dakika sürekli karıştırarak kavurun.\n5. Yıkanmış kırmızı mercimekleri ekleyip sebzelerle birlikte 2 dakika daha çevirin.\n6. Sıcak suyu azar azar dökün, kaynadıktan sonra kapağını yarım kapatarak orta-kısık ateşte 20-25 dakika mercimekler tamamen yumuşayana kadar pişirin.\n7. Tencereyi ocaktan alıp tuz ve karabiberi ekleyin; el blenderı ile ipeksi ve pürüzsüz bir kıvam alana kadar çekin.\n8. Kıvamı koyuysa az miktar sıcak su ekleyip 2 dakika daha kaynatın; küçük tavada tereyağında kırmızı pul biberi kızdırın.\n9. Çorbayı sıcak kaselere paylaştırıp üzerine kızgın pul biberli tereyağı gezdirin ve limon dilimiyle servis edin.",
                    PrepTimeMinutes = 10,
                    CookTimeMinutes = 25,
                    Servings = 4,
                    CaloriesPerServing = 185,
                    ImageUrl = "/assets/mercimek-corbasi.jpg",
                    CategoryId = Cat("corbalar"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Kırmızı Mercimek", 200m, "gram", "Yıkanmış"),
                    ("Soğan", 1m, "adet", "Orta boy"),
                    ("Havuç", 1m, "adet", null),
                    ("Tereyağı", 1.5m, "yemek kaşığı", null),
                    ("Un", 1m, "yemek kaşığı", null),
                    ("Su", 1200m, "ml", "Sıcak"),
                    ("Tuz", 1.5m, "tatlı kaşığı", null),
                    ("Karabiber", 0.5m, "tatlı kaşığı", null),
                    ("Kırmızı Pul Biber", 1m, "tatlı kaşığı", "Üzeri için")
                }
            ),
            (
                new Recipe
                {
                    Title = "Ezogelin Çorbası",
                    Slug = "ezogelin-corbasi",
                    Description = "Mercimek, bulgur, pirinç ve naneli salça sosuyla doyurucu Gaziantep usulü çorba.",
                    Instructions = "1. Kırmızı mercimek, ince bulgur ve pirinci ayrı veya birlikte soğuk suda güzelce yıkayıp süzün.\n2. Soğanı çok ince yemeklik doğrayın; sarımsakları incecik kıyın veya ezin.\n3. Geniş tencerede zeytinyağını ısıtıp soğanları pembeleşene kadar yaklaşık 4 dakika kavurun.\n4. Sarımsağı ekleyip 30 saniye çevirdikten sonra domates salçasını ilave ederek kokusu çıkana kadar 2 dakika kavurun.\n5. Yıkanmış bakliyatları tencereye alın ve salçalı sosla bütünleşmesi için 2 dakika sürekli karıştırın.\n6. Sıcak suyu tencereye döküp karıştırın; kaynama noktasına gelince altını kısarak kapağı aralık şekilde 25-30 dakika pişirin.\n7. Bakliyatlar tamamen yumuşadığında tuz, kuru nane ve kırmızı pul biberi ekleyip karıştırın.\n8. Çorbayı kapağı kapalı halde ocaktan alıp lezzetlerin oturması için 5 dakika dinlendirin.\n9. Sıcak kaselere servis edin; arzu ederseniz üzerine ekstra zeytinyağı ve limon suyu gezdirin.",
                    PrepTimeMinutes = 15,
                    CookTimeMinutes = 30,
                    Servings = 4,
                    CaloriesPerServing = 210,
                    ImageUrl = "/assets/ezogelin-corbasi.jpg",
                    CategoryId = Cat("corbalar"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Kırmızı Mercimek", 150m, "gram", null),
                    ("Bulgur", 40m, "gram", "İnce bulgur"),
                    ("Pirinç", 30m, "gram", null),
                    ("Soğan", 1m, "adet", "İnce doğranmış"),
                    ("Sarımsak", 2m, "diş", null),
                    ("Domates Salçası", 1.5m, "yemek kaşığı", null),
                    ("Zeytinyağı", 2m, "yemek kaşığı", null),
                    ("Su", 1300m, "ml", "Sıcak"),
                    ("Kuru Nane", 1.5m, "tatlı kaşığı", null),
                    ("Kırmızı Pul Biber", 1m, "tatlı kaşığı", null),
                    ("Tuz", 1.5m, "tatlı kaşığı", null)
                }
            ),
            (
                new Recipe
                {
                    Title = "Karnıyarık",
                    Slug = "karniyarik",
                    Description = "Fırında közlenmiş patlıcanların kıymalı ve domatesli iç harçla buluştuğu klasik ana yemek.",
                    Instructions = "1. Patlıcanları alacalı soyup acısını almak için tuzlu soğuk suda 15-20 dakika bekletin, ardından kağıt havluyla iyice kurulayın.\n2. Patlıcanların her tarafına fırça ile zeytinyağı sürüp fırın tepsisine dizin ve 200°C fırında 20-25 dakika yumuşayana dek ön pişirme yapın.\n3. Bu sırada soğanı yemeklik, sarımsakları ve yeşil biberleri ince doğrayın; domatesleri küçük küpler halinde hazırlayın.\n4. Geniş tavada zeytinyağını ısıtıp soğanları yumuşayana kadar 3 dakika kavurun; ardından sarımsak ve yeşil biberleri ekleyip 2 dakika çevirin.\n5. Dana kıymayı tavaya alıp suyunu salıp tamamen çekene kadar yüksek-orta ateşte kavurun.\n6. Domates salçasını ekleyip 1 dakika kavurduktan sonra küp doğranmış domatesleri, tuz ve karabiberi ilave edin.\n7. Harcı kısık ateşte domatesler suyunu çekip özleşene kadar 8-10 dakika pişirin ve ocaktan alın.\n8. Fırından çıkan yumuşamış patlıcanların ortasını uzunlamasına bıçakla yarıp kaşık sırtıyla genişletin; kıymalı harcı bolca paylaştırın.\n9. Her patlıcanın üzerine bir dilim domates ve yeşil biber yerleştirip fırın kabına sıcak suyla açılmış salça sosunu gezdirin.\n10. Önceden ısıtılmış 190°C fırında 25 dakika pişirip 5 dakika dinlendirdikten sonra sıcak servis edin.",
                    PrepTimeMinutes = 25,
                    CookTimeMinutes = 35,
                    Servings = 4,
                    CaloriesPerServing = 360,
                    ImageUrl = "/assets/karniyarik.jpg",
                    CategoryId = Cat("ana-yemekler"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Patlıcan", 4m, "adet", "Orta boy"),
                    ("Dana Kıyma", 300m, "gram", null),
                    ("Soğan", 1m, "adet", "Yemeklik doğranmış"),
                    ("Yeşil Biber", 3m, "adet", null),
                    ("Domates", 2m, "adet", null),
                    ("Sarımsak", 2m, "diş", null),
                    ("Domates Salçası", 1m, "yemek kaşığı", null),
                    ("Zeytinyağı", 3m, "yemek kaşığı", null),
                    ("Tuz", 1m, "tatlı kaşığı", null),
                    ("Karabiber", 0.5m, "tatlı kaşığı", null)
                }
            ),
            (
                new Recipe
                {
                    Title = "Hünkar Beğendi",
                    Slug = "hunkar-begendi",
                    Description = "Köz patlıcanlı beşamel beğendi yatağında lokum gibi kavrulmuş etli saray yemeği.",
                    Instructions = "1. Patlıcanlara bıçakla birkaç delik açıp 220°C fırında veya ocak üzerinde kabukları iyice büzülüp yumuşayana dek 25-30 dakika közleyin.\n2. Közlenen patlıcanların kabuklarını sıcakken soyun; kararmaması için bekletmeden tahtada ince ince kıyın.\n3. Sos tavasında soğan, sarımsak ve küp doğranmış domatesleri doğrayarak etli harç için hazırlık yapın.\n4. Ayrı bir tavada dana kıymayı suyunu salıp çekene kadar kavurun; doğranmış soğan ve sarımsağı ekleyip 4 dakika soteleyin.\n5. Domates salçasını, küp domatesleri, tuz ve karabiberi ilave edip harcı kısık ateşte 12-15 dakika yumuşayıp özleşene kadar pişirin.\n6. Beğendi için geniş bir sos tenceresinde tereyağını eritin ve unu ekleyip kokusu çıkana kadar 2 dakika sürekli karıştırarak kavurun.\n7. Ilık sütü azar azar ve çırpma teliyle hızla karıştırarak dökün; topaksız ve koyu bir beşamel sos elde edin.\n8. Közlenmiş kıyılmış patlıcanları ve bir tutam tuzu beşamel sosa ekleyip kısık ateşte 4-5 dakika iyice özdeşleşene kadar çevirin.\n9. Geniş servis tabaklarına sıcak patlıcan beğendiyi yayın; ortasını hafif çukurlaştırıp sıcak etli harcı üzerine yerleştirin ve bekletmeden servis edin.",
                    PrepTimeMinutes = 25,
                    CookTimeMinutes = 40,
                    Servings = 4,
                    CaloriesPerServing = 440,
                    ImageUrl = "/assets/hunkar-begendi.jpg",
                    CategoryId = Cat("ana-yemekler"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Patlıcan", 4m, "adet", "Közlemelik"),
                    ("Dana Kıyma", 400m, "gram", null),
                    ("Süt", 250m, "ml", null),
                    ("Un", 2m, "yemek kaşığı", null),
                    ("Tereyağı", 2m, "yemek kaşığı", null),
                    ("Soğan", 1m, "adet", null),
                    ("Domates", 2m, "adet", null),
                    ("Domates Salçası", 1m, "yemek kaşığı", null),
                    ("Sarımsak", 2m, "diş", null),
                    ("Tuz", 1m, "tatlı kaşığı", null),
                    ("Karabiber", 0.5m, "tatlı kaşığı", null)
                }
            ),
            (
                new Recipe
                {
                    Title = "Fırın Sütlaç",
                    Slug = "firin-sutlac",
                    Description = "Üzeri nar gibi kızarmış, tam kıvamında geleneksel vanilyalı fırın sütlaç.",
                    Instructions = "1. Pirinci nişastası çıkması için sudan bir kez geçirip süzün ve küçük bir tencereye alın.\n2. Üzerine 300 ml suyu ekleyip kısık-orta ateşte pirinçler tamamen yumuşayıp suyunu çekene kadar yaklaşık 12-15 dakika haşlayın.\n3. Geniş bir tencereye soğuk sütü alın; yumuşayan pirinçleri içine ekleyip karıştırarak kaynama noktasına getirin.\n4. Kaynadıktan sonra ocağı kısın ve pirinçlerle süt özleşene kadar ara sıra karıştırarak 10 dakika pişirin.\n5. Toz şekeri ilave edip erimesi için 5 dakika daha karıştırarak kaynatın.\n6. Ayrı bir kasede nişastayı yarım çay bardağı soğuk sütle topak kalmayana kadar açıp yavaşça tencereye dökün.\n7. Vanilini ekleyip sütlaç muhallebi kıvamına gelene kadar sürekli karıştırarak 4-5 dakika daha pişirin.\n8. Sütlacı ısıya dayanıklı toprak güveç kaselerine paylaştırıp derin bir fırın tepsisine dizin; tepsiye kaselerin yarısına gelecek kadar soğuk su ekleyin.\n9. Önceden ısıtılmış 200°C fırının üst ızgara rafında üzeri nar gibi kızarana kadar 12-18 dakika fırınlayıp soğuduktan sonra servis edin.",
                    PrepTimeMinutes = 15,
                    CookTimeMinutes = 35,
                    Servings = 6,
                    CaloriesPerServing = 265,
                    ImageUrl = "/assets/firin-sutlac.jpg",
                    CategoryId = Cat("tatlilar"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Süt", 1000m, "ml", "Tam yağlı"),
                    ("Pirinç", 100m, "gram", "Baldo veya Osmancık"),
                    ("Toz Şeker", 180m, "gram", null),
                    ("Nişasta", 2m, "yemek kaşığı", "Buğday veya mısır"),
                    ("Vanilin", 1m, "paket", null),
                    ("Su", 300m, "ml", "Pirinç haşlamak için")
                }
            ),
            (
                new Recipe
                {
                    Title = "İrmik Helvası",
                    Slug = "irmik-helvasi",
                    Description = "Tereyağında altın rengini alana dek kavrulmuş sütlü ve tam ölçülü irmik helvası.",
                    Instructions = "1. Süt, su ve toz şekeri küçük bir sos tenceresine alıp orta ateşte şeker tamamen eriyene kadar ısıtın; kaynatmadan sıcak tutun.\n2. Geniş ve kalın tabanlı bir tencerede tereyağını kısık ateşte köpürene kadar eritin.\n3. İrmiği tereyağına ekleyip tahta kaşıkla hiç durmadan karıştırmaya başlayın.\n4. Kısık-orta ateşte irmiğin rengi açık sarıdan kehribar-altın tonuna dönüp hoş bir koku yayana dek 12-15 dakika sabırla kavurun.\n5. Ocağı en kısığa alın ve buhara dikkat ederek sıcak sütlü şerbeti yavaşça irmiğin üzerine dökün.\n6. Topaklanma olmaması için hızlıca birkaç tur karıştırıp tencerenin kapağını hemen kapatın.\n7. Kısık ateşte şerbetin tamamı çekilene kadar 3-4 dakika pişirin ve ocağı kapatın.\n8. Tencere ile kapak arasına temiz bir kağıt havlu yerleştirip helvayı 10-12 dakika dinlendirin ve demlendirin.\n9. Dinlenen helvayı karıştırıp havalandırın; kaşık veya kaseyle şekil vererek ılık olarak servis edin.",
                    PrepTimeMinutes = 5,
                    CookTimeMinutes = 20,
                    Servings = 6,
                    CaloriesPerServing = 320,
                    ImageUrl = "/assets/irmik-helvasi.jpg",
                    CategoryId = Cat("tatlilar"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("İrmik", 250m, "gram", null),
                    ("Tereyağı", 3m, "yemek kaşığı", null),
                    ("Toz Şeker", 200m, "gram", null),
                    ("Süt", 250m, "ml", null),
                    ("Su", 250m, "ml", null)
                }
            ),
            (
                new Recipe
                {
                    Title = "Zeytinyağlı Taze Fasulye",
                    Slug = "zeytinyagli-taze-fasulye",
                    Description = "Domates ve sızma zeytinyağı ile kendi suyunda ağır ağır pişmiş hafif yaz yemeği.",
                    Instructions = "1. Taze fasulyeleri bol suda yıkayıp uç kısımlarını kesin; varsa kılçıklarını temizleyip ortadan ikiye kırın.\n2. Soğanı yemeklik doğrayın; sarımsakları ince dilimleyin; olgun domateslerin kabuklarını soyup küçük küpler halinde doğrayın.\n3. Yayvan bir tencereye sızma zeytinyağını alıp soğanları hafif pembeleşene kadar 3-4 dakika soteleyin.\n4. Sarımsakları ekleyip kokusu çıkana kadar 1 dakika daha çevirin.\n5. Doğranmış domateslerin yarısını tencerenin tabanına yayın; üzerine temizlenmiş taze fasulyeleri düzenli şekilde dizin.\n6. Kalan domatesleri fasulyelerin üstüne örtün; tuz ve toz şekeri eşitçe serpin.\n7. Tencerenin kapağını sıkıca kapatıp hiç su eklemeden en kısık ateşte fasulyeler kendi suyunu salıp yumuşayana dek 30-35 dakika pişirin.\n8. Gerekirse son 10 dakikada yarım çay bardağı sıcak su ekleyerek fasulyelerin yumuşaklığını kontrol edin.\n9. Tencereyi ocaktan alıp kapağı kapalı halde oda sıcaklığında soğutun; zeytinyağı parlaklığıyla soğuk veya ılık servis edin.",
                    PrepTimeMinutes = 15,
                    CookTimeMinutes = 35,
                    Servings = 4,
                    CaloriesPerServing = 215,
                    ImageUrl = "/assets/zeytinyagli-taze-fasulye.jpg",
                    CategoryId = Cat("zeytinyaglilar"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Taze Fasulye", 500m, "gram", "Ayıklanmış"),
                    ("Domates", 3m, "adet", "Olgun"),
                    ("Soğan", 1m, "adet", "Yemeklik"),
                    ("Sarımsak", 2m, "diş", null),
                    ("Zeytinyağı", 4m, "yemek kaşığı", "Sızma"),
                    ("Toz Şeker", 5m, "gram", "1 tatlı kaşığı"),
                    ("Tuz", 1m, "tatlı kaşığı", null)
                }
            ),
            (
                new Recipe
                {
                    Title = "Yayla Çorbası",
                    Slug = "yayla-corbasi",
                    Description = "Nane ve kızgın tereyağı sosuyla ferah, ipeksi kıvamda klasik yoğurtlu yayla çorbası.",
                    Instructions = "1. Pirinci soğuk suda birkaç kez yıkayıp süzün ve çorba tenceresine alın.\n2. Üzerine sıcak suyu ekleyip pirinçler tamamen açılıp yumuşayana kadar 12-15 dakika haşlayın.\n3. Derin bir kasede oda sıcaklığındaki yoğurt, yumurta sarısı ve unu tel çırpıcıyla pürüzsüz olana kadar çırpın.\n4. Pirincin sıcak haşlama suyundan bir kepçe alıp terbiyeye incecik akıtarak hızla çırpın; bu işlemi ikinci kepçeyle tekrarlayıp terbiyeyi ılıtın.\n5. Ocağı orta-kısık seviyeye getirip ılınmış terbiyeyi tencereye yavaşça dökün.\n6. Yoğurdun kesilmemesi için çorba kaynayana kadar aynı yönde sürekli karıştırın.\n7. Kaynamaya başladıktan sonra kısık ateşte 5 dakika daha pişirin ve tuzu en son ilave ederek karıştırın.\n8. Küçük bir sos tavasında tereyağını eritip kuru naneyi köpürene kadar 15-20 saniye kızdırın.\n9. Çorbayı sıcak kaselere alıp üzerine naneli tereyağını gezdirerek hemen servis edin.",
                    PrepTimeMinutes = 10,
                    CookTimeMinutes = 20,
                    Servings = 4,
                    CaloriesPerServing = 165,
                    ImageUrl = "/assets/yayla-corbasi.jpg",
                    CategoryId = Cat("corbalar"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Pirinç", 60m, "gram", "Yıkanmış"),
                    ("Su", 1200m, "ml", "Sıcak"),
                    ("Yoğurt", 6m, "yemek kaşığı", "Oda sıcaklığında"),
                    ("Yumurta", 1m, "adet", "Sarısı"),
                    ("Un", 1.5m, "yemek kaşığı", null),
                    ("Tereyağı", 1.5m, "yemek kaşığı", "Üzeri için"),
                    ("Kuru Nane", 2m, "tatlı kaşığı", null),
                    ("Tuz", 1m, "tatlı kaşığı", null)
                }
            ),
            (
                new Recipe
                {
                    Title = "Tarhana Çorbası",
                    Slug = "tarhana-corbasi",
                    Description = "Ev yapımı fermente tarhana ve salçalı sarımsaklı sosuyla şifa dolu geleneksel kış çorbası.",
                    Instructions = "1. Kuru tarhanayı geniş bir kaseye alıp üzerine suyun yaklaşık 250 ml'lik kısmını soğuk olarak ekleyin.\n2. Topaklanma olmaması için tarhanayı 10 dakika ıslanmaya bırakın, ardından çırpma teliyle pürüzsüz hale getirin.\n3. Sarımsakları incecik ezin; çorba tenceresinde tereyağını eritip sarımsakları kokusu çıkana kadar 30 saniye çevirin.\n4. Domates ve biber salçasını tencereye ekleyip yaklaşık 2 dakika güzelce kavurun.\n5. Kalan suyu yavaşça tencereye ilave edip karıştırarak kaynama noktasına yaklaştırın.\n6. Islatılmış tarhana karışımını ince bir akışla tencereye döküp hemen çırpmaya başlayın.\n7. Çorba kaynayana dek dibi tutmaması ve topaklanmaması için sürekli karıştırarak orta ateşte pişirin.\n8. Kaynadıktan sonra altını kısıp kıvamı koyulaşana kadar 12-15 dakika daha arada karıştırarak pişirin.\n9. Tuz, kuru nane ve kırmızı pul biberi ekleyip 2 dakika demlendirdikten sonra kızarmış ekmek eşliğinde sıcak servis edin.",
                    PrepTimeMinutes = 12,
                    CookTimeMinutes = 18,
                    Servings = 4,
                    CaloriesPerServing = 175,
                    ImageUrl = "/assets/tarhana-corbasi.jpg",
                    CategoryId = Cat("corbalar"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Tarhana", 4m, "yemek kaşığı", "Ev yapımı"),
                    ("Domates Salçası", 1m, "yemek kaşığı", null),
                    ("Biber Salçası", 0.5m, "yemek kaşığı", null),
                    ("Tereyağı", 1.5m, "yemek kaşığı", null),
                    ("Sarımsak", 2m, "diş", "Ezilmiş"),
                    ("Su", 1250m, "ml", null),
                    ("Kuru Nane", 1.5m, "tatlı kaşığı", null),
                    ("Kırmızı Pul Biber", 0.5m, "tatlı kaşığı", null),
                    ("Tuz", 1m, "tatlı kaşığı", null)
                }
            ),
            (
                new Recipe
                {
                    Title = "Kayseri Mantısı",
                    Slug = "manti",
                    Description = "El açması minik bohça hamurları, sarımsaklı yoğurt ve salçalı tereyağı sosuyla efsane mantı.",
                    Instructions = "1. Geniş bir yoğurma kabına unu ve tuzu alıp ortasını havuz gibi açın; yumurta ve suyu azar azar ekleyerek sertçe bir mantı hamuru yoğurun.\n2. Hamuru pürüzsüz bir beze haline getirip nemli bir mutfak bezinin altında 20-25 dakika dinlendirin.\n3. İç harç için soğanı rendeleyip fazla suyunu sıkın; dana kıyma, tuz ve karabiberle homojen olana kadar yoğurun.\n4. Dinlenen hamuru unlanmış tezgahta oklava ile bıçak sırtı inceliğinde büyük bir yufka şeklinde açın.\n5. Hamuru önce şeritlere, ardından yaklaşık 2x2 cm boyutlarında minik karelere kesin.\n6. Her karenin ortasına nohut büyüklüğünde kıymalı harç koyup dört köşesini ortada birleştirerek bohça şeklinde sıkıca kapatın.\n7. Geniş bir tencerede bol suyu kaynatıp tuz ekleyin; mantıları suya bırakıp yüzeye çıkana ve hamuru yumuşayana dek 12-15 dakika haşlayın.\n8. Haşlama sürerken yoğurdu ezilmiş sarımsak ve bir tutam tuzla çırpın; ayrı bir tavada tereyağında domates salçası, pul biber ve naneyi kızdırın.\n9. Haşlanan mantıları kevgirle süzüp servis tabağına alın; üzerine sarımsaklı yoğurt ve sıcak tereyağı sosu gezdirerek hemen servis edin.",
                    PrepTimeMinutes = 40,
                    CookTimeMinutes = 20,
                    Servings = 4,
                    CaloriesPerServing = 420,
                    ImageUrl = "/assets/manti.jpg",
                    CategoryId = Cat("ana-yemekler"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Un", 300m, "gram", "Hamur için"),
                    ("Yumurta", 1m, "adet", null),
                    ("Su", 1500m, "ml", "Hamur ve haşlama"),
                    ("Dana Kıyma", 200m, "gram", null),
                    ("Soğan", 1m, "adet", "Rendelenmiş"),
                    ("Yoğurt", 8m, "yemek kaşığı", null),
                    ("Sarımsak", 2m, "diş", "Ezilmiş"),
                    ("Tereyağı", 2m, "yemek kaşığı", null),
                    ("Domates Salçası", 0.5m, "yemek kaşığı", null),
                    ("Kırmızı Pul Biber", 1m, "tatlı kaşığı", null),
                    ("Kuru Nane", 1m, "tatlı kaşığı", null),
                    ("Karabiber", 0.5m, "tatlı kaşığı", null),
                    ("Tuz", 1.5m, "tatlı kaşığı", null)
                }
            ),
            (
                new Recipe
                {
                    Title = "Etli Kuru Fasulye",
                    Slug = "kuru-fasulye",
                    Description = "Lokum gibi pişmiş kuşbaşı etli ve helva kıvamında soslu geleneksel Türk kuru fasulyesi.",
                    Instructions = "1. Kuru fasulyeyi bir gece önceden bol soğuk suda ıslatarak kabarmasını sağlayın; ertesi gün suyunu süzüp yıkayın.\n2. Fasulyeleri tencereye alıp üzerini geçecek kadar suyla yarı yumuşayana kadar 20 dakika haşlayın ve süzün.\n3. Soğanı ince yemeklik doğrayın; pişirme tenceresinde tereyağı ve zeytinyağını birlikte ısıtın.\n4. Kuşbaşı dana etini tencereye ekleyip yüksek-orta ateşte suyunu salıp tamamen çekene kadar kavurun.\n5. Doğranmış soğanları ilave edip yumuşayıp şeffaflaşana dek 4 dakika soteleyin.\n6. Domates ve biber salçasını tencereye ekleyip kokusu çıkana kadar 2 dakika sürekli karıştırarak kavurun.\n7. Yarı haşlanmış kuru fasulyeleri tencereye alıp et ve salçalı sosla nazikçe harmanlayın.\n8. Üzerini 2 parmak geçecek kadar sıcak su ekleyin; kaynadıktan sonra ocağı kısarak kapağı kapalı 40-45 dakika fasulyeler dağılmadan yumuşayana dek pişirin.\n9. Tuz, karabiber ve kırmızı pul biberi ekleyip 5 dakika daha dinlendirdikten sonra sıcak servis edin.",
                    PrepTimeMinutes = 20,
                    CookTimeMinutes = 60,
                    Servings = 4,
                    CaloriesPerServing = 345,
                    ImageUrl = "/assets/kuru-fasulye.jpg",
                    CategoryId = Cat("ana-yemekler"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Kuru Fasulye", 300m, "gram", "İspir veya dermason"),
                    ("Kuşbaşı Dana Eti", 250m, "gram", null),
                    ("Soğan", 1m, "adet", "Yemeklik doğranmış"),
                    ("Domates Salçası", 1.5m, "yemek kaşığı", null),
                    ("Biber Salçası", 0.5m, "yemek kaşığı", null),
                    ("Tereyağı", 1.5m, "yemek kaşığı", null),
                    ("Zeytinyağı", 2m, "yemek kaşığı", null),
                    ("Su", 1000m, "ml", "Sıcak"),
                    ("Tuz", 1.5m, "tatlı kaşığı", null),
                    ("Karabiber", 0.5m, "tatlı kaşığı", null),
                    ("Kırmızı Pul Biber", 0.5m, "tatlı kaşığı", null)
                }
            ),
            (
                new Recipe
                {
                    Title = "İzmir Köfte",
                    Slug = "izmir-kofte",
                    Description = "Altın rengi kızarmış elma dilim patates, biber ve domates sosuyla fırınlanmış nefis İzmir köfte.",
                    Instructions = "1. Soğanı rendeleyip suyunu süzün; sarımsakları ezin ve maydanozu incecik kıyın.\n2. Geniş bir kasede dana kıyma, soğan, sarımsak, yumurta, galeta unu, maydanoz, kimyon, karabiber ve tuzu 8-10 dakika iyice özleşene kadar yoğurun.\n3. Köfte harcının üzerini kapatıp dinlenmesi için buzdolabında 15 dakika bekletin.\n4. Patatesleri soyup kalın elma dilimleri şeklinde doğrayın; domatesleri ve yeşil biberleri tepsiye uygun boyutlarda dilimleyin.\n5. Dinlenen köfte harcından ceviz büyüklüğünde parçalar alıp avucunuzda parmak-oval form verin.\n6. Geniş tavada sıvı yağı ısıtıp patatesleri hafif altın rengi alana dek kızartın ve kağıt havlu üzerine çıkarın.\n7. Aynı tavada köfteleri dış yüzeyleri mühürlenip renk alana kadar her iki yüzünü 2'şer dakika ön pişirme yapın.\n8. Fırın kabına bir köfte, bir patates olacak şekilde sırayla dizin; aralarına ve üstüne domates ile yeşil biber dilimlerini yerleştirin.\n9. Domates salçasını sıcak suyla açıp bir tutam tuz ve karabiberle tatlandırarak tepsiye gezdirin.\n10. Önceden ısıtılmış 190°C fırında sosu kıvam alıp patatesler tamamen yumuşayana dek 30 dakika pişirip sıcak servis edin.",
                    PrepTimeMinutes = 25,
                    CookTimeMinutes = 35,
                    Servings = 4,
                    CaloriesPerServing = 395,
                    ImageUrl = "/assets/izmir-kofte.jpg",
                    CategoryId = Cat("ana-yemekler"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Dana Kıyma", 400m, "gram", null),
                    ("Patates", 3m, "adet", "Orta boy"),
                    ("Soğan", 1m, "adet", "Rendelenmiş"),
                    ("Yumurta", 1m, "adet", null),
                    ("Galeta Unu", 3m, "yemek kaşığı", null),
                    ("Sarımsak", 2m, "diş", null),
                    ("Maydanoz", 0.25m, "demet", "İnce kıyılmış"),
                    ("Domates", 2m, "adet", "Dilimlenmiş"),
                    ("Yeşil Biber", 3m, "adet", null),
                    ("Domates Salçası", 1.5m, "yemek kaşığı", null),
                    ("Sıvı Yağ", 3m, "yemek kaşığı", null),
                    ("Su", 400m, "ml", "Sıcak"),
                    ("Kimyon", 1m, "tatlı kaşığı", null),
                    ("Karabiber", 0.5m, "tatlı kaşığı", null),
                    ("Tuz", 1.5m, "tatlı kaşığı", null)
                }
            ),
            (
                new Recipe
                {
                    Title = "Tavuk Sote",
                    Slug = "tavuk-sote",
                    Description = "Renkli kapya ve yeşil biberlerle yüksek ateşte sotelenmiş, kekikli pratik tavuk sote.",
                    Instructions = "1. Tavuk göğsünü aynı büyüklükte kuşbaşı parçalara doğrayın ve fazla nemini kağıt havluyla alın.\n2. Soğanı yemeklik, sarımsakları ince doğrayın; kapya ve yeşil biberlerin çekirdeklerini temizleyip iri küpler halinde kesin.\n3. Domateslerin kabuklarını soyup tavla zarı büyüklüğünde doğrayın.\n4. Geniş bir tavayı yüksek ateşte iyice ısıtıp zeytinyağını ekleyin; tavukları tek kat halinde bırakıp 2 dakika karıştırmadan mühürleyin.\n5. Tavuklar suyunu salıp tekrar çekerek hafifçe renk alana kadar 5-6 dakika soteleyin.\n6. Doğranmış soğan ve sarımsağı ekleyip yumuşayana kadar 3 dakika daha karıştırarak kavurun.\n7. Kapya ve yeşil biberleri ilave edip diri kalmaları için yüksek-orta ateşte 3-4 dakika çevirin.\n8. Domates salçasını ve doğranmış domatesleri ekleyip kapağını kapatın; orta-kısık ateşte 8-10 dakika suyunu salıp çekmesini bekleyin.\n9. Kekik, karabiber, kırmızı pul biber ve tuzu ekleyip 2 dakika harmanladıktan sonra sıcak olarak servis edin.",
                    PrepTimeMinutes = 15,
                    CookTimeMinutes = 25,
                    Servings = 4,
                    CaloriesPerServing = 275,
                    ImageUrl = "/assets/tavuk-sote.jpg",
                    CategoryId = Cat("ana-yemekler"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Tavuk Göğsü", 500m, "gram", "Kuşbaşı doğranmış"),
                    ("Soğan", 1m, "adet", null),
                    ("Kapya Biber", 2m, "adet", null),
                    ("Yeşil Biber", 2m, "adet", null),
                    ("Domates", 3m, "adet", null),
                    ("Sarımsak", 2m, "diş", null),
                    ("Domates Salçası", 1m, "yemek kaşığı", null),
                    ("Zeytinyağı", 3m, "yemek kaşığı", null),
                    ("Kekik", 1m, "tatlı kaşığı", null),
                    ("Karabiber", 0.5m, "tatlı kaşığı", null),
                    ("Kırmızı Pul Biber", 0.5m, "tatlı kaşığı", null),
                    ("Tuz", 1m, "tatlı kaşığı", null)
                }
            ),
            (
                new Recipe
                {
                    Title = "Zeytinyağlı Yaprak Sarma",
                    Slug = "zeytinyagli-yaprak-sarma",
                    Description = "Çam fıstığı, kuş üzümü ve tarçınlı iç harcıyla kalem gibi sarılmış klasik zeytinyağlı sarma.",
                    Instructions = "1. Salamura asma yapraklarını geniş bir kapta ılık suda 20 dakika bekletip fazla tuzunu giderin; ardından suyunu süzün.\n2. Pirinci nişastası çıkana dek bol soğuk suda yıkayıp süzün; soğanları çok ince yemeklik doğrayın.\n3. Geniş bir tavada zeytinyağını ısıtıp soğanları ve çam fıstıklarını hafif pembeleşip kokusu çıkana kadar 5 dakika kavurun.\n4. Yıkanmış pirinci ekleyip şeffaflaşana dek 4 dakika daha çevirin.\n5. Kuş üzümü, kuru nane, tarçın, karabiber, toz şeker ve tuzu ilave edip karıştırın.\n6. Yarım su bardağı sıcak suyu ekleyip kapağı kapalı halde kısık ateşte iç harcı suyunu çekene kadar 6-7 dakika yarı pişirip ılınmaya bırakın.\n7. Her asma yaprağını damarlı ve mat yüzü üste gelecek şekilde serin; sap kısmına bir tatlı kaşığı harç koyup kenarlarını içe katlayarak kalem gibi sıkıca sarın.\n8. Tencerenin tabanına yırtık birkaç yaprak serip sarmaları yan yana sıkıca dizin; üzerlerine limon dilimleri, zeytinyağı ve sarmaların hizasında sıcak su ekleyin.\n9. Üzerine ısıya dayanıklı düz bir tabak kapatarak kısık ateşte 40-45 dakika yumuşayana kadar pişirin; tencere kapağı kapalı şekilde oda sıcaklığında dinlendirip servis edin.",
                    PrepTimeMinutes = 45,
                    CookTimeMinutes = 45,
                    Servings = 6,
                    CaloriesPerServing = 230,
                    ImageUrl = "/assets/zeytinyagli-yaprak-sarma.jpg",
                    CategoryId = Cat("zeytinyaglilar"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Asma Yaprağı", 350m, "gram", "Salamura veya taze"),
                    ("Pirinç", 250m, "gram", "Yıkanmış"),
                    ("Soğan", 2m, "adet", "İnce yemeklik"),
                    ("Zeytinyağı", 6m, "yemek kaşığı", "Sızma"),
                    ("Çam Fıstığı", 2m, "yemek kaşığı", null),
                    ("Kuş Üzümü", 2m, "yemek kaşığı", null),
                    ("Kuru Nane", 2m, "tatlı kaşığı", null),
                    ("Tarçın", 0.5m, "tatlı kaşığı", null),
                    ("Karabiber", 0.5m, "tatlı kaşığı", null),
                    ("Toz Şeker", 10m, "gram", "2 tatlı kaşığı"),
                    ("Tuz", 1m, "tatlı kaşığı", null),
                    ("Limon", 1m, "adet", "Dilimlenmiş"),
                    ("Su", 400m, "ml", "Sıcak")
                }
            ),
            (
                new Recipe
                {
                    Title = "İmambayıldı",
                    Slug = "imambayildi",
                    Description = "Bol soğan, sarımsak, domates ve sızma zeytinyağı ile ağır ağır pişmiş nefis soğuk zeytinyağlı.",
                    Instructions = "1. Patlıcanları alacalı soyup acısını çıkarmak için tuzlu suda 15-20 dakika bekletin, ardından iyice kurulayın.\n2. Patlıcanların üzerine fırçayla zeytinyağı sürüp fırın tepsisinde 200°C'de 25 dakika yumuşayana dek ön pişirme yapın.\n3. Soğanları ince piyazlık, sarımsakları ince halkalar halinde, yeşil biberleri ve olgun domatesleri küp küp doğrayın.\n4. Geniş tavada zeytinyağını ısıtıp soğanları kısık ateşte karamelize olmadan şeffaflaşana kadar 6-7 dakika kavurun.\n5. Sarımsak ve yeşil biberleri ekleyip 3 dakika daha yumuşatın.\n6. Küp doğranmış domatesleri, toz şekeri, tuzu ve karabiberi ilave edip harç suyunu hafifçe çekene kadar 10 dakika pişirin.\n7. Harcı ocaktan alıp ince kıyılmış maydanozu ekleyerek karıştırın ve ılınmaya bırakın.\n8. Fırından çıkan patlıcanların ortasını boylamasına yarıp kaşık sırtıyla genişletin; hazırladığınız soğanlı domates harcını bolca doldurun.\n9. Tepsiye kalan zeytinyağı ile 150 ml sıcak suyu gezdirip 180°C fırında 25 dakika pişirin; oda sıcaklığında dinlendirdikten sonra soğuk servis edin.",
                    PrepTimeMinutes = 25,
                    CookTimeMinutes = 40,
                    Servings = 4,
                    CaloriesPerServing = 240,
                    ImageUrl = "/assets/imambayildi.jpg",
                    CategoryId = Cat("zeytinyaglilar"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Patlıcan", 4m, "adet", "Bostan veya kemer"),
                    ("Soğan", 3m, "adet", "Piyazlık doğranmış"),
                    ("Domates", 3m, "adet", "Olgun"),
                    ("Yeşil Biber", 3m, "adet", null),
                    ("Sarımsak", 4m, "diş", "İnce dilim"),
                    ("Zeytinyağı", 5m, "yemek kaşığı", "Sızma"),
                    ("Maydanoz", 0.5m, "demet", null),
                    ("Toz Şeker", 10m, "gram", null),
                    ("Tuz", 1.5m, "tatlı kaşığı", null),
                    ("Karabiber", 0.5m, "tatlı kaşığı", null),
                    ("Su", 150m, "ml", "Sıcak")
                }
            ),
            (
                new Recipe
                {
                    Title = "Şakşuka",
                    Slug = "saksuka",
                    Description = "Küp doğranmış patlıcan, patates ve biberlerin sarımsaklı domates sosuyla buluştuğu nefis meze-yemek.",
                    Instructions = "1. Patlıcanları alacalı soyup eşit küpler halinde doğrayın; tuzlu suda 15 dakika bekletip kağıt havluyla tamamen kurulayın.\n2. Patatesleri soyup patlıcanlarla aynı boyutta küpler halinde doğrayın; yeşil ve kapya biberleri iri halkalar halinde hazırlayın.\n3. Derin bir tavada sıvı yağı ısıtıp önce patatesleri altın rengini alana dek kızartın ve kağıt havlu serili tabağa alın.\n4. Ardından patlıcanları kızartıp kağıt havluya çıkarın; son olarak yeşil ve kapya biberleri hafifçe yumuşayana kadar 2 dakika çevirin.\n5. Domates sosu için domatesleri rendeleyin, sarımsakları incecik ezin.\n6. Ayrı bir sos tavasında zeytinyağını ısıtıp ezilmiş sarımsağı kokusu çıkana kadar 30 saniye çevirin.\n7. Domates salçasını ekleyip 1 dakika kavurduktan sonra rendelenmiş domates, toz şeker, tuz ve karabiberi ekleyin.\n8. Sosu orta-kısık ateşte suyunu çekip koyulaşana kadar 12-15 dakika pişirin.\n9. Kızarmış tüm sebzeleri servis tabağına yayıp üzerine sıcak domates sosunu gezdirin ve ince kıyılmış maydanozla süsleyerek ılık veya soğuk servis edin.",
                    PrepTimeMinutes = 20,
                    CookTimeMinutes = 25,
                    Servings = 4,
                    CaloriesPerServing = 225,
                    ImageUrl = "/assets/saksuka.jpg",
                    CategoryId = Cat("zeytinyaglilar"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Patlıcan", 3m, "adet", "Küp doğranmış"),
                    ("Patates", 2m, "adet", "Orta boy"),
                    ("Yeşil Biber", 2m, "adet", null),
                    ("Kapya Biber", 1m, "adet", null),
                    ("Domates", 3m, "adet", "Rendelenmiş"),
                    ("Sarımsak", 3m, "diş", null),
                    ("Domates Salçası", 1m, "yemek kaşığı", null),
                    ("Sıvı Yağ", 4m, "yemek kaşığı", "Kızartmak için"),
                    ("Zeytinyağı", 2m, "yemek kaşığı", "Sos için"),
                    ("Toz Şeker", 5m, "gram", null),
                    ("Tuz", 1m, "tatlı kaşığı", null),
                    ("Karabiber", 0.5m, "tatlı kaşığı", null),
                    ("Maydanoz", 0.25m, "demet", "Süsleme için")
                }
            ),
            (
                new Recipe
                {
                    Title = "Haydari",
                    Slug = "haydari",
                    Description = "Süzme yoğurt, beyaz peynir ve kızgın naneli tereyağı ile dakikalar içinde hazır ferah meze.",
                    Instructions = "1. Süzme yoğurdu karıştırmadan önce 10 dakika oda sıcaklığında bekletin; dereotunu yıkayıp kağıt havluyla kurulayın ve çok ince kıyın.\n2. Küçük bir sos tavasında tereyağını kısık ateşte köpürene kadar eritin.\n3. Kuru naneyi eriyen tereyağına ekleyip yakmadan kokusu çıkana kadar 15 saniye çevirin ve tavayı ocaktan alıp tamamen ılınmaya bırakın.\n4. Derin bir karıştırma kabında beyaz peyniri çatal sırtıyla hiç topak kalmayana kadar ezin.\n5. Süzme yoğurdu ezilmiş beyaz peynire ekleyip pürüzsüz ve kremsi bir doku alana kadar karıştırın.\n6. Ezilmiş sarımsağı, ince kıyılmış dereotunun büyük kısmını, tuzu ve ılınmış naneli tereyağını karışıma ilave edin.\n7. Tüm malzemeleri nazik ama homojen şekilde birleştirip aromaların bütünleşmesi için buzdolabında 20 dakika dinlendirin.\n8. Servis tabağına yayıp kaşık sırtıyla dairesel şekil verin; üzerine sızma zeytinyağı ve kalan dereotunu serperek soğuk servis edin.",
                    PrepTimeMinutes = 10,
                    CookTimeMinutes = 3,
                    Servings = 4,
                    CaloriesPerServing = 145,
                    ImageUrl = "/assets/haydari.jpg",
                    CategoryId = Cat("mezeler"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Süzme Yoğurt", 8m, "yemek kaşığı", null),
                    ("Beyaz Peynir", 60m, "gram", "Tam yağlı"),
                    ("Tereyağı", 1m, "yemek kaşığı", null),
                    ("Sarımsak", 1m, "diş", "Ezilmiş"),
                    ("Kuru Nane", 1.5m, "tatlı kaşığı", null),
                    ("Dereotu", 0.25m, "demet", "İnce kıyılmış"),
                    ("Zeytinyağı", 1m, "yemek kaşığı", "Üzeri için"),
                    ("Tuz", 0.5m, "tatlı kaşığı", null)
                }
            ),
            (
                new Recipe
                {
                    Title = "Humus",
                    Slug = "humus",
                    Description = "İpeksi kıvamlı tahinli nohut ezmesi, limon ve sumaklı zeytinyağı sosuyla klasik Orta Doğu ve Hatay mezesi.",
                    Instructions = "1. Kuru nohutları bir gece önceden bol soğuk suda ıslatıp ertesi gün suyunu süzerek temiz suyla doldurun.\n2. Nohutları orta-kısık ateşte iyice ezilecek kıvama gelene dek yaklaşık 40-45 dakika haşlayın ve süsleme için bir yemek kaşığı ayırın.\n3. Daha ipeksi bir kıvam için ılık nohutları temiz bir bezle ovarak veya elle sıkarak dış zarlarını ayıklayın.\n4. Limonu sıkıp taze suyunu hazırlayın; sarımsakları incecik ezin.\n5. Mutfak robotuna tahin ve limon suyunu önce koyup 1 dakika çırparak kremsi ve açık renkli bir baz oluşturun.\n6. Ezilmiş sarımsak, kimyon, tuz ve haşlanmış nohutları ekleyip robotu yüksek devirde çalıştırın.\n7. Kıvamı açmak ve kadifemsi bir pürüzsüzlük yakalamak için buz gibi soğuk suyu yemek kaşığı ölçüsüyle azar azar ekleyip 2-3 dakika daha çekin.\n8. Hazırladığınız humusu geniş bir servis tabağına aktarıp kaşık sırtıyla ortasında sığ bir havuz oluşturun.\n9. Üzerine bol sızma zeytinyağı gezdirin; ayırdığınız bütün nohutlar, sumak ve kırmızı pul biber serperek servis edin.",
                    PrepTimeMinutes = 15,
                    CookTimeMinutes = 40,
                    Servings = 4,
                    CaloriesPerServing = 260,
                    ImageUrl = "/assets/humus.jpg",
                    CategoryId = Cat("mezeler"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Nohut", 250m, "gram", "Haşlanmalık kuru"),
                    ("Tahin", 4m, "yemek kaşığı", null),
                    ("Limon", 1m, "adet", "Suyu sıkılmış"),
                    ("Sarımsak", 2m, "diş", null),
                    ("Zeytinyağı", 3m, "yemek kaşığı", "Sızma"),
                    ("Kimyon", 1m, "tatlı kaşığı", null),
                    ("Kırmızı Pul Biber", 0.5m, "tatlı kaşığı", null),
                    ("Sumak", 0.5m, "tatlı kaşığı", null),
                    ("Tuz", 1m, "tatlı kaşığı", null),
                    ("Su", 100m, "ml", "Soğuk")
                }
            ),
            (
                new Recipe
                {
                    Title = "Peynirli Su Böreği",
                    Slug = "peynirli-su-boregi",
                    Description = "Altı üstü nar gibi kızarmış, yumuşacık katlarıyla çay saatlerinin yıldızı peynirli su böreği.",
                    Instructions = "1. Maydanozları yıkayıp kuruladıktan sonra incecik kıyın; beyaz peyniri derin bir kapta ufalayıp maydanozla harmanlayarak iç harcı hazırlayın.\n2. Tereyağını kısık ateşte eritip ılınmaya bırakın; büyük bir kasede yumurta, süt, sıvı yağ ve erimiş tereyağının yarısını çırpın.\n3. Fırın tepsisinin tabanını ve kenarlarını kalan tereyağıyla iyice yağlayın.\n4. Geniş bir tencerede tuzlu su kaynatın; hemen yanına içinde soğuk su bulunan derin bir şoklama kabı hazırlayın.\n5. İlk yufkayı haşlamadan kuru olarak tepsiye serin ve kenarlarını dışarı sarkıtın; üzerine sütlü yağ sosundan bolca gezdirin.\n6. İkinci yufkayı kaynar suya bırakıp 15 saniye bekletin, delikli kepçeyle çıkarıp hemen soğuk suya daldırın ve fazla suyunu nazikçe sıkın.\n7. Haşlanan yufkayı buruşturarak tepsiye serin ve soslayın; orta kata gelince peynirli maydanozlu iç harcı her yere eşitçe yayın.\n8. Kalan yufkaları aynı haşlama-şoklama yöntemiyle üst üste döşeyin; alttan sarkan kuru yufka kenarlarını böreğin üzerine katlayıp kalan sosu sürün.\n9. Önceden ısıtılmış 185°C fırında altı ve üstü altın rengi olana kadar 40-45 dakika pişirin; fırından çıkınca 10 dakika dinlendirip kare dilimleyin.",
                    PrepTimeMinutes = 30,
                    CookTimeMinutes = 40,
                    Servings = 8,
                    CaloriesPerServing = 340,
                    ImageUrl = "/assets/peynirli-su-boregi.jpg",
                    CategoryId = Cat("hamur-isleri"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Yufka", 5m, "adet", "Günlük taze yufka"),
                    ("Beyaz Peynir", 300m, "gram", "Ufalanmış"),
                    ("Maydanoz", 0.5m, "demet", "İnce kıyılmış"),
                    ("Yumurta", 3m, "adet", null),
                    ("Süt", 250m, "ml", null),
                    ("Tereyağı", 4m, "yemek kaşığı", "Eritilmiş"),
                    ("Sıvı Yağ", 3m, "yemek kaşığı", null),
                    ("Tuz", 1m, "tatlı kaşığı", null),
                    ("Su", 2000m, "ml", "Haşlama için")
                }
            ),
            (
                new Recipe
                {
                    Title = "Kıymalı Pide",
                    Slug = "kiymali-pide",
                    Description = "Kenarları çıtır, içi sulu ve baharatlı kıymalı harçla fırından yeni çıkmış ev yapımı Karadeniz pidesi.",
                    Instructions = "1. Ilık su, kuru maya ve toz şekeri küçük bir kapta karıştırıp mayanın köpüklenip aktifleşmesi için 5 dakika bekletin.\n2. Geniş yoğurma kabına unu ve tuzu alıp karıştırın; aktifleşmiş maya karışımını ve sıvı yağı ekleyerek ele yapışmayan yumuşak bir hamur yoğurun.\n3. Hamuru hafif yağlı bir kaba alıp üzerini streç film veya nemli bezle örtün; ılık ortamda iki katına çıkana kadar 45-50 dakika mayalandırın.\n4. Hamur mayalanırken soğanı, yeşil biberleri, kabuksuz domatesleri ve maydanozu çok ince doğrayın.\n5. Derin bir kasede dana kıyma, doğranmış sebzeler, domates salçası, karabiber, pul biber ve tuzu sulu ama sürülebilir kıvam alana dek iyice yoğurun.\n6. Mayalanan hamurun gazını hafifçe alıp 4 eşit bezeye bölün; unlanmış tezgahta her bezeyi merdaneyle yaklaşık 30-35 cm uzunluğunda oval şekilde açın.\n7. Açtığınız hamurları pişirme kağıdı serili tepsiye alın; kıymalı harcı kenarlarda 2 cm boşluk kalacak şekilde ortaya yayın.\n8. Hamurun kenarlarını içe doğru kıvırıp uçlarını bükerek klasik kayık formunu verin.\n9. Önceden ısıtılmış 220°C fırında kenarları çıtır kızarana kadar 18-20 dakika pişirin; fırından çıkar çıkmaz sıcak kenarlara tereyağı sürüp dilimleyerek servis edin.",
                    PrepTimeMinutes = 55,
                    CookTimeMinutes = 20,
                    Servings = 4,
                    CaloriesPerServing = 465,
                    ImageUrl = "/assets/kiymali-pide.jpg",
                    CategoryId = Cat("hamur-isleri"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Un", 400m, "gram", null),
                    ("Kuru Maya", 1m, "paket", null),
                    ("Su", 220m, "ml", "Ilık"),
                    ("Sıvı Yağ", 2m, "yemek kaşığı", null),
                    ("Toz Şeker", 5m, "gram", null),
                    ("Tuz", 1.5m, "tatlı kaşığı", null),
                    ("Dana Kıyma", 300m, "gram", "Orta yağlı"),
                    ("Soğan", 1m, "adet", "İnce doğranmış"),
                    ("Domates", 2m, "adet", "Küp doğranmış"),
                    ("Yeşil Biber", 2m, "adet", "İnce kıyılmış"),
                    ("Domates Salçası", 1m, "yemek kaşığı", null),
                    ("Maydanoz", 0.25m, "demet", null),
                    ("Karabiber", 0.5m, "tatlı kaşığı", null),
                    ("Kırmızı Pul Biber", 1m, "tatlı kaşığı", null),
                    ("Tereyağı", 1.5m, "yemek kaşığı", "Kenarları için")
                }
            ),
            (
                new Recipe
                {
                    Title = "Revani",
                    Slug = "revani",
                    Description = "Limon kokulu şerbetini tam çeken, sünger dokulu ve puf kabaran geleneksel irmikli revani.",
                    Instructions = "1. Önce şerbeti hazırlayın: su ve toz şekerin yarısından fazlasını tencereye alıp kaynayana kadar karıştırın.\n2. Şerbet kaynayınca ocağı kısıp limon suyunu ekleyin; 10-12 dakika hafif koyulaşana kadar kaynatıp tamamen soğumaya bırakın.\n3. Fırın kabını sıvı yağ ile yağlayın ve fırını 175°C'ye ayarlayıp ısıtmaya başlayın.\n4. Derin bir çırpma kabında yumurtalar ve kalan toz şekeri rengi açılıp köpük köpük kabarana kadar mikserle 4-5 dakika çırpın.\n5. Yoğurt, sıvı yağ ve ince rendelenmiş limon kabuğunu ekleyip düşük devirde kısa süre karıştırın.\n6. İrmik, elenmiş un, kabartma tozu ve vanilini ekleyip spatulayla veya düşük devirde topak kalmayacak şekilde nazikçe yedirin.\n7. Harcı hazırladığınız fırın kabına eşitçe dökün ve tezgaha iki kez vurarak hava kabarcıklarını alın.\n8. 175°C önceden ısıtılmış fırında üzeri altın sarısı kızarıp kürdan temiz çıkana kadar 30-35 dakika pişirin.\n9. Fırından çıkardıktan 3-4 dakika sonra ılık kekin üzerine soğuk şerbeti kepçe kepçe gezdirin; en az 2 saat şerbetini çekmesi için dinlendirip dilimleyin.",
                    PrepTimeMinutes = 15,
                    CookTimeMinutes = 35,
                    Servings = 8,
                    CaloriesPerServing = 310,
                    ImageUrl = "/assets/revani.jpg",
                    CategoryId = Cat("tatlilar"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Yumurta", 3m, "adet", null),
                    ("Toz Şeker", 400m, "gram", "Kek ve şerbet için"),
                    ("Yoğurt", 6m, "yemek kaşığı", null),
                    ("Sıvı Yağ", 6m, "yemek kaşığı", null),
                    ("İrmik", 180m, "gram", null),
                    ("Un", 140m, "gram", null),
                    ("Kabartma Tozu", 1m, "paket", null),
                    ("Vanilin", 1m, "paket", null),
                    ("Limon", 0.5m, "adet", "Suyu ve kabuk rendesi"),
                    ("Su", 500m, "ml", "Şerbet için")
                }
            ),
            (
                new Recipe
                {
                    Title = "Cevizli Baklava",
                    Slug = "cevizli-baklava",
                    Description = "İncecik çıtır baklavalık yufkalar, bol iri ceviz içi ve altın rengi tereyağıyla bayram sofralarının tacı.",
                    Instructions = "1. Şerbet için su ve toz şekeri tencereye alıp orta ateşte şeker eriyene dek karıştırın; kaynayınca limon suyunu ekleyin.\n2. Kısık ateşte hafif kıvam alana kadar 15 dakika kaynatın ve ocaktan alıp oda sıcaklığında tamamen soğumaya bırakın.\n3. Tereyağını kısık ateşte eritin; yüzeyinde biriken beyaz köpükleri ve dibinde kalan süt tortusunu süzüp sıvı yağ ile karıştırın.\n4. Ceviz içini mutfak robotunda veya bıçakla un haline getirmeden iri parçalı şekilde çekin.\n5. Fırın tepsisinin tabanını yağ karışımıyla fırçalayın; ilk baklavalık yufkayı serip kurumasını önleyerek üzerini incecik yağlayın.\n6. Yufkaların yarısını her katın arasına fırça ile yağ sürerek üst üste dikkatlice yerleştirin.\n7. Ortaya geldiğinizde iri çekilmiş ceviz içini tepsinin her noktasına eşit kalınlıkta serpin; kalan yufkaları da aynı şekilde aralarını yağlayarak kapatın.\n8. Keskin bir bıçakla tepsiye değmeden muntazam baklava veya kare dilimleri kesin; kalan ılık yağ karışımını tüm çizgilerin üzerine gezdirin.\n9. Önceden ısıtılmış 170°C fırında çıtır altın rengi olana kadar 45-50 dakika pişirin.\n10. Fırından çıkan sıcak baklavaya tamamen soğumuş şerbeti kepçe kepçe dökün; üzerini örtmeden en az 3-4 saat şerbetini çekmeye bırakıp servis edin.",
                    PrepTimeMinutes = 35,
                    CookTimeMinutes = 50,
                    Servings = 12,
                    CaloriesPerServing = 385,
                    ImageUrl = "/assets/cevizli-baklava.jpg",
                    CategoryId = Cat("tatlilar"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Baklavalık Yufka", 36m, "adet", null),
                    ("Ceviz İçi", 250m, "gram", "İri çekilmiş"),
                    ("Tereyağı", 12m, "yemek kaşığı", "Eritilmiş ve köpüğü alınmış"),
                    ("Sıvı Yağ", 4m, "yemek kaşığı", null),
                    ("Toz Şeker", 450m, "gram", "Şerbet için"),
                    ("Su", 450m, "ml", "Şerbet için"),
                    ("Limon", 0.5m, "adet", "Suyu")
                }
            ),
            (
                new Recipe
                {
                    Title = "Islak Kek",
                    Slug = "islak-kek",
                    Description = "Bol kakaolu parlak sosunu içine çeken, yumuşacık ve yoğun çikolata lezzetli klasik ıslak kek.",
                    Instructions = "1. Fırını 180°C'ye ayarlayıp ısıtmaya başlayın; orta boy kare veya dikdörtgen fırın kabını sıvı yağ ile yağlayın.\n2. Yumurta ve kek için ayrılan toz şekeri derin bir kapta beyazlaşıp krema kıvamına gelene kadar mikserle 4 dakika çırpın.\n3. Kek için süt, sıvı yağ ve kakaoyu ekleyip düşük devirde pürüzsüz olana kadar karıştırın.\n4. Un, kabartma tozu ve vanilini eleyerek karışıma ilave edin; spatulayla hava sönmeden homojen bir harç elde edin.\n5. Kek harcını tepsiye döküp 180°C fırında yaklaşık 28-30 dakika pişirin; orta kısma batırdığınız kürdan temiz çıkınca fırından alın.\n6. Kek pişerken sos için kalan süt, toz şeker, sıvı yağ ve kakaoyu küçük bir tencerede çırpma teliyle iyice karıştırın.\n7. Sosu orta ateşte sürekli karıştırarak kenarlarından kaynamaya başlayana dek ısıtın ve ocaktan alıp 5 dakika ılınmasını bekleyin.\n8. Fırından çıkan kekin ilk sıcağı geçtikten sonra dilimleyin ve her dilime kürdanla birkaç küçük delik açarak sosun içine işlemesini sağlayın.\n9. Sıcak-ılık kakaolu sosu kepçeyle kekin her yerine eşit şekilde gezdirin; oda sıcaklığına gelip sosu tamamen çektikten sonra servis edin.",
                    PrepTimeMinutes = 15,
                    CookTimeMinutes = 30,
                    Servings = 8,
                    CaloriesPerServing = 295,
                    ImageUrl = "/assets/islak-kek.jpg",
                    CategoryId = Cat("tatlilar"),
                    CreatedAtUtc = DateTime.UtcNow
                },
                new (string, decimal, string, string?)[]
                {
                    ("Yumurta", 3m, "adet", null),
                    ("Toz Şeker", 250m, "gram", "Kek ve sos için"),
                    ("Süt", 450m, "ml", "Kek ve sos için"),
                    ("Sıvı Yağ", 8m, "yemek kaşığı", "Kek ve sos için"),
                    ("Kakao", 5m, "yemek kaşığı", "Kek ve sos için"),
                    ("Un", 180m, "gram", null),
                    ("Kabartma Tozu", 1m, "paket", null),
                    ("Vanilin", 1m, "paket", null)
                }
            )
        };

        foreach (var (recipe, items) in recipes)
        {
            var existing = await context.Recipes.FirstOrDefaultAsync(r => r.Slug == recipe.Slug);
            if (existing is not null)
            {
                if (string.IsNullOrWhiteSpace(existing.ImageUrl) && !string.IsNullOrWhiteSpace(recipe.ImageUrl))
                {
                    existing.ImageUrl = recipe.ImageUrl;
                }

                var existingSteps = (existing.Instructions ?? string.Empty)
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length;
                var seedSteps = recipe.Instructions
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length;
                if (existingSteps < seedSteps)
                {
                    existing.Instructions = recipe.Instructions;
                }
                continue;
            }

            foreach (var (ingredientName, quantity, unit, notes) in items)
            {
                recipe.RecipeIngredients.Add(new RecipeIngredient
                {
                    IngredientId = Ing(ingredientName),
                    Quantity = quantity,
                    Unit = unit,
                    Notes = notes
                });
            }

            await context.Recipes.AddAsync(recipe);
        }

        await context.SaveChangesAsync();
    }
}
