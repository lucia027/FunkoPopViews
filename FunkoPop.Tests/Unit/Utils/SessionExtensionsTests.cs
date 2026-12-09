using System.Text.Json;
using FluentAssertions;
using FunkoPop.Shared.Domain;
using FunkoPop.Shared.Utils;
using FunkoPop.Tests.TestDoubles;
using Microsoft.AspNetCore.Http;
using NUnit.Framework;

namespace FunkoPop.Tests.Unit.Utils;

[TestFixture]
[Category("Unit")]
public class SessionExtensionsTests
{
    [Test]
    public void SetJson_ListaCompleta_PermiteIdaYVueltaSinPerderDatos()
    {
        // Arrange
        var sesion = new FakeSession();
        var lineas = new List<CarritoItem> { new() { FunkoId = 4, Nombre = "Muñeco 日本", Precio = 12.50m, Cantidad = 3 } };
        // Act
        sesion.SetJson("carrito", lineas);
        // Assert
        sesion.GetJson<List<CarritoItem>>("carrito").Should().BeEquivalentTo(lineas);
        sesion.GetString("carrito").Should().NotBeNullOrEmpty();
    }

    [Test]
    public void GetJson_ClaveAusente_DevuelveDefault()
    {
        // Arrange
        var sesion = new FakeSession();
        // Act
        var resultado = sesion.GetJson<List<CarritoItem>>("ausente");
        // Assert
        resultado.Should().BeNull();
        sesion.Keys.Should().BeEmpty();
    }

    [Test]
    public void GetJson_JsonNulo_DevuelveNull()
    {
        // Arrange
        var sesion = new FakeSession();
        sesion.SetJson<List<CarritoItem>?>("carrito", null);
        // Act
        var resultado = sesion.GetJson<List<CarritoItem>>("carrito");
        // Assert
        resultado.Should().BeNull();
    }

    [Test]
    public void GetJson_JsonCorrupto_NoOcultaElError()
    {
        // Arrange
        var sesion = new FakeSession();
        sesion.SetString("carrito", "no es json");
        // Act
        Action accion = () => sesion.GetJson<List<CarritoItem>>("carrito");
        // Assert
        accion.Should().Throw<JsonException>();
    }
}
