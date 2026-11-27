using FluentAssertions;
using NUnit.Framework;

namespace FunkoPop.Tests.Seeders;

[TestFixture]
[Category("Unit")]
public class SeedImagesTests {
    [TestCase("DefaultImage.jpg")]
    [TestCase("DefaultImage.png")]
    public void ImagenInicial_EnLaSalidaDelProyecto_EstaDisponible(string nombre) {
        // Arrange
        var ruta = Path.Combine(AppContext.BaseDirectory, "SeedImages", "funkos", nombre);

        // Act
        var imagen = new FileInfo(ruta);

        // Assert
        imagen.Exists.Should().BeTrue();
        imagen.Length.Should().BeGreaterThan(0);
    }
}
