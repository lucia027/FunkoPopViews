using System.Collections.Immutable;
using CSharpFunctionalExtensions;
using FunkoPop.Mvc.Models;
using FunkoPop.Shared.Dto.Funko;
using FunkoPop.Shared.Errors;
using FunkoPop.Shared.Services.Categoria;
using FunkoPop.Shared.Services.Funko;
using FunkoPop.Shared.Services.Proveedor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace FunkoPop.Mvc.Controllers;

/// <summary>
/// Controlador para gestión de funkos
/// </summary>
public class FunkosController : Controller
{
    private readonly IFunkoService _funkoService;
    private readonly ICategoriaService _categoriaService;
    private readonly IProveedorService _proveedorService;

    public FunkosController(IFunkoService funkoService,
        ICategoriaService categoriaService,
        IProveedorService proveedorService)
    {
        _funkoService = funkoService;
        _categoriaService = categoriaService;
        _proveedorService = proveedorService;
    }

    /// <summary>
    /// Muestra la vista de inicio del catálogo de Funkos.
    /// </summary>
    public async Task<IActionResult> Index(string? nombre, string? categoria) {
        var funkos = await _funkoService.GetAll();
        var categorias = await _categoriaService.GetAll();
        
        if(!string.IsNullOrWhiteSpace(nombre)) funkos =  funkos.Where(f => f.Nombre.Contains(nombre, StringComparison.OrdinalIgnoreCase));
        if(!string.IsNullOrEmpty(categoria)) funkos = funkos.Where(f => f.Categoria.Id == categoria);
        
        var model = new IndexViewModel(funkos.ToList(),  categorias.ToList(), nombre, categoria);
        return View(model);
    }

    /// <summary>
    /// Vista del formulario para crear un nuevo funko
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Create()
        => View(await CrearFormulario());

    /// <summary>
    /// Procesa la petición de creación de un Funko.
    /// </summary>
    /// <remarks>
    /// Implementa ValidateAntiForgeryToken para proteger
    /// la aplicación frente a ataques CSRF
    /// (Cross-Site Request Forgery).
    ///
    /// ASP.NET Core genera un token antifalsificación
    /// asociado a una cookie y a un campo oculto del formulario.
    /// Cuando se envía la petición POST, el framework comprueba
    /// la validez y correspondencia de ambos elementos,
    /// rechazando las solicitudes que no superen la validación.
    /// </remarks>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(await CrearFormulario(model.Funko));
        }

        var result = await _funkoService.Create(model.Funko);

        if (result.IsFailure)
        {
            TempData["Error"] = result.Error.Message;
            return View(await CrearFormulario(model.Funko));
        }

        TempData["Success"] = "Producto creado exitosamente";

        return RedirectToAction(nameof(Details), new { id = result.Value.Id });
    }
    
    /// <summary>
    /// Crea un <see cref="CreateViewModel"/>
    /// </summary>
    /// <param name="dto">Dto que almacena los campos que el usario necesita rellenar</param>
    /// <returns><see cref="CreateViewModel"/></returns>
    private async Task<CreateViewModel> CrearFormulario(CreateFunkoDto? dto = null) => new()
    {
        Funko       = dto ?? new CreateFunkoDto(),
        Categorias  = (await _categoriaService.GetAll()).ToImmutableList(),
        Proveedores = (await _proveedorService.GetAll()).ToImmutableList()
    };
    
    /// <summary>
    /// Vista de los detalles de un funko
    /// </summary>
    /// <param name="id">Identifica al funko deseado</param>
    public async Task<IActionResult> Details(long id) {
        var result = await _funkoService.GetById(id);

        if (result.IsFailure) {
            TempData["Error"] = "Funko no encontrado";
            return RedirectToAction(nameof(Index));
        }
        return View(result.Value);
    }
    
    /// <summary>
    /// Vista de la página Delete
    /// </summary>
    /// <param name="id">Identifica al funko deseado</param>
    [HttpGet]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _funkoService.GetById(id);

        if (result.IsFailure)
        {
            TempData["Error"] = "Funko no encontrado";
            return RedirectToAction(nameof(Index));
        }
        return View(result.Value);
    }

    /// <summary>
    /// Procesa la confirmación de eliminación de un Funko.
    /// </summary>
    /// <remarks>
    /// Implementa ValidateAntiForgeryToken para proteger
    /// la aplicación frente a ataques CSRF
    /// (Cross-Site Request Forgery).
    ///
    /// ASP.NET Core genera un token antifalsificación
    /// asociado a una cookie y a un campo oculto del formulario.
    /// Cuando se envía la petición POST, el framework comprueba
    /// la validez y correspondencia de ambos elementos,
    /// rechazando las solicitudes que no superen la validación.
    /// </remarks>
    /// <param name="id">Identifica al funko deseado</param>
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmado(long id)
    {
        var result = await _funkoService.SoftDelete(id);

        if (result.IsFailure)
        {
            TempData["Error"] = result.Error.Message;
            return RedirectToAction(
                nameof(Details), new { id = id }
            );
        }

        TempData["Success"] = "Funko eliminado correctamente";
        return RedirectToAction(nameof(Index));
    }

}
