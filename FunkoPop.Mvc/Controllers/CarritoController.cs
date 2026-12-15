using FunkoPop.Mvc.Models;
using FunkoPop.Shared.Services.Carrito;
using FunkoPop.Shared.Services.Funko;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FunkoPop.Mvc.Controllers;

/// <summary>
/// Carrito de la compra guardado en la sesión del navegador.
/// No hay base de datos detrás: el servicio escribe en la sesión de la petición y lo
/// que se escriba ahí muere cuando muere esa sesión. Los tres POST cierran con el
/// patrón Post-Redirect-Get y el mensaje viaja en TempData.
/// </summary>
/// <param name="carrito">Carrito en sesión.</param>
/// <param name="servicio">Catálogo: sirve para mirar si el producto existe antes de añadirlo.</param>
[Authorize(Policy = "RequireUser")]
public class CarritoController(ICarritoService carrito, IFunkoService servicio) : Controller
{
    /// <summary>
    /// Vista del carrito con sus líneas y los totales del resumen.
    /// </summary>
    /// <returns>Vista con las líneas y los totales leídos de la sesión.</returns>
    [HttpGet]
    public IActionResult Index()
        => View(new CarritoViewModel(carrito.GetLines(), carrito.TotalPrice, carrito.TotalUnits));

    /// <summary>
    /// Añade una unidad del producto. En el formulario solo viaja el identificador:
    /// el precio lo manda el servidor, que es quien lo lee del catálogo.
    /// </summary>
    /// <param name="id">Identificador del producto que se añade.</param>
    /// <returns>Redirección al carrito con el aviso en TempData.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anadir(long id)
    {
        var funko = await servicio.GetById(id);
        if (funko.IsFailure)
        {
            TempData["Error"] = "El producto que intentabas añadir ya no existe";
            return RedirectToAction(nameof(FunkosController.Index), "Funkos");
        }

        var linea = carrito.Add(funko.Value);
        if(linea.IsFailure)  TempData["Error"] = $"{linea.Error.Message}";
        else TempData["Exito"] = $"\"{linea.Value.Nombre}\" se ha añadido al carrito";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Quita la línea entera del producto indicado.
    /// </summary>
    /// <param name="id">Identificador del producto que se quita.</param>
    /// <returns>Redirección al carrito con el aviso en TempData.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Quitar(long id)
    {
        var quitada = carrito.Remove(id);

        TempData[quitada ? "Exito" : "Error"] = quitada
            ? "Producto retirado del carrito"
            : "Ese producto ya no estaba en el carrito";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Vacía el carrito entero: borra la clave de la sesión.
    /// </summary>
    /// <returns>Redirección al carrito con el aviso en TempData.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Vaciar()
    {
        carrito.Clear();
        TempData["Exito"] = "Carrito vaciado";
        return RedirectToAction(nameof(Index));
    }
}
