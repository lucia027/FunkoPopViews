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
    }

    [TearDown]
    public void TearDown()
    {
        _usuarios.Object.Dispose();
        _roles.Object.Dispose();
    }

    private UserSeeder Crear(string? correo = "admin@example.test", string? clave = "Admin123!") =>
        new(_usuarios.Object, _roles.Object,
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
                { ["Admin:Email"] = correo, ["Admin:Password"] = clave }).Build(), NullLogger<UserSeeder>.Instance);

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task SeedAsync_SinCorreo_NoConsultaRolesNiUsuarios(string? correo)
    {
        // Arrange
        var seeder = Crear(correo);
        // Act
        Func<Task> accion = () => seeder.SeedAsync();
        // Assert
        await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Admin:Email*");
        _roles.Verify(r => r.RoleExistsAsync(It.IsAny<string>()), Times.Never);
        _usuarios.Verify(u => u.FindByEmailAsync(It.IsAny<string>()), Times.Never);
        _usuarios.Verify(u => u.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task SeedAsync_ErrorCreandoRol_NoCreaAdministrador()
    {
        // Arrange
        var seeder = Crear();
        _roles.Setup(r => r.RoleExistsAsync("ADMIN")).ReturnsAsync(false);
        _roles.Setup(r => r.CreateAsync(It.IsAny<IdentityRole<Guid>>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Rol rechazado" }));
        // Act
        Func<Task> accion = () => seeder.SeedAsync();
        // Assert
        await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage("*roles de Identity*");
        _roles.Verify(r => r.RoleExistsAsync("ADMIN"), Times.Once);
        _roles.Verify(r => r.RoleExistsAsync("USER"), Times.Never);
        _roles.Verify(r => r.CreateAsync(It.Is<IdentityRole<Guid>>(r => r.Name == "ADMIN")), Times.Once);
        _usuarios.Verify(u => u.FindByEmailAsync(It.IsAny<string>()), Times.Never);
        _usuarios.Verify(u => u.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task SeedAsync_AdministradorNuevoSinClave_NoCreaUsuario(string? clave)
    {
        // Arrange
        var seeder = Crear(clave: clave);
        _roles.Setup(r => r.RoleExistsAsync(It.IsAny<string>())).ReturnsAsync(true);
        _usuarios.Setup(u => u.FindByEmailAsync("admin@example.test")).ReturnsAsync((AppUser?)null);
        // Act
        Func<Task> accion = () => seeder.SeedAsync();
        // Assert
        await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Admin:Password*");
        _roles.Verify(r => r.RoleExistsAsync("ADMIN"), Times.Once);
        _roles.Verify(r => r.RoleExistsAsync("USER"), Times.Once);
        _roles.Verify(r => r.CreateAsync(It.IsAny<IdentityRole<Guid>>()), Times.Never);
        _usuarios.Verify(u => u.FindByEmailAsync("admin@example.test"), Times.Once);
        _usuarios.Verify(u => u.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
        _usuarios.Verify(u => u.AddToRoleAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task SeedAsync_CreateRechazado_NoAsignaRoles()
    {
        // Arrange
        var seeder = Crear();
        _roles.Setup(r => r.RoleExistsAsync(It.IsAny<string>())).ReturnsAsync(true);
        _usuarios.Setup(u => u.CreateAsync(It.IsAny<AppUser>(), "Admin123!"))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Usuario rechazado" }));
        // Act
        Func<Task> accion = () => seeder.SeedAsync();
        // Assert
        await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage("*crear el administrador inicial*");
        _roles.Verify(r => r.RoleExistsAsync("ADMIN"), Times.Once);
        _roles.Verify(r => r.RoleExistsAsync("USER"), Times.Once);
        _usuarios.Verify(u => u.FindByEmailAsync("admin@example.test"), Times.Once);
        _usuarios.Verify(u => u.CreateAsync(It.Is<AppUser>(u => u.Email == "admin@example.test"
            && u.UserName == u.Email && u.Nombre == "Admin" && u.Apellidos == "Sistema"), "Admin123!"), Times.Once);
        _usuarios.Verify(u => u.IsInRoleAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
        _usuarios.Verify(u => u.AddToRoleAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
    }

    [TestCase(true, true)]
    [TestCase(false, true)]
    [TestCase(false, false)]
    public async Task SeedAsync_UsuarioExistente_CompletaRolSoloSiFalta(bool tieneRol, bool asignacionCorrecta)
    {
        // Arrange
        var usuario = new AppUser { Email = "admin@example.test" };
        var seeder = Crear(clave: null);
        _roles.Setup(r => r.RoleExistsAsync(It.IsAny<string>())).ReturnsAsync(true);
        _usuarios.Setup(u => u.FindByEmailAsync(usuario.Email)).ReturnsAsync(usuario);
        _usuarios.Setup(u => u.IsInRoleAsync(usuario, "ADMIN")).ReturnsAsync(tieneRol);
        _usuarios.Setup(u => u.AddToRoleAsync(usuario, "ADMIN")).ReturnsAsync(asignacionCorrecta
            ? IdentityResult.Success : IdentityResult.Failed(new IdentityError { Description = "Asignación rechazada" }));
        // Act
        Func<Task> accion = () => seeder.SeedAsync();
        // Assert
        if (tieneRol || asignacionCorrecta) await accion.Should().NotThrowAsync();
        else await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage("*asignar el rol*");
        _roles.Verify(r => r.RoleExistsAsync("ADMIN"), Times.Once);
        _roles.Verify(r => r.RoleExistsAsync("USER"), Times.Once);
        _roles.Verify(r => r.CreateAsync(It.IsAny<IdentityRole<Guid>>()), Times.Never);
        _usuarios.Verify(u => u.FindByEmailAsync(usuario.Email), Times.Once);
        _usuarios.Verify(u => u.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
        _usuarios.Verify(u => u.IsInRoleAsync(usuario, "ADMIN"), Times.Once);
        _usuarios.Verify(u => u.AddToRoleAsync(usuario, "ADMIN"), tieneRol ? Times.Never() : Times.Once());
    }

    [Test]
    public async Task SeedAsync_BaseVacia_CreaAmbosRolesYAdministrador()
    {
        // Arrange
        var seeder = Crear();
        _roles.Setup(r => r.RoleExistsAsync(It.IsAny<string>())).ReturnsAsync(false);
        _roles.Setup(r => r.CreateAsync(It.IsAny<IdentityRole<Guid>>())).ReturnsAsync(IdentityResult.Success);
        _usuarios.Setup(u => u.CreateAsync(It.IsAny<AppUser>(), "Admin123!")).ReturnsAsync(IdentityResult.Success);
        _usuarios.Setup(u => u.AddToRoleAsync(It.IsAny<AppUser>(), "ADMIN")).ReturnsAsync(IdentityResult.Success);
        // Act
        await seeder.SeedAsync();
        // Assert
        _roles.Verify(r => r.RoleExistsAsync("ADMIN"), Times.Once);
        _roles.Verify(r => r.RoleExistsAsync("USER"), Times.Once);
        _roles.Verify(r => r.CreateAsync(It.Is<IdentityRole<Guid>>(r => r.Name == "ADMIN")), Times.Once);
        _roles.Verify(r => r.CreateAsync(It.Is<IdentityRole<Guid>>(r => r.Name == "USER")), Times.Once);
        _usuarios.Verify(u => u.FindByEmailAsync("admin@example.test"), Times.Once);
        _usuarios.Verify(u => u.CreateAsync(It.Is<AppUser>(u => u.Email == "admin@example.test"), "Admin123!"), Times.Once);
        _usuarios.Verify(u => u.IsInRoleAsync(It.Is<AppUser>(u => u.Email == "admin@example.test"), "ADMIN"), Times.Once);
        _usuarios.Verify(u => u.AddToRoleAsync(It.Is<AppUser>(u => u.Email == "admin@example.test"), "ADMIN"), Times.Once);
    }
}
