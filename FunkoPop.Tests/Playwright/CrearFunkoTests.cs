using Microsoft.Playwright;
using NUnit.Framework;
using System.Text.RegularExpressions;

namespace FunkoPop.Tests.Playwright;

/// <summary>
/// Flujos de alta de Funkos con el usuario ADMIN.
/// </summary>
[TestFixture]
public class CrearFunkoTests : E2ETestBase
{
    [Test]
    public async Task Create_MuestraElFormularioAlAdministrador()
    {
        await LoginComoAdminAsync();

        await Page.GotoAsync($"{Url}/Funkos/Create");

        await Expect(Page.Locator("[data-validation='create-funko-form']")).ToBeVisibleAsync();
        await Expect(Page.Locator("[data-validation='create-submit']")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Create_SinDatos_MuestraLosErroresDeValidacion()
    {
        await LoginComoAdminAsync();
        await Page.GotoAsync($"{Url}/Funkos/Create");

        await Page.Locator("[data-validation='create-submit']").ClickAsync();

        // La validación de cliente rellena los mensajes junto a cada campo.
        await Expect(Page.Locator("[data-validation='create-nombre-error']")).ToHaveTextAsync(new Regex(".+"));
        await Expect(Page.Locator("[data-validation='create-precio-error']")).ToHaveTextAsync(new Regex(".+"));
        await Expect(Page.Locator("[data-validation='create-stock-error']")).ToHaveTextAsync(new Regex(".+"));
        await Expect(Page).ToHaveURLAsync(new Regex("/Funkos/Create"));
    }

    [Test]
    public async Task Create_ConDatosValidos_SinImagen_CreaElFunkoYLoMuestraEnDetalles()
    {
        await LoginComoAdminAsync();

        var nombre = $"Funko E2E {Guid.NewGuid():N}";

        await Page.GotoAsync($"{Url}/Funkos/Create");
        await Page.Locator("[data-validation='create-nombre']").FillAsync(nombre);
        await Page.Locator("[data-validation='create-categoria']")
            .SelectOptionAsync(new SelectOptionValue { Index = 1 });
        await Page.Locator("[data-validation='create-proveedor']")
            .SelectOptionAsync(new SelectOptionValue { Index = 1 });
        await Page.Locator("[data-validation='create-precio']").FillAsync("19,99");
        await Page.Locator("[data-validation='create-stock']").FillAsync("3");

        await Page.Locator("[data-validation='create-submit']").ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/Funkos/Details/"));
        await Expect(Page.Locator("[data-validation='details-name']")).ToHaveTextAsync(nombre);
        await Expect(Page.Locator("[data-validation='details-stock']")).ToContainTextAsync("3");
        var imagen = Page.Locator("[data-validation='details-image']");
        await Expect(imagen).ToBeVisibleAsync();
        await Expect(imagen).ToHaveAttributeAsync("src", new Regex("DefaultImage\\.png$"));
        await Expect(imagen).ToHaveAttributeAsync("alt", nombre);
    }
    
    [Test]
    public async Task Create_ConDatosValidos_ConImagen_GuardaLaImagenYLaMuestraEnDetalles()
    {
        await LoginComoAdminAsync();

        var nombre = $"Funko E2E {Guid.NewGuid():N}";

        await Page.GotoAsync($"{Url}/Funkos/Create");
        await Page.Locator("[data-validation='create-nombre']").FillAsync(nombre);
        await Page.Locator("[data-validation='create-categoria']")
            .SelectOptionAsync(new SelectOptionValue { Index = 1 });
        await Page.Locator("[data-validation='create-proveedor']")
            .SelectOptionAsync(new SelectOptionValue { Index = 1 });
        await Page.Locator("[data-validation='create-precio']").FillAsync("19,99");
        await Page.Locator("[data-validation='create-stock']").FillAsync("3");

        await Page.Locator("[data-validation='create-imagen']")
            .SetInputFilesAsync(Path.Combine(AppContext.BaseDirectory, "SeedImages", "funkos", "ariel.png"));
        
        await Page.Locator("[data-validation='create-submit']").ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/Funkos/Details/"));
        await Expect(Page.Locator("[data-validation='details-name']")).ToHaveTextAsync(nombre);

        var imagen = Page.Locator("[data-validation='details-image']");
        await Expect(imagen).ToBeVisibleAsync();
        await Expect(imagen).ToHaveAttributeAsync("src", new Regex("/uploads/funkos/.+\\.png$"));
        await Expect(imagen).ToHaveAttributeAsync("alt", nombre);

        var src = await imagen.GetAttributeAsync("src");
        Assert.That(src, Does.Not.Contain("funko-sin-foto"));
    }
}
