using FluentAssertions;
using FunkoPop.Shared.Infrastructure;
using FunkoPop.Shared.Services.Categoria;
using FunkoPop.Shared.Services.Funko;
using FunkoPop.Shared.Services.Proveedor;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace FunkoPop.Tests.Infrastructure;

[TestFixture]
public class ServicesConfigTests
{
    [Test]
    public void AddServices_Siempre_RegistraServiciosScoped()
    {
        // Arrange
        var servicios = new ServiceCollection();

        // Act
        var resultado = servicios.AddServices();

        // Assert
        resultado.Should().BeSameAs(servicios);
        servicios.Should().Contain(d => d.ServiceType == typeof(ICategoriaService)
            && d.ImplementationType == typeof(CategoriaService) && d.Lifetime == ServiceLifetime.Scoped);
        servicios.Should().Contain(d => d.ServiceType == typeof(IFunkoService)
            && d.ImplementationType == typeof(FunkoServices) && d.Lifetime == ServiceLifetime.Scoped);
        servicios.Should().Contain(d => d.ServiceType == typeof(IProveedorService)
            && d.ImplementationType == typeof(ProveedorService) && d.Lifetime == ServiceLifetime.Scoped);
    }
}
