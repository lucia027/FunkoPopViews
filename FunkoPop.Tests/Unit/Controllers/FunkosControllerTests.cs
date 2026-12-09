using CSharpFunctionalExtensions;
using FluentAssertions;
using FunkoPop.Mvc.Controllers;
using FunkoPop.Mvc.Models;
using FunkoPop.Shared.Dto.Categoria;
using FunkoPop.Shared.Dto.Funko;
using FunkoPop.Shared.Dtos.Proveedor;
using FunkoPop.Shared.Errors;
using FunkoPop.Shared.Services.Categoria;
using FunkoPop.Shared.Services.Funko;
using FunkoPop.Shared.Services.Proveedor;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.OutputCaching;
using Moq;
using NUnit.Framework;

namespace FunkoPop.Tests.Unit.Controllers;

/// <summary>
/// Pruebas unitarias del catálogo y regresiones de los formularios: modelos, IDs y avisos.
/// Siguen el ejemplo HomeControllerTests de 02-ProductosMvc, sin arrancar el servidor.
/// Los avisos usan TempDataDictionary como ProductosControllerTests de 03-ProductosFormularios.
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
    private List<ProveedorDto> _proveedores = null!;
    private Mock<ITempDataProvider> _tempDataProviderMock = null!;
    private Mock<IOutputCacheStore> _outPutCacheStore = null!;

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
                _categorias[0], "proveedor-1", "Funko Corp", false, fecha, fecha),
            new(2, "Darth Vader", 16.50m, 5, "uploads/funkos/DefaultImage.png",
                _categorias[1], "proveedor-1", "Funko Corp", false, fecha, fecha),
            new(3, "Goku Super Saiyan", 15.00m, 8, "uploads/funkos/DefaultImage.png",
                _categorias[2], "proveedor-1", "Funko Corp", false, fecha, fecha),
            new(4, "Iron Patriot", 17.00m, 4, "uploads/funkos/DefaultImage.png",
                _categorias[0], "proveedor-1", "Funko Corp", false, fecha, fecha)
        };
        _proveedores = new List<ProveedorDto> {
            new("proveedor-1", "Funko Corp", false, fecha, fecha)
        };

        _funkoServiceMock = new Mock<IFunkoService>();
        _categoriaServiceMock = new Mock<ICategoriaService>();
        _proveedorServiceMock = new Mock<IProveedorService>();
        _outPutCacheStore = new Mock<IOutputCacheStore>();
        _tempDataProviderMock = new Mock<ITempDataProvider>();
        _tempDataProviderMock.Setup(p => p.LoadTempData(It.IsAny<HttpContext>()));
        _tempDataProviderMock.Setup(p => p.LoadTempData(It.IsAny<HttpContext>()))
            .Returns(new Dictionary<string, object>());
        _controller = new FunkosController(
            _funkoServiceMock.Object,
            _categoriaServiceMock.Object,
            _proveedorServiceMock.Object,
            _outPutCacheStore.Object) {
            ControllerContext = new ControllerContext {
                HttpContext = new DefaultHttpContext { Session = new FunkoPop.Tests.TestDoubles.FakeSession() }
            }
        };
        _controller.TempData = new TempDataDictionary(
            _controller.HttpContext, _tempDataProviderMock.Object);
    }

    /// <summary>
    /// Libera el controlador creado para la prueba.
    /// </summary>
    [TearDown]
    public void TearDown() => _controller?.Dispose();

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
    [Test]
    public async Task Details_Existente_DevuelveElFunkoConElNombreDelProveedor() {
        // Arrange
        var funko = _funkos[0];
        var proveedor = _proveedores[0];
        _funkoServiceMock.Setup(s => s.GetById(funko.Id))
            .ReturnsAsync(Result.Success<FunkoDto, DomainError>(funko));

        // Act
        var resultado = await _controller.Details(funko.Id);

        // Assert
        var vista = resultado.Should().BeOfType<ViewResult>().Subject;
        var modelo = vista.Model.Should().BeOfType<FunkoDto>().Subject;
        modelo.Should().BeSameAs(funko);
        modelo.Proveedor.Should().Be(proveedor.Id);
        modelo.ProveedorNombre.Should().Be(proveedor.Nombre);
        modelo.ProveedorNombre.Should().NotBe(proveedor.Id);
        _funkoServiceMock.Verify(s => s.GetById(funko.Id), Times.Once);
        _proveedorServiceMock.Verify(s => s.GetById(It.IsAny<string>()), Times.Never);
        _categoriaServiceMock.Verify(s => s.GetAll(), Times.Never);
        _proveedorServiceMock.Verify(s => s.GetAll(), Times.Never);
        _tempDataProviderMock.Verify(p => p.LoadTempData(It.IsAny<HttpContext>()), Times.Never);
    }

    [Test]
    public async Task Delete_Existente_DevuelveElFunkoConElNombreDelProveedor() {
        // Arrange
        var funko = _funkos[0];
        var proveedor = _proveedores[0];
        _funkoServiceMock.Setup(s => s.GetById(funko.Id))
            .ReturnsAsync(Result.Success<FunkoDto, DomainError>(funko));

        // Act
        var resultado = await _controller.Delete(funko.Id);

        // Assert
        var vista = resultado.Should().BeOfType<ViewResult>().Subject;
        var modelo = vista.Model.Should().BeOfType<FunkoDto>().Subject;
        modelo.Should().BeSameAs(funko);
        modelo.Proveedor.Should().Be(proveedor.Id);
        modelo.ProveedorNombre.Should().Be(proveedor.Nombre);
        modelo.ProveedorNombre.Should().NotBe(proveedor.Id);
        _funkoServiceMock.Verify(s => s.GetById(funko.Id), Times.Once);
        _proveedorServiceMock.Verify(s => s.GetById(It.IsAny<string>()), Times.Never);
        _categoriaServiceMock.Verify(s => s.GetAll(), Times.Never);
        _proveedorServiceMock.Verify(s => s.GetAll(), Times.Never);
        _funkoServiceMock.Verify(s => s.SoftDelete(It.IsAny<long>()), Times.Never);
        _tempDataProviderMock.Verify(p => p.LoadTempData(It.IsAny<HttpContext>()), Times.Never);
    }

    [Test]
    public async Task Edit_GetExistente_PrecargaIdentificadoresYConservaImagenYDatos() {
        // Arrange
        var funko = _funkos[0];
        _funkoServiceMock.Setup(s => s.GetById(funko.Id))
            .ReturnsAsync(Result.Success<FunkoDto, DomainError>(funko));
        _categoriaServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_categorias);
        _proveedorServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_proveedores);

        // Act
        var resultado = await _controller.Edit(funko.Id);

        // Assert
        var vista = resultado.Should().BeOfType<ViewResult>().Subject;
        var modelo = vista.Model.Should().BeOfType<EditViewModel>().Subject;
        modelo.FunkoViejo.Should().Be(funko.Id);
        modelo.Funko.Categoria.Should().Be(funko.Categoria.Id);
        modelo.Funko.Categoria.Should().NotBe(funko.Categoria.Nombre);
        modelo.Funko.Proveedor.Should().Be(funko.Proveedor);
        modelo.Funko.Nombre.Should().Be(funko.Nombre);
        modelo.Funko.Precio.Should().Be(funko.Precio);
        modelo.Funko.Stock.Should().Be(funko.Stock);
        modelo.Funko.Imagen.Should().BeNull();
        modelo.ImagenActual.Should().Be(funko.Imagen);
        modelo.Categorias.Should().Equal(_categorias);
        modelo.Proveedores.Should().Equal(_proveedores);
        _funkoServiceMock.Verify(s => s.GetById(funko.Id), Times.Once);
        _categoriaServiceMock.Verify(s => s.GetAll(), Times.Once);
        _proveedorServiceMock.Verify(s => s.GetAll(), Times.Once);
        _funkoServiceMock.Verify(s => s.Update(It.IsAny<UpdateFunkoDto>(), It.IsAny<long>()), Times.Never);
        _tempDataProviderMock.Verify(p => p.LoadTempData(It.IsAny<HttpContext>()), Times.Never);
    }

    [TestCase("Details")]
    [TestCase("Edit")]
    [TestCase("Delete")]
    public async Task Get_FunkoInexistente_RedirigeAlListadoConAviso(string accion) {
        // Arrange
        _funkoServiceMock.Setup(s => s.GetById(99))
            .ReturnsAsync(Result.Failure<FunkoDto, DomainError>(FunkoError.FunkoNotFound(99)));

        // Act
        var resultado = accion switch {
            "Details" => await _controller.Details(99),
            "Edit" => await _controller.Edit(99),
            _ => await _controller.Delete(99)
        };

        // Assert
        var redirect = resultado.Should().BeOfType<RedirectToActionResult>().Subject;
        redirect.ActionName.Should().Be(nameof(FunkosController.Index));
        _controller.TempData["Error"].Should().Be("Funko no encontrado");
        _controller.TempData.ContainsKey("Success").Should().BeFalse();
        _funkoServiceMock.Verify(s => s.GetById(99), Times.Once);
        _proveedorServiceMock.Verify(s => s.GetById(It.IsAny<string>()), Times.Never);
        _categoriaServiceMock.Verify(s => s.GetAll(), Times.Never);
        _proveedorServiceMock.Verify(s => s.GetAll(), Times.Never);
        _funkoServiceMock.Verify(s => s.SoftDelete(It.IsAny<long>()), Times.Never);
        _tempDataProviderMock.Verify(p => p.LoadTempData(_controller.HttpContext), Times.Once);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Create_Post_ConservaIdsYPreparaAvisoSegunResultado(bool exito) {
        // Arrange
        var funko = _funkos[0];
        var dto = new CreateFunkoDto { Nombre = funko.Nombre, Precio = funko.Precio, Stock = funko.Stock,
            Categoria = funko.Categoria.Id, Proveedor = funko.Proveedor };
        var model = new CreateViewModel { Funko = dto };
        var error = FunkoError.FunkoAlreadyExists(dto.Nombre);
        _funkoServiceMock.Setup(s => s.Create(dto)).ReturnsAsync(exito
            ? Result.Success<FunkoDto, DomainError>(funko)
            : Result.Failure<FunkoDto, DomainError>(error));
        _categoriaServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_categorias);
        _proveedorServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_proveedores);

        // Act
        var resultado = await _controller.Create(model);

        // Assert
        if (exito) {
            var redirect = resultado.Should().BeOfType<RedirectToActionResult>().Subject;
            redirect.ActionName.Should().Be(nameof(FunkosController.Details));
            redirect.RouteValues!["id"].Should().Be(funko.Id);
            _controller.TempData["Success"].Should().Be("Producto creado exitosamente");
            _controller.TempData.ContainsKey("Error").Should().BeFalse();
        } else {
            var vista = resultado.Should().BeOfType<ViewResult>().Subject;
            var formulario = vista.Model.Should().BeOfType<CreateViewModel>().Subject;
            formulario.Funko.Should().BeSameAs(dto);
            formulario.Categorias.Should().Equal(_categorias);
            formulario.Proveedores.Should().Equal(_proveedores);
            _controller.TempData["Error"].Should().Be(error.Message);
            _controller.TempData.ContainsKey("Success").Should().BeFalse();
        }
        _funkoServiceMock.Verify(s => s.Create(It.Is<CreateFunkoDto>(f => ReferenceEquals(f, dto)
            && f.Categoria == funko.Categoria.Id && f.Proveedor == funko.Proveedor)), Times.Once);
        _categoriaServiceMock.Verify(s => s.GetAll(), exito ? Times.Never() : Times.Once());
        _proveedorServiceMock.Verify(s => s.GetAll(), exito ? Times.Never() : Times.Once());
        _funkoServiceMock.Verify(s => s.Update(It.IsAny<UpdateFunkoDto>(), It.IsAny<long>()), Times.Never);
        _tempDataProviderMock.Verify(p => p.LoadTempData(_controller.HttpContext), Times.Once);
        _outPutCacheStore.Verify(s => s.EvictByTagAsync("funkos", CancellationToken.None),
            exito ? Times.Once() : Times.Never());
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Edit_PostSinImagen_EnviaIdsYPreparaAvisoSegunResultado(bool exito) {
        // Arrange
        var funko = _funkos[0];
        var dto = new UpdateFunkoDto { Nombre = funko.Nombre, Precio = 20m, Stock = funko.Stock,
            Categoria = funko.Categoria.Id, Proveedor = funko.Proveedor };
        var model = new EditViewModel { FunkoViejo = funko.Id, ImagenActual = funko.Imagen, Funko = dto };
        var error = CategoriaError.CategoriaBadRequest(dto.Categoria);
        _funkoServiceMock.Setup(s => s.GetById(funko.Id))
            .ReturnsAsync(Result.Success<FunkoDto, DomainError>(funko));
        _funkoServiceMock.Setup(s => s.Update(dto, funko.Id)).ReturnsAsync(exito
            ? Result.Success<FunkoDto, DomainError>(funko with { Precio = dto.Precio })
            : Result.Failure<FunkoDto, DomainError>(error));
        _categoriaServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_categorias);
        _proveedorServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_proveedores);

        // Act
        var resultado = await _controller.Edit(model);

        // Assert
        if (exito) {
            var redirect = resultado.Should().BeOfType<RedirectToActionResult>().Subject;
            redirect.ActionName.Should().Be(nameof(FunkosController.Details));
            redirect.RouteValues!["id"].Should().Be(funko.Id);
            _controller.TempData["Success"].Should().Be("Producto actualizado correctamente");
            _controller.TempData.ContainsKey("Error").Should().BeFalse();
        } else {
            var vista = resultado.Should().BeOfType<ViewResult>().Subject;
            vista.Model.Should().BeSameAs(model);
            model.Funko.Should().BeSameAs(dto);
            model.Categorias.Should().Equal(_categorias);
            model.Proveedores.Should().Equal(_proveedores);
            _controller.TempData["Error"].Should().Be(error.Message);
            _controller.TempData.ContainsKey("Success").Should().BeFalse();
        }
        _funkoServiceMock.Verify(s => s.Update(It.Is<UpdateFunkoDto>(f => ReferenceEquals(f, dto)
            && f.Categoria == funko.Categoria.Id && f.Proveedor == funko.Proveedor
            && f.Imagen == null && f.Precio == 20m), funko.Id), Times.Once);
        _categoriaServiceMock.Verify(s => s.GetAll(), exito ? Times.Never() : Times.Once());
        _proveedorServiceMock.Verify(s => s.GetAll(), exito ? Times.Never() : Times.Once());
        _funkoServiceMock.Verify(s => s.Create(It.IsAny<CreateFunkoDto>()), Times.Never);
        _funkoServiceMock.Verify(s => s.GetById(funko.Id), Times.Once);
        _outPutCacheStore.Verify(s => s.EvictByTagAsync("funkos", CancellationToken.None),
            exito ? Times.Once() : Times.Never());
        _tempDataProviderMock.Verify(p => p.LoadTempData(_controller.HttpContext), Times.Once);
    }

    [Test]
    public async Task Create_Get_CargaOpcionesSinGuardar() {
        // Arrange
        _categoriaServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_categorias);
        _proveedorServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_proveedores);
        // Act
        var resultado = await _controller.Create();
        // Assert
        var modelo = resultado.Should().BeOfType<ViewResult>().Subject.Model.Should().BeOfType<CreateViewModel>().Subject;
        modelo.Funko.Should().NotBeNull();
        modelo.Categorias.Should().Equal(_categorias);
        modelo.Proveedores.Should().Equal(_proveedores);
        _categoriaServiceMock.Verify(s => s.GetAll(), Times.Once);
        _proveedorServiceMock.Verify(s => s.GetAll(), Times.Once);
        _funkoServiceMock.Verify(s => s.Create(It.IsAny<CreateFunkoDto>()), Times.Never);
        _outPutCacheStore.Verify(s => s.EvictByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Create_ModeloInvalido_ConservaFormularioSinGuardarNiInvalidarCache() {
        // Arrange
        var dto = new CreateFunkoDto { Nombre = "introducido" };
        _controller.ModelState.AddModelError("Precio", "Precio inválido");
        _categoriaServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_categorias);
        _proveedorServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_proveedores);
        // Act
        var resultado = await _controller.Create(new CreateViewModel { Funko = dto });
        // Assert
        var modelo = resultado.Should().BeOfType<ViewResult>().Subject.Model.Should().BeOfType<CreateViewModel>().Subject;
        modelo.Funko.Should().BeSameAs(dto);
        modelo.Categorias.Should().Equal(_categorias);
        modelo.Proveedores.Should().Equal(_proveedores);
        _controller.ModelState.IsValid.Should().BeFalse();
        _funkoServiceMock.Verify(s => s.Create(It.IsAny<CreateFunkoDto>()), Times.Never);
        _categoriaServiceMock.Verify(s => s.GetAll(), Times.Once);
        _proveedorServiceMock.Verify(s => s.GetAll(), Times.Once);
        _outPutCacheStore.Verify(s => s.EvictByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Edit_ModeloInvalido_RecuperaImagenDelServidorYNoActualiza() {
        // Arrange
        var funko = _funkos[0];
        var modelo = new EditViewModel { FunkoViejo = funko.Id, ImagenActual = "manipulada.png",
            Funko = new UpdateFunkoDto { Nombre = "introducido" } };
        _controller.ModelState.AddModelError("Precio", "Precio inválido");
        _funkoServiceMock.Setup(s => s.GetById(funko.Id)).ReturnsAsync(Result.Success<FunkoDto, DomainError>(funko));
        _categoriaServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_categorias);
        _proveedorServiceMock.Setup(s => s.GetAll()).ReturnsAsync(_proveedores);
        // Act
        var resultado = await _controller.Edit(modelo);
        // Assert
        resultado.Should().BeOfType<ViewResult>().Which.Model.Should().BeSameAs(modelo);
        modelo.ImagenActual.Should().Be(funko.Imagen);
        modelo.Funko.Nombre.Should().Be("introducido");
        modelo.Categorias.Should().Equal(_categorias);
        modelo.Proveedores.Should().Equal(_proveedores);
        _funkoServiceMock.Verify(s => s.GetById(funko.Id), Times.Once);
        _funkoServiceMock.Verify(s => s.Update(It.IsAny<UpdateFunkoDto>(), It.IsAny<long>()), Times.Never);
        _categoriaServiceMock.Verify(s => s.GetAll(), Times.Once);
        _proveedorServiceMock.Verify(s => s.GetAll(), Times.Once);
        _outPutCacheStore.Verify(s => s.EvictByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Edit_PostInexistente_NoActualizaNiCargaOpciones() {
        // Arrange
        var modelo = new EditViewModel { FunkoViejo = 99 };
        _funkoServiceMock.Setup(s => s.GetById(99)).ReturnsAsync(Result.Failure<FunkoDto, DomainError>(FunkoError.FunkoNotFound(99)));
        // Act
        var resultado = await _controller.Edit(modelo);
        // Assert
        resultado.Should().BeOfType<RedirectToActionResult>().Which.ActionName.Should().Be("Index");
        _controller.TempData["Error"].Should().Be("Funko no encontrado");
        _funkoServiceMock.Verify(s => s.GetById(99), Times.Once);
        _funkoServiceMock.Verify(s => s.Update(It.IsAny<UpdateFunkoDto>(), It.IsAny<long>()), Times.Never);
        _categoriaServiceMock.Verify(s => s.GetAll(), Times.Never);
        _proveedorServiceMock.Verify(s => s.GetAll(), Times.Never);
        _outPutCacheStore.Verify(s => s.EvictByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task DeleteConfirmado_ResultadoDelServicio_InvalidaCacheSoloEnExito(bool exito) {
        // Arrange
        var error = FunkoError.FunkoNotFound(1);
        _funkoServiceMock.Setup(s => s.SoftDelete(1)).ReturnsAsync(exito
            ? Result.Success<bool, DomainError>(true) : Result.Failure<bool, DomainError>(error));
        // Act
        var resultado = await _controller.DeleteConfirmado(1);
        // Assert
        var redirect = resultado.Should().BeOfType<RedirectToActionResult>().Subject;
        redirect.ActionName.Should().Be(exito ? "Index" : "Details");
        if (exito) _controller.TempData["Success"].Should().Be("Funko eliminado correctamente");
        else {
            redirect.RouteValues!["id"].Should().Be(1L);
            _controller.TempData["Error"].Should().Be(error.Message);
        }
        _funkoServiceMock.Verify(s => s.SoftDelete(1), Times.Once);
        _funkoServiceMock.Verify(s => s.HardDelete(It.IsAny<long>()), Times.Never);
        _outPutCacheStore.Verify(s => s.EvictByTagAsync("funkos", CancellationToken.None), exito ? Times.Once() : Times.Never());
    }

    [TestCase(0)]
    [TestCase(4)]
    public async Task Details_Visita_IncrementeSoloElContadorDelFunko(int anteriores) {
        // Arrange
        _controller.HttpContext.Session.SetInt32("VisitasFunko_1", anteriores);
        _controller.HttpContext.Session.SetInt32("VisitasFunko_2", 9);
        _funkoServiceMock.Setup(s => s.GetById(1)).ReturnsAsync(Result.Success<FunkoDto, DomainError>(_funkos[0]));
        // Act
        await _controller.Details(1);
        // Assert
        ((int)_controller.ViewBag.Visitas).Should().Be(anteriores + 1);
        _controller.HttpContext.Session.GetInt32("VisitasFunko_1").Should().Be(anteriores + 1);
        _controller.HttpContext.Session.GetInt32("VisitasFunko_2").Should().Be(9);
        _funkoServiceMock.Verify(s => s.GetById(1), Times.Once);
        _outPutCacheStore.Verify(s => s.EvictByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
