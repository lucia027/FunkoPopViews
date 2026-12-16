using FunkoPop.Shared.Domain;
using Microsoft.AspNetCore.Identity;

namespace FunkoPop.Shared.Data.Seed.Efc;

/// <summary>Prepara los roles y la cuenta inicial de administración sin duplicarlos.</summary>
public class UserSeeder(
    UserManager<AppUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    IConfiguration configuration,
    ILogger<UserSeeder> logger) {
    /// <summary>
    /// Crea los roles, el administrador y, si está activado, el usuario de pruebas
    /// a partir de la configuración local.
    /// </summary>
    public async Task SeedAsync() {
        var correo = configuration["Admin:Email"];
        if (string.IsNullOrWhiteSpace(correo)) {
            throw new InvalidOperationException("Configura Admin:Email antes de sembrar el administrador.");
        }

        string[] roles = ["ADMIN", "USER"];
        foreach (var rol in roles) {
            if (await roleManager.RoleExistsAsync(rol)) continue;

            var resultadoRol = await roleManager.CreateAsync(new IdentityRole<Guid>(rol));
            if (!resultadoRol.Succeeded) {
                logger.LogWarning("No se pudo crear el rol {Rol}: {Errores}", rol,
                    string.Join(", ", resultadoRol.Errors.Select(e => e.Description)));
                throw new InvalidOperationException("No se pudieron preparar los roles de Identity.");
            }
        }

        var administrador = await userManager.FindByEmailAsync(correo);
        if (administrador is null) {
            var clave = configuration["Admin:Password"];
            if (string.IsNullOrWhiteSpace(clave)) {
                throw new InvalidOperationException("Configura Admin:Password antes de crear el administrador.");
            }

            administrador = new AppUser {
                UserName = correo,
                Email = correo,
                Nombre = "Admin",
                Apellidos = "Sistema"
            };

            var resultado = await userManager.CreateAsync(administrador, clave);
            if (!resultado.Succeeded) {
                logger.LogWarning("No se pudo crear el administrador: {Errores}",
                    string.Join(", ", resultado.Errors.Select(e => e.Description)));
                throw new InvalidOperationException("No se pudo crear el administrador inicial.");
            }

            logger.LogInformation("Administrador inicial creado.");
        }

        // También completa la asignación si una ejecución anterior quedó a medias.
        if (!await userManager.IsInRoleAsync(administrador, "ADMIN")) {
            var resultado = await userManager.AddToRoleAsync(administrador, "ADMIN");
            if (!resultado.Succeeded) {
                logger.LogWarning("No se pudo asignar el rol ADMIN: {Errores}",
                    string.Join(", ", resultado.Errors.Select(e => e.Description)));
                throw new InvalidOperationException("No se pudo asignar el rol al administrador inicial.");
            }
        }

        await SembrarUsuarioDePruebasAsync();
    }

    /// <summary>
    /// Crea el usuario USER de pruebas
    /// </summary>
    private async Task SembrarUsuarioDePruebasAsync() {

        var correo = configuration["User:Email"];
        if (string.IsNullOrWhiteSpace(correo)) {
            throw new InvalidOperationException("Configura User:Email antes de sembrar el usuario de pruebas.");
        }

        var clave = configuration["User:Password"];
        if (string.IsNullOrWhiteSpace(clave)) {
            throw new InvalidOperationException("Configura User:Password antes de crear el usuario de pruebas.");
        }

        var usuario = await userManager.FindByEmailAsync(correo);
        if (usuario is null) {
            usuario = new AppUser {
                UserName = correo,
                Email = correo,
                Nombre = "User",
                Apellidos = "Pruebas"
            };

            var resultado = await userManager.CreateAsync(usuario, clave);
            if (!resultado.Succeeded) {
                logger.LogWarning("No se pudo crear el usuario de pruebas: {Errores}",
                    string.Join(", ", resultado.Errors.Select(e => e.Description)));
                throw new InvalidOperationException("No se pudo crear el usuario de pruebas.");
            }

            logger.LogInformation("Usuario de pruebas creado.");
        }

        if (!await userManager.IsInRoleAsync(usuario, "USER")) {
            var resultado = await userManager.AddToRoleAsync(usuario, "USER");
            if (!resultado.Succeeded) {
                logger.LogWarning("No se pudo asignar el rol USER: {Errores}",
                    string.Join(", ", resultado.Errors.Select(e => e.Description)));
                throw new InvalidOperationException("No se pudo asignar el rol al usuario de pruebas.");
            }
        }
    }
}
