using Business.DTOs;
using FluentValidation;

namespace Business.Validators;

public class CreateCalorieLogDtoValidator : AbstractValidator<CreateCalorieLogDto>
{
    public CreateCalorieLogDtoValidator()
    {
        RuleFor(x => x.Servings)
            .GreaterThan(0).WithMessage("Porsiyon miktarı 0'dan büyük olmalıdır.")
            .LessThanOrEqualTo(100m).WithMessage("Porsiyon miktarı en fazla 100 olabilir.");

        When(x => !x.RecipeId.HasValue, () =>
        {
            RuleFor(x => x.FoodName)
                .NotEmpty().WithMessage("Tarif seçilmediğinde yemek adı zorunludur.")
                .MaximumLength(150).WithMessage("Yemek adı en fazla 150 karakter olabilir.");

            RuleFor(x => x.CaloriesPerServing)
                .NotNull().WithMessage("Tarif seçilmediğinde porsiyon kalorisi zorunludur.")
                .GreaterThanOrEqualTo(0).WithMessage("Porsiyon kalorisi negatif olamaz.")
                .LessThanOrEqualTo(50_000).WithMessage("Porsiyon kalorisi en fazla 50.000 olabilir.");
        });

        When(x => x.CaloriesPerServing.HasValue, () =>
        {
            RuleFor(x => x.CaloriesPerServing!.Value)
                .GreaterThanOrEqualTo(0).WithMessage("Porsiyon kalorisi negatif olamaz.")
                .LessThanOrEqualTo(50_000).WithMessage("Porsiyon kalorisi en fazla 50.000 olabilir.");
        });

        When(x => !string.IsNullOrWhiteSpace(x.FoodName), () =>
        {
            RuleFor(x => x.FoodName!)
                .MaximumLength(150).WithMessage("Yemek adı en fazla 150 karakter olabilir.");
        });
    }
}
