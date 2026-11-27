using System.Collections.Immutable;
using FunkoPop.Shared.Dto.Categoria;
using FunkoPop.Shared.Dto.Funko;
using FunkoPop.Shared.Dtos.Proveedor;

namespace FunkoPop.Mvc.Models;

/// <summary>
/// ViewModel que contiene los datos necesarios para editar
/// un Funko, incluyendo el identificador original, los datos
/// modificables y las listas auxiliares para los desplegables.
/// </summary>
public class EditViewModel
{
    /// <summary>
    /// Ruta de la imagen actualmente asociada al Funko.
    /// Se utiliza para mostrar la imagen original en la vista de edición.
    /// </summary>
    public string? ImagenActual { get; set; }
    
    /// <summary>
    /// Identificador del Funko original que se desea actualizar.
    /// Se utiliza para localizar el registro en el servicio,
    /// ya que el UpdateFunkoDto no contiene este identificador.
    /// </summary>
    public long FunkoViejo { get; set; }

    /// <summary>
    /// DTO que contiene los nuevos datos del Funko
    /// que se enviarán al servicio para su actualización.
    /// </summary>
    public UpdateFunkoDto Funko { get; set; } = new();

    /// <summary>
    /// Lista inmutable de categorías disponibles.
    /// Se utiliza para cargar las opciones del desplegable
    /// de categorías en el formulario de edición.
    /// </summary>
    public ImmutableList<CategoriaDto> Categorias { get; set; }
        = ImmutableList<CategoriaDto>.Empty;

    /// <summary>
    /// Lista inmutable de proveedores disponibles.
    /// Se utiliza para cargar las opciones del desplegable
    /// de proveedores en el formulario de edición.
    /// </summary>
    public ImmutableList<ProveedorDto> Proveedores { get; set; }
        = ImmutableList<ProveedorDto>.Empty;
}