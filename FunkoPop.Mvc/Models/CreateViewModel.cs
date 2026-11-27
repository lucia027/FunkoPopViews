using System.Collections.Immutable;
using FunkoPop.Shared.Dto.Categoria;
using FunkoPop.Shared.Dto.Funko;
using FunkoPop.Shared.Dtos.Proveedor;

namespace FunkoPop.Mvc.Models;

public class CreateViewModel
{
    public CreateFunkoDto Funko { get; set; } = new();
    public ImmutableList<CategoriaDto> Categorias { get; init; } = ImmutableList<CategoriaDto>.Empty;
    public ImmutableList<ProveedorDto> Proveedores { get; init; } = ImmutableList<ProveedorDto>.Empty;
}