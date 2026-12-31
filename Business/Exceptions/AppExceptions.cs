namespace Business.Exceptions;

/// <summary>
/// Kayıt bulunamadığında fırlatılan iş katmanı istisnası (HTTP 404).
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

/// <summary>
/// Geçersiz iş kuralı veya istek parametresi hatası (HTTP 400).
/// </summary>
public class BadRequestException : Exception
{
    public BadRequestException(string message) : base(message) { }
}

/// <summary>
/// Çakışan kayıt veya silme kısıtı ihlali hatası (HTTP 409).
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}

/// <summary>
/// Yetki dışı erişim hatası (HTTP 403).
/// </summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
}

/// <summary>
/// Kimlik doğrulama hatası (HTTP 401).
/// </summary>
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message) { }
}
