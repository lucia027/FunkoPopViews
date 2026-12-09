using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using FunkoPop.Mvc.Models;
using NUnit.Framework;

namespace FunkoPop.Tests.Unit.Models;

[TestFixture]
[Category("Unit")]
public class IdentityInputTests
{
    [TestCase("ana@example.test", "clave", true)]
    [TestCase("", "clave", false)]
    [TestCase("no-es-correo", "clave", false)]
    [TestCase("ana@example.test", "", false)]
    [TestCase("ana@example.test", "   ", false)]
    public void Login_Anotaciones_ValidanCorreoYClaveObligatorios(string correo, string clave, bool valido)
    {
        // Arrange
        var modelo = new LoginInput { Email = correo, Password = clave };
        var errores = new List<ValidationResult>();
        // Act
        var resultado = Validator.TryValidateObject(modelo, new ValidationContext(modelo), errores, true);
        // Assert
        resultado.Should().Be(valido);
        if (valido) errores.Should().BeEmpty();
        else errores.Should().ContainSingle().Which.MemberNames.Should().Contain(correo is "" or "no-es-correo" ? "Email" : "Password");
    }

    [TestCase("Nombre")]
    [TestCase("Apellidos")]
    [TestCase("Email")]
    [TestCase("Password")]
    [TestCase("ConfirmPassword")]
    public void Registro_CampoObligatorioVacio_IdentificaElCampo(string campo)
    {
        // Arrange
        var modelo = new RegistroInput { Nombre = "Ana", Apellidos = "Prueba", Email = "ana@example.test",
            Password = "Clave123!", ConfirmPassword = "Clave123!" };
        typeof(RegistroInput).GetProperty(campo)!.SetValue(modelo, "");
        var errores = new List<ValidationResult>();
        // Act
        var resultado = Validator.TryValidateObject(modelo, new ValidationContext(modelo), errores, true);
        // Assert
        resultado.Should().BeFalse();
        errores.SelectMany(e => e.MemberNames).Should().Contain(campo);
    }

    [TestCase(7, false)]
    [TestCase(8, true)]
    [TestCase(100, true)]
    [TestCase(101, false)]
    public void Registro_LongitudClave_RespetaLosLimitesDelFormulario(int longitud, bool valido)
    {
        // Arrange
        var clave = new string('a', longitud);
        var modelo = new RegistroInput { Nombre = "Ana", Apellidos = "Prueba", Email = "ana@example.test",
            Password = clave, ConfirmPassword = clave };
        var errores = new List<ValidationResult>();
        // Act
        var resultado = Validator.TryValidateObject(modelo, new ValidationContext(modelo), errores, true);
        // Assert
        resultado.Should().Be(valido);
        if (valido) errores.Should().BeEmpty();
        else errores.Should().ContainSingle().Which.MemberNames.Should().Contain("Password");
    }

    [Test]
    public void Registro_ConfirmacionDistinta_RechazaElFormulario()
    {
        // Arrange
        var modelo = new RegistroInput { Nombre = "Ana", Apellidos = "Prueba", Email = "ana@example.test",
            Password = "Clave123!", ConfirmPassword = "Otra123!" };
        var errores = new List<ValidationResult>();
        // Act
        var resultado = Validator.TryValidateObject(modelo, new ValidationContext(modelo), errores, true);
        // Assert
        resultado.Should().BeFalse();
        errores.Should().ContainSingle().Which.ErrorMessage.Should().Be("Las claves no coinciden");
    }
}
