using FunkoApi.Back.Dto.Categoria;
using FunkoApi.Back.Models;

namespace FunkoPop.Mvc.Models;

public class CreateViewModel(List<CategoriaDto> Categorias)
{
    public List<Categoria> Categorias { get; init; }
}