using FunkoPop.Shared.Config;
using FunkoPop.Shared.Domain;
using FunkoPop.Shared.Models;
using FunkoPop.Shared.Repositories.Proveedor;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MongoDB.Bson;

namespace FunkoPop.Shared.Data.Seed.Efc;

/// <summary>
/// Clase encargada de sembrar categorías y Funkos en PostgreSQL,
/// utilizando los identificadores de los proveedores existentes en MongoDB.
/// </summary>
public class EfcSeeder(
    AppDbContext context,
    ILogger<EfcSeeder> logger,
    IProveedorRepository proveedorRepository,
    IOptions<StorageSettings> storageOptions)
{
    /// <summary>
    /// Construye la ruta relativa con la que la aplicación sirve una imagen de Funko.
    /// Se usan barras inclinadas para que la ruta funcione igual en Windows y en Linux.
    /// </summary>
    /// <param name="nombreArchivo">Nombre del archivo dentro de la carpeta de imágenes de Funkos.</param>
    /// <returns>Ruta relativa lista para guardar en la propiedad <c>Imagen</c>.</returns>
    private string RutaImagen(string nombreArchivo) =>
        $"{storageOptions.Value.UploadPath.TrimEnd('/', '\\')}/{storageOptions.Value.Folders["Funkos"]}/{nombreArchivo}";

    /// <summary>
    /// Ejecuta el sembrado inicial de categorías y Funkos,
    /// y actualiza la secuencia de identificadores de los Funkos en PostgreSQL.
    /// </summary>
    public async Task SeedAsync() {
        try {
            logger.LogInformation("Sembrando datos iniciales en PostgreSQL...");
            
            await SeedCategoriasAsync();
            await SeedFunkosAsync();

            await context.Database.ExecuteSqlRawAsync(
                "SELECT setval(pg_get_serial_sequence('\"Funkos\"', 'Id'), COALESCE(MAX(\"Id\"), 1)) FROM \"Funkos\";"
            );

            logger.LogInformation("Datos de PostgreSQL sembrados correctamente.");
        } catch (Exception ex) {
            logger.LogWarning(ex, "Error al sembrar datos en PostgreSQL");
            throw;
        }
    }

    /// <summary>
    /// Inserta las categorías iniciales que todavía no existen,
    /// conservando los identificadores generados por el contexto.
    /// </summary>
    private async Task SeedCategoriasAsync() {
        var categorias = new List<Categoria> {
            new("Marvel", false, DateTime.UtcNow, DateTime.UtcNow),
            new("Star Wars", false, DateTime.UtcNow, DateTime.UtcNow),
            new("Anime", false, DateTime.UtcNow, DateTime.UtcNow),
            new("Sanrio", false, DateTime.UtcNow, DateTime.UtcNow),
            new("Princesas", false, DateTime.UtcNow, DateTime.UtcNow),
            new("Terror", false, DateTime.UtcNow, DateTime.UtcNow)
        };

        var categoriasNuevas = new List<Categoria>();
        foreach (var categoria in categorias) {
            if (!await context.Categorias.IgnoreQueryFilters().AnyAsync(c => c.Nombre == categoria.Nombre))
                categoriasNuevas.Add(categoria);
        }

        await context.Categorias.AddRangeAsync(categoriasNuevas);
        await context.SaveChangesAsync();
        logger.LogInformation("Insertadas {Count} categorías de ejemplo.", categoriasNuevas.Count);
    }

    /// <summary>
    /// Inserta los Funkos iniciales que todavía no existen, asociándolos con sus
    /// categorías y proveedores correspondientes. La mayoría usa una imagen propia;
    /// solo los tres Funkos originales conservan la imagen por defecto.
    /// </summary>
    private async Task SeedFunkosAsync() {
        var categorias = await context.Categorias
            .Where(c => !c.IsDeleted)
            .ToDictionaryAsync(c => c.Nombre, c => c);

        Categoria ObtenerCategoria(string nombre) =>
            categorias.TryGetValue(nombre, out var categoria)
                ? categoria
                : throw new InvalidOperationException(
                    $"Debe existir la categoría activa {nombre} antes de sembrar los Funkos.");

        var marvel = ObtenerCategoria("Marvel");
        var starWars = ObtenerCategoria("Star Wars");
        var anime = ObtenerCategoria("Anime");
        var sanrio = ObtenerCategoria("Sanrio");
        var princesas = ObtenerCategoria("Princesas");
        var terror = ObtenerCategoria("Terror");

        var proveedores = (await proveedorRepository.GetAll()).ToList();
        var proveedorFunkoCorp = proveedores.FirstOrDefault(p => p.Nombre == "Funko Corp" && !p.IsDeleted);
        var proveedorToyMaster = proveedores.FirstOrDefault(p => p.Nombre == "Toy Master" && !p.IsDeleted);
        var proveedorGeekToys = proveedores.FirstOrDefault(p => p.Nombre == "Geek Toys" && !p.IsDeleted);

        if (proveedorFunkoCorp == null || proveedorToyMaster == null || proveedorGeekToys == null)
            throw new InvalidOperationException(
                "Deben existir los proveedores activos Funko Corp, Toy Master y Geek Toys en MongoDB antes de sembrar los Funkos.");

        var ahora = DateTime.UtcNow;

        Funko Crear(string nombre, decimal precio, int stock, string imagen,
            Categoria categoria, ObjectId proveedor) =>
            new() {
                Id = 0,
                Nombre = nombre,
                Precio = precio,
                Stock = stock,
                Imagen = RutaImagen(imagen),
                CategoriaId = categoria.Id,
                Categoria = categoria,
                ProveedorId = proveedor,
                IsDeleted = false,
                CreatedAt = ahora,
                UpdatedAt = ahora
            };

        var funkos = new List<Funko> {
            Crear("Iron Man", 14.99m, 10, storageOptions.Value.DefaultImage,
                marvel, proveedorFunkoCorp.Id),
            Crear("Darth Vader", 16.50m, 5, storageOptions.Value.DefaultImage,
                starWars, proveedorToyMaster.Id),
            Crear("Goku Super Saiyan", 15.00m, 8, storageOptions.Value.DefaultImage,
                anime, proveedorGeekToys.Id),

            Crear("Hello Kitty", 14.99m, 12, "hello-kitty.png",
                sanrio, proveedorGeekToys.Id),
            Crear("My Melody", 13.99m, 9, "my-melody.png",
                sanrio, proveedorGeekToys.Id),
            Crear("Kuromi", 15.99m, 7, "kuromi.png",
                sanrio, proveedorGeekToys.Id),
            Crear("Cinnamoroll", 14.50m, 11, "cinnamoroll.png",
                sanrio, proveedorGeekToys.Id),
            Crear("Pompompurin", 13.50m, 8, "pompompurin.png",
                sanrio, proveedorGeekToys.Id),
            Crear("Badtz-Maru", 12.99m, 6, "badtz-maru.png",
                sanrio, proveedorGeekToys.Id),
            Crear("Gudetama", 13.99m, 10, "gudetama.png",
                sanrio, proveedorGeekToys.Id),

            Crear("Blancanieves", 17.99m, 6, "blancanieves.png",
                princesas, proveedorToyMaster.Id),
            Crear("Cenicienta", 18.50m, 5, "cenicienta.png",
                princesas, proveedorToyMaster.Id),
            Crear("Aurora", 19.99m, 4, "aurora.png",
                princesas, proveedorToyMaster.Id),
            Crear("Ariel", 18.99m, 7, "ariel.png",
                princesas, proveedorToyMaster.Id),
            Crear("Bella", 19.50m, 5, "bella.png",
                princesas, proveedorToyMaster.Id),
            Crear("Jazmín", 17.50m, 6, "jasmine.png",
                princesas, proveedorToyMaster.Id),

            Crear("Ghostface", 21.99m, 4, "ghostface.png",
                terror, proveedorFunkoCorp.Id),
            Crear("Chucky", 22.50m, 3, "chucky.png",
                terror, proveedorFunkoCorp.Id),
            Crear("Pennywise", 23.99m, 4, "pennywise.png",
                terror, proveedorFunkoCorp.Id),
            Crear("Jason Voorhees", 21.50m, 3, "jason-voorhees.png",
                terror, proveedorFunkoCorp.Id),
            Crear("Michael Myers", 20.99m, 5, "michael-myers.png",
                terror, proveedorFunkoCorp.Id),
            Crear("Leatherface", 20.50m, 3, "leatherface.png",
                terror, proveedorFunkoCorp.Id)
        };

        var nombresExistentes = (await context.Funkos.IgnoreQueryFilters()
            .Select(f => f.Nombre)
            .ToListAsync()).ToHashSet();

        var funkosNuevos = funkos.Where(f => !nombresExistentes.Contains(f.Nombre)).ToList();

        if (funkosNuevos.Count == 0) {
            logger.LogInformation("Los Funkos de ejemplo ya existen. Sembrado omitido.");
            return;
        }

        await context.Funkos.AddRangeAsync(funkosNuevos);
        await context.SaveChangesAsync();
        logger.LogInformation("Insertados {Count} funkos de ejemplo.", funkosNuevos.Count);
    }
}
