using System.Collections.Immutable;
using FunkoPop.Mvc.Models;
using FunkoPop.Shared.Dto.Funko;
using FunkoPop.Shared.Services.Categoria;
using FunkoPop.Shared.Services.Funko;
using FunkoPop.Shared.Services.Proveedor;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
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
    private readonly IOutputCacheStore _outputCacheStore;

    public FunkosController(IFunkoService funkoService,
        ICategoriaService categoriaService,
        IProveedorService proveedorService,
        IOutputCacheStore outputCacheStore)
    {
        _funkoService = funkoService;
        _categoriaService = categoriaService;
        _proveedorService = proveedorService;
        _outputCacheStore = outputCacheStore;
    }
    
    /// <summary>
    /// Muestra la vista de inicio del catálogo de Funkos.
    /// </summary>
    [OutputCache(PolicyName = "funkos", VaryByQueryKeys = new[] { "nombre", "categoria", "lang" })]
    public async Task<IActionResult> Index(string? nombre, string? categoria) {
        Serilog.Log.Information("Ejecutando Index: generando el catálogo");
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
    [Authorize(Policy = "RequireAdmin")]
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
    [Authorize(Policy = "RequireAdmin")]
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
        
        // El catálogo ha cambiado: eliminar las respuestas cacheadas de Funkos.
        await _outputCacheStore.EvictByTagAsync("funkos", CancellationToken.None);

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
        
        var clave = $"VisitasFunko_{id}";
        var visitas = (HttpContext.Session.GetInt32(clave) ?? 0) + 1;
        HttpContext.Session.SetInt32(clave, visitas);
        
        ViewBag.Visitas = visitas;
        
        return View(result.Value);
    }
    
    /// <summary>
    /// Vista de la página Delete
    /// </summary>
    /// <param name="id">Identifica al funko deseado</param>
    [HttpGet]
    [Authorize(Policy = "RequireAdmin")]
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
    [Authorize(Policy = "RequireAdmin")]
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
        
        // El catálogo ha cambiado: eliminar las respuestas cacheadas de Funkos.
        await _outputCacheStore.EvictByTagAsync("funkos", CancellationToken.None);

        TempData["Success"] = "Funko eliminado correctamente";
        
        return RedirectToAction(nameof(Index));
    }
    
    /// <summary>
    /// Vista del formulario para editar un Funko existente.
    /// Recupera los datos actuales del Funko y construye un
    /// <see cref="EditViewModel"/> con los valores iniciales
    /// y las listas necesarias para los desplegables.
    /// </summary>
    /// <param name="id">Identificador del Funko que se desea editar.</param>
    /// <returns>Vista de edición con los datos del Funko.</returns>
    [HttpGet]
    [Authorize(Policy = "RequireAdmin")]
    public async Task<IActionResult> Edit(long id)
    {
        var result = await _funkoService.GetById(id);

        if (result.IsFailure)
        {
            TempData["Error"] = "Funko no encontrado";
            return RedirectToAction(nameof(Index));
        }

        var viewModel = new EditViewModel
        {
            ImagenActual = result.Value.Imagen,
            FunkoViejo = id,

            Funko = new UpdateFunkoDto
            {
                Nombre = result.Value.Nombre,
                Precio = result.Value.Precio,
                Stock = result.Value.Stock,
                Categoria = result.Value.Categoria.Id,
                Proveedor = result.Value.Proveedor
            },

            Categorias = (await _categoriaService.GetAll()).ToImmutableList(),
            Proveedores = (await _proveedorService.GetAll()).ToImmutableList()
        };

        return View(viewModel);
    }
    
    /// <summary>
    /// Procesa la petición de actualización de un Funko.
    /// </summary>
    /// <remarks>
    /// Comprueba que los datos recibidos superen las validaciones
    /// del modelo mediante ModelState.
    ///
    /// Si existen errores de validación, se vuelven a cargar
    /// las categorías y proveedores para reconstruir los
    /// desplegables y se devuelve el formulario conservando
    /// los datos introducidos por el usuario.
    ///
    /// Si el servicio devuelve un error, se informa al usuario
    /// mediante TempData y se vuelve a mostrar el formulario.
    ///
    /// Si la actualización finaliza correctamente, se redirige
    /// a la vista de detalles del Funko actualizado.
    /// </remarks>
    /// <param name="model">
    /// ViewModel que contiene el identificador del Funko original,
    /// los nuevos datos de actualización y las listas auxiliares.
    /// </param>
    /// <returns>Vista de edición o redirección a los detalles del Funko.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "RequireAdmin")]
    public async Task<IActionResult> Edit(EditViewModel model)
    {
        // La ruta original se recupera del servidor, también si se devuelve el formulario con errores.
        var actual = await _funkoService.GetById(model.FunkoViejo);
        if (actual.IsFailure)
        {
            TempData["Error"] = "Funko no encontrado";
            return RedirectToAction(nameof(Index));
        }

        model.ImagenActual = actual.Value.Imagen;

        if (!ModelState.IsValid)
        {
            model.Categorias = (await _categoriaService.GetAll()).ToImmutableList();
            model.Proveedores = (await _proveedorService.GetAll()).ToImmutableList();

            return View(model);
        }

        var result = await _funkoService.Update(model.Funko, model.FunkoViejo);

        if (result.IsFailure)
        {
            TempData["Error"] = result.Error.Message;

            model.Categorias = (await _categoriaService.GetAll()).ToImmutableList();
            model.Proveedores = (await _proveedorService.GetAll()).ToImmutableList();

            return View(model);
        }
        
        // El catálogo ha cambiado: eliminar las respuestas cacheadas de Funkos.
        await _outputCacheStore.EvictByTagAsync("funkos", CancellationToken.None);

        TempData["Success"] = "Producto actualizado correctamente";

        return RedirectToAction(nameof(Details), new { id = model.FunkoViejo });
    }
}
