using CSharpFunctionalExtensions;
using FunkoPop.Shared.Domain;
using FunkoPop.Shared.Dto.Funko;
using FunkoPop.Shared.Errors;
using FunkoPop.Shared.Utils;

namespace FunkoPop.Shared.Services.Carrito;


/// <summary>
/// Carrito sobre <c>ISession</c>.
/// La sesión se pide al contexto HTTP (HttpContext.Session), igual que en las dos
/// visiones, y el contenido viaja serializado con los métodos SetJson y GetJson:
/// un solo objeto, un solo paso de ida y vuelta.
/// </summary>
/// <param name="accessor">Acceso al contexto HTTP de la petición en curso.</param>
public class CarritoService(IHttpContextAccessor accessor) : ICarritoService
{
    /// <summary>Clave de la sesión donde vive la lista de líneas.</summary>
    private const string CartKey = "Carrito";

    /// <summary>
    /// La sesión de la petición en curso. Sin HttpContext no hay carrito: este servicio
    /// solo funciona dentro de una petición con el middleware de sesión configurado.
    /// </summary>
    private ISession Session => accessor.HttpContext?.Session
        ?? throw new InvalidOperationException(
            "No hay HttpContext disponible: el carrito solo existe dentro de una petición con sesión.");

    /// <inheritdoc />
    public IReadOnlyList<CarritoItem> GetLines() =>
        Session.GetJson<List<CarritoItem>>(CartKey) ?? [];

    /// <inheritdoc />
    public Result<CarritoItem, DomainError> Add(FunkoDto funko)
    {
        var lineas = GetLines().ToList();
        var existente = lineas.FirstOrDefault(l => l.FunkoId == funko.Id);

        CarritoItem linea;
        if (existente is null)
        {
            if (funko.Stock < 1) return CarritoItemError.StockInsuficente(funko.Nombre);
            linea = new CarritoItem {FunkoId = funko.Id, Nombre = funko.Nombre, Precio = funko.Precio, Cantidad = 1};
            lineas.Add(linea);
        }
        else
        {
            linea = existente with { Cantidad = existente.Cantidad + 1 };
            if (linea.Cantidad > funko.Stock) return CarritoItemError.StockInsuficente(linea.Nombre);
            lineas[lineas.IndexOf(existente)] = linea;
        }

        Session.SetJson(CartKey, lineas);
        return linea;
    }

    /// <inheritdoc />
    public bool Remove(long funkoId)
    {
        var lineas = GetLines().ToList();
        var quitada = lineas.RemoveAll(l => l.FunkoId == funkoId) > 0;

        if (quitada)
        {
            Session.SetJson(CartKey, lineas);
        }
        return quitada;
    }

    /// <inheritdoc />
    public void Clear() => Session.Remove(CartKey);

    /// <inheritdoc />
    public int TotalUnits => GetLines().Sum(l => l.Cantidad);
    
    /// <inheritdoc />
    public decimal TotalPrice => GetLines().Sum(l => l.Cantidad * l.Precio);
}
