---
name: mutfak-mimarisi
description: Projede N-Tier (Entity, DataAccess, Business, API) katmanlı yapısını, Generic Repository ve Dependency Injection kurulumunu yönetir.
---

1. Entity, DataAccess, Business ve API katmanlarını birbirinden ayır.
2. `IRepository<T>` ve `Repository<T>` sınıflarını oluştur.
3. `Program.cs` içinde tüm servisleri `AddScoped` ile Dependency Injection konteynerine kaydet.