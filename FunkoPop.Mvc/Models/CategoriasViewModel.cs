using FunkoPop.Shared.Dto.Categoria;

namespace FunkoPop.Mvc.Models;

/// <summary>
/// Datos que necesita la vista del listado de categorías.
/// </summary>
/// <param name="Categorias">Categorías que la vista muestra como enlaces al catálogo filtrado.</param>
public record CategoriasViewModel(IReadOnlyList<CategoriaDto> Categorias);
