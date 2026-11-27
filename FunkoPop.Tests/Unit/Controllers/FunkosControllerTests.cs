using FluentAssertions;
using FunkoPop.Mvc.Controllers;
using FunkoPop.Mvc.Models;
using FunkoPop.Shared.Dto.Categoria;
using FunkoPop.Shared.Dto.Funko;
using FunkoPop.Shared.Services.Categoria;
using FunkoPop.Shared.Services.Funko;
using FunkoPop.Shared.Services.Proveedor;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace FunkoPop.Tests.Unit.Controllers;

/// <summary>
/// Pruebas unitarias del catálogo: resultados, filtros y valores enviados a la vista.
/// Siguen el ejemplo HomeControllerTests de 02-ProductosMvc, sin arrancar el servidor.
/// </summary>
[TestFixture]
[Category("Unit")]
public class FunkosControllerTests {
    private Mock<IFunkoService> _funkoServiceMock = null!;
    private Mock<ICategoriaService> _categoriaServiceMock = null!;
    private Mock<IProveedorService> _proveedorServiceMock = null!;
    private FunkosController _controller = null!;
    private List<CategoriaDto> _categorias = null!;
    private List<FunkoDto> _funkos = null!;

    /// <summary>
    /// Prepara datos deterministas, servicios simulados y un controlador nuevo para cada caso.
    /// </summary>
    [SetUp]
    public void SetUp() {
        var fecha = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        _categorias = new List<CategoriaDto> {
            new("marvel", "Marvel", false, fecha, fecha),
            new("star-wars", "Star Wars", false, fecha, fecha),
            new("anime", "Anime", false, fecha, fecha)
        };
        _funkos = new List<FunkoDto> {
            new(1, "Iron Man", 14.99m, 10, "uploads/funkos/DefaultImage.png",
                _categorias[0], "proveedor-1", false, fecha, fecha),
            new(2, "Darth Vader", 16.50m, 5, "uploads/funkos/DefaultImage.png",
                _categorias[1], "proveedor-1", false, fecha, fecha),
            new(3, "Goku Super Saiyan", 15.00m, 8, "uploads/funkos/DefaultImage.png",
                _categorias[2], "proveedor-1", false, fecha, fecha),
            new(4, "Iron Patriot", 17.00m, 4, "uploads/funkos/DefaultImage.png",
                _categorias[0], "proveedor-1", false, fecha, fecha)
        };

        _funkoServiceMock = new Mock<IFunkoService>();
        _categoriaServiceMock = new Mock<ICategoriaService>();
        _proveedorServiceMock = new Mock<IProveedorService>();
        _controller = new FunkosController(
            _funkoServiceMock.Object,
            _categoriaServiceMock.Object,
            _proveedorServiceMock.Object) {
            ControllerContext = new ControllerContext {
                HttpContext = new DefaultHttpContext()
            }
        };
    }

    /// <summary>
    /// Libera el controlador creado para la prueba.
    /// </summary>
    [TearDown]
    public void TearDown() => _controller.Dispose();

