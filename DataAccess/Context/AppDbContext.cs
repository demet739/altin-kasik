using Entity.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Context;

/// <summary>
/// Uygulamanın Entity Framework Core veritabanı bağlamı.
/// </summary>
public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();
    public DbSet<RecipeReview> RecipeReviews => Set<RecipeReview>();
    public DbSet<FavoriteRecipe> FavoriteRecipes => Set<FavoriteRecipe>();
    public DbSet<ShoppingNotebookItem> ShoppingNotebookItems => Set<ShoppingNotebookItem>();
    public DbSet<CalorieLogEntry> CalorieLogEntries => Set<CalorieLogEntry>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(entity =>
        {
            entity.Property(u => u.FullName).HasMaxLength(120).IsRequired();
        });

        builder.Entity<Category>(entity =>
        {
            entity.Property(c => c.Name).HasMaxLength(80).IsRequired();
            entity.Property(c => c.Slug).HasMaxLength(100).IsRequired();
            entity.Property(c => c.Description).HasMaxLength(400);

            entity.HasIndex(c => c.Name).IsUnique();
            entity.HasIndex(c => c.Slug).IsUnique();
        });

        builder.Entity<Ingredient>(entity =>
        {
            entity.Property(i => i.Name).HasMaxLength(100).IsRequired();
            entity.Property(i => i.NormalizedName).HasMaxLength(100).IsRequired();
            entity.Property(i => i.DefaultUnit).HasMaxLength(30).IsRequired();
            entity.Property(i => i.CaloriesPer100g).HasPrecision(8, 2);

            entity.HasIndex(i => i.Name).IsUnique();
            entity.HasIndex(i => i.NormalizedName);
        });

        builder.Entity<Recipe>(entity =>
        {
            entity.Property(r => r.Title).HasMaxLength(150).IsRequired();
            entity.Property(r => r.Slug).HasMaxLength(180).IsRequired();
            entity.Property(r => r.Description).HasMaxLength(500).IsRequired();
            entity.Property(r => r.Instructions).HasMaxLength(6000).IsRequired();
            entity.Property(r => r.ImageUrl).HasMaxLength(500);
            entity.Property(r => r.ReviewNote).HasMaxLength(500);
            entity.Property(r => r.IsApproved).IsRequired();
            entity.Property(r => r.ApprovalStatus)
                .HasConversion<int>()
                .IsRequired();

            entity.HasIndex(r => r.Slug).IsUnique();
            entity.HasIndex(r => new { r.IsApproved, r.ApprovalStatus });
            entity.HasIndex(r => r.CreatedByUserId);

            entity.HasOne(r => r.Category)
                .WithMany(c => c.Recipes)
                .HasForeignKey(r => r.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.CreatedByUser)
                .WithMany(u => u.CreatedRecipes)
                .HasForeignKey(r => r.CreatedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<RecipeIngredient>(entity =>
        {
            entity.Property(ri => ri.Quantity).HasPrecision(10, 2);
            entity.Property(ri => ri.Unit).HasMaxLength(30).IsRequired();
            entity.Property(ri => ri.Notes).HasMaxLength(120);

            entity.HasIndex(ri => new { ri.RecipeId, ri.IngredientId }).IsUnique();

            entity.HasOne(ri => ri.Recipe)
                .WithMany(r => r.RecipeIngredients)
                .HasForeignKey(ri => ri.RecipeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ri => ri.Ingredient)
                .WithMany(i => i.RecipeIngredients)
                .HasForeignKey(ri => ri.IngredientId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<RecipeReview>(entity =>
        {
            entity.Property(rr => rr.Comment).HasMaxLength(1000).IsRequired();

            entity.HasOne(rr => rr.Recipe)
                .WithMany(r => r.Reviews)
                .HasForeignKey(rr => rr.RecipeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(rr => rr.User)
                .WithMany(u => u.Reviews)
                .HasForeignKey(rr => rr.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<FavoriteRecipe>(entity =>
        {
            entity.HasKey(fr => new { fr.UserId, fr.RecipeId });

            entity.HasOne(fr => fr.User)
                .WithMany(u => u.Favorites)
                .HasForeignKey(fr => fr.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(fr => fr.Recipe)
                .WithMany(r => r.Favorites)
                .HasForeignKey(fr => fr.RecipeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ShoppingNotebookItem>(entity =>
        {
            entity.Property(s => s.ItemName).HasMaxLength(150).IsRequired();
            entity.Property(s => s.Quantity).HasPrecision(10, 2);
            entity.Property(s => s.Unit).HasMaxLength(30).IsRequired();
            entity.Property(s => s.RecipeTitle).HasMaxLength(150);

            entity.HasOne(s => s.User)
                .WithMany(u => u.ShoppingNotebookItems)
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(s => s.Ingredient)
                .WithMany(i => i.ShoppingNotebookItems)
                .HasForeignKey(s => s.IngredientId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<CalorieLogEntry>(entity =>
        {
            entity.Property(c => c.FoodName).HasMaxLength(150).IsRequired();
            entity.Property(c => c.Servings).HasPrecision(6, 2);

            entity.HasOne(c => c.User)
                .WithMany(u => u.CalorieLogEntries)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(c => c.Recipe)
                .WithMany(r => r.CalorieLogEntries)
                .HasForeignKey(c => c.RecipeId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
