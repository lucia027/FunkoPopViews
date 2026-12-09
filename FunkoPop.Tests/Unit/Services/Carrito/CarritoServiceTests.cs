using FluentAssertions;
using FunkoPop.Shared.Domain;
using FunkoPop.Shared.Dto.Categoria;
using FunkoPop.Shared.Dto.Funko;
using FunkoPop.Shared.Errors;
using FunkoPop.Shared.Services.Carrito;
using FunkoPop.Tests.TestDoubles;
using Microsoft.AspNetCore.Http;
using NUnit.Framework;

namespace FunkoPop.Tests.Unit.Services.Carrito;

[TestFixture]
[Category("Unit")]
public class CarritoServiceTests
{
    private FakeSession _sesion = null!;
    private CarritoService _carrito = null!;

    [SetUp]
    public void SetUp()
    {
        _sesion = new FakeSession();
        _carrito = CrearCarrito(_sesion);
    }

    private static CarritoService CrearCarrito(ISession sesion) =>
        new(new HttpContextAccessor { HttpContext = new DefaultHttpContext { Session = sesion } });

    public static FunkoDto Producto(long id = 1, decimal precio = 15m, int stock = 3)
    {
        var fecha = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        return new FunkoDto(id, "Iron Man", precio, stock, "imagen.png",
            new CategoriaDto("marvel", "Marvel", false, fecha, fecha), "proveedor", "Funko", false, fecha, fecha);
    }

    [Test]
    public void GetLines_SesionVacia_DevuelveListaYTotalesVacios()
    {
        // Arrange
        var carrito = _carrito;
        // Act
        var lineas = carrito.GetLines();
        // Assert
        lineas.Should().BeEmpty();
        carrito.TotalUnits.Should().Be(0);
        carrito.TotalPrice.Should().Be(0);
    }

    [Test]
    public void Add_NuevoProducto_GuardaLosDatosDelCatalogo()
    {
        // Arrange
        var producto = Producto();
        // Act
        var resultado = _carrito.Add(producto);
        // Assert
        resultado.IsSuccess.Should().BeTrue();
        resultado.Value.Should().BeEquivalentTo(new CarritoItem
            { FunkoId = 1, Nombre = "Iron Man", Precio = 15m, Cantidad = 1 });
        _carrito.GetLines().Should().ContainSingle().Which.Should().BeEquivalentTo(resultado.Value);
    }

    [TestCase(2)]
    [TestCase(3)]
    public void Add_HastaElStock_IncrementaSinDuplicarLineas(int cantidad)
    {
        // Arrange
        var producto = Producto();
        for (var i = 1; i < cantidad; i++) _carrito.Add(producto);
        // Act
        var resultado = _carrito.Add(producto);
        // Assert
        resultado.IsSuccess.Should().BeTrue();
        resultado.Value.Cantidad.Should().Be(cantidad);
        _carrito.GetLines().Should().ContainSingle().Which.Cantidad.Should().Be(cantidad);
        _carrito.TotalUnits.Should().Be(cantidad);
        _carrito.TotalPrice.Should().Be(cantidad * producto.Precio);
    }

    [Test]
    public void Add_StockSuperado_DevuelveErrorSinCambiarLaSesion()
    {
        // Arrange
        var producto = Producto(stock: 1);
        _carrito.Add(producto);
        var anterior = _sesion.GetString("Carrito");
        // Act
        var resultado = _carrito.Add(producto);
        // Assert
        resultado.IsFailure.Should().BeTrue();
        resultado.Error.Should().BeEquivalentTo(CarritoItemError.StockInsuficente(producto.Nombre));
        _sesion.GetString("Carrito").Should().Be(anterior);
        _carrito.TotalUnits.Should().Be(1);
    }

    [Test]
    public void Add_ProductoSinStock_NoDebeCrearUnaLinea()
    {
        // Arrange
        var producto = Producto(stock: 0);
        // Act
        var resultado = _carrito.Add(producto);
        // Assert
        resultado.IsFailure.Should().BeTrue("no se puede comprar un producto sin existencias");
        resultado.Error.Should().BeEquivalentTo(CarritoItemError.StockInsuficente(producto.Nombre));
        _carrito.GetLines().Should().BeEmpty();
    }

    [Test]
    public void Add_CambioDePrecio_ConservaElPrecioCongelado()
    {
        // Arrange
        _carrito.Add(Producto());
        // Act
        var resultado = _carrito.Add(Producto(precio: 99m));
        // Assert
        resultado.IsSuccess.Should().BeTrue();
        resultado.Value.Precio.Should().Be(15m);
        _carrito.TotalPrice.Should().Be(30m);
    }

    [Test]
    public void TotalPrice_DistintosProductos_SumaPreciosPorCantidades()
    {
        // Arrange
        _carrito.Add(Producto());
        _carrito.Add(Producto());
        _carrito.Add(Producto(2, 12.50m));
        // Act
        var total = _carrito.TotalPrice;
        // Assert
        total.Should().Be(42.50m);
        _carrito.TotalUnits.Should().Be(3);
        _carrito.GetLines().Should().HaveCount(2);
    }

    [TestCase(1, true)]
    [TestCase(99, false)]
    public void Remove_LineaExistenteOAusente_ConservaLasOtrasLineas(long id, bool esperado)
    {
        // Arrange
        _carrito.Add(Producto());
        _carrito.Add(Producto());
        _carrito.Add(Producto(2));
        // Act
        var resultado = _carrito.Remove(id);
        // Assert
        resultado.Should().Be(esperado);
        _carrito.GetLines().Should().HaveCount(esperado ? 1 : 2);
        _carrito.GetLines().Should().Contain(l => l.FunkoId == 2 && l.Cantidad == 1);
        _carrito.TotalUnits.Should().Be(esperado ? 1 : 3);
    }

    [Test]
    public void Clear_CarritoLleno_EliminaSoloLaClaveDelCarrito()
    {
        // Arrange
        _carrito.Add(Producto());
        _sesion.SetString("otra", "conservar");
        // Act
        _carrito.Clear();
        // Assert
        _sesion.Keys.Should().NotContain("Carrito");
        _sesion.GetString("otra").Should().Be("conservar");
        _carrito.GetLines().Should().BeEmpty();
        _carrito.TotalPrice.Should().Be(0);
    }

    [Test]
    public void GetLines_OtraInstanciaMismaSesion_RecuperaElCarrito()
    {
        // Arrange
        _carrito.Add(Producto());
        // Act
        var siguiente = CrearCarrito(_sesion).GetLines();
        // Assert
        siguiente.Should().ContainSingle().Which.FunkoId.Should().Be(1);
    }

    [Test]
    public void GetLines_OtraSesion_NoComparteCarrito()
    {
        // Arrange
        _carrito.Add(Producto());
        // Act
        var siguiente = CrearCarrito(new FakeSession()).GetLines();
        // Assert
        siguiente.Should().BeEmpty();
    }

    [Test]
    public void GetLines_SinPeticion_ExplicaElErrorDeConfiguracion()
    {
        // Arrange
        var carrito = new CarritoService(new HttpContextAccessor { HttpContext = null });
        // Act
        Action accion = () => carrito.GetLines();
        // Assert
        accion.Should().Throw<InvalidOperationException>().WithMessage("*HttpContext*");
    }
}
