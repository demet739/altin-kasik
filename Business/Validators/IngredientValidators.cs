using Business.DTOs;
using FluentValidation;

namespace Business.Validators;

public class CreateOrUpdateIngredientDtoValidator : AbstractValidator<CreateOrUpdateIngredientDto>
{
    public CreateOrUpdateIngredientDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Malzeme adı zorunludur.")
            .MaximumLength(100).WithMessage("Malzeme adı en fazla 100 karakter olabilir.");

        RuleFor(x => x.DefaultUnit)
            .NotEmpty().WithMessage("Varsayılan birim zorunludur.")
            .MaximumLength(30).WithMessage("Varsayılan birim en fazla 30 karakter olabilir.");

        RuleFor(x => x.CaloriesPer100g)
            .GreaterThanOrEqualTo(0).WithMessage("100 gram kalori değeri 0 veya daha büyük olmalıdır.");
    }
}
