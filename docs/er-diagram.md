# Veritabanı ER Diyagramı — Altın Kaşık

Aşağıdaki diyagram `Entity/Entities/` varlık modelleri ve `DataAccess/Context/AppDbContext.cs` yapılandırmasına göre üretilmiştir.

```mermaid
erDiagram
    AppUser ||--o{ Recipe : "önerir (CreatedByUserId, SetNull)"
    AppUser ||--o{ RecipeReview : "yazar (Cascade)"
    AppUser ||--o{ FavoriteRecipe : "favoriler (Cascade)"
    AppUser ||--o{ ShoppingNotebookItem : "sahiptir (Cascade)"
    AppUser ||--o{ CalorieLogEntry : "kaydeder (Cascade)"

    Category ||--o{ Recipe : "içerir (Restrict)"

    Recipe ||--o{ RecipeIngredient : "barındırır (Cascade)"
    Recipe ||--o{ RecipeReview : "alır (Cascade)"
    Recipe ||--o{ FavoriteRecipe : "eklenir (Cascade)"
    Recipe ||--o{ CalorieLogEntry : "referanslanır (SetNull)"

    Ingredient ||--o{ RecipeIngredient : "kullanılır (Restrict)"
    Ingredient ||--o{ ShoppingNotebookItem : "bağlanır (SetNull)"

    AppUser {
        string Id PK "IdentityUser"
        string UserName
        string Email UK
        string FullName
        datetime CreatedAtUtc
    }

    Category {
        int Id PK
        string Name UK
        string Slug UK
        string Description
    }

    Ingredient {
        int Id PK
        string Name UK
        string NormalizedName
        string DefaultUnit
        decimal CaloriesPer100g
    }

    Recipe {
        int Id PK
        string Title
        string Slug UK
        string Description
        string Instructions
        int PrepTimeMinutes
        int CookTimeMinutes
        int Servings
        int CaloriesPerServing
        string ImageUrl
        int CategoryId FK
        string CreatedByUserId FK
        bool IsApproved
        int ApprovalStatus "0=Pending, 1=Approved, 2=Rejected"
        datetime CreatedAtUtc
        datetime ReviewedAtUtc
        string ReviewNote
    }

    RecipeIngredient {
        int Id PK
        int RecipeId FK
        int IngredientId FK
        decimal Quantity
        string Unit
        string Notes
    }

    RecipeReview {
        int Id PK
        int RecipeId FK
        string UserId FK
        int Rating
        string Comment
        datetime CreatedAtUtc
    }

    FavoriteRecipe {
        string UserId PK, FK
        int RecipeId PK, FK
        datetime CreatedAtUtc
    }

    ShoppingNotebookItem {
        int Id PK
        string UserId FK
        int IngredientId FK
        string ItemName
        decimal Quantity
        string Unit
        int RecipeId "Opsiyonel referans (FK tanımsız)"
        string RecipeTitle
        bool IsPurchased
        datetime CreatedAtUtc
    }

    CalorieLogEntry {
        int Id PK
        string UserId FK
        int RecipeId FK
        string FoodName
        decimal Servings
        int CaloriesPerServing
        int TotalCalories
        date LoggedDate
        datetime CreatedAtUtc
    }
```

## Önemli İndeks ve Kısıtlar

- **`AppUser`**: ASP.NET Core `IdentityUser` tablosundan (`AspNetUsers`) türetilir; `RequireUniqueEmail = true`.
- **`Category`**: `Name` ve `Slug` üzerinde tekil (`UNIQUE`) indeks.
- **`Ingredient`**: `Name` üzerinde tekil (`UNIQUE`), `NormalizedName` üzerinde arama indeksi.
- **`Recipe`**: `Slug` üzerinde tekil (`UNIQUE`), `(IsApproved, ApprovalStatus)` ve `CreatedByUserId` üzerinde indeksler.
- **`RecipeIngredient`**: `(RecipeId, IngredientId)` üzerinde bileşik tekil (`UNIQUE`) indeks.
- **`FavoriteRecipe`**: `(UserId, RecipeId)` bileşik birincil anahtar (`PK`).
- **`ShoppingNotebookItem`**: `RecipeId` alanı tarif silinse bile alışveriş notunun korunması için `RecipeTitle` anlık görüntüsüyle birlikte yabancı anahtar (`FK`) olmadan tutulur.
- **`RecipeApprovalStatus`**: `0 = Pending (Beklemede)`, `1 = Approved (Onaylandı)`, `2 = Rejected (Reddedildi)`.
