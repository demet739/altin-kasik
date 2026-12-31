using Business.DTOs;

namespace Business.Interfaces;

/// <summary>
/// Kullanıcı kayıt, giriş, çıkış ve profil servisi arayüzü.
/// </summary>
public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterDto dto, CancellationToken ct = default);
    Task<AuthResponseDto> LoginAsync(LoginDto dto, CancellationToken ct = default);
    Task<LogoutResponseDto> LogoutAsync(string userId, CancellationToken ct = default);
    Task<UserProfileDto> GetCurrentUserAsync(string userId, CancellationToken ct = default);
}
