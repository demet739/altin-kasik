using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Business.Helpers;

/// <summary>
/// Türkçe metinler için URL dostu slug ve normalize metin yardımcısı.
/// </summary>
public static partial class SlugHelper
{
    private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");

    public static string NormalizeTurkish(string value)
    {
        return value.Trim().ToLower(TrCulture);
    }

    public static string GenerateSlug(string value)
    {
        var text = value.Trim().ToLower(TrCulture)
            .Replace("ç", "c")
            .Replace("ğ", "g")
            .Replace("ı", "i")
            .Replace("ö", "o")
            .Replace("ş", "s")
            .Replace("ü", "u");

        text = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch);
            }
        }

        var cleaned = NonAlphanumericRegex().Replace(sb.ToString(), "-").Trim('-');
        return MultiDashRegex().Replace(cleaned, "-");
    }

    [GeneratedRegex(@"[^a-z0-9\-]")]
    private static partial Regex NonAlphanumericRegex();

    [GeneratedRegex(@"-{2,}")]
    private static partial Regex MultiDashRegex();
}
