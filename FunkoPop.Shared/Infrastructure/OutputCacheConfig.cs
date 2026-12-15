namespace FunkoPop.Shared.Infrastructure;

/// <summary>
/// Configura la caché de salida del catálogo, categorías y AcercaDe.
/// </summary>
public static class OutputCacheConfig {
    /// <summary>
    /// Registra las políticas públicas con 60 segundos de caducidad,
    /// etiquetas y variación por cookies e idioma.
    /// </summary>
    /// <param name="services">Colección de servicios de la aplicación.</param>
    /// <returns>La colección de servicios para encadenar la configuración.</returns>
    public static IServiceCollection AddOutputCacheConfig(this IServiceCollection services) {
        services.AddOutputCache(options => {
            options.AddPolicy("funkos", politica => politica
                .Expire(TimeSpan.FromSeconds(60))
                .Tag("funkos")
                .SetVaryByHeader(new[] { "Cookie", "Accept-Language" }));

            options.AddPolicy("categorias", politica => politica
                .Expire(TimeSpan.FromSeconds(60))
                .Tag("categorias")
                .SetVaryByHeader(new[] { "Cookie", "Accept-Language" }));

            options.AddPolicy("acerca", politica => politica
                .Expire(TimeSpan.FromSeconds(60))
                .Tag("acerca")
                .SetVaryByHeader(new[] { "Cookie", "Accept-Language" }));
        });

        return services;
    }

    /// <summary>
    /// Incorpora la caché de salida al conducto HTTP.
    /// Debe colocarse después del enrutamiento y antes de los endpoints.
    /// </summary>
    /// <param name="app">Aplicación cuyo conducto HTTP se configura.</param>
    /// <returns>La aplicación para encadenar la configuración.</returns>
    public static IApplicationBuilder UseOutputCacheConfig(this IApplicationBuilder app) {
        app.UseOutputCache();
        return app;
    }
}
