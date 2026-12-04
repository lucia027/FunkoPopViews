using System.ComponentModel.DataAnnotations;
using FunkoPop.Shared.Models;

namespace FunkoPop.Shared.Domain;

/// <summary>
/// Modelo que representa un CarritoItem (un item que está en un carrito) en la base de datos,
/// Incluye asl usuario y asl funko al que hacen referencia.
/// </summary>
public record CarritoItem
{
    /// <summary>ID único del item</summary>
    public long Id { get; set; }

    /// <summary>ID del usuario propietario del carrito (FK).</summary>
    public long UsuarioId { get; set; }

    /// <summary>Usuario propietario del carrito.</summary>
    public virtual AppUser Usuario { get; set; } = null!;

    /// <summary>ID del producto en el carrito (FK).</summary>
    public long ProductoId { get; set; }

    /// <summary>Producto en el carrito.</summary>
    public virtual Funko Funko { get; set; } = null!;

    /// <summary>Precio del funko al momento de agregarlo al carrito.</summary>
    public decimal Precio { get; set; }
    
    /// <summary>Cantidad de unidades que se quiere del funko</summary>
    public decimal Cantidad { get; set; }
}