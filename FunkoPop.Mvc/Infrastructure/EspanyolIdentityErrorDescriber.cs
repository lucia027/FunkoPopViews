using Microsoft.AspNetCore.Identity;

namespace FunkoPop.Mvc.Infrastructure;

/// <summary>
/// Traduce los errores de Identity sin cambiar sus códigos ni sus validaciones.
/// </summary>
public class EspanyolIdentityErrorDescriber : IdentityErrorDescriber {
    private static IdentityError Error(string codigo, string mensaje) => new() {
        Code = codigo,
        Description = mensaje
    };

    public override IdentityError DefaultError() =>
        Error(nameof(DefaultError), "Se ha producido un error. Vuelve a intentarlo.");
    public override IdentityError ConcurrencyFailure() =>
        Error(nameof(ConcurrencyFailure), "Los datos han cambiado. Recarga la página y vuelve a intentarlo.");
    public override IdentityError PasswordMismatch() =>
        Error(nameof(PasswordMismatch), "La contraseña actual no es correcta.");
    public override IdentityError InvalidToken() =>
        Error(nameof(InvalidToken), "El código de verificación no es válido o ha caducado.");
    public override IdentityError RecoveryCodeRedemptionFailed() =>
        Error(nameof(RecoveryCodeRedemptionFailed), "El código de recuperación no es válido.");
    public override IdentityError LoginAlreadyAssociated() =>
        Error(nameof(LoginAlreadyAssociated), "Este acceso ya está asociado a otra cuenta.");
    public override IdentityError InvalidUserName(string? userName) =>
        Error(nameof(InvalidUserName), "El nombre de usuario no es válido.");
    public override IdentityError InvalidEmail(string? email) =>
        Error(nameof(InvalidEmail), "El correo electrónico no tiene un formato válido.");
    public override IdentityError DuplicateUserName(string userName) =>
        Error(nameof(DuplicateUserName), "Ya existe una cuenta con ese nombre de usuario.");
    public override IdentityError DuplicateEmail(string email) =>
        Error(nameof(DuplicateEmail), "Ya existe una cuenta con ese correo electrónico.");
    public override IdentityError InvalidRoleName(string? role) =>
        Error(nameof(InvalidRoleName), "El nombre del rol no es válido.");
    public override IdentityError DuplicateRoleName(string role) =>
        Error(nameof(DuplicateRoleName), "Ese rol ya existe.");
    public override IdentityError UserAlreadyHasPassword() =>
        Error(nameof(UserAlreadyHasPassword), "La cuenta ya tiene una contraseña.");
    public override IdentityError UserLockoutNotEnabled() =>
        Error(nameof(UserLockoutNotEnabled), "El bloqueo no está habilitado para esta cuenta.");
    public override IdentityError UserAlreadyInRole(string role) =>
        Error(nameof(UserAlreadyInRole), "La cuenta ya tiene asignado ese rol.");
    public override IdentityError UserNotInRole(string role) =>
        Error(nameof(UserNotInRole), "La cuenta no tiene asignado ese rol.");
    public override IdentityError PasswordTooShort(int length) =>
        Error(nameof(PasswordTooShort), $"La contraseña debe tener al menos {length} caracteres.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        Error(nameof(PasswordRequiresUniqueChars), $"La contraseña debe contener al menos {uniqueChars} caracteres distintos.");
    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        Error(nameof(PasswordRequiresNonAlphanumeric), "La contraseña debe incluir al menos un símbolo.");
    public override IdentityError PasswordRequiresDigit() =>
        Error(nameof(PasswordRequiresDigit), "La contraseña debe incluir al menos un número.");
    public override IdentityError PasswordRequiresLower() =>
        Error(nameof(PasswordRequiresLower), "La contraseña debe incluir al menos una letra minúscula.");
    public override IdentityError PasswordRequiresUpper() =>
        Error(nameof(PasswordRequiresUpper), "La contraseña debe incluir al menos una letra mayúscula.");
}
