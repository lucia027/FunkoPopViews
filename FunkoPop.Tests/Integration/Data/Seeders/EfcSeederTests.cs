using FluentAssertions;
using FunkoPop.Shared.Data;
using FunkoPop.Shared.Config;
using FunkoPop.Shared.Data.Seed.Efc;
using FunkoPop.Shared.Domain;
using FunkoPop.Shared.Models;
using FunkoPop.Shared.Repositories.Proveedor;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using Moq;
using NUnit.Framework;
using Testcontainers.PostgreSql;

namespace FunkoPop.Tests.Seeders;

[TestFixture]
[Category("Integration")]
[NonParallelizable]
public class EfcSeederTests
{
    private PostgreSqlContainer _container = null!;
    private AppDbContext _context = null!;
    private Mock<IProveedorRepository> _proveedorRepositoryMock = null!;
    private EfcSeeder _seeder = null!;
    private bool _databaseCreated;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _container = new PostgreSqlBuilder().WithImage("postgres:17-alpine")
            .WithDatabase("seeder_test").WithUsername("test").WithPassword("test").Build();
        await _container.StartAsync();
    }

    [SetUp]
    public async Task SetUp()
    {
        _databaseCreated = false;
        _context = null!;
        _context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_container.GetConnectionString()).Options);
        await _context.Database.MigrateAsync();
        _databaseCreated = true;
        _proveedorRepositoryMock = new Mock<IProveedorRepository>();
        var storageOptions = Options.Create(new StorageSettings
        {
            UploadPath = "uploads", DefaultImage = "DefaultImage.png",
            Folders = new Dictionary<string, string> { ["Funkos"] = "funkos" }
        });
        _seeder = new EfcSeeder(_context, NullLogger<EfcSeeder>.Instance, _proveedorRepositoryMock.Object, storageOptions);
    }

    [TearDown]
    public async Task TearDown()
    {
        if (_context is null) return;
        try
        {
            if (_databaseCreated) await _context.Database.EnsureDeletedAsync();
        }
        finally
        {
            await _context.DisposeAsync();
        }
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (_container is not null) await _container.DisposeAsync();
    }

    [Test]
    public async Task SeedAsync_BaseVacia_InsertaCategoriasYFunkosConSusRelaciones()
    {
        // Arrange
        var fecha = DateTime.UtcNow;
        var proveedores = new[]
        {
            new Proveedor(ObjectId.GenerateNewId(), "Funko Corp", false, fecha, fecha),
            new Proveedor(ObjectId.GenerateNewId(), "Toy Master", false, fecha, fecha),
            new Proveedor(ObjectId.GenerateNewId(), "Geek Toys", false, fecha, fecha)
        };
        _proveedorRepositoryMock.Setup(r => r.GetAll()).ReturnsAsync(proveedores);

        // Act
        await _seeder.SeedAsync();

        // Assert
        var categorias = await _context.Categorias.AsNoTracking().ToListAsync();
        var funkos = await _context.Funkos.AsNoTracking().Include(f => f.Categoria).OrderBy(f => f.Id).ToListAsync();
        categorias.Select(c => c.Nombre).Should().BeEquivalentTo(
            "Marvel", "Star Wars", "Anime", "Sanrio", "Princesas", "Terror");
        categorias.Should().OnlyContain(c => c.Id.Length == 11 && !c.IsDeleted);
        funkos.Select(f => f.Nombre).Should().Equal(
            "Iron Man", "Darth Vader", "Goku Super Saiyan",
            "Hello Kitty", "My Melody", "Kuromi", "Cinnamoroll", "Pompompurin", "Badtz-Maru", "Gudetama",
            "Blancanieves", "Cenicienta", "Aurora", "Ariel", "Bella", "Jazmín",
            "Ghostface", "Chucky", "Pennywise", "Jason Voorhees", "Michael Myers", "Leatherface");
        funkos.Select(f => f.Categoria!.Nombre).Should().Equal(
            "Marvel", "Star Wars", "Anime",
            "Sanrio", "Sanrio", "Sanrio", "Sanrio", "Sanrio", "Sanrio", "Sanrio",
            "Princesas", "Princesas", "Princesas", "Princesas", "Princesas", "Princesas",
            "Terror", "Terror", "Terror", "Terror", "Terror", "Terror");
        funkos.Select(f => f.ProveedorId).Distinct().Should().BeEquivalentTo(proveedores.Select(p => p.Id));
        funkos.Count(f => f.Imagen.EndsWith("DefaultImage.png")).Should().Be(3);
        funkos.Should().OnlyContain(f => f.Imagen.EndsWith(".png"));
        _proveedorRepositoryMock.Verify(r => r.GetAll(), Times.Once);
    }

    [Test]
    public async Task SeedAsync_EjecutadoDosVeces_NoDuplicaDatos()
    {
        // Arrange
        var fecha = DateTime.UtcNow;
        var proveedores = new[]
        {
            new Proveedor(ObjectId.GenerateNewId(), "Funko Corp", false, fecha, fecha),
            new Proveedor(ObjectId.GenerateNewId(), "Toy Master", false, fecha, fecha),
            new Proveedor(ObjectId.GenerateNewId(), "Geek Toys", false, fecha, fecha)
        };
        _proveedorRepositoryMock.Setup(r => r.GetAll()).ReturnsAsync(proveedores);
        await _seeder.SeedAsync();
        var idsIniciales = await _context.Categorias.Select(c => c.Id).OrderBy(id => id).ToListAsync();

        // Act
        await _seeder.SeedAsync();

        // Assert
        (await _context.Categorias.CountAsync()).Should().Be(6);
        (await _context.Funkos.CountAsync()).Should().Be(22);
        (await _context.Categorias.Select(c => c.Id).OrderBy(id => id).ToListAsync()).Should().Equal(idsIniciales);
        _proveedorRepositoryMock.Verify(r => r.GetAll(), Times.Exactly(2));
    }

    [TestCase("Funko Corp", false)]
    [TestCase("Toy Master", false)]
    [TestCase("Geek Toys", false)]
    [TestCase("Funko Corp", true)]
    [TestCase("Toy Master", true)]
    [TestCase("Geek Toys", true)]
    public async Task SeedAsync_ProveedorAusenteOEliminado_PropagaErrorSinInsertarFunkos(string nombre, bool eliminado)
    {
        // Arrange
        var fecha = DateTime.UtcNow;
        var proveedores = new[]
        {
            new Proveedor(ObjectId.GenerateNewId(), "Funko Corp", false, fecha, fecha),
            new Proveedor(ObjectId.GenerateNewId(), "Toy Master", false, fecha, fecha),
            new Proveedor(ObjectId.GenerateNewId(), "Geek Toys", false, fecha, fecha)
        }.Where(p => eliminado || p.Nombre != nombre)
            .Select(p => p with { IsDeleted = eliminado && p.Nombre == nombre }).ToArray();
        _proveedorRepositoryMock.Setup(r => r.GetAll()).ReturnsAsync(proveedores);

        // Act
        Func<Task> accion = () => _seeder.SeedAsync();

        // Assert
        await accion.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Deben existir los proveedores activos Funko Corp, Toy Master y Geek Toys en MongoDB antes de sembrar los Funkos.");
        (await _context.Categorias.CountAsync()).Should().Be(6);
        (await _context.Funkos.CountAsync()).Should().Be(0);
        _proveedorRepositoryMock.Verify(r => r.GetAll(), Times.Once);
    }

    [Test]
    public async Task SeedAsync_TrasSembrar_PermiteCrearFunkoSinColisionDeId()
    {
        // Arrange
        var fecha = DateTime.UtcNow;
        var proveedores = new[]
        {
            new Proveedor(ObjectId.GenerateNewId(), "Funko Corp", false, fecha, fecha),
            new Proveedor(ObjectId.GenerateNewId(), "Toy Master", false, fecha, fecha),
            new Proveedor(ObjectId.GenerateNewId(), "Geek Toys", false, fecha, fecha)
        };
        _proveedorRepositoryMock.Setup(r => r.GetAll()).ReturnsAsync(proveedores);
        await _seeder.SeedAsync();
        _context.ChangeTracker.Clear();
        var categoria = await _context.Categorias.SingleAsync(c => c.Nombre == "Marvel");
        var nuevo = new Funko(0, "Nuevo Funko", 20m, 2, "nueva.png", categoria.Id,
            categoria, proveedores[0].Id, false, fecha, fecha);

        // Act
        _context.Funkos.Add(nuevo);
        await _context.SaveChangesAsync();

        // Assert
        nuevo.Id.Should().BeGreaterThan(22);
        (await _context.Funkos.CountAsync()).Should().Be(23);
        (await _context.Funkos.AsNoTracking().SingleAsync(f => f.Id == nuevo.Id)).Nombre.Should().Be("Nuevo Funko");
        _proveedorRepositoryMock.Verify(r => r.GetAll(), Times.Once);
    }

    [TestCase("Marvel")]
    [TestCase("Star Wars")]
    [TestCase("Anime")]
    [TestCase("Sanrio")]
    [TestCase("Princesas")]
    [TestCase("Terror")]
    public async Task SeedAsync_CategoriaExistenteEliminada_PropagaErrorSinDuplicarlaNiCrearFunkos(string nombre)
    {
        // Arrange
        var fecha = DateTime.UtcNow;
        var categoria = new Categoria(nombre, true, fecha, fecha, "categoria01");
        _context.Categorias.Add(categoria);
        await _context.SaveChangesAsync();

        // Act
        Func<Task> accion = () => _seeder.SeedAsync();

        // Assert
        await accion.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"Debe existir la categoría activa {nombre} antes de sembrar los Funkos.");
        var persistida = await _context.Categorias.IgnoreQueryFilters().AsNoTracking().SingleAsync(c => c.Nombre == nombre);
        persistida.Id.Should().Be(categoria.Id);
        persistida.IsDeleted.Should().BeTrue();
        (await _context.Categorias.IgnoreQueryFilters().CountAsync()).Should().Be(6);
        (await _context.Categorias.CountAsync()).Should().Be(5);
        (await _context.Funkos.CountAsync()).Should().Be(0);
        _proveedorRepositoryMock.Verify(r => r.GetAll(), Times.Never);
    }

    [Test]
    public async Task SeedAsync_ErrorEnRepositorio_PropagaElErrorSinInsertarFunkos()
    {
        // Arrange
        var error = new InvalidOperationException("Sin conexión");
        _proveedorRepositoryMock.Setup(r => r.GetAll()).ThrowsAsync(error);

        // Act
        Func<Task> accion = () => _seeder.SeedAsync();

        // Assert
        (await accion.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Sin conexión")).Which.Should().BeSameAs(error);
        (await _context.Funkos.CountAsync()).Should().Be(0);
        _proveedorRepositoryMock.Verify(r => r.GetAll(), Times.Once);
    }
}
