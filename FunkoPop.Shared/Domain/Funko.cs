using FunkoPop.Shared.Models;
using MongoDB.Bson;

namespace FunkoPop.Shared.Domain;

public record Funko
{
    public long Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public decimal Precio { get; set; }
    public int Stock { get; set; }
    public string Imagen { get; set; } = string.Empty;
    public string CategoriaId { get; set; } = string.Empty;
    public Categoria? Categoria { get; set; }
    public ObjectId ProveedorId { get; set; }
    public uint Version { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Constructor vacío
    public Funko() { }

    // Constructor antiguo de 11 parámetros
    public Funko(
        long id,
        string nombre,
        decimal precio,
        int stock,
        string imagen,
        string categoriaId,
        Categoria? categoria,
        ObjectId proveedorId,
        bool isDeleted,
        DateTime createdAt,
        DateTime updatedAt)
    {
        Id = id;
        Nombre = nombre;
        Precio = precio;
        Stock = stock;
        Imagen = imagen;
        CategoriaId = categoriaId;
        Categoria = categoria;
        ProveedorId = proveedorId;
        IsDeleted = isDeleted;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    // Constructor simplificado
    public Funko(
        string nombre,
        decimal precio,
        int stock,
        string imagen,
        string categoriaId,
        ObjectId proveedorId)
    {
        Nombre = nombre;
        Precio = precio;
        Stock = stock;
        Imagen = imagen;
        CategoriaId = categoriaId;
        ProveedorId = proveedorId;
    }
}