---
name: kiler-veritabani
description: EF Core Code-First Migration yönetimi, veritabanı ilişkileri ve ilk çalıştırmada Seed Data (örnek yemek ve kullanıcılar) yükleme adımlarını uygular.
---

1. `DbContext` sınıfını `DataAccess` katmanında tanımla.
2. Sadece okuma yapılan sorgularda performans için `AsNoTracking()` kullan.
3. Uygulama ilk çalıştığında en az 1 Admin, 1 User hesabı ve birkaç örnek yemek tarifi ekleyen Seed Data sınıfını devreye al.