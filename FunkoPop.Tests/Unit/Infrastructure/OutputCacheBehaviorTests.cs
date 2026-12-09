using System.Security.Claims;
using FluentAssertions;
using FunkoPop.Shared.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace FunkoPop.Tests.Unit.Infrastructure;

// Conducto mínimo del ejemplo 08-ProductosOptimizacion/Config/OutputCacheConfigTests.cs.
// No levanta la web ni valida rutas, autenticación o formularios por HTTP.
[TestFixture]
[Category("Unit")]
public class OutputCacheBehaviorTests
{
    [Test]
    public async Task Get_MismaConsulta_RespondeDesdeCacheLaSegundaVez()
    {
        // Arrange
        using var conducto = new Conducto();
        // Act
        var primera = await conducto.Peticion();
        var segunda = await conducto.Peticion();
        // Assert
        conducto.Llegadas.Should().Be(1);
        primera.Should().BeEmpty();
        segunda.Should().NotBeEmpty();
    }

    [Test]
    public async Task Get_CookiesDistintas_NoComparteLaRespuesta()
    {
        // Arrange
        using var conducto = new Conducto();
        // Act
        await conducto.Peticion(cookie: "vista=tabla");
        await conducto.Peticion(cookie: "vista=fichas");
        var repetida = await conducto.Peticion(cookie: "vista=tabla");
        // Assert
        conducto.Llegadas.Should().Be(2);
        repetida.Should().NotBeEmpty();
    }

    [TestCase("?nombre=goku", "?nombre=iron")]
    [TestCase("?categoria=marvel", "?categoria=anime")]
    public async Task Get_FiltrosDistintos_ConservaEntradasSeparadas(string una, string otra)
    {
        // Arrange
        using var conducto = new Conducto();
        // Act
        await conducto.Peticion(query: una);
        await conducto.Peticion(query: otra);
        var repetida = await conducto.Peticion(query: una);
        // Assert
        conducto.Llegadas.Should().Be(2);
        repetida.Should().NotBeEmpty();
    }

    [TestCase("POST", false, false, 200)]
    [TestCase("GET", true, false, 200)]
    [TestCase("GET", false, true, 200)]
    [TestCase("GET", false, false, 404)]
    [TestCase("GET", false, false, 500)]
    public async Task Peticion_NoCacheable_LlegaSiempreAlTerminal(string metodo, bool cookieRespuesta, bool autenticado, int estado)
    {
        // Arrange
        using var conducto = new Conducto(c =>
        {
            c.Response.StatusCode = estado;
            if (cookieRespuesta) c.Response.Headers.SetCookie = "sesion=prueba";
        });
        // Act
        await conducto.Peticion(metodo, autenticado: autenticado);
        var segunda = await conducto.Peticion(metodo, autenticado: autenticado);
        // Assert
        conducto.Llegadas.Should().Be(2);
        segunda.Should().BeEmpty();
    }

    [Test]
    public async Task EvictByTagAsync_CatalogoModificado_ObligaARegenerarLaRespuesta()
    {
        // Arrange
        using var conducto = new Conducto();
        await conducto.Peticion();
        // Act
        await conducto.Almacen.EvictByTagAsync("funkos", CancellationToken.None);
        var siguiente = await conducto.Peticion();
        // Assert
        siguiente.Should().BeEmpty();
        conducto.Llegadas.Should().Be(2);
    }

    private sealed class Conducto : IDisposable
    {
        private readonly ServiceProvider _proveedor;
        private readonly RequestDelegate _conducto;
        public int Llegadas { get; private set; }
        public IOutputCacheStore Almacen => _proveedor.GetRequiredService<IOutputCacheStore>();

        public Conducto(Action<HttpContext>? terminal = null)
        {
            var servicios = new ServiceCollection();
            servicios.AddLogging();
            servicios.AddOutputCacheConfig();
            _proveedor = servicios.BuildServiceProvider();
            var app = new ApplicationBuilder(_proveedor);
            app.UseOutputCacheConfig();
            app.Run(c => { Llegadas++; terminal?.Invoke(c); return Task.CompletedTask; });
            _conducto = app.Build();
        }

        public async Task<string> Peticion(string metodo = "GET", string? cookie = null, string query = "", bool autenticado = false)
        {
            var c = new DefaultHttpContext { RequestServices = _proveedor };
            c.Request.Method = metodo;
            c.Request.Path = "/Funkos";
            c.Request.QueryString = new QueryString(query);
            if (cookie is not null) c.Request.Headers.Cookie = cookie;
            if (autenticado) c.User = new ClaimsPrincipal(new ClaimsIdentity("pruebas"));
            c.SetEndpoint(new Endpoint(_ => Task.CompletedTask,
                new EndpointMetadataCollection(new OutputCacheAttribute
                    { PolicyName = "funkos", VaryByQueryKeys = ["nombre", "categoria"] }), null));
            await _conducto(c);
            return c.Response.Headers.Age.ToString();
        }

        public void Dispose() => _proveedor.Dispose();
    }
}
