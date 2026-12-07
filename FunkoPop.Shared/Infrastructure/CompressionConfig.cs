using System.IO.Compression;
using Microsoft.AspNetCore.ResponseCompression;

namespace FunkoPop.Shared.Infrastructure;

/// <summary>
/// Configura y activa la compresión de respuestas HTTP con Gzip.
/// Reduce el tamaño del texto enviado sin modificar su contenido.
/// </summary>
public static class CompressionConfig {
    /// <summary>
    /// Registra el proveedor Gzip, habilita la compresión en HTTPS
    /// y establece el nivel Fastest para priorizar la rapidez de compresión.
    /// </summary>
    /// <param name="services">Colección de servicios de la aplicación.</param>
    /// <returns>La colección de servicios para encadenar la configuración.</returns>
    public static IServiceCollection AddResponseCompressionConfig(this IServiceCollection services) {
        services.AddResponseCompression(options => {
            options.Providers.Add<GzipCompressionProvider>();
            options.EnableForHttps = true;
        });
        services.Configure<GzipCompressionProviderOptions>(opciones => opciones.Level = CompressionLevel.Fastest);

        return services;
    }
    
    /// <summary>
    /// Incorpora el middleware de compresión al conducto HTTP.
    /// Debe colocarse antes de los componentes cuyas respuestas se quieren comprimir.
    /// La compresión se aplica si el cliente admite Gzip mediante Accept-Encoding.
    /// </summary>
    /// <param name="app">Aplicación cuyo conducto HTTP se configura.</param>
    /// <returns>La aplicación para encadenar la configuración del conducto.</returns>
    public static IApplicationBuilder UseResponseCompressionConfig(this IApplicationBuilder app) {
        app.UseResponseCompression();
        return app;
    }
}
