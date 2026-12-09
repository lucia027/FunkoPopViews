using FluentAssertions;
using FunkoPop.Shared.Config;
using FunkoPop.Shared.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;

namespace FunkoPop.Tests.Infrastructure;

[TestFixture]
[Category("Integration")]
public class StorageInitializationExtensionsTests
{
    [TestCase("Development", false)]
    [TestCase("Development", true)]
    [TestCase("Production", false)]
    [TestCase("Production", true)]
    public async Task InitializeStorage_SegunEntorno_LimpiaOConservaYCopiaSemillas(string entorno, bool sinWebRoot)
    {
        // Arrange
        var raiz = Path.Combine(Path.GetTempPath(), "opencode", "funko-init-tests", Guid.NewGuid().ToString());
        var destino = Path.Combine(raiz, "uploads", "funkos");
        Directory.CreateDirectory(destino);
        var origen = Path.Combine(AppContext.BaseDirectory, "SeedImages", "funkos");
        var semillas = Directory.GetFiles(origen, "*", SearchOption.AllDirectories);
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{StorageSettings.SectionName}:Folders:Funkos"] = "funkos"
        }).Build();
        var primera = Path.Combine(destino, Path.GetRelativePath(origen, semillas[0]));
        Directory.CreateDirectory(Path.GetDirectoryName(primera)!);
        await File.WriteAllTextAsync(primera, "foto del usuario");
        var anterior = Path.Combine(destino, "anterior.txt");
        await File.WriteAllTextAsync(anterior, "conservar en producción");
        try
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = raiz, EnvironmentName = entorno });
            await using var app = builder.Build();
            app.Environment.WebRootPath = sinWebRoot ? null! : raiz;
            // Act
            app.InitializeStorage(configuracion);
            app.InitializeStorage(configuracion);
            // Assert
            semillas.Should().NotBeEmpty();
            foreach (var semilla in semillas)
            {
                var copia = Path.Combine(destino, Path.GetRelativePath(origen, semilla));
                File.Exists(copia).Should().BeTrue();
                var esperado = entorno == "Production" && copia == primera
                    ? System.Text.Encoding.UTF8.GetBytes("foto del usuario") : await File.ReadAllBytesAsync(semilla);
                (await File.ReadAllBytesAsync(copia)).Should().Equal(esperado);
            }
            File.Exists(anterior).Should().Be(entorno == "Production");
        }
        finally
        {
            Directory.Delete(raiz, true);
        }
    }

    [Test]
    public async Task InitializeStorage_RutaOcupadaPorArchivo_PropagaErrorSinBorrarElArchivo()
    {
        // Arrange
        var raiz = Path.Combine(Path.GetTempPath(), "opencode", "funko-init-tests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(raiz);
        var uploads = Path.Combine(raiz, "uploads");
        await File.WriteAllTextAsync(uploads, "no soy una carpeta");
        try
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = raiz });
            await using var app = builder.Build();
            app.Environment.WebRootPath = raiz;
            var configuracion = new ConfigurationBuilder().Build();
            // Act
            Action accion = () => app.InitializeStorage(configuracion);
            // Assert
            accion.Should().Throw<IOException>();
            File.ReadAllText(uploads).Should().Be("no soy una carpeta");
        }
        finally
        {
            Directory.Delete(raiz, true);
        }
    }
}
