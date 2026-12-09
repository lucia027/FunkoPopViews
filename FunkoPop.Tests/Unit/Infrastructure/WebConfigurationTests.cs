using System.IO.Compression;
using FluentAssertions;
using FunkoPop.Shared.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace FunkoPop.Tests.Unit.Infrastructure;

[TestFixture]
[Category("Unit")]
public class WebConfigurationTests
{
    [Test]
    public void AddSessionState_ConfiguraCookieYTiempoDeSesion()
    {
        // Arrange
        var servicios = new ServiceCollection();
        // Act
        var resultado = servicios.AddSessionState(".Pruebas.Session");
        // Assert
        resultado.Should().BeSameAs(servicios);
        using var proveedor = servicios.BuildServiceProvider();
        var opciones = proveedor.GetRequiredService<IOptions<SessionOptions>>().Value;
        opciones.IdleTimeout.Should().Be(TimeSpan.FromMinutes(20));
        opciones.Cookie.Name.Should().Be(".Pruebas.Session");
        opciones.Cookie.HttpOnly.Should().BeTrue();
        opciones.Cookie.IsEssential.Should().BeTrue();
        proveedor.GetRequiredService<IHttpContextAccessor>().Should().NotBeNull();
    }

    [Test]
    public void AddResponseCompressionConfig_RegistraGzipHttpsYNivelFastest()
    {
        // Arrange
        var servicios = new ServiceCollection();
        // Act
        var resultado = servicios.AddResponseCompressionConfig();
        // Assert
        resultado.Should().BeSameAs(servicios);
        using var proveedor = servicios.BuildServiceProvider();
        var opciones = proveedor.GetRequiredService<IOptions<ResponseCompressionOptions>>().Value;
        opciones.Providers.Should().ContainSingle();
        opciones.EnableForHttps.Should().BeTrue();
        proveedor.GetRequiredService<IOptions<GzipCompressionProviderOptions>>().Value.Level.Should().Be(CompressionLevel.Fastest);
    }

    [Test]
    public void AddIdentityConfiguration_ConservaPoliticaDeClavesYCookieWeb()
    {
        // Arrange
        var servicios = new ServiceCollection();
        servicios.AddLogging();
        var config = new ConfigurationBuilder().Build();
        // Act
        servicios.AddIdentityConfiguration(config, null!); // El método no consulta el entorno.
        // Assert
        using var proveedor = servicios.BuildServiceProvider();
        var opciones = proveedor.GetRequiredService<IOptions<IdentityOptions>>().Value;
        opciones.Password.RequiredLength.Should().Be(8);
        opciones.Password.RequireDigit.Should().BeTrue();
        opciones.Password.RequireUppercase.Should().BeTrue();
        opciones.Password.RequireLowercase.Should().BeTrue();
        opciones.Password.RequireNonAlphanumeric.Should().BeTrue();
        opciones.User.RequireUniqueEmail.Should().BeTrue();
        opciones.Lockout.MaxFailedAccessAttempts.Should().Be(5);
        opciones.Lockout.DefaultLockoutTimeSpan.Should().Be(TimeSpan.FromMinutes(5));
        var cookie = proveedor.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(IdentityConstants.ApplicationScheme);
        cookie.Cookie.Name.Should().Be(".FunkoPop.Identity");
        cookie.Cookie.HttpOnly.Should().BeTrue();
        cookie.LoginPath.Value.Should().Be("/Login/Login");
        cookie.AccessDeniedPath.Value.Should().Be("/Login/AccessDenied");
        cookie.ExpireTimeSpan.Should().Be(TimeSpan.FromMinutes(60));
        cookie.SlidingExpiration.Should().BeTrue();
    }

    [TestCase("RequireAdmin", "ADMIN", true)]
    [TestCase("RequireAdmin", "USER", false)]
    [TestCase("RequireAdmin", "", false)]
    [TestCase("RequireUser", "USER", true)]
    [TestCase("RequireUser", "ADMIN", true)]
    [TestCase("RequireUser", "", false)]
    public async Task Politica_RolDelUsuario_PermiteSoloLosRolesConfigurados(string politica, string rol, bool permitido)
    {
        // Arrange
        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddIdentityConfiguration(new ConfigurationBuilder().Build(), null!);
        using var proveedor = servicios.BuildServiceProvider();
        var identidad = new System.Security.Claims.ClaimsIdentity("pruebas");
        if (rol != "") identidad.AddClaim(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, rol));
        var usuario = new System.Security.Claims.ClaimsPrincipal(identidad);
        var autorizacion = proveedor.GetRequiredService<IAuthorizationService>();
        // Act
        var resultado = await autorizacion.AuthorizeAsync(usuario, null, politica);
        // Assert
        resultado.Succeeded.Should().Be(permitido);
    }
}
