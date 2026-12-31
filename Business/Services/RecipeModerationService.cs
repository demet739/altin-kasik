using System.Globalization;
using System.Text.RegularExpressions;
using Business.Interfaces;
using DataAccess.Repositories;
using Entity.Entities;
using Microsoft.EntityFrameworkCore;

namespace Business.Services;

/// <summary>
/// Bekleyen kullanıcı tariflerini Türkçe karakter ve içerik tutarlılığına göre otomatik onaylayan veya reddeden servis.
/// </summary>
public partial class RecipeModerationService : IRecipeModerationService
{
    public static readonly TimeSpan AutoReviewDelay = TimeSpan.FromMinutes(1);

    private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly HashSet<char> TurkishVowels = ['a', 'e', 'ı', 'i', 'o', 'ö', 'u', 'ü'];

    private static readonly string[] KeyboardSmashPatterns =
    [
        "asdf", "sdfg", "dfgh", "fghj", "ghjk", "hjkl", "qwer", "wert", "erty", "rtyu",
        "tyui", "yuio", "uiop", "zxcv", "xcvb", "cvbn", "vbnm", "poiu", "oiuy", "lkjh",
        "kjhg", "jhgf", "mnbv", "nbvc", "abcd", "bcde", "cdef", "qazw", "wsxe", "dsaf",
        "fdsa", "trew"
    ];

    private static readonly HashSet<string> JunkTitleWords = new(StringComparer.Ordinal)
    {
        "test", "deneme", "asdf", "asdfg", "qwe", "qwerty", "salla", "sallama", "bla",
        "blabla", "abc", "abcd", "xyz", "lol", "xxx", "zzz", "aaa", "bbb", "ccc", "ddd",
        "eee", "fff", "ggg", "hhh", "random", "rastgele", "bos", "boş", "yok", "sa", "as",
        "selam", "merhaba", "naber", "helo", "hello", "foo", "bar", "spam", "fake", "123",
        "1234", "12345", "asdasd", "qweqwe", "sfsdf", "gdgd", "hghg"
    };

    private static readonly HashSet<string> JunkTokens = new(StringComparer.Ordinal)
    {
        "asdf", "asdfg", "asdfgh", "asdasd", "qwerty", "qwe", "qweqwe", "zxcv", "salla",
        "sallama", "blabla", "bla", "deneme", "test", "spam", "lorem", "ipsum", "xxx", "zzz",
        "lol", "hah", "hehe", "dfg", "fgh", "ghj", "hjk", "jkl", "sfsd", "dsfs", "kjh"
    };

    private readonly IRepository<Recipe> _recipeRepository;

    public RecipeModerationService(IRepository<Recipe> recipeRepository)
    {
        _recipeRepository = recipeRepository;
    }

    public RecipeModerationResult Evaluate(Recipe recipe)
    {
        var reasons = new List<string>();

        EvaluateTitle(recipe.Title, reasons);
        EvaluateBodyText(recipe.Description, "Açıklama", minLength: 15, minWords: 3, reasons);
        EvaluateBodyText(recipe.Instructions, "Yapılış adımları", minLength: 40, minWords: 8, reasons);
        EvaluateNumbers(recipe, reasons);
        EvaluateIngredients(recipe, reasons);

        if (reasons.Count == 0)
        {
            return new RecipeModerationResult(
                true,
                "Otomatik inceleme onaylandı: Başlık, açıklama, malzemeler ve yapılış adımları uygun bulundu; tarif katalogda yayınlandı.");
        }

        var combined = string.Join(" ", reasons.Distinct().Take(3));
        var note = $"Otomatik inceleme reddedildi: {combined}";
        if (note.Length > 495)
        {
            note = note[..492] + "...";
        }

        return new RecipeModerationResult(false, note);
    }

    public async Task<int> ProcessPendingRecipesAsync(CancellationToken ct = default)
    {
        var cutoffUtc = DateTime.UtcNow - AutoReviewDelay;

        var pendingRecipes = await _recipeRepository
            .Query(asNoTracking: false)
            .Include(r => r.RecipeIngredients)
                .ThenInclude(ri => ri.Ingredient)
            .Where(r => !r.IsApproved &&
                        r.ApprovalStatus == RecipeApprovalStatus.Pending &&
                        r.CreatedAtUtc <= cutoffUtc)
            .ToListAsync(ct);

        if (pendingRecipes.Count == 0)
        {
            return 0;
        }

        var now = DateTime.UtcNow;
        foreach (var recipe in pendingRecipes)
        {
            var result = Evaluate(recipe);
            recipe.IsApproved = result.IsApproved;
            recipe.ApprovalStatus = result.IsApproved
                ? RecipeApprovalStatus.Approved
                : RecipeApprovalStatus.Rejected;
            recipe.ReviewedAtUtc = now;
            recipe.ReviewNote = result.Reason;
            _recipeRepository.Update(recipe);
        }

        await _recipeRepository.SaveChangesAsync(ct);
        return pendingRecipes.Count;
    }

    private static void EvaluateTitle(string? rawTitle, List<string> reasons)
    {
        var title = (rawTitle ?? string.Empty).Trim();
        var lower = title.ToLower(TrCulture);
        var lettersOnly = new string(lower.Where(char.IsLetter).ToArray());

        if (lettersOnly.Length < 3)
        {
            reasons.Add("Tarif başlığı çok kısa veya anlamlı harf içermiyor.");
            return;
        }

        if (HasRepeatedCharRun(lower, 4) || ContainsKeyboardSmash(lower))
        {
            reasons.Add("Tarif başlığı anlamsız veya rastgele tuş vuruşları içeriyor.");
            return;
        }

        var tokens = ExtractWordTokens(lower);
        if (tokens.Count > 0 && tokens.All(t => JunkTitleWords.Contains(t)))
        {
            reasons.Add("Tarif başlığı deneme veya geçersiz bir ifadeye benziyor.");
            return;
        }

        var vowelRatio = ComputeVowelRatio(lettersOnly);
        if (lettersOnly.Length >= 5 && (vowelRatio < 0.20 || vowelRatio > 0.85))
        {
            reasons.Add("Tarif başlığındaki harf dağılımı doğal görünmüyor.");
        }
    }

