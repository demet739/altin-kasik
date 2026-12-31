using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace DataAccess.Context;

/// <summary>
/// EF Core tasarım zamanı (migration) araçları için DbContext fabrikası.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var currentDir = Directory.GetCurrentDirectory();
        var candidateBasePaths = new[]
        {
            currentDir,
            Path.Combine(currentDir, "API"),
            Path.GetFullPath(Path.Combine(currentDir, "..", "API"))
        };

        var configBasePath = candidateBasePaths.FirstOrDefault(path =>
            File.Exists(Path.Combine(path, "appsettings.Development.json")) ||
            File.Exists(Path.Combine(path, "appsettings.json"))) ?? currentDir;

        var environmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";

        var configuration = new ConfigurationBuilder()
            .SetBasePath(configBasePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{environmentName}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var provider = configuration["Database:Provider"] ?? "Sqlite";
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString) ||
            connectionString.StartsWith("CHANGE_ME", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Tasarım zamanı bağlantısı bulunamadı. Lütfen API/appsettings.Development.json içinde veya ortam değişkenlerinde ConnectionStrings:DefaultConnection değerini tanımlayın.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

        if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            optionsBuilder.UseSqlite(connectionString);
        }
        else
        {
            throw new NotSupportedException($"Desteklenmeyen veritabanı sağlayıcısı: {provider}");
        }

        return new AppDbContext(optionsBuilder.Options);
    }
}
