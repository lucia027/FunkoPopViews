using FunkoApi.Back.Dto.Categoria;
using FunkoApi.Back.Dto.Funko;
using FunkoApi.Back.Dtos.Proveedor;
using FunkoApi.Back.Models;

namespace FunkoPop.Mvc.Models;

public class CreateViewModel
{
    public CreateFunkoDto Funko { get; init; } = new();
    public List<CategoriaDto> Categorias { get; init; } = new();
    public List<ProveedorDto> Proveedores { get; init; } = new();
}