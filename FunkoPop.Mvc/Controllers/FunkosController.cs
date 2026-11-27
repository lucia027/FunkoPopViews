using System.Collections.Immutable;
using FunkoPop.Mvc.Models;
using FunkoPop.Shared.Dto.Funko;
using FunkoPop.Shared.Services.Categoria;
using FunkoPop.Shared.Services.Funko;
using FunkoPop.Shared.Services.Proveedor;
using Microsoft.AspNetCore.Mvc;

namespace FunkoPop.Mvc.Controllers;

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

    [HttpGet]
    public async Task<IActionResult> Create()
        => View(await CrearFormulario());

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
    
    private async Task<CreateViewModel> CrearFormulario(CreateFunkoDto? dto = null) => new()
    {
        Funko       = dto ?? new CreateFunkoDto(),
        Categorias  = (await _categoriaService.GetAll()).ToImmutableList(),
        Proveedores = (await _proveedorService.GetAll()).ToImmutableList()
    };
}