    private static void EvaluateBodyText(string? rawText, string label, int minLength, int minWords, List<string> reasons)
    {
        var text = (rawText ?? string.Empty).Trim();
        var lower = text.ToLower(TrCulture);
        var lettersOnly = new string(lower.Where(char.IsLetter).ToArray());
        var words = ExtractWordTokens(lower);

        if (text.Length < minLength || words.Count < minWords)
        {
            reasons.Add($"{label} çok kısa; en az {minWords} anlamlı kelime girilmeli.");
            return;
        }

        if (HasRepeatedCharRun(lower, 4))
        {
            reasons.Add($"{label} içinde art arda tekrarlanan anlamsız karakterler var.");
            return;
        }

        if (ContainsKeyboardSmash(lower))
        {
            reasons.Add($"{label} rastgele klavye dizilimi içeriyor.");
            return;
        }

        if (lettersOnly.Length >= 10)
        {
            var vowelRatio = ComputeVowelRatio(lettersOnly);
            if (vowelRatio < 0.22 || vowelRatio > 0.82)
            {
                reasons.Add($"{label} doğal bir Türkçe tarif metni gibi görünmüyor.");
                return;
            }
        }

        var distinctRatio = words.Count == 0 ? 0 : (double)words.Distinct().Count() / words.Count;
        if (words.Count >= 5 && distinctRatio < 0.45)
        {
            reasons.Add($"{label} aşırı tekrarlanan kelimeler içeriyor.");
            return;
        }

        var suspiciousCount = words.Count(IsSuspiciousWord);
        if (suspiciousCount >= Math.Max(2, (int)Math.Ceiling(words.Count * 0.35)))
        {
            reasons.Add($"{label} anlamsız veya rastgele kelimeler içeriyor.");
        }
    }

    private static void EvaluateNumbers(Recipe recipe, List<string> reasons)
    {
        if (recipe.PrepTimeMinutes < 0 || recipe.CookTimeMinutes < 0 ||
            recipe.PrepTimeMinutes > 1440 || recipe.CookTimeMinutes > 1440 ||
            (recipe.PrepTimeMinutes + recipe.CookTimeMinutes) < 1)
        {
            reasons.Add("Hazırlık ve pişirme süreleri gerçekçi görünmüyor.");
        }

        if (recipe.Servings < 1 || recipe.Servings > 100)
        {
            reasons.Add("Porsiyon sayısı 1 ile 100 arasında olmalıdır.");
        }

        if (recipe.CaloriesPerServing < 1 || recipe.CaloriesPerServing > 5000)
        {
            reasons.Add("Porsiyon başına kalori değeri gerçekçi değil (1–5000 kcal olmalı).");
        }
    }

    private static void EvaluateIngredients(Recipe recipe, List<string> reasons)
    {
        var count = recipe.RecipeIngredients?.Count ?? 0;
        if (count < 2)
        {
            reasons.Add("Geçerli bir tarif için en az 2 malzeme eklenmelidir.");
            return;
        }

        if (recipe.RecipeIngredients!.Any(ri => ri.Quantity <= 0 || ri.Quantity > 50_000))
        {
            reasons.Add("Malzeme miktarları gerçekçi görünmüyor.");
        }

        foreach (var ri in recipe.RecipeIngredients!)
        {
            var ingName = ri.Ingredient?.Name?.Trim();
            if (string.IsNullOrWhiteSpace(ingName))
            {
                continue;
            }

            var lower = ingName.ToLower(TrCulture);
            if (HasRepeatedCharRun(lower, 4) || ContainsKeyboardSmash(lower) || JunkTitleWords.Contains(lower))
            {
                reasons.Add($"'{ingName}' geçerli bir malzeme adı gibi görünmüyor.");
                break;
            }
        }
    }

    private static bool IsSuspiciousWord(string word)
    {
        if (JunkTokens.Contains(word))
        {
            return true;
        }

        if (word.Length >= 5 && !word.Any(c => TurkishVowels.Contains(c)))
        {
            return true;
        }

        return HasRepeatedCharRun(word, 3);
    }

    private static bool HasRepeatedCharRun(string text, int runLength)
    {
        var count = 1;
        for (var i = 1; i < text.Length; i++)
        {
            if (char.IsLetter(text[i]) && text[i] == text[i - 1])
            {
                count++;
                if (count >= runLength)
                {
                    return true;
                }
            }
            else
            {
                count = 1;
            }
        }
        return false;
    }

    private static bool ContainsKeyboardSmash(string text)
    {
        foreach (var pattern in KeyboardSmashPatterns)
        {
            if (text.Contains(pattern, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private static double ComputeVowelRatio(string lettersOnly)
    {
        if (lettersOnly.Length == 0)
        {
            return 0;
        }
        var vowelCount = lettersOnly.Count(c => TurkishVowels.Contains(c));
        return (double)vowelCount / lettersOnly.Length;
    }

    private static List<string> ExtractWordTokens(string text)
    {
        return WordRegex()
            .Matches(text)
            .Select(m => m.Value)
            .ToList();
    }

    [GeneratedRegex(@"[\p{L}]+", RegexOptions.CultureInvariant)]
    private static partial Regex WordRegex();
}
