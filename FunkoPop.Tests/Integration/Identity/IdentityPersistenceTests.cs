using FluentAssertions;
using FunkoPop.Shared.Data;
using FunkoPop.Shared.Data.Seed.Efc;
using FunkoPop.Shared.Domain;
using FunkoPop.Shared.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using Testcontainers.PostgreSql;

namespace FunkoPop.Tests.Integration.Identity;

// Ciclo de vida de 11-ProductosEFCore; se adapta a las migraciones y a Identity reales de esta web.
[TestFixture]
[Category("Integration")]
[NonParallelizable]
public class IdentityPersistenceTests
{
    private PostgreSqlContainer _postgres = null!;
    private ServiceProvider _proveedor = null!;
    private IServiceScope _scope = null!;
    // El scope es el propietario: libera el contexto y los gestores de Identity.
    private AppDbContext Db => _scope.ServiceProvider.GetRequiredService<AppDbContext>();
    private UserManager<AppUser> _usuarios => _scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
    private RoleManager<IdentityRole<Guid>> _roles => _scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder().WithImage("postgres:17-alpine")
            .WithDatabase("identity_tests").WithUsername("test").WithPassword("test").Build();
        await _postgres.StartAsync();
    }

    [SetUp]
    public async Task SetUp()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddDbContext<AppDbContext>(o => o.UseNpgsql(_postgres.GetConnectionString()));
        servicios.AddIdentityConfiguration(new ConfigurationBuilder().Build(), builder.Environment);
        _proveedor = servicios.BuildServiceProvider();
        _scope = _proveedor.CreateScope();
        await Db.Database.MigrateAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        try
        {
            if (_scope is not null) await Db.Database.EnsureDeletedAsync();
        }
        finally
        {
            _scope?.Dispose();
            if (_proveedor is not null) await _proveedor.DisposeAsync();
        }
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (_postgres is not null) await _postgres.DisposeAsync();
    }

    private static AppUser Usuario(string correo = "ana@example.test") => new()
        { UserName = correo, Email = correo, Nombre = "Ana", Apellidos = "Prueba" };

    private AppDbContext NuevoContexto() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(_postgres.GetConnectionString()).Options);

    [Test]
    public async Task CreateAsync_UsuarioValido_PersistePerfilYHashEnPostgres()
    {
        // Arrange
        var usuario = Usuario();
        // Act
        var resultado = await _usuarios.CreateAsync(usuario, "Clave123!");
        // Assert
        resultado.Succeeded.Should().BeTrue();
        await using var lectura = NuevoContexto();
        var guardado = await lectura.Users.AsNoTracking().SingleAsync();
        guardado.Id.Should().Be(usuario.Id);
        guardado.Nombre.Should().Be("Ana");
        guardado.Apellidos.Should().Be("Prueba");
        guardado.NormalizedEmail.Should().Be("ANA@EXAMPLE.TEST");
        guardado.PasswordHash.Should().NotBeNullOrEmpty().And.NotBe("Clave123!");
        (await lectura.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
    }

    [TestCase("corta", "PasswordTooShort")]
    [TestCase("Claveabc!", "PasswordRequiresDigit")]
    [TestCase("clave123!", "PasswordRequiresUpper")]
    [TestCase("CLAVE123!", "PasswordRequiresLower")]
    [TestCase("Clave1234", "PasswordRequiresNonAlphanumeric")]
    public async Task CreateAsync_ClaveInvalida_NoPersisteUsuario(string clave, string codigo)
    {
        // Arrange
        var usuario = Usuario();
        // Act
        var resultado = await _usuarios.CreateAsync(usuario, clave);
        // Assert
        resultado.Succeeded.Should().BeFalse();
        resultado.Errors.Should().Contain(e => e.Code == codigo);
        await using var lectura = NuevoContexto();
        (await lectura.Users.AnyAsync()).Should().BeFalse();
    }

    [Test]
    public async Task CreateAsync_CorreoDuplicadoConOtroNombre_RechazaSinCrearOtraCuenta()
    {
        // Arrange
        (await _usuarios.CreateAsync(Usuario(), "Clave123!")).Succeeded.Should().BeTrue();
        var duplicado = Usuario("ANA@example.test");
        duplicado.UserName = "otra-cuenta";
        // Act
        var resultado = await _usuarios.CreateAsync(duplicado, "Clave123!");
        // Assert
        resultado.Succeeded.Should().BeFalse();
        resultado.Errors.Should().Contain(e => e.Code == "DuplicateEmail");
        await using var lectura = NuevoContexto();
        (await lectura.Users.CountAsync()).Should().Be(1);
    }

    [TestCase("Clave123!", true)]
    [TestCase("Incorrecta123!", false)]
    public async Task CheckPasswordAsync_ClaveCorrectaOIncorrecta_CompruebaElHashPersistido(string clave, bool esperado)
    {
        // Arrange
        (await _usuarios.CreateAsync(Usuario(), "Clave123!")).Succeeded.Should().BeTrue();
        using var otraPeticion = _proveedor.CreateScope();
        var gestor = otraPeticion.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var usuario = await gestor.FindByEmailAsync("ana@example.test");
        // Act
        var resultado = await gestor.CheckPasswordAsync(usuario!, clave);
        // Assert
        resultado.Should().Be(esperado);
    }

    [TestCase("Clave123!", true)]
    [TestCase("Incorrecta123!", false)]
    public async Task ChangePasswordAsync_ClaveAnteriorValidaOInvalida_PersisteSoloElCambioValido(string anterior, bool esperado)
    {
        // Arrange
        var usuario = Usuario();
        (await _usuarios.CreateAsync(usuario, "Clave123!")).Succeeded.Should().BeTrue();
        // Act
        var resultado = await _usuarios.ChangePasswordAsync(usuario, anterior, "Nueva123!");
        // Assert
        resultado.Succeeded.Should().Be(esperado);
        using var otraPeticion = _proveedor.CreateScope();
        var gestor = otraPeticion.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var persistido = await gestor.FindByEmailAsync(usuario.Email!);
        (await gestor.CheckPasswordAsync(persistido!, "Nueva123!")).Should().Be(esperado);
        (await gestor.CheckPasswordAsync(persistido!, "Clave123!")).Should().Be(!esperado);
        if (!esperado) resultado.Errors.Should().Contain(e => e.Code == "PasswordMismatch");
    }

    [Test]
    public async Task AddToRoleAsync_RolUser_PersisteAsignacionEntrePeticiones()
    {
        // Arrange
        (await _roles.CreateAsync(new IdentityRole<Guid>("USER"))).Succeeded.Should().BeTrue();
        var usuario = Usuario();
        (await _usuarios.CreateAsync(usuario, "Clave123!")).Succeeded.Should().BeTrue();
        // Act
        var resultado = await _usuarios.AddToRoleAsync(usuario, "USER");
        // Assert
        resultado.Succeeded.Should().BeTrue();
        using var otraPeticion = _proveedor.CreateScope();
        var gestor = otraPeticion.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var persistido = await gestor.FindByIdAsync(usuario.Id.ToString());
        (await gestor.GetRolesAsync(persistido!)).Should().Equal("USER");
        await using var lectura = NuevoContexto();
        (await lectura.UserRoles.CountAsync()).Should().Be(1);
    }

    private UserSeeder Sembrador(string? correo = "admin@example.test", string? clave = "Admin123!")
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["Admin:Email"] = correo, ["Admin:Password"] = clave }).Build();
        return new UserSeeder(_usuarios, _roles, config, NullLogger<UserSeeder>.Instance);
    }

    [Test]
    public async Task SeedAsync_DosEjecuciones_NoDuplicaRolesNiAdministrador()
    {
        // Arrange
        var seeder = Sembrador();
        await seeder.SeedAsync();
        // Act
        await seeder.SeedAsync();
        // Assert
        await using var lectura = NuevoContexto();
        (await lectura.Users.CountAsync()).Should().Be(1);
        (await lectura.Roles.Select(r => r.Name).ToListAsync()).Should().BeEquivalentTo("ADMIN", "USER");
        (await lectura.UserRoles.CountAsync()).Should().Be(1);
        var admin = await _usuarios.FindByEmailAsync("admin@example.test");
        (await _usuarios.IsInRoleAsync(admin!, "ADMIN")).Should().BeTrue();
    }

    [Test]
    public async Task SeedAsync_AdministradorExistenteSinRol_CompletaSinExigirClaveInicial()
    {
        // Arrange
        var admin = Usuario("admin@example.test");
        (await _usuarios.CreateAsync(admin, "Admin123!")).Succeeded.Should().BeTrue();
        var seeder = Sembrador(clave: null);
        // Act
        await seeder.SeedAsync();
        // Assert
        (await _usuarios.IsInRoleAsync(admin, "ADMIN")).Should().BeTrue();
        await using var lectura = NuevoContexto();
        (await lectura.Users.CountAsync()).Should().Be(1);
        (await lectura.Users.SingleAsync()).Id.Should().Be(admin.Id);
    }

    [TestCase(null, "Admin123!", "*Admin:Email*")]
    [TestCase("admin@example.test", null, "*Admin:Password*")]
    [TestCase("admin@example.test", "corta", "*administrador inicial*")]
    public async Task SeedAsync_ConfiguracionInvalida_NoCreaAdministrador(string? correo, string? clave, string mensaje)
    {
        // Arrange
        var seeder = Sembrador(correo, clave);
        // Act
        Func<Task> accion = () => seeder.SeedAsync();
        // Assert
        await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage(mensaje);
        await using var lectura = NuevoContexto();
        (await lectura.Users.AnyAsync()).Should().BeFalse();
    }
}
