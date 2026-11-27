using FluentAssertions;
using FunkoPop.Shared.Infrastructure;
using FunkoPop.Shared.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;

namespace FunkoPop.Tests.Infrastructure;

[TestFixture]
public class StorageConfigTests
{
    [Test]
    public void AddStorage_Siempre_RegistraServicioScoped()
    {
        // Arrange
        var servicios = new ServiceCollection();

        // Act
        var resultado = servicios.AddStorage(new ConfigurationBuilder().Build());

        // Assert
        resultado.Should().BeSameAs(servicios);
        servicios.Should().Contain(d => d.ServiceType == typeof(IStorageService)
            && d.ImplementationType == typeof(FileSystemStorageService) && d.Lifetime == ServiceLifetime.Scoped);
    }
}
