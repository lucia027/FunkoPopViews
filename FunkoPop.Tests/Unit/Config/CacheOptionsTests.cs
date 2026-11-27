using FluentAssertions;
using FunkoPop.Shared.Cache;
using FunkoPop.Shared.Config;
using NUnit.Framework;

namespace FunkoPop.Tests.Config;

[TestFixture]
public class CacheOptionsTests
{
    [TestCase(30, 10)]
    [TestCase(5, 2)]
    public void Expiration_MinutosConfigurados_ConvierteATimeSpan(int absoluta, int deslizante)
    {
        // Arrange
        var opciones = new CacheOptions { DefaultExpirationMinutes = absoluta, SlidingExpirationMinutes = deslizante };

        // Act
        var resultado = (opciones.DefaultExpiration, opciones.SlidingExpiration);

        // Assert
        resultado.Should().Be((TimeSpan.FromMinutes(absoluta), TimeSpan.FromMinutes(deslizante)));
    }
}
