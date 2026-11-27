using FunkoPop.Shared.Dto.Categoria;
using FunkoPop.Shared.Dto.Funko;

namespace FunkoPop.Mvc.Models;

public record IndexViewModel(
    IReadOnlyList<FunkoDto> Funkos,
    IReadOnlyList<CategoriaDto> Categorias,
    string? Nombre,
    string? CategoriaSeleccionada
) { }