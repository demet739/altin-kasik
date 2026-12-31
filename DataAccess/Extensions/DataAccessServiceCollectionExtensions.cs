using DataAccess.Context;
using DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DataAccess.Extensions;

/// <summary>
/// Veri erişim katmanı bağımlılıklarını kaydeden genişletme sınıfı.
/// </summary>
public static class DataAccessServiceCollectionExtensions
{
    public static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"] ?? "Sqlite";
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString) ||
            connectionString.StartsWith("CHANGE_ME", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection yapılandırılmamış. Lütfen appsettings.example.json şablonuna uygun olarak appsettings.Development.json veya ortam değişkenlerini ayarlayın.");
        }

        services.AddDbContext<AppDbContext>(options =>
        {
            if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlite(connectionString);
            }
            else
            {
                throw new NotSupportedException(
                    $"Desteklenmeyen veritabanı sağlayıcısı '{provider}'. Canlı ortamda farklı sağlayıcı eklemek için DataAccessServiceCollectionExtensions sınıfını güncelleyin.");
            }
        });

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

        return services;
    }
}
