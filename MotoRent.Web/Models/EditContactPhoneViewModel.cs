using System.ComponentModel.DataAnnotations;

namespace MotoRent.Web.Models;

public class EditContactPhoneViewModel
{
    [Display(Name = "Име")]
    [StringLength(60, ErrorMessage = "Името може да е до 60 символа.")]
    public string? FirstName { get; set; }

    [Display(Name = "Фамилия")]
    [StringLength(60, ErrorMessage = "Фамилията може да е до 60 символа.")]
    public string? LastName { get; set; }

    [Display(Name = "Телефон за връзка")]
    [RegularExpression(@"^\+?[0-9]{7,15}$",
        ErrorMessage = "Въведи между 7 и 15 цифри. Можеш да сложиш + в началото.")]
    public string? PhoneNumber { get; set; }
}