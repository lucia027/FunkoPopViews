using System.ComponentModel.DataAnnotations;

namespace FunkoPop.Mvc.Models;

public class LoginInput {
    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La clave es obligatoria")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}