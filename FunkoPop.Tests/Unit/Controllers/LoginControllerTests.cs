using System.Security.Claims;
using FluentAssertions;
using FunkoPop.Mvc.Controllers;
using FunkoPop.Mvc.Models;
using FunkoPop.Shared.Domain;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using IdentitySignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace FunkoPop.Tests.Unit.Controllers;

[TestFixture]
[Category("Unit")]
public class LoginControllerTests
{
    private Mock<UserManager<AppUser>> _usuarios = null!;
    private Mock<SignInManager<AppUser>> _accesos = null!;
    private LoginController _controlador = null!;

    [SetUp]
    public void SetUp()
    {
        // Mismos constructores de mocks que CuentaControllerTests de 06-ProductosIdentity.
        _usuarios = new Mock<UserManager<AppUser>>(
            Mock.Of<IUserStore<AppUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);
        _accesos = new Mock<SignInManager<AppUser>>(
            _usuarios.Object, new HttpContextAccessor(), Mock.Of<IUserClaimsPrincipalFactory<AppUser>>(),
            Options.Create(new IdentityOptions()), NullLogger<SignInManager<AppUser>>.Instance,
            Mock.Of<IAuthenticationSchemeProvider>(), Mock.Of<IUserConfirmation<AppUser>>());
        var http = new DefaultHttpContext();
        _controlador = new LoginController(_accesos.Object, _usuarios.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, Mock.Of<ITempDataProvider>())
        };
    }

    [TearDown]
    public void TearDown() => _controlador.Dispose();

    [TestCase("Index")]
    [TestCase("MiCuenta")]
    [TestCase("ChangePassword")]
    [TestCase("AccessDenied")]
    [TestCase("Login")]
    [TestCase("Registro")]
    public void Get_Accion_DevuelveVistaSinConsultarIdentity(string accion)
    {
        // Arrange
        var controlador = _controlador;
        // Act
        var resultado = accion switch
        {
            "Index" => controlador.Index(),
            "MiCuenta" => controlador.MiCuenta(),
            "ChangePassword" => controlador.ChangePassword(),
            "AccessDenied" => controlador.AccessDenied(),
            "Login" => controlador.Login(),
            _ => controlador.Registro()
        };
        // Assert
        var vista = resultado.Should().BeOfType<ViewResult>().Subject;
        if (accion == "Login") vista.Model.Should().BeOfType<LoginInput>();
        if (accion == "Registro") vista.Model.Should().BeOfType<RegistroInput>();
        _usuarios.Verify(u => u.GetUserAsync(It.IsAny<ClaimsPrincipal>()), Times.Never);
        _accesos.Verify(s => s.PasswordSignInAsync(It.IsAny<string>(), It.IsAny<string>(), false, false), Times.Never);
    }

    [Test]
    public async Task Login_ModeloInvalido_NoConsultaCredenciales()
    {
        // Arrange
        var input = new LoginInput();
        _controlador.ModelState.AddModelError("Email", "Obligatorio");
        // Act
        var resultado = await _controlador.Login(input);
        // Assert
        resultado.Should().BeOfType<ViewResult>().Which.Model.Should().BeSameAs(input);
        _accesos.Verify(s => s.PasswordSignInAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Login_Credenciales_RedirigeODevuelveErrorGenerico(bool exito)
    {
        // Arrange
        var input = new LoginInput { Email = "ana@example.test", Password = "Clave123!" };
        _accesos.Setup(s => s.PasswordSignInAsync(input.Email, input.Password, false, false))
            .ReturnsAsync(exito ? IdentitySignInResult.Success : IdentitySignInResult.Failed);
        // Act
        var resultado = await _controlador.Login(input);
        // Assert
        if (exito)
        {
            var redireccion = resultado.Should().BeOfType<RedirectToActionResult>().Subject;
            redireccion.ActionName.Should().Be("Index");
            redireccion.ControllerName.Should().Be("Funkos");
        }
        else
        {
            resultado.Should().BeOfType<ViewResult>().Which.Model.Should().BeSameAs(input);
            _controlador.ModelState[string.Empty]!.Errors.Should().ContainSingle()
                .Which.ErrorMessage.Should().Be("El correo o la clave no son correctos");
        }
        _accesos.Verify(s => s.PasswordSignInAsync(input.Email, input.Password, false, false), Times.Once);
    }

    private static RegistroInput RegistroValido() => new()
    {
        Nombre = "Ana", Apellidos = "Prueba", Email = "ana@example.test",
        Password = "Clave123!", ConfirmPassword = "Clave123!"
    };

    [Test]
    public async Task Registro_ModeloInvalido_NoCreaUsuarioNiIniciaSesion()
    {
        // Arrange
        var input = RegistroValido();
        _controlador.ModelState.AddModelError("Email", "Correo inválido");
        // Act
        var resultado = await _controlador.Registro(input);
        // Assert
        resultado.Should().BeOfType<ViewResult>().Which.Model.Should().BeSameAs(input);
        _usuarios.Verify(u => u.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
        _usuarios.Verify(u => u.AddToRoleAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
        _accesos.Verify(s => s.SignInAsync(It.IsAny<AppUser>(), false, null), Times.Never);
    }

    [TestCase("creacion")]
    [TestCase("rol")]
    [TestCase("exito")]
    public async Task Registro_ResultadoDeIdentity_RespetaErroresYOrdenDeEfectos(string escenario)
    {
        // Arrange
        var input = RegistroValido();
        var fallo = IdentityResult.Failed(new IdentityError { Description = "Error uno" }, new IdentityError { Description = "Error dos" });
        _usuarios.Setup(u => u.CreateAsync(It.IsAny<AppUser>(), input.Password))
            .ReturnsAsync(escenario == "creacion" ? fallo : IdentityResult.Success);
        _usuarios.Setup(u => u.AddToRoleAsync(It.IsAny<AppUser>(), "USER"))
            .ReturnsAsync(escenario == "rol" ? fallo : IdentityResult.Success);
        _accesos.Setup(s => s.SignInAsync(It.IsAny<AppUser>(), false, null)).Returns(Task.CompletedTask);
        // Act
        var resultado = await _controlador.Registro(input);
        // Assert
        if (escenario == "exito")
        {
            var redireccion = resultado.Should().BeOfType<RedirectToActionResult>().Subject;
            redireccion.ActionName.Should().Be("Index");
            redireccion.ControllerName.Should().Be("Funkos");
        }
        else
        {
            resultado.Should().BeOfType<ViewResult>().Which.Model.Should().BeSameAs(input);
            _controlador.ModelState[string.Empty]!.Errors.Select(e => e.ErrorMessage)
                .Should().Equal("Error uno", "Error dos");
        }
        _usuarios.Verify(u => u.CreateAsync(It.Is<AppUser>(a => a.Email == input.Email && a.UserName == input.Email
            && a.Nombre == input.Nombre && a.Apellidos == input.Apellidos), input.Password), Times.Once);
        _usuarios.Verify(u => u.AddToRoleAsync(It.Is<AppUser>(a => a.Email == input.Email), "USER"),
            escenario == "creacion" ? Times.Never() : Times.Once());
        _accesos.Verify(s => s.SignInAsync(It.Is<AppUser>(a => a.Email == input.Email), false, null),
            escenario == "exito" ? Times.Once() : Times.Never());
    }

    [Test]
    public async Task Salir_CierraSesion_RedirigeAIndex()
    {
        // Arrange
        _accesos.Setup(s => s.SignOutAsync()).Returns(Task.CompletedTask);
        // Act
        var resultado = await _controlador.Salir();
        // Assert
        resultado.Should().BeOfType<RedirectToActionResult>().Which.ActionName.Should().Be("Index");
        _accesos.Verify(s => s.SignOutAsync(), Times.Once);
    }

    [Test]
    public async Task ChangePassword_UsuarioAusente_RedirigeALoginSinCambiarClave()
    {
        // Arrange
        _usuarios.Setup(u => u.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync((AppUser?)null);
        // Act
        var resultado = await _controlador.ChangePassword("actual", "Nueva123!", "Nueva123!");
        // Assert
        resultado.Should().BeOfType<RedirectToActionResult>().Which.ActionName.Should().Be("Login");
        _usuarios.Verify(u => u.GetUserAsync(_controlador.User), Times.Once);
        _usuarios.Verify(u => u.ChangePasswordAsync(It.IsAny<AppUser>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [TestCase("", "Nueva123!", "Nueva123!", "Todos los campos son obligatorios")]
    [TestCase("   ", "Nueva123!", "Nueva123!", "Todos los campos son obligatorios")]
    [TestCase("actual", "", "", "Todos los campos son obligatorios")]
    [TestCase("actual", "Nueva123!", "otra", "Las contraseñas no coinciden")]
    [TestCase("actual", "Corta1!", "Corta1!", "La contraseña debe tener al menos 8 caracteres")]
    public async Task ChangePassword_DatosInvalidos_NoModificaLaClave(string actual, string nueva, string confirmar, string mensaje)
    {
        // Arrange
        var usuario = new AppUser();
        _usuarios.Setup(u => u.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(usuario);
        // Act
        var resultado = await _controlador.ChangePassword(actual, nueva, confirmar);
        // Assert
        resultado.Should().BeOfType<ViewResult>();
        _controlador.TempData["Error"].Should().Be(mensaje);
        _controlador.TempData.ContainsKey("Success").Should().BeFalse();
        _usuarios.Verify(u => u.GetUserAsync(_controlador.User), Times.Once);
        _usuarios.Verify(u => u.ChangePasswordAsync(It.IsAny<AppUser>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ChangePassword_DatosValidos_ProcesaElResultadoDeIdentity(bool exito)
    {
        // Arrange
        var usuario = new AppUser();
        _usuarios.Setup(u => u.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(usuario);
        _usuarios.Setup(u => u.ChangePasswordAsync(usuario, "Actual123!", "Nueva123!"))
            .ReturnsAsync(exito ? IdentityResult.Success : IdentityResult.Failed(
                new IdentityError { Description = "Clave incorrecta" }, new IdentityError { Description = "Rechazada" }));
        // Act
        var resultado = await _controlador.ChangePassword("Actual123!", "Nueva123!", "Nueva123!");
        // Assert
        if (exito)
        {
            resultado.Should().BeOfType<RedirectToActionResult>().Which.ActionName.Should().Be("MiCuenta");
            _controlador.TempData["Success"].Should().Be("Contraseña cambiada correctamente");
        }
        else
        {
            resultado.Should().BeOfType<ViewResult>();
            _controlador.TempData["Error"].Should().Be("Error al cambiar la contraseña: Clave incorrecta, Rechazada");
        }
        _usuarios.Verify(u => u.GetUserAsync(_controlador.User), Times.Once);
        _usuarios.Verify(u => u.ChangePasswordAsync(usuario, "Actual123!", "Nueva123!"), Times.Once);
    }
}
