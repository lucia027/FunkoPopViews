using Microsoft.Playwright;
using NUnit.Framework;

namespace FunkoPop.Tests.Playwright;

/// <summary>
/// Flujos del carrito con el usuario USER sembrado por la aplicación.
/// </summary>
[TestFixture]
public class CarritoTests : E2ETestBase
{
    [Test]
    public async Task AnadirFunkoDesdeCatalogo_ApareceEnElCarrito()
    {
        await LoginComoUserAsync();
        await VaciarCarritoSiTieneLineasAsync();

        var id = await PrimerFunkoDelCatalogoAsync();
        await AnadirDesdeCatalogoAsync(id);

        await Expect(Page).ToHaveURLAsync($"{Url}/Carrito");
        await Expect(Linea(id)).ToBeVisibleAsync();
        await Expect(Page.Locator("[data-validation='cart-success']")).ToBeVisibleAsync();
        await Expect(Page.Locator("[data-validation='cart-total-units']")).ToHaveTextAsync("1");
        await Expect(Linea(id).Locator("[data-validation='cart-item-quantity']")).ToContainTextAsync("1");
    }

    [Test]
    public async Task AnadirLaMismaUnidadDosVeces_IncrementaLaCantidad()
    {
        await LoginComoUserAsync();
        await VaciarCarritoSiTieneLineasAsync();

        var id = await PrimerFunkoDelCatalogoAsync();
        await AnadirDesdeCatalogoAsync(id);
        
        await Linea(id).Locator("[data-validation='cart-add']").ClickAsync();

        await Expect(Linea(id).Locator("[data-validation='cart-item-quantity']")).ToContainTextAsync("2");
        await Expect(Page.Locator("[data-validation='cart-total-units']")).ToHaveTextAsync("2");
    }

    [Test]
    public async Task AnadirAlCarritoMasQueStock_NoSePuede()
    {
        await LoginComoUserAsync();
        await VaciarCarritoSiTieneLineasAsync();

        var id = await PrimerFunkoDelCatalogoAsync();
        var stock = await StockPrimerFunkoDelCatalogoAsync();
        await AnadirDesdeCatalogoAsync(id);

        //ya se ha pulsado una vez y por lo tanto se necesita la misma cantidad de veces como stock tenga para sobrepasarlo que no deje añadir más
        for (var i = 0; i < stock; i++)
        {
            await Linea(id).Locator("[data-validation='cart-add']").ClickAsync();
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        await Expect(Linea(id).Locator("[data-validation='cart-item-quantity']")).ToContainTextAsync(stock.ToString());
        await Expect(Page.Locator("[data-validation='cart-error']")).ToContainTextAsync("No se pueden añadir más unidades");
    }

    [Test]
    public async Task VaciarElCarrito_EliminaTodasLasLineas()
    {
        await LoginComoUserAsync();
        await VaciarCarritoSiTieneLineasAsync();

        var id = await PrimerFunkoDelCatalogoAsync();
        await AnadirDesdeCatalogoAsync(id);

        await Page.Locator("[data-validation='cart-clear']").ClickAsync();

        await Expect(Page.Locator("[data-validation='cart-empty']")).ToBeVisibleAsync();
        await Expect(Page.Locator("[data-validation='cart-lines']")).ToBeHiddenAsync();
        await Expect(Page.Locator("[data-validation='cart-success']")).ToHaveTextAsync("Carrito vaciado");
    }

    private ILocator Linea(string id) =>
        Page.Locator($"[data-validation='cart-item'][data-funko-id='{id}']");

    private async Task AnadirDesdeCatalogoAsync(string id)
    {
        await Page.GotoAsync($"{Url}/Funkos");
        await Page.Locator($"[data-validation='catalog-item'][data-funko-id='{id}'] [data-validation='catalog-add-to-cart']")
            .ClickAsync();
    }
}
