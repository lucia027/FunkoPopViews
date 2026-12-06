namespace FunkoPop.Shared.Infrastructure;

/// <summary>
/// Configuración de la sesión y del acceso al contexto HTTP.
/// </summary>
public static class SessionConfig {
    public static IServiceCollection AddSessionState(this IServiceCollection services, string nombreCookie) {
        services.AddSession(options => {
            options.IdleTimeout = TimeSpan.FromMinutes(20);
            options.Cookie.Name = nombreCookie;
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
        });

        services.AddHttpContextAccessor();
        return services;
    }
}