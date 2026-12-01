using System.ComponentModel.DataAnnotations;

namespace MotoRent.Web.Models;

public class CreateRentalListingViewModel : IValidatableObject
{
    public const int MinimumYear = 1885;

    public static int MaximumYear => DateTime.Today.Year;

    [Display(Name = "Дата на раждане")]
    [DataType(DataType.Date)]
    public DateOnly? DateOfBirth { get; set; }

    [Required(ErrorMessage = "Избери категория.")]
    [EnumDataType(typeof(MotorcycleCategory), ErrorMessage = "Избери валидна категория.")]
    [Display(Name = "Категория")]
    public MotorcycleCategory? Category { get; set; }

    [Required]
    [StringLength(60)]
    [Display(Name = "Марка")]
    public string Make { get; set; } = string.Empty;

    [Required]
    [StringLength(80)]
    [Display(Name = "Модел")]
    public string Model { get; set; } = string.Empty;

    [Required(ErrorMessage = "Избери година на производство.")]
    [Display(Name = "Година на производство")]
    public int? Year { get; set; }

    [Required(ErrorMessage = "Избери категория на книжката.")]
    [EnumDataType(typeof(DrivingLicenseCategory),
        ErrorMessage = "Избери валидна категория на книжката.")]
    [Display(Name = "Изисквана категория на книжката")]
    public DrivingLicenseCategory? RequiredLicenseCategory { get; set; }

    [Required(ErrorMessage = "Въведи кубатура.")]
    [Range(0, 10000, ErrorMessage = "Въведи кубатура между 0 и 10 000 см³.")]
    [Display(Name = "Кубатура (см³)")]
    public int? EngineDisplacementCc { get; set; }

    [Required(ErrorMessage = "Въведи мощност.")]
    [Range(1, 2000, ErrorMessage = "Въведи мощност между 1 и 2000 к.с.")]
    [Display(Name = "Мощност (к.с.)")]
    public int? PowerHp { get; set; }

    [Required]
    [StringLength(80)]
    [Display(Name = "Град")]
    public string City { get; set; } = string.Empty;

    [Required]
    [Range(typeof(decimal), "1", "10000")]
    [Display(Name = "Цена на ден (€)")]
    public decimal? DailyPrice { get; set; }

    [Required]
    [StringLength(2000)]
    [Display(Name = "Описание")]
    public string Description { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Year is int year && (year < MinimumYear || year > MaximumYear))
        {
            yield return new ValidationResult(
                $"Избери година между {MinimumYear} и {MaximumYear}.",
                new[] { nameof(Year) });
        }
    }
}