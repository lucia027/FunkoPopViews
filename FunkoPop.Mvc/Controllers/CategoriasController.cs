using FunkoPop.Mvc.Models;
using FunkoPop.Shared.Services.Categoria;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace FunkoPop.Mvc.Controllers;

/// <summary>
/// Controlador que muestra las categorías disponibles para consultar el catálogo de Funkos.
/// </summary>
public class CategoriasController : Controller {
    /// <summary>
    /// Servicio utilizado para consultar las categorías.
    /// </summary>
    private readonly ICategoriaService _categoriaService;

    /// <summary>
    /// Inicializa el controlador con el servicio de categorías recibido por inyección de dependencias.
    /// </summary>
    /// <param name="categoriaService">Servicio de consulta de categorías.</param>
    public CategoriasController(ICategoriaService categoriaService) {
        _categoriaService = categoriaService;
    }

    /// <summary>
    /// Obtiene las categorías y prepara el modelo para la vista del listado.
    /// </summary>
    /// <returns>Una tarea cuyo resultado es la vista Index con las categorías disponibles.</returns>
    [HttpGet]
    [OutputCache(PolicyName = "categorias")]
    public async Task<IActionResult> Index() {
        var categorias = await _categoriaService.GetAll();
        return View(new CategoriasViewModel(categorias.ToList()));
    }
}
