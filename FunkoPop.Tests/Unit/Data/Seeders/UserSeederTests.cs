using FluentAssertions;
using FunkoPop.Shared.Data.Seed.Efc;
using FunkoPop.Shared.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;

namespace FunkoPop.Tests.Unit.Data.Seeders;

[TestFixture]
[Category("Unit")]
public class UserSeederTests
{
    private Mock<UserManager<AppUser>> _usuarios = null!;
    private Mock<RoleManager<IdentityRole<Guid>>> _roles = null!;

    [SetUp]
    public void SetUp()
    {
        _usuarios = new Mock<UserManager<AppUser>>(Mock.Of<IUserStore<AppUser>>(),
            null!, null!, null!, null!, null!, null!, null!, null!);
        _roles = new Mock<RoleManager<IdentityRole<Guid>>>(Mock.Of<IRoleStore<IdentityRole<Guid>>>(),
            null!, null!, null!, null!);

        _usuarios.Setup(u => u.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);
        _usuarios.Setup(u => u.AddToRoleAsync(It.IsAny<AppUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);
    }

    [TearDown]
    public void TearDown()
    {
        _usuarios.Object.Dispose();
        _roles.Object.Dispose();
    }

    private UserSeeder Crear(
        string? adminEmail = "admin@example.test",
        string? adminPassword = "Admin123!",
        string? userEmail = "user@example.test",
        string? userPassword = "User123!")
    {
        var datos = new Dictionary<string, string?>
        {
            ["Admin:Email"] = adminEmail,
            ["Admin:Password"] = adminPassword,
            ["User:Email"] = userEmail,
            ["User:Password"] = userPassword
        };

        return new UserSeeder(
            _usuarios.Object,
            _roles.Object,
            new ConfigurationBuilder().AddInMemoryCollection(datos).Build(),
            NullLogger<UserSeeder>.Instance);
    }

    //tets admin
    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task SeedAsync_AdminSinCorreo_LanzaErrorYNoCreaNada(string? correo)
    {
        var seeder = Crear(adminEmail: correo);

        Func<Task> accion = () => seeder.SeedAsync();

        await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Admin:Email*");
        _roles.Verify(r => r.RoleExistsAsync(It.IsAny<string>()), Times.Never);
        _usuarios.Verify(u => u.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task SeedAsync_ErrorCreandoRolAdmin_LanzaErrorYNoCreaAdmin()
    {
        var seeder = Crear();
        _roles.Setup(r => r.RoleExistsAsync("ADMIN")).ReturnsAsync(false);
        _roles.Setup(r => r.CreateAsync(It.Is<IdentityRole<Guid>>(r => r.Name == "ADMIN")))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Rol rechazado" }));

        Func<Task> accion = () => seeder.SeedAsync();

        await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage("*roles de Identity*");
        _roles.Verify(r => r.CreateAsync(It.Is<IdentityRole<Guid>>(r => r.Name == "ADMIN")), Times.Once);
        _usuarios.Verify(u => u.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task SeedAsync_AdminNuevoSinClave_LanzaErrorYNoCreaAdmin(string? clave)
    {
        var seeder = Crear(adminPassword: clave);
        _roles.Setup(r => r.RoleExistsAsync("ADMIN")).ReturnsAsync(true);
        _roles.Setup(r => r.RoleExistsAsync("USER")).ReturnsAsync(true);
        _usuarios.Setup(u => u.FindByEmailAsync("admin@example.test")).ReturnsAsync((AppUser?)null);

        Func<Task> accion = () => seeder.SeedAsync();

        await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Admin:Password*");
        _usuarios.Verify(u => u.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task SeedAsync_CreateAdminRechazado_LanzaErrorYNoAsignaRolAdmin()
    {
        var seeder = Crear();
        _roles.Setup(r => r.RoleExistsAsync("ADMIN")).ReturnsAsync(true);
        _roles.Setup(r => r.RoleExistsAsync("USER")).ReturnsAsync(true);
        _usuarios.Setup(u => u.FindByEmailAsync("admin@example.test")).ReturnsAsync((AppUser?)null);
        _usuarios.Setup(u => u.CreateAsync(It.Is<AppUser>(u => u.Email == "admin@example.test"), "Admin123!"))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Usuario rechazado" }));

        Func<Task> accion = () => seeder.SeedAsync();

        await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage("*crear el administrador inicial*");
        _usuarios.Verify(u => u.AddToRoleAsync(It.Is<AppUser>(u => u.Email == "admin@example.test"), "ADMIN"), Times.Never);
    }

    [TestCase(true, true)]
    [TestCase(false, true)]
    [TestCase(false, false)]
    public async Task SeedAsync_AdminExistente_AsignaRolAdminSoloSiFalta(bool tieneRol, bool asignacionCorrecta)
    {
        var admin = new AppUser { Email = "admin@example.test" };
        var user = new AppUser { Email = "user@example.test" };
        var seeder = Crear(adminPassword: null);

        _roles.Setup(r => r.RoleExistsAsync("ADMIN")).ReturnsAsync(true);
        _roles.Setup(r => r.RoleExistsAsync("USER")).ReturnsAsync(true);
        _usuarios.Setup(u => u.FindByEmailAsync("admin@example.test")).ReturnsAsync(admin);
        _usuarios.Setup(u => u.FindByEmailAsync("user@example.test")).ReturnsAsync(user);
        _usuarios.Setup(u => u.IsInRoleAsync(admin, "ADMIN")).ReturnsAsync(tieneRol);
        _usuarios.Setup(u => u.IsInRoleAsync(user, "USER")).ReturnsAsync(true);
        _usuarios.Setup(u => u.AddToRoleAsync(admin, "ADMIN")).ReturnsAsync(asignacionCorrecta
            ? IdentityResult.Success
            : IdentityResult.Failed(new IdentityError { Description = "Asignación rechazada" }));

        Func<Task> accion = () => seeder.SeedAsync();

        if (tieneRol || asignacionCorrecta) await accion.Should().NotThrowAsync();
        else await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage("*asignar el rol al administrador inicial*");

        _usuarios.Verify(u => u.IsInRoleAsync(admin, "ADMIN"), Times.Once);
        _usuarios.Verify(u => u.AddToRoleAsync(admin, "ADMIN"), tieneRol ? Times.Never() : Times.Once());
    }

   //tets user
    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task SeedAsync_UsuarioPruebasSinCorreo_LanzaError(string? correo)
    {
        var admin = new AppUser { Email = "admin@example.test" };
        var seeder = Crear(userEmail: correo);

        _roles.Setup(r => r.RoleExistsAsync("ADMIN")).ReturnsAsync(true);
        _roles.Setup(r => r.RoleExistsAsync("USER")).ReturnsAsync(true);
        _usuarios.Setup(u => u.FindByEmailAsync("admin@example.test")).ReturnsAsync(admin);
        _usuarios.Setup(u => u.IsInRoleAsync(admin, "ADMIN")).ReturnsAsync(true);

        Func<Task> accion = () => seeder.SeedAsync();

        await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage("*User:Email*");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task SeedAsync_UsuarioPruebasSinClave_LanzaError(string? clave)
    {
        var admin = new AppUser { Email = "admin@example.test" };
        var seeder = Crear(userPassword: clave);

        _roles.Setup(r => r.RoleExistsAsync("ADMIN")).ReturnsAsync(true);
        _roles.Setup(r => r.RoleExistsAsync("USER")).ReturnsAsync(true);
        _usuarios.Setup(u => u.FindByEmailAsync("admin@example.test")).ReturnsAsync(admin);
        _usuarios.Setup(u => u.IsInRoleAsync(admin, "ADMIN")).ReturnsAsync(true);

        Func<Task> accion = () => seeder.SeedAsync();

        await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage("*User:Password*");
    }

    [Test]
    public async Task SeedAsync_RolUserNoExiste_CreaRolUserYAsignaRol()
    {
        var admin = new AppUser { Email = "admin@example.test" };
        var seeder = Crear();

        _roles.Setup(r => r.RoleExistsAsync("ADMIN")).ReturnsAsync(true);
        _roles.Setup(r => r.RoleExistsAsync("USER")).ReturnsAsync(false);
        _roles.Setup(r => r.CreateAsync(It.Is<IdentityRole<Guid>>(r => r.Name == "USER")))
            .ReturnsAsync(IdentityResult.Success);
        _usuarios.Setup(u => u.FindByEmailAsync("admin@example.test")).ReturnsAsync(admin);
        _usuarios.Setup(u => u.FindByEmailAsync("user@example.test")).ReturnsAsync((AppUser?)null);
        _usuarios.Setup(u => u.IsInRoleAsync(admin, "ADMIN")).ReturnsAsync(true);
        _usuarios.Setup(u => u.IsInRoleAsync(It.Is<AppUser>(u => u.Email == "user@example.test"), "USER"))
            .ReturnsAsync(false);

        await seeder.SeedAsync();

        _roles.Verify(r => r.CreateAsync(It.Is<IdentityRole<Guid>>(r => r.Name == "USER")), Times.Once);
        _usuarios.Verify(u => u.CreateAsync(
            It.Is<AppUser>(u => u.Email == "user@example.test" && u.Nombre == "User" && u.Apellidos == "Pruebas"),
            "User123!"), Times.Once);
        _usuarios.Verify(u => u.AddToRoleAsync(
            It.Is<AppUser>(u => u.Email == "user@example.test"), "USER"), Times.Once);
    }

    [Test]
    public async Task SeedAsync_CreateUsuarioPruebasRechazado_LanzaErrorYNoAsignaRolUser()
    {
        var admin = new AppUser { Email = "admin@example.test" };
        var seeder = Crear();

        _roles.Setup(r => r.RoleExistsAsync("ADMIN")).ReturnsAsync(true);
        _roles.Setup(r => r.RoleExistsAsync("USER")).ReturnsAsync(true);
        _usuarios.Setup(u => u.FindByEmailAsync("admin@example.test")).ReturnsAsync(admin);
        _usuarios.Setup(u => u.FindByEmailAsync("user@example.test")).ReturnsAsync((AppUser?)null);
        _usuarios.Setup(u => u.IsInRoleAsync(admin, "ADMIN")).ReturnsAsync(true);
        _usuarios.Setup(u => u.CreateAsync(It.Is<AppUser>(u => u.Email == "user@example.test"), "User123!"))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Error usuario" }));

        Func<Task> accion = () => seeder.SeedAsync();

        await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage("*crear el usuario de pruebas*");
        _usuarios.Verify(u => u.AddToRoleAsync(It.Is<AppUser>(u => u.Email == "user@example.test"), "USER"), Times.Never);
    }
}
