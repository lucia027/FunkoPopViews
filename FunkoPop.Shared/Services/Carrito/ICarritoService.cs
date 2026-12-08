using CSharpFunctionalExtensions;
using FunkoPop.Shared.Domain;
using FunkoPop.Shared.Dto.Funko;
using FunkoPop.Shared.Errors;

namespace FunkoPop.Shared.Services.Carrito;

public interface ICarritoService
{
    /// <summary>
    /// Líneas que hay ahora en el carrito; vacío si es la primera visita.
    /// </summary>
    /// <returns>Las líneas del carrito.</returns>
    IReadOnlyList<CarritoItem> GetLines();

    /// <summary>
    /// Añade una unidad del producto; si ya estaba, sube la cantidad en vez de repetir la línea.
    /// </summary>
    /// <param name="producto">Producto que se añade, con su precio del momento.</param>
    /// <returns>La línea resultante, con la cantidad actualizada o un error de dominio.</returns>
    Result<CarritoItem, DomainError> Add(FunkoDto producto);

    /// <summary>
    /// Quita la línea entera del producto indicado.
    /// </summary>
    /// <param name="funkoId">Identificador del funko.</param>
    /// <returns>true si había una línea; false si no estaba en el carrito.</returns>
    bool Remove(long funkoId);

    /// <summary>
    /// Vacía el carrito entero.
    /// </summary>
    void Clear();

    /// <summary>
    /// Suma de unidades de todas las líneas, para el contador del layout.
    /// </summary>
    int TotalUnits { get; }
    
    /// <summary>
    /// Suma de los precios * cantidades.
    /// </summary>
    decimal TotalPrice { get; }
}