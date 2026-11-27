using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using FunkoPop.Shared.Dto.Funko;
using NUnit.Framework;

namespace FunkoPop.Tests.Dtos.Funko;

[TestFixture]
public class UpdateFunkoDtoTests
{
    [TestCase("Nombre")]
    [TestCase("Precio")]
    [TestCase("Stock")]
    [TestCase("Categoria")]
    [TestCase("Proveedor")]
    public void Validar_CampoInvalido_IdentificaPropiedad(string campo)
    {
        // Arrange
        var dto = new UpdateFunkoDto
        {
            Nombre = "Iron Man", Precio = 15m, Stock = 1,
            Categoria = "categoria01", Proveedor = "000000000000000000000001"
        };
        dto = campo switch
        {
            "Nombre" => dto with { Nombre = new string('A', 101) },
            "Precio" => dto with { Precio = 0 },
            "Stock" => dto with { Stock = -1 },
            "Categoria" => dto with { Categoria = "" },
            _ => dto with { Proveedor = "" }
        };
        var errores = new List<ValidationResult>();

        // Act
        var resultado = Validator.TryValidateObject(dto, new ValidationContext(dto), errores, true);

        // Assert
        resultado.Should().BeFalse();
        errores.Should().ContainSingle().Which.MemberNames.Should().Contain(campo);
    }

    [TestCase(int.MinValue, false)]
    [TestCase(-1, false)]
    [TestCase(0, true)]
    [TestCase(1, true)]
    [TestCase(int.MaxValue, true)]
    public void Validar_StockEnLimites_RespetaRango(int stock, bool valido)
    {
        // Arrange
        var dto = new UpdateFunkoDto
        {
            Nombre = "Iron Man", Precio = 15m, Stock = stock,
            Categoria = "categoria01", Proveedor = "000000000000000000000001"
        };
        var errores = new List<ValidationResult>();

        // Act
        var resultado = Validator.TryValidateObject(dto, new ValidationContext(dto), errores, true);

        // Assert
        resultado.Should().Be(valido);
        if (valido) errores.Should().BeEmpty();
        else errores.Should().ContainSingle().Which.MemberNames.Should().Contain(nameof(dto.Stock));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Validar_DatosValidosConImagenOpcional_PasaValidacion(bool conImagen)
    {
        // Arrange
        Microsoft.AspNetCore.Http.IFormFile? imagen = conImagen ? new Moq.Mock<Microsoft.AspNetCore.Http.IFormFile>().Object : null;
        var dto = new UpdateFunkoDto
        {
            Nombre = "Iron Man", Precio = 15m, Stock = 1, Imagen = imagen,
            Categoria = "categoria01", Proveedor = "000000000000000000000001"
        };
        var errores = new List<ValidationResult>();

        // Act
        var resultado = Validator.TryValidateObject(dto, new ValidationContext(dto), errores, true);

        // Assert
        resultado.Should().BeTrue();
        errores.Should().BeEmpty();
    }
}
