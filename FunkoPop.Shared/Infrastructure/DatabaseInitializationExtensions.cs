using FunkoPop.Shared.Data;
using FunkoPop.Shared.Data.Seed.Efc;
using FunkoPop.Shared.Data.Seed.Mongo;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using Serilog;

namespace FunkoPop.Shared.Infrastructure;

/// <summary>
/// Reúne la preparación de las bases de datos y sus datos iniciales.
/// </summary>
public static class DatabaseInitializationExtensions {
    /// <summary>
    /// Elimina la base de datos de MongoDB y recrea la de PostgreSQL antes de sembrar
    /// proveedores, categorías y funkos en Development. En Production solo siembra
    /// cuando se solicita la carga inicial puntual, sin eliminar bases existentes.
    /// </summary>
    /// <param name="app">Aplicación de la que se resuelven los contextos y seeders.</param>
    /// <returns>Una tarea que finaliza cuando termina la inicialización.</returns>
    public static async Task InitializeDatabaseAsync(this WebApplication app) {
        using var scope = app.Services.CreateScope();
        var env = app.Services.GetRequiredService<IWebHostEnvironment>();
        
        if (env.IsDevelopment())
        {
            Log.Information("Entorno Development detectado - Ejecutando seeders...");

            // ---------- MongoDB (driver nativo) ----------
            Log.Information("Configurando MongoDB con driver nativo...");
            
            var mongoDatabase = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
            
            await mongoDatabase.Client.DropDatabaseAsync(mongoDatabase.DatabaseNamespace.DatabaseName);
            Log.Information("[MongoDB] Base de datos eliminada y lista para resembrar.");
            var mongoSeeder = scope.ServiceProvider.GetRequiredService<MongoSeeder>();
            
            await mongoSeeder.SeedAsync();
            
            Log.Information("[MongoDB] Sembrado de datos realizado");

            // ---------- PostgreSQL (EF Core) ----------    
            Log.Information("Configurando PostgreSQL con EF Core...");

            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            Log.Information("[EF Core] Eliminando y recreando la base de datos...");
            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();

            var userSeeder = scope.ServiceProvider.GetRequiredService<UserSeeder>();
            await userSeeder.SeedAsync();

            var efSeeder = scope.ServiceProvider.GetRequiredService<EfcSeeder>();
            await efSeeder.SeedAsync();

            Log.Information("[EF Core] Base de datos recreada con sembrado de datos");
        }
        else if (env.IsProduction() && app.Configuration.GetValue<bool>("Database:InitializeOnly"))
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await context.Database.MigrateAsync();
            await context.Database.MigrateAsync();

            // No completar semillas por nombre en un catálogo ya utilizado:
            // eso podría recuperar registros borrados o renombrados por las usuarias.
            if (await context.Funkos.IgnoreQueryFilters().AnyAsync()
                || await context.Categorias.IgnoreQueryFilters().AnyAsync()) {
                throw new InvalidOperationException(
                    "El catálogo ya contiene datos. Se cancela la carga inicial para conservarlos.");
            }

            var userSeeder = scope.ServiceProvider.GetRequiredService<UserSeeder>();
            await userSeeder.SeedAsync();

            app.Logger.LogInformation("Production: cargando proveedores y después categorías y Funkos.");
            var mongoSeeder = scope.ServiceProvider.GetRequiredService<MongoSeeder>();
            await mongoSeeder.SeedAsync();

            var efSeeder = scope.ServiceProvider.GetRequiredService<EfcSeeder>();
            await efSeeder.SeedAsync();
            app.Logger.LogInformation("Production: carga inicial de datos completada.");
        }
        else
        {
            app.Logger.LogInformation("Arranque sin sembrado. Se conservan las bases de datos existentes.");
        }
        
        
    }
}
