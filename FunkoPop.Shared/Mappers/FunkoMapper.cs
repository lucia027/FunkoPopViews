using FunkoPop.Shared.Domain;
using FunkoPop.Shared.Dto.Categoria;
using FunkoPop.Shared.Dto.Funko;
using FunkoPop.Shared.Dtos.Proveedor;
using FunkoPop.Shared.Models;

namespace FunkoPop.Shared.Mappers;

/// <summary>
/// Métodos de extensión para mapear entre el <see cref="Funko" /> y el DTO <see cref="FunkoDto" />.
/// </summary>
public static class FunkoMapper {
    /// <summary>
    /// Convierte <see cref="Funko" /> a su respectivo <see cref="FunkoDto" />
    /// </summary>
    /// <param name="funko">Entidad Funko a mapear.</param>
    /// <param name="proveedorNombre">Nombre del proveedor asociado, si se conoce.</param>
    /// <returns>FunkoDto resultante.</returns>
    public static FunkoDto ToDto(this Funko funko, string proveedorNombre = "") {
        return new FunkoDto(
            funko.Id,
            funko.Nombre,
            funko.Precio,
            funko.Stock,
            funko.Imagen,
            funko.Categoria?.ToDto() ?? new CategoriaDto(string.Empty, "", false, DateTime.UtcNow, DateTime.UtcNow),
            funko.ProveedorId.ToString() ?? "",
            proveedorNombre,
            funko.IsDeleted,
            funko.CreatedAt,
            funko.UpdatedAt
        );
    }

    // /// <summary>
    // /// Convierte un <see cref="FunkoDto"/>. a su respectivo <see cref="Funko"/>
    // /// </summary>
    // /// <param name="dto">DTO de Funko a mapear.</param>
    // /// <param name="idCategoria">El id de la categoria</param>
    // /// <returns>Funko resultante.</returns>
    // public static Funko ToModel(this FunkoDto dto)
    // {
    //     return new Funko(
    //         dto.Id,
    //         dto.Nombre,
    //         dto.Precio,
    //         dto.Stock,
    //         dto.Categoria.ToModel(),
    //         dto.ProveedorType.ToModel(),
    //         dto.IsDeleted,
    //         dto.CreatedAt,
    //         dto.UpdatedAt
    //     );
    // }
}
