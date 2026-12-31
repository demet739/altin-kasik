using Entity.Entities;

namespace Business.Interfaces;

/// <summary>
/// JWT erişim anahtarı oluşturma servisi arayüzü.
/// </summary>
public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateToken(AppUser user, IList<string> roles);
}
