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
    
    public async Task<IActionResult> Details(long id) {
        var result = await _funkoService.GetById(id);

        if (result.IsFailure) {
            TempData["Error"] = "Funko no encontrado";
            return RedirectToAction("Index", "Home");
        }
        return View(result.Value);
    }
    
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
                nameof(Details), id
            );
        }

        TempData["Success"] = "Funko eliminado correctamente";
        return RedirectToAction(nameof(Index));
    }

}