    /// <summary>
    /// Comprueba la búsqueda parcial, las mayúsculas, los filtros vacíos y su combinación.
    /// También verifica que los filtros no recortan las opciones del selector.
    /// </summary>
    /// <param name="nombre">Texto recibido por la acción.</param>
    /// <param name="categoria">Identificador de la categoría recibida.</param>
    /// <param name="idsEsperados">Identificadores que deben llegar a la vista, en su orden original.</param>
    [TestCase(null, null, new long[] { 1, 2, 3, 4 }, TestName = "Index_SinFiltros_DevuelveTodosLosFunkos")]
    [TestCase("", "", new long[] { 1, 2, 3, 4 }, TestName = "Index_FiltrosVacios_DevuelveTodosLosFunkos")]
    [TestCase("   ", null, new long[] { 1, 2, 3, 4 }, TestName = "Index_NombreConEspacios_NoFiltra")]
    [TestCase("goku", null, new long[] { 3 }, TestName = "Index_NombreEnMinusculas_EncuentraElFunko")]
    [TestCase("GOKU", null, new long[] { 3 }, TestName = "Index_NombreEnMayusculas_EncuentraElFunko")]
    [TestCase("Saiyan", null, new long[] { 3 }, TestName = "Index_ParteDelNombre_EncuentraElFunko")]
    [TestCase("iron", null, new long[] { 1, 4 }, TestName = "Index_NombreConVariasCoincidencias_DevuelveTodas")]
    [TestCase("zzzz", null, new long[] { }, TestName = "Index_NombreSinCoincidencias_DevuelveListaVacia")]
    [TestCase(null, "marvel", new long[] { 1, 4 }, TestName = "Index_CategoriaMarvel_DevuelveSoloSusFunkos")]
    [TestCase(null, "star-wars", new long[] { 2 }, TestName = "Index_CategoriaStarWars_DevuelveSoloSusFunkos")]
    [TestCase(null, "inexistente", new long[] { }, TestName = "Index_CategoriaInexistente_DevuelveListaVacia")]
    [TestCase("iron", "marvel", new long[] { 1, 4 }, TestName = "Index_FiltrosCompatibles_DevuelveCoincidencias")]
    [TestCase("goku", "marvel", new long[] { }, TestName = "Index_FiltrosIncompatibles_NoLosCombinaComoUnOR")]
    [TestCase("", "anime", new long[] { 3 }, TestName = "Index_NombreVacioYCategoria_AplicaSoloLaCategoria")]
    [TestCase("goku", "", new long[] { 3 }, TestName = "Index_NombreYCategoriaVacia_AplicaSoloElNombre")]
    public async Task Index_ConFiltros_DevuelveElModeloEsperado(
        string? nombre, string? categoria, long[] idsEsperados) {
        // Arrange
        _funkoServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_funkos);
        _categoriaServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_categorias);

        // Act
        var resultado = await _controller.Index(nombre, categoria);

        // Assert
        var vista = resultado.Should().BeOfType<ViewResult>().Subject;
        var modelo = vista.Model.Should().BeOfType<IndexViewModel>().Subject;
        modelo.Funkos.Select(f => f.Id).Should().Equal(idsEsperados);
        modelo.Categorias.Should().Equal(_categorias);
        modelo.Nombre.Should().Be(nombre);
        modelo.CategoriaSeleccionada.Should().Be(categoria);
        _funkoServiceMock.Verify(s => s.GetAll(), Times.Once);
        _categoriaServiceMock.Verify(s => s.GetAll(), Times.Once);
        _funkoServiceMock.Verify(s => s.GetByName(It.IsAny<string>()), Times.Never);
        _proveedorServiceMock.Verify(s => s.GetAll(), Times.Never);
    }

    /// <summary>
    /// Comprueba que un catálogo vacío conserva las categorías disponibles para filtrar.
    /// </summary>
    [Test]
    public async Task Index_SinFunkos_DevuelveListaVaciaYConservaLasCategorias() {
        // Arrange
        _funkoServiceMock.Setup(s => s.GetAll()).ReturnsAsync(Array.Empty<FunkoDto>());
        _categoriaServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_categorias);

        // Act
        var resultado = await _controller.Index(null, null);

        // Assert
        var vista = resultado.Should().BeOfType<ViewResult>().Subject;
        var modelo = vista.Model.Should().BeOfType<IndexViewModel>().Subject;
        modelo.Funkos.Should().BeEmpty();
        modelo.Categorias.Should().Equal(_categorias);
        _funkoServiceMock.Verify(s => s.GetAll(), Times.Once);
        _categoriaServiceMock.Verify(s => s.GetAll(), Times.Once);
        _proveedorServiceMock.Verify(s => s.GetAll(), Times.Never);
    }

    /// <summary>
    /// Comprueba que el catálogo vacío también admite una lista de categorías vacía.
    /// </summary>
    [Test]
    public async Task Index_SinFunkosNiCategorias_DevuelveAmbasListasVacias() {
        // Arrange
        _funkoServiceMock.Setup(s => s.GetAll()).ReturnsAsync(Array.Empty<FunkoDto>());
        _categoriaServiceMock.Setup(s => s.GetAll()).ReturnsAsync(Array.Empty<CategoriaDto>());

        // Act
        var resultado = await _controller.Index(null, null);

        // Assert
        var vista = resultado.Should().BeOfType<ViewResult>().Subject;
        var modelo = vista.Model.Should().BeOfType<IndexViewModel>().Subject;
        modelo.Funkos.Should().BeEmpty();
        modelo.Categorias.Should().BeEmpty();
        _funkoServiceMock.Verify(s => s.GetAll(), Times.Once);
        _categoriaServiceMock.Verify(s => s.GetAll(), Times.Once);
        _proveedorServiceMock.Verify(s => s.GetAll(), Times.Never);
    }
}
