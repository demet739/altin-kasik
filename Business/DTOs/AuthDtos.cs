namespace Business.DTOs;

/// <summary>
/// Kullanıcı kayıt isteği DTO'su.
/// </summary>
public class RegisterDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Kullanıcı giriş isteği DTO'su.
/// </summary>
public class LoginDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Kimliği doğrulanmış kullanıcı profil bilgisi DTO'su.
/// </summary>
public class UserProfileDto
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
}

/// <summary>
/// Kimlik doğrulama (kayıt/giriş) yanıt DTO'su.
/// </summary>
public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public UserProfileDto User { get; set; } = new();
}

/// <summary>
/// Çıkış yanıt DTO'su.
/// </summary>
public class LogoutResponseDto
{
    public string Message { get; set; } = string.Empty;
}
