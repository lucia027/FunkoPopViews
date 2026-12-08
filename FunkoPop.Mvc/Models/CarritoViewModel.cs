using FunkoPop.Shared.Domain;

namespace FunkoPop.Mvc.Models;

/// <summary>
/// Datos que necesita la vista del carrito: las líneas que hay en la sesión
/// y los dos totales que se muestran en el resumen.
/// </summary>
/// <param name="Items">Líneas que hay ahora en el carrito.</param>
/// <param name="PrecioTotal">Suma de los subtotales de todas las líneas.</param>
/// <param name="TotalItems">Suma de unidades de todas las líneas.</param>
public record CarritoViewModel(
    IReadOnlyList<CarritoItem> Items,
    decimal PrecioTotal,
    int TotalItems
);
