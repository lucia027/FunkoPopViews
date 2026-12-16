using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace FunkoPop.Tests.Playwright;

/// <summary>
/// Flujo de Login entrar, salir y crear usuario.
/// </summary>
[TestFixture]
public class LoginTests : E2ETestBase
{
    [Test]
    public async Task Logearse_Como_Admin_Funciona()
    {
        await LoginComoAdminAsync();

        await Expect(Page.Locator("[data-validation='nav-account']")).ToBeVisibleAsync();

        // Solo ADMIN ve el enlace de crear
        await Expect(Page.Locator("[data-validation='catalog-create-link']")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Registro_CreaUsuario()
    {

        await RegistrarUsuarioAsync( EmailUnico(), UserPassword);

        await Expect(Page).ToHaveURLAsync(HomeUrl);
        await Expect(Page.Locator("[data-validation='nav-account']")).ToBeVisibleAsync();

        // Solo USER ve el carrito en la navegación
        await Expect(Page.Locator("[data-validation='nav-cart']")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Logearse_Como_User_Funciona()
    {
        await LoginComoUserAsync();

        await Expect(Page.Locator("[data-validation='nav-account']")).ToBeVisibleAsync();
        await Expect(Page.Locator("[data-validation='nav-cart']")).ToBeVisibleAsync();
        await Expect(Page.Locator("[data-validation='catalog-create-link']")).ToBeHiddenAsync();
    }

    [Test]
    public async Task Signout_Como_User_CierraSesion()
    {
        await LoginComoUserAsync();

        await CerrarSesionAsync();
        
        await Expect(Page.Locator("[data-validation='nav-login']")).ToBeVisibleAsync();
        await Expect(Page.Locator("[data-validation='nav-cart-guest']")).ToBeVisibleAsync();
        await Expect(Page.Locator("[data-validation='nav-cart']")).ToBeHiddenAsync();
        await Expect(Page.Locator("[data-validation='nav-account']")).ToBeHiddenAsync();
    }
    
    [Test]
    public async Task Signout_Como_Admin_CierraSesion()
    {
        await LoginComoAdminAsync();

        await CerrarSesionAsync();
        
        await Expect(Page.Locator("[data-validation='nav-login']")).ToBeVisibleAsync();
        await Expect(Page.Locator("[data-validation='nav-cart-guest']")).ToBeVisibleAsync();
        await Expect(Page.Locator("[data-validation='nav-cart']")).ToBeHiddenAsync();
        await Expect(Page.Locator("[data-validation='nav-account']")).ToBeHiddenAsync();
    }

    private static string EmailUnico() => $"user_{Guid.NewGuid():N}@test.local";

    private async Task RegistrarUsuarioAsync(string email, string password)
    {
        await Page.GotoAsync($"{Url}/Login/Registro");

        await Page.Locator("[data-validation='registro-nombre']").FillAsync("Usuario");
        await Page.Locator("[data-validation='registro-apellidos']").FillAsync("Prueba");
        await Page.Locator("[data-validation='registro-email']").FillAsync(email);
        await Page.Locator("[data-validation='registro-password']").FillAsync(password);
        await Page.Locator("[data-validation='registro-confirmacion']").FillAsync(password);
        await Page.Locator("[data-validation='registro-submit']").ClickAsync();
    }
}
