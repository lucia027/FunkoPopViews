using FunkoPop.Shared.Models;

namespace FunkoPop.Shared.Domain;

/// <summary>
/// Representa un elemento dentro del carrito de compras asociandolo a un<see cref="Funko"/> y conservando
/// el precio congelado al momento de añadirlo.
/// </summary>
public record CarritoItem
{
    /// <summary>
    /// Clave foránea de <see cref="Funko"/>
    /// </summary>
    public long FunkoId { get; set; }
    
    /// <summary>
    /// El nombre del funko.
    /// </summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>
    /// Precio unitario del Funko en el momento en que se añadió al carrito,
    /// para evitar que cambios posteriores de catálogo alteren el importe del carrito.
    /// </summary>
    public decimal Precio { get; set; }

    /// <summary>
    /// Cantidad de unidades solicitadas de este Funko en el carrito.
    /// </summary>
    public int Cantidad { get; set; }
    
    /// <summary>Constructor sin parámetros requerido por Entity Framework Core.</summary>
    public CarritoItem() { }
}