using CSharpFunctionalExtensions;
using FluentAssertions;
using FunkoPop.Mvc.Controllers;
using FunkoPop.Mvc.Models;
using FunkoPop.Shared.Dto.Funko;
using FunkoPop.Shared.Errors;
using FunkoPop.Shared.Services.Carrito;
using FunkoPop.Shared.Services.Funko;
using FunkoPop.Tests.TestDoubles;
using FunkoPop.Tests.Unit.Services.Carrito;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using NUnit.Framework;

namespace FunkoPop.Tests.Unit.Controllers;

[TestFixture]
[Category("Unit")]
public class CarritoControllerTests
{
    private Mock<IFunkoService> _catalogo = null!;
    private CarritoService _carrito = null!;
    private CarritoController _controlador = null!;

    [SetUp]
    public void SetUp()
    {
        var http = new DefaultHttpContext { Session = new FakeSession() };
        _carrito = new CarritoService(new HttpContextAccessor { HttpContext = http });
        _catalogo = new Mock<IFunkoService>();
        _controlador = new CarritoController(_carrito, _catalogo.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, Mock.Of<ITempDataProvider>())
        };
    }

    [TearDown]
    public void TearDown() => _controlador.Dispose();

    [TestCase(false)]
    [TestCase(true)]
    public void Index_ConYSinLineas_DevuelveResumenSinConsultarCatalogo(bool lleno)
    {
        // Arrange
        if (lleno) _carrito.Add(CarritoServiceTests.Producto());
        // Act
        var resultado = _controlador.Index();
        // Assert
        var modelo = resultado.Should().BeOfType<ViewResult>().Subject.Model
            .Should().BeOfType<CarritoViewModel>().Subject;
        modelo.Should().BeEquivalentTo(new CarritoViewModel(_carrito.GetLines(), lleno ? 15m : 0m, lleno ? 1 : 0));
        _catalogo.Verify(s => s.GetById(It.IsAny<long>()), Times.Never);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Anadir_ProductoExistente_InformaExitoOStockInsuficiente(bool lleno)
    {
        // Arrange
        var producto = CarritoServiceTests.Producto(stock: 1);
        if (lleno) _carrito.Add(producto);
        _catalogo.Setup(s => s.GetById(1)).ReturnsAsync(Result.Success<FunkoDto, DomainError>(producto));
        // Act
        var resultado = await _controlador.Anadir(1);
        // Assert
        resultado.Should().BeOfType<RedirectToActionResult>().Which.ActionName.Should().Be("Index");
        _carrito.GetLines().Should().ContainSingle().Which.Cantidad.Should().Be(1);
        if (lleno)
        {
            _controlador.TempData["Error"].Should().Be(CarritoItemError.StockInsuficente(producto.Nombre).Message);
            _controlador.TempData.ContainsKey("Exito").Should().BeFalse();
        }
        else
        {
            _controlador.TempData["Exito"].Should().Be("\"Iron Man\" se ha añadido al carrito");
            _controlador.TempData.ContainsKey("Error").Should().BeFalse();
        }
        _catalogo.Verify(s => s.GetById(1), Times.Once);
    }

    [Test]
    public async Task Anadir_ProductoInexistente_NoModificaElCarrito()
    {
        // Arrange
        _carrito.Add(CarritoServiceTests.Producto());
        _catalogo.Setup(s => s.GetById(99)).ReturnsAsync(Result.Failure<FunkoDto, DomainError>(FunkoError.FunkoNotFound(99)));
        // Act
        var resultado = await _controlador.Anadir(99);
        // Assert
        var redirect = resultado.Should().BeOfType<RedirectToActionResult>().Subject;
        redirect.ControllerName.Should().Be("Funkos");
        redirect.ActionName.Should().Be("Index");
        _controlador.TempData["Error"].Should().Be("El producto que intentabas añadir ya no existe");
        _carrito.GetLines().Should().ContainSingle().Which.FunkoId.Should().Be(1);
        _catalogo.Verify(s => s.GetById(99), Times.Once);
    }

    [TestCase(1, "Exito", "Producto retirado del carrito", 0)]
    [TestCase(99, "Error", "Ese producto ya no estaba en el carrito", 1)]
    public void Quitar_ProductoExistenteOAusente_InformaResultado(long id, string clave, string mensaje, int lineas)
    {
        // Arrange
        _carrito.Add(CarritoServiceTests.Producto());
        // Act
        var resultado = _controlador.Quitar(id);
        // Assert
        resultado.Should().BeOfType<RedirectToActionResult>().Which.ActionName.Should().Be("Index");
        _controlador.TempData[clave].Should().Be(mensaje);
        _carrito.GetLines().Should().HaveCount(lineas);
        _catalogo.Verify(s => s.GetById(It.IsAny<long>()), Times.Never);
    }

    [Test]
    public void Vaciar_CarritoLleno_RedirigeConAvisoYTotalesCero()
    {
        // Arrange
        _carrito.Add(CarritoServiceTests.Producto());
        // Act
        var resultado = _controlador.Vaciar();
        // Assert
        resultado.Should().BeOfType<RedirectToActionResult>().Which.ActionName.Should().Be("Index");
        _controlador.TempData["Exito"].Should().Be("Carrito vaciado");
        _carrito.TotalUnits.Should().Be(0);
        _carrito.TotalPrice.Should().Be(0);
        _catalogo.Verify(s => s.GetById(It.IsAny<long>()), Times.Never);
    }
}
