using System.ComponentModel.DataAnnotations;

namespace LabApp.Models;

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Obecne hasło jest wymagane.")]
    [DataType(DataType.Password)]
    [Display(Name = "Obecne hasło")]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = "Nowe hasło jest wymagane.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nowe hasło")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Potwierdzenie nowego hasła jest wymagane.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Nowe hasła muszą być identyczne.")]
    [Display(Name = "Potwierdź nowe hasło")]
    public string ConfirmNewPassword { get; set; } = "";
}