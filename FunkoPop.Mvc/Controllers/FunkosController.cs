using System.Collections.Immutable;
using FunkoApi.Back.Services.Categoria;
using FunkoApi.Back.Services.Funko;
using FunkoApi.Back.Services.Proveedor;
using FunkoPop.Mvc.Models;
using Microsoft.AspNetCore.Mvc;

namespace FunkoPop.Mvc.Controllers;

public class FunkosController : Controller
{
    private readonly IFunkoService _funkoService;
    private readonly ICategoriaService _categoriaService;
    private readonly IProveedorService _proveedorService;

    public FunkosController(
        IFunkoService funkoService,
        ICategoriaService categoriaService, 
        IProveedorService proveedorService)
    {
        _funkoService = funkoService;
        _categoriaService = categoriaService;
        _proveedorService = proveedorService;
    }

    [HttpGet]
    public async Task<IActionResult> Create() 
    {
        var viewModel = new CreateViewModel
        {
            Categorias = (await _categoriaService.GetAll()).ToList(),
            Proveedores = (await _proveedorService.GetAll()).ToList()
        };

        return View(viewModel);
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateViewModel model)
    {
        if (!ModelState.IsValid) 
        {
            model.Categorias = (await _categoriaService.GetAll()).ToImmutableList();
            model.Proveedores = (await _proveedorService.GetAll()).ToImmutableList();
            return View(model);
        }
        
        await _funkoService.Create(model.Funko);
        
        return RedirectToAction(nameof(Index));
    }
}