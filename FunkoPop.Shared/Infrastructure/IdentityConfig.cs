using FunkoPop.Shared.Data;
using FunkoPop.Shared.Domain;
using Microsoft.AspNetCore.Identity;
using Serilog;
namespace FunkoPop.Shared.Infrastructure;

/// <summary>
/// Configuración de Identity con cookies y autorización.
/// </summary>
public static class IdentityConfig {
    /// <summary>
    /// Registra Identity, su cookie y las políticas de autorización.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <param name="configuration">Configuración de la app.</param>
    /// <param name="environment">Entorno de la aplicación.</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddIdentityConfiguration(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment) {
        Log.Information("Configurando Identity con cookies...");

        // ── Identity ─────────────────────────────────────────────────────────
        // configuración manual de identity para AppUser especificando:
        //contraseñas válidas, intentos hasta bloquea la cuenta, tiempo de bloqueo
        //especifica que el email debe ser único
        //y se añade además: los roles, el servicio propio para registrarse (Sing in)
        //conecta el sistema de Identity con tu base de datos utilizando Entity Framework Core
        //registra los proveedores estándar encargados de generar tokens de un solo uso (OTP)
        services.AddIdentity<AppUser, IdentityRole<Guid>>(options => {
            // Password
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;

            // Lockout
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            options.Lockout.MaxFailedAccessAttempts = 5;

            // User
            options.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders();
        
        // Cookie de autenticación de la web MVC.
        services.ConfigureApplicationCookie(options => {
            options.Cookie.Name = ".FunkoPop.Identity";
            options.Cookie.HttpOnly = true;
            options.LoginPath = "/Login/Login";
            options.AccessDeniedPath = "/Login/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
            options.SlidingExpiration = true;
        });

        // ── Authorization Policies ───────────────────────────────────────────
        services.AddAuthorizationBuilder()
            .AddPolicy("RequireAdmin", policy => policy.RequireRole("ADMIN"))
            .AddPolicy("RequireUser", policy => policy.RequireRole("USER", "ADMIN"));

        Log.Information("Identity con cookies configurado correctamente.");
        return services;
    }
}