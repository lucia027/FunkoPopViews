using FluentAssertions;
using FunkoPop.Mvc.Controllers;
using FunkoPop.Mvc.Models;
using FunkoPop.Shared.Dto.Categoria;
using FunkoPop.Shared.Services.Categoria;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace FunkoPop.Tests.Unit.Controllers;

/// <summary>
/// Pruebas unitarias del listado de categorías, sin acceder a la base de datos.
/// </summary>
[TestFixture]
[Category("Unit")]
public class CategoriasControllerTests {
    private Mock<ICategoriaService> _categoriaServiceMock = null!;
    private CategoriasController _controller = null!;

    /// <summary>
    /// Crea un servicio simulado y un controlador independientes para cada prueba.
    /// </summary>
    [SetUp]
    public void SetUp() {
        _categoriaServiceMock = new Mock<ICategoriaService>();
        _controller = new CategoriasController(_categoriaServiceMock.Object);
    }

    /// <summary>
    /// Libera el controlador al terminar cada prueba.
    /// </summary>
    [TearDown]
    public void TearDown() => _controller.Dispose();

    /// <summary>
    /// Comprueba que la vista recibe todas las categorías devueltas por el servicio.
    /// </summary>
    [Test]
    public async Task Index_ConCategorias_DevuelveVistaConElListadoCompleto() {
        // Arrange
        var fecha = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var categorias = new List<CategoriaDto> {
            new("marvel", "Marvel", false, fecha, fecha),
            new("anime", "Anime", false, fecha, fecha)
        };
        _categoriaServiceMock.Setup(s => s.GetAll()).ReturnsAsync(categorias);

        // Act
        var resultado = await _controller.Index();

        // Assert
        var vista = resultado.Should().BeOfType<ViewResult>().Subject;
        var modelo = vista.Model.Should().BeOfType<CategoriasViewModel>().Subject;
        modelo.Categorias.Should().Equal(categorias);
        _categoriaServiceMock.Verify(s => s.GetAll(), Times.Once);
        _categoriaServiceMock.Verify(s => s.GetById(It.IsAny<string>()), Times.Never);
    }

    /// <summary>
    /// Comprueba que la ausencia de categorías se representa mediante una lista vacía.
    /// </summary>
    [Test]
    public async Task Index_SinCategorias_DevuelveVistaConLaListaVacia() {
        // Arrange
        _categoriaServiceMock.Setup(s => s.GetAll()).ReturnsAsync(Array.Empty<CategoriaDto>());

        // Act
        var resultado = await _controller.Index();

        // Assert
        var vista = resultado.Should().BeOfType<ViewResult>().Subject;
        var modelo = vista.Model.Should().BeOfType<CategoriasViewModel>().Subject;
        modelo.Categorias.Should().BeEmpty();
        _categoriaServiceMock.Verify(s => s.GetAll(), Times.Once);
        _categoriaServiceMock.Verify(s => s.GetById(It.IsAny<string>()), Times.Never);
    }
}
