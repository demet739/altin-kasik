namespace Business.DTOs;

/// <summary>
/// Standart API hata yanıt modeli.
/// </summary>
public class ApiErrorDto
{
    public int StatusCode { get; set; }
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]>? Errors { get; set; }
}

/// <summary>
/// Sayfalı liste yanıt modeli.
/// </summary>
/// <typeparam name="T">Öğe tipi.</typeparam>
public class PagedResultDto<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
}

/// <summary>
/// Görsel yükleme yanıt modeli.
/// </summary>
public class ImageUploadResultDto
{
    public string Url { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
}
