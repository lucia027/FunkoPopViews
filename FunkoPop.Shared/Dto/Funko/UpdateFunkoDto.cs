using System.ComponentModel.DataAnnotations;
using FunkoPop.Shared.Utils;
using Microsoft.AspNetCore.Mvc;

namespace FunkoPop.Shared.Dto.Funko;

/// <summary>
/// DTO que contiene los datos necesarios para actualizar un Funko.
/// Incluye las validaciones de los campos mediante Data Annotations.
/// </summary>
public record UpdateFunkoDto {
    
    /// <summary>Nombre que tendrá el funko después de actualizarlo.</summary>
    [Required(ErrorMessage = "El nombre es obligatorio")]
    [MaxLength(100, ErrorMessage = "El nombre no puede tener más de 100 caracteres")]
    public string Nombre { get; init; } = string.Empty;

    /// <summary>Nuevo precio de venta sujeto al intervalo de validación.</summary>
    [Required(ErrorMessage = "El precio es obligatorio")]
    [Range(0.01, 999999.99, ErrorMessage = "El precio debe estar entre 0,01 y 999.999,99")]
    [ModelBinder(typeof(PrecioModelBinder))]
    public decimal Precio { get; init; }

    /// <summary>Número de unidades que se almacenará tras la actualización.</summary>
    [Required(ErrorMessage = "El stock es obligatorio.")]    
    [Range(0, int.MaxValue, ErrorMessage = "El stock debe ser un número entero igual o mayor que 0")]
    public int Stock { get; init; }
    
    /// <summary>Imagen opcional de reemplazo; si no se aporta, se conserva la actual.</summary>
    public IFormFile? Imagen { get; init; }

    /// <summary>Solicita sustituir la imagen actual por la predeterminada al guardar.</summary>
    public bool EliminarImagen { get; init; }

    /// <summary>Identificador de la categoría que se asignará al funko.</summary>
    [Required(ErrorMessage = "La categoría es obligatoria")]
    public string Categoria { get; init; } = string.Empty;

    /// <summary>Identificador textual del proveedor que quedará asociado al funko.</summary>
    [Required(ErrorMessage = "El proveedor es obligatorio")]
    public string Proveedor { get; init; } = string.Empty;
}
