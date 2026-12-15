using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace FunkoPop.Shared.Infrastructure;

/// <summary>
/// Configuración de la localización de la aplicación.
/// </summary>
public static class LocalizationConfig {
    public static IServiceCollection AddAppLocalization(this IServiceCollection services) {
        // Los recursos se mantienen en la carpeta de Resources.
        services.AddLocalization(options => options.ResourcesPath = "Resources");

        // Middleware y selector leen las mismas opciones del contenedor.
        services.Configure<RequestLocalizationOptions>(opciones => {
            var culturas = new[] {
                new CultureInfo("es-ES"), 
                new CultureInfo("en-US"), 
                new CultureInfo("ko-KR")
            };

            opciones.DefaultRequestCulture = new RequestCulture("es-ES");
            opciones.SupportedCultures = culturas;
            opciones.SupportedUICultures = culturas;
            opciones.ApplyCurrentCultureToResponseHeaders = true;

            var proveedorQuery = new QueryStringRequestCultureProvider {
                QueryStringKey = "lang",
                UIQueryStringKey = "lang"
            };
            opciones.RequestCultureProviders = new List<IRequestCultureProvider> {
                proveedorQuery,
                new CookieRequestCultureProvider(),
                new AcceptLanguageHeaderRequestCultureProvider()
            };
        });

        return services;
    }

    public static IApplicationBuilder UseAppLocalization(this IApplicationBuilder app) {
        app.UseRequestLocalization();
        return app;
    }
}
