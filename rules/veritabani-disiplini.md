# Veritabanı ve Migration Kuralı
- Veritabanı şema değişiklikleri yalnızca EF Core Code-First Migrations ile yönetilir.
- Seed Data mekanizması tekrar çalıştırıldığında aynı kaydı mükerrer eklemeyecek (idempotent) şekilde yazılır.