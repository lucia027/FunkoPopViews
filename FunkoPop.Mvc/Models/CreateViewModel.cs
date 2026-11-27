using System.Collections.Immutable;
using FunkoPop.Mvc.Controllers;
using FunkoPop.Shared.Dto.Categoria;
using FunkoPop.Shared.Dto.Funko;
using FunkoPop.Shared.Dtos.Proveedor;

namespace FunkoPop.Mvc.Models;

/// <summary>
/// Agrupa las propiedades necesarias que los métodos Create de <see cref="FunkosController"/> necesitan para: crear la vista, procesar y almacenar los datos
/// </summary>
public class CreateViewModel
{
    public CreateFunkoDto Funko { get; set; } = new();
    public ImmutableList<CategoriaDto> Categorias { get; init; } = ImmutableList<CategoriaDto>.Empty;
    public ImmutableList<ProveedorDto> Proveedores { get; init; } = ImmutableList<ProveedorDto>.Empty;
}