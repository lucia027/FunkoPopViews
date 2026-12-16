using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FunkoPop.Shared.Utils;

/// <summary>
/// Convierte el precio de un formulario sin depender de la cultura de la petición.
/// Acepta el punto o la coma como separador decimal (16.95 o 16,95) y hasta dos decimales.
/// No admite separadores de miles, porque "1.234" sería ambiguo entre idiomas.
/// Sin este binder, con la cultura en-US el texto "16,95" se interpretaría como 1695.
/// </summary>
public sealed partial class PrecioModelBinder : IModelBinder {
    // Mismo patrón que valida el cliente en _ValidationScriptsPartial.cshtml.
    [GeneratedRegex(@"^\d+(?:[.,]\d{1,2})?$")]
    private static partial Regex PatronPrecio();

    public Task BindModelAsync(ModelBindingContext bindingContext) {
        ArgumentNullException.ThrowIfNull(bindingContext);

        var valor = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (valor == ValueProviderResult.None) {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valor);

        var texto = valor.FirstValue?.Trim();
        if (string.IsNullOrEmpty(texto)) {
            // Se deja sin asignar: [Required] y [Range] informan del error.
            return Task.CompletedTask;
        }

        if (PatronPrecio().IsMatch(texto)
            && decimal.TryParse(texto.Replace(',', '.'),
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var precio)) {
            bindingContext.Result = ModelBindingResult.Success(precio);
        } else {
            bindingContext.ModelState.TryAddModelError(
                bindingContext.ModelName,
                "El precio debe ser un número con hasta dos decimales, por ejemplo 11,22 o 11.22.");
        }

        return Task.CompletedTask;
    }
}
