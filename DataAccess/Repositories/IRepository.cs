namespace DataAccess.Repositories;

/// <summary>
/// Tüm varlıklar için genel depo (Generic Repository) arayüzü.
/// </summary>
/// <typeparam name="T">Varlık tipi.</typeparam>
public interface IRepository<T> where T : class
{
    IQueryable<T> Query(bool asNoTracking = true);
    Task<T?> GetByIdAsync(object id, CancellationToken ct = default);
    Task AddAsync(T entity, CancellationToken ct = default);
    void Update(T entity);
    void Delete(T entity);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
