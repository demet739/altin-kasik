using System.Globalization;
using Business.DTOs;
using FluentValidation;

namespace Business.Validators;

public class RecipeMatchRequestDtoValidator : AbstractValidator<RecipeMatchRequestDto>
{
    public RecipeMatchRequestDtoValidator()
    {
        RuleFor(x => x.IngredientIds)
            .NotNull().WithMessage("Malzeme listesi zorunludur.")
            .Must(ids => ids is { Count: > 0 }).WithMessage("Eşleştirme için en az 1 malzeme seçilmelidir.")
            .Must(ids => ids == null || ids.All(id => id > 0)).WithMessage("Malzeme kimlikleri pozitif olmalıdır.");
    }
}

public class RecipeIngredientInputDtoValidator : AbstractValidator<RecipeIngredientInputDto>
{
    public RecipeIngredientInputDtoValidator()
    {
        RuleFor(x => x)
            .Must(x => (x.IngredientId.HasValue && x.IngredientId.Value > 0) ||
                       !string.IsNullOrWhiteSpace(x.IngredientName))
            .WithMessage("Listeden bir malzeme seçin veya yeni malzeme adı girin.");

        When(x => x.IngredientId.HasValue, () =>
        {
            RuleFor(x => x.IngredientId!.Value)
                .GreaterThan(0).WithMessage("Geçerli bir malzeme kimliği girilmelidir.");
        });

        When(x => !string.IsNullOrWhiteSpace(x.IngredientName), () =>
        {
            RuleFor(x => x.IngredientName!.Trim())
                .MinimumLength(2).WithMessage("Malzeme adı en az 2 karakter olmalıdır.")
                .MaximumLength(100).WithMessage("Malzeme adı en fazla 100 karakter olabilir.");
        });

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Malzeme miktarı 0'dan büyük olmalıdır.");

        RuleFor(x => x.Unit)
            .NotEmpty().WithMessage("Malzeme birimi zorunludur.")
            .MaximumLength(30).WithMessage("Malzeme birimi en fazla 30 karakter olabilir.");

        RuleFor(x => x.Notes)
            .MaximumLength(120).WithMessage("Malzeme notu en fazla 120 karakter olabilir.");
    }
}

public class CreateOrUpdateRecipeDtoValidator : AbstractValidator<CreateOrUpdateRecipeDto>
{
    private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");

    public CreateOrUpdateRecipeDtoValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Tarif başlığı zorunludur.")
            .MaximumLength(150).WithMessage("Tarif başlığı en fazla 150 karakter olabilir.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Tarif açıklaması zorunludur.")
            .MaximumLength(500).WithMessage("Tarif açıklaması en fazla 500 karakter olabilir.");

        RuleFor(x => x.Instructions)
            .NotEmpty().WithMessage("Hazırlanış adımları zorunludur.")
            .MaximumLength(6000).WithMessage("Hazırlanış adımları en fazla 6000 karakter olabilir.");

        RuleFor(x => x.PrepTimeMinutes)
            .GreaterThanOrEqualTo(0).WithMessage("Hazırlık süresi negatif olamaz.");

        RuleFor(x => x.CookTimeMinutes)
            .GreaterThanOrEqualTo(0).WithMessage("Pişirme süresi negatif olamaz.");

        RuleFor(x => x.Servings)
            .GreaterThanOrEqualTo(1).WithMessage("Porsiyon sayısı en az 1 olmalıdır.");

        RuleFor(x => x.CaloriesPerServing)
            .GreaterThanOrEqualTo(0).WithMessage("Porsiyon başına kalori negatif olamaz.");

        RuleFor(x => x.ImageUrl)
            .MaximumLength(500).WithMessage("Görsel bağlantısı en fazla 500 karakter olabilir.");

        RuleFor(x => x.CategoryId)
            .GreaterThan(0).WithMessage("Geçerli bir kategori seçilmelidir.");

        RuleFor(x => x.Ingredients)
            .NotNull().WithMessage("Malzeme listesi zorunludur.")
            .Must(list => list is { Count: > 0 }).WithMessage("Tarifte en az 1 malzeme bulunmalıdır.")
            .Must(HaveUniqueIngredients)
            .WithMessage("Aynı malzeme bir tarifte birden fazla kez eklenemez.");

        RuleForEach(x => x.Ingredients).SetValidator(new RecipeIngredientInputDtoValidator());
    }

    private static bool HaveUniqueIngredients(List<RecipeIngredientInputDto>? list)
    {
        if (list is null)
        {
            return true;
        }

        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in list)
        {
            string? key = null;
            if (item.IngredientId.HasValue && item.IngredientId.Value > 0)
            {
                key = $"id:{item.IngredientId.Value}";
            }
            else if (!string.IsNullOrWhiteSpace(item.IngredientName))
            {
                key = $"name:{item.IngredientName.Trim().ToLower(TrCulture)}";
            }

            if (key is not null && !keys.Add(key))
            {
                return false;
            }
        }

        return true;
    }
}
