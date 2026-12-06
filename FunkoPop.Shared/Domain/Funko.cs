using FunkoPop.Shared.Models;
using MongoDB.Bson;

namespace FunkoPop.Shared.Domain;

/// <summary>
/// Modelo que representa un Funko en la base de datos,
/// incluyendo su categoría, proveedor, precio, stock, límites y fechas.
/// </summary>
public record Funko
{
    /// <summary>Identificador único del Funko.</summary>
    public long Id { get; set; }

    /// <summary>Nombre del Funko.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Precio unitario del Funko.</summary>
    public decimal Precio { get; set; }

    /// <summary>Stock total disponible del Funko.</summary>
    public int Stock { get; set; }

    /// <summary>URL o ruta de la imagen del Funko.</summary>
    public string Imagen { get; set; } = string.Empty;

    /// <summary>Identificador de la categoría asociada (clave foránea).</summary>
    public string CategoriaId { get; set; } = string.Empty;

    /// <summary>Categoría asociada al Funko.</summary>
    public virtual Categoria? Categoria { get; set; }

    /// <summary>Identificador del proveedor en MongoDB.</summary>
    public ObjectId ProveedorId { get; set; }

    /// <summary>Token de concurrencia optimista mapeado a <c>xmin</c> en PostgreSQL.</summary>
    public uint Version { get; set; }

    /// <summary>Indica si el registro está marcado como borrado lógico.</summary>
    public bool IsDeleted { get; set; }

    /// <summary>Fecha y hora UTC de creación del registro.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Fecha y hora UTC de la última actualización del registro.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Constructor sin parámetros requerido por Entity Framework Core.</summary>
    public Funko() { }
}