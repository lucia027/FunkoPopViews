using FluentAssertions;
using NUnit.Framework;

namespace FunkoPop.Tests.Seeders;

[TestFixture]
[Category("Unit")]
public class SeedImagesTests {
    [TestCase("DefaultImage.jpg")]
    [TestCase("DefaultImage.png")]
    [TestCase("hello-kitty.png")]
    [TestCase("my-melody.png")]
    [TestCase("kuromi.png")]
    [TestCase("cinnamoroll.png")]
    [TestCase("pompompurin.png")]
    [TestCase("badtz-maru.png")]
    [TestCase("gudetama.png")]
    [TestCase("blancanieves.png")]
    [TestCase("cenicienta.png")]
    [TestCase("aurora.png")]
    [TestCase("ariel.png")]
    [TestCase("bella.png")]
    [TestCase("jasmine.png")]
    [TestCase("ghostface.png")]
    [TestCase("chucky.png")]
    [TestCase("pennywise.png")]
    [TestCase("jason-voorhees.png")]
    [TestCase("michael-myers.png")]
    [TestCase("leatherface.png")]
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
