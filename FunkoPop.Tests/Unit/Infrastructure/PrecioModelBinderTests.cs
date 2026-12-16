using System.Globalization;
using FluentAssertions;
using FunkoPop.Shared.Utils;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Primitives;
using Moq;
using NUnit.Framework;

namespace FunkoPop.Tests.Unit.Infrastructure;

[TestFixture]
[Category("Unit")]
public class PrecioModelBinderTests
{
    [TestCase("16,95", "16.95", "en-US")]
    [TestCase("16.95", "16.95", "en-US")]
    [TestCase("16,95", "16.95", "es-ES")]
    [TestCase("16.95", "16.95", "es-ES")]
    [TestCase("11,22", "11.22", "ko-KR")]
    [TestCase("11.2", "11.2", "ko-KR")]
    [TestCase("25", "25", "en-US")]
    [TestCase(" 19,99 ", "19.99", "en-US")]
    public async Task Binder_PuntoOComa_InterpretaElPrecioSinDependerDelIdioma(string texto, string esperado, string cultura)
    {
        // Arrange
        using var _ = CulturaActual(cultura);
        var contexto = CrearContexto(texto);
        // Act
        await new PrecioModelBinder().BindModelAsync(contexto);
        // Assert
        contexto.Result.IsModelSet.Should().BeTrue();
        contexto.Result.Model.Should().Be(decimal.Parse(esperado, CultureInfo.InvariantCulture));
        contexto.ModelState.ErrorCount.Should().Be(0);
    }

    [TestCase("1.234")]
    [TestCase("1.234,56")]
    [TestCase("1,234.56")]
    [TestCase("16,955")]
    [TestCase("1,2,3")]
    [TestCase("-5")]
    [TestCase("abc")]
    public async Task Binder_FormatoNoAdmitido_AnadeErrorDeModelo(string texto)
    {
        // Arrange
        var contexto = CrearContexto(texto);
        // Act
        await new PrecioModelBinder().BindModelAsync(contexto);
        // Assert
        contexto.Result.IsModelSet.Should().BeFalse();
        contexto.ModelState.ErrorCount.Should().BeGreaterThan(0);
    }

    [Test]
    public async Task Binder_ValorVacio_NoAsignaModelo()
    {
        // Arrange
        var contexto = CrearContexto("");
        // Act
        await new PrecioModelBinder().BindModelAsync(contexto);
        // Assert
        contexto.Result.IsModelSet.Should().BeFalse();
    }

    private static DefaultModelBindingContext CrearContexto(string texto)
    {
        var proveedor = new Mock<IValueProvider>();
        proveedor.Setup(p => p.GetValue("Funko.Precio"))
            .Returns(new ValueProviderResult(new StringValues(texto), CultureInfo.CurrentCulture));

        return new DefaultModelBindingContext
        {
            ModelName = "Funko.Precio",
            ModelState = new ModelStateDictionary(),
            ValueProvider = proveedor.Object
        };
    }

    private static IDisposable CulturaActual(string nombre)
    {
        var anterior = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(nombre);
        return new Restaurar(anterior);
    }

    private sealed class Restaurar(CultureInfo anterior) : IDisposable
    {
        public void Dispose() => CultureInfo.CurrentCulture = anterior;
    }
}
