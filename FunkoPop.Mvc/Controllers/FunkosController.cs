using FunkoApi.Back.Services.Categoria;
using FunkoApi.Back.Services.Funko;
using FunkoPop.Mvc.Models;
using Microsoft.AspNetCore.Mvc;

namespace FunkoPop.Mvc.Controllers;

public class FunkosController : Controller
{
    public async Task<IActionResult> Create(ICategoriaService service)
    {
        var categorias = await service.GetAll();
        var proveedores = await service.GetAll();
        return View(new CreateViewModel(categorias.ToList()));
    }
}