using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace FunkoPop.Mvc.Controllers;

/// <summary>
/// Guarda una cultura soportada en la cookie y vuelve al catálogo.
/// </summary>
public class IdiomaController(IOptions<RequestLocalizationOptions> opciones) : Controller {
    public IActionResult Index(string? lang, string? nombre, string? categoria) {
        var culturas = opciones.Value.SupportedCultures ?? [];
        CultureInfo? cultura = null;

        if (!string.IsNullOrWhiteSpace(lang)) {
            try {
                cultura = new CultureInfo(lang);
            } catch (CultureNotFoundException) {
                cultura = null;
            }
        }

        if (cultura is null || culturas.All(c => c.Name != cultura.Name)) {
            cultura = new CultureInfo("es-ES");
        }

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(cultura)),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) });

        return RedirectToAction("Index", "Funkos", new { nombre, categoria });
    }
}
