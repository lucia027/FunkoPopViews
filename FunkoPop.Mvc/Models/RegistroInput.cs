using System.ComponentModel.DataAnnotations;

namespace FunkoPop.Mvc.Models;

public class RegistroInput {
    [Required(ErrorMessage = "El nombre es obligatorio")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Los apellidos son obligatorios")]
    public string Apellidos { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La clave es obligatoria")]
    [StringLength(100, MinimumLength = 8,
        ErrorMessage = "La clave debe tener al menos 8 caracteres")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Repite la clave")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Las claves no coinciden")]
    public string ConfirmPassword { get; set; } = string.Empty;
}