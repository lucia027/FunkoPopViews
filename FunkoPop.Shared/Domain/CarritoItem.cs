using FunkoPop.Shared.Models;

namespace FunkoPop.Shared.Domain;

/// <summary>
/// Representa un elemento dentro del carrito de compras de un usuario,
/// asociando un <see cref="AppUser"/> con un <see cref="Funko"/> y conservando
/// el precio congelado al momento de añadirlo.
/// </summary>
public record CarritoItem
{
    /// <summary>
    /// Identificador único del elemento en el carrito (clave primaria).
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Identificador del usuario propietario del carrito (clave foránea hacia <see cref="AppUser"/>).
    /// </summary>
    public Guid UsuarioId { get; set; }

    /// <summary>
    /// Entidad de navegación al usuario propietario del carrito.
    /// </summary>
    public virtual AppUser Usuario { get; set; } = null!;

    /// <summary>
    /// Identificador del Funko añadido al carrito (clave foránea hacia <see cref="Funko"/>).
    /// </summary>
    public long ProductoId { get; set; }

    /// <summary>
    /// Entidad de navegación al Funko asociado a este elemento del carrito.
    /// </summary>
    public virtual Funko Funko { get; set; } = null!;

    /// <summary>
    /// Precio unitario del Funko en el momento en que se añadió al carrito,
    /// para evitar que cambios posteriores de catálogo alteren el importe del carrito.
    /// </summary>
    public decimal Precio { get; set; }

    /// <summary>
    /// Cantidad de unidades solicitadas de este Funko en el carrito.
    /// </summary>
    public int Cantidad { get; set; }

    /// <summary>
    /// Token de concurrencia optimista mapeado a la columna del sistema <c>xmin</c>
    /// en PostgreSQL mediante <c>ModelBuilder</c> para detectar conflictos de escritura.
    /// </summary>
    public uint Version { get; set; }

    /// <summary>
    /// Indica si el registro está marcado como eliminado lógicamente.
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>
    /// Fecha y hora en UTC en que se creó el registro.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Fecha y hora en UTC de la última actualización del registro.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>Constructor sin parámetros requerido por Entity Framework Core.</summary>
    public CarritoItem() { }
}