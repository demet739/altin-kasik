---
name: mutfak-guvenligi
description: ASP.NET Core Identity ile kayıt, giriş, çıkış, rol tabanlı yetkilendirme (Admin/User) ve gizli anahtar güvenliğini uygular.
---

1. Admin ve User rollerini oluştur; yönetim uç noktalarını `[Authorize(Roles = "Admin")]` ile koru.
2. Gerçek şifre ve connection string bilgilerini koda gömme; `appsettings.example.json` şablonu ekle.
3. Canlı frontend URL'si için CORS politikasını yapılandır.