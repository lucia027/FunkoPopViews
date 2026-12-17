using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace FunkoPop.Tests.Playwright;

/// <summary>
/// Base de los tests E2E: lee la configuración de la web y centraliza
/// el inicio y cierre de sesión que comparten todos los flujos.
/// </summary>
public abstract class E2ETestBase : PageTest
{
    protected static readonly IConfiguration Config = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false)
        .AddJsonFile("appsettings.Development.json", optional: true)
        .AddUserSecrets(Assembly.GetExecutingAssembly())
        .AddEnvironmentVariables()
        .Build();

    protected static readonly string Url = Config["Mvc:BaseUrl"]!;

    /// <summary>
    /// La ruta por defecto del catálogo se genera como "/" porque Index es la acción
    /// predeterminada de la ruta de MVC.
    /// </summary>
    protected static readonly string HomeUrl = $"{Url.TrimEnd('/')}/";
    protected static readonly string UserEmail = Config["User:Email"]!;
    protected static readonly string UserPassword = Config["User:Password"]!;
    protected static readonly string AdminEmail = Config["Admin:Email"]!;
    protected static readonly string AdminPassword = Config["Admin:Password"]!;

    protected async Task LoginComoUserAsync()
    {
        await Page.GotoAsync($"{Url}/Login/Login");
        await Page.Locator("[data-validation='login-email']").FillAsync(UserEmail);
        await Page.Locator("[data-validation='login-password']").FillAsync(UserPassword);
        await Page.Locator("[data-validation='login-submit']").ClickAsync();
        await Expect(Page).ToHaveURLAsync(HomeUrl);
    }

    protected async Task LoginComoAdminAsync()
    {
        await Page.GotoAsync($"{Url}/Login/Login");
        await Page.Locator("[data-validation='login-email']").FillAsync(AdminEmail);
        await Page.Locator("[data-validation='login-password']").FillAsync(AdminPassword);
        await Page.Locator("[data-validation='login-submit']").ClickAsync();
        await Expect(Page).ToHaveURLAsync(HomeUrl);
    }

    protected async Task CerrarSesionAsync()
    {
        await Page.GotoAsync($"{Url}/Login/MiCuenta");
        await Page.Locator("[data-validation='account-signout']").ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{Url}/Login");
    }

    /// <summary>
    /// Deja el carrito vacío para que cada test parta del mismo estado.
    /// </summary>
    protected async Task VaciarCarritoSiTieneLineasAsync()
    {
        await Page.GotoAsync($"{Url}/Carrito");

        var vaciar = Page.Locator("[data-validation='cart-clear']");
        if (await vaciar.CountAsync() > 0)
        {
            await vaciar.ClickAsync();
            await Expect(Page.Locator("[data-validation='cart-empty']")).ToBeVisibleAsync();
        }
    }

    /// <summary>
    /// Devuelve el identificador del primer Funko del catálogo.
    /// </summary>
    protected async Task<string> PrimerFunkoDelCatalogoAsync()
    {
        await Page.GotoAsync($"{Url}/Funkos");

        var primero = Page.Locator("[data-validation='catalog-item']").First;
        await Expect(primero).ToBeVisibleAsync();

        var id = await primero.GetAttributeAsync("data-funko-id");
        Assert.That(id, Is.Not.Null.And.Not.Empty, "El primer Funko del catálogo no tiene data-funko-id.");
        return id!;
    }
    
    /// <summary>
    /// Devuelve el stock del primer Funko del catálogo.
    /// </summary>
    protected async Task<int> StockPrimerFunkoDelCatalogoAsync()
    {
        await Page.GotoAsync($"{Url}/Funkos");

        var stock = Page.Locator("[data-validation='catalog-item']")
            .First
            .Locator("[data-validation='catalog-item-stock']");

        await Expect(stock).ToBeVisibleAsync();

        var texto = await stock.InnerTextAsync();
        
        var match = Regex.Match(texto, @"\d+");

        if (!match.Success)
            throw new FormatException($"No se pudo obtener el stock: {texto}");

        return int.Parse(match.Value);
    }
}
