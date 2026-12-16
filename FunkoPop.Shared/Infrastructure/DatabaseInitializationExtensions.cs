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
            Log.Information("Entorno: Development - Ejecutando seeders...");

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
            await context.Database.MigrateAsync();

            var userSeeder = scope.ServiceProvider.GetRequiredService<UserSeeder>();
            await userSeeder.SeedAsync();
            Log.Information("[EF Core] Sembrado de usuarios realizado");

            var efSeeder = scope.ServiceProvider.GetRequiredService<EfcSeeder>();
            await efSeeder.SeedAsync();

            Log.Information("[EF Core] Sembrado de funkos y categorias realizado");
        }
        
        else if (env.IsProduction())
        {
            Log.Information("Entorno: Production");
            
            Log.Information("Aplicando migraciones de PostgreSQL...");
            var potgresDb = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await potgresDb.Database.MigrateAsync();
            
            if (await potgresDb.Funkos.IgnoreQueryFilters().AnyAsync() || await potgresDb.Categorias.IgnoreQueryFilters().AnyAsync()) {
                var mongoContext = scope.ServiceProvider.GetRequiredService<DbContextMongo>();
            
                if (await mongoContext.Proveedores.Find(_ => true).AnyAsync()) {
                    Log.Information("Tanto la base de datos de mongo como postgres contienen datos. No se aplica el sembrado.");
                    return;
                }
                Log.Information("La base de datos de postgres tiene datos pero la de mongo no. Sembrando la base de datos de monggo.");
                var seed = scope.ServiceProvider.GetRequiredService<MongoSeeder>();
                await seed.SeedAsync();
                Log.Information("Production: Se han cargado los datos de prooveedores");
                return;
            }

            var userSeeder = scope.ServiceProvider.GetRequiredService<UserSeeder>();
            await userSeeder.SeedAsync();
            Log.Information("Production: Se han cargado los datos de usuarios");
            
            var mongoSeeder = scope.ServiceProvider.GetRequiredService<MongoSeeder>();
            await mongoSeeder.SeedAsync();
            Log.Information("Production: Se han cargado los datos de prooveedores");

            var efSeeder = scope.ServiceProvider.GetRequiredService<EfcSeeder>();
            await efSeeder.SeedAsync();
            Log.Information("Production: Se han cargado los datos de categorias y funkos");
        }
        else
        {
            Log.Information("Arranque sin sembrado");
        }
        
    }
}
