using FunkoPop.Shared.Cache;
using FunkoPop.Shared.Data;
using FunkoPop.Shared.Services.Carrito;
using FunkoPop.Shared.Services.Categoria;
using FunkoPop.Shared.Services.Funko;
using FunkoPop.Shared.Services.Funko.Transactions;
using FunkoPop.Shared.Services.Proveedor;
using FunkoPop.Shared.Storage;
using Microsoft.Extensions.Options;
using Serilog;

namespace FunkoPop.Shared.Infrastructure;

/// <summary>
/// Configuración de servicios de negocio.
/// </summary>
public static class ServicesConfig {
    /// <summary>
    /// Registra todos los servicios de negocio en el contenedor de dependencias.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <returns>IServiceCollection para encadenar.</returns>
    public static IServiceCollection AddServices(this IServiceCollection services) {
        Log.Information("Registrando servicios...");

        services.AddScoped<ICarritoService, CarritoService>();
        services.AddScoped<IFunkoService, FunkoServices>();
        services.AddScoped<ICategoriaService, CategoriaService>();
        services.AddScoped<IProveedorService, ProveedorService>();
        services.AddScoped<FunkoTransactionsService>(sp => new FunkoTransactionsService(
            sp.GetRequiredService<AppDbContext>(),
            "funko:",
            sp.GetRequiredService<IOptions<CacheOptions>>(),
            sp.GetRequiredService<ICacheService>(),
            sp.GetRequiredService<IStorageService>(),
            sp.GetRequiredService<ILogger<FunkoTransactionsService>>()
        ));

        Log.Information("Servicios registrados correctamente.");
        return services;
    }
}
