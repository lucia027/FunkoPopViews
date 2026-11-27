using FluentAssertions;
using FunkoPop.Shared.Errors;
using NUnit.Framework;

namespace FunkoPop.Tests.Errors;

[TestFixture]
public class DomainErrorsTests
{
    [TestFixture]
    public class CasosValidos
    {
        [Test]
        public void NotFoundError_Factories_ConstruyenMensajesEstandar()
        {
            // Act
            var byId = NotFoundError.FromId(4, "Funko");
            var byName = NotFoundError.FromName("Iron Man", "Funko");

            // Assert
            byId.Message.Should().Be("Funko con ID 4 no encontrado");
            byName.Message.Should().Be("Funko con nombre Iron Man no encontrado");
            byId.ToString().Should().Contain("Funko con ID 4 no encontrado");
        }

        [Test]
        public void NotFoundError_FromObjectId_ConstruyeMensajeEstandar()
        {
            // Arrange
            const string id = "507f1f77bcf86cd799439011";

            // Act
            var error = NotFoundError.FromObjectId(id, "Proveedor");

            // Assert
            error.Message.Should().Be($"Proveedor con ID {id} no encontrado");
            error.Should().BeOfType<NotFoundError>();
        }

        [Test]
        public void ConflictError_Dependency_ConstruyeMensajeDeBorrado()
        {
            // Arrange
            const string id = "cat00000001";

            // Act
            var error = ConflictError.Dependency("Categoria", id);

            // Assert
            error.Message.Should().Be($"No se puede borrar Categoria con el valor '{id}'");
        }

        [Test]
        public void ErroresEspecializados_Factories_ConstruyenMensajes()
        {
            // Arrange
            // Factories puras, sin dependencias.

            // Act
            var validation = BadRequestError.ValidationError.WithFieldErrors(
                new Dictionary<string, string[]> { ["Nombre"] = ["Es obligatorio"] });
            var conflict = ConflictError.Duplicate("Funko", "Iron Man");

            // Assert
            validation.ValidationErrors.Should().ContainKey("Nombre");
            conflict.Message.Should().Contain("Iron Man");
        }

        [Test]
        public void FunkoError_YCategoriaError_DevuelvenTiposCorrectos()
        {
            // Act
            var funko = FunkoError.FunkoAlreadyExists("Iron Man");
            var categoria = CategoriaError.CategoriaNotFound("cat00000001");

            // Assert
            funko.Should().BeOfType<ConflictError>();
            funko.Message.Should().Contain("Iron Man");
            categoria.Should().BeOfType<NotFoundError>();
            categoria.Message.Should().Contain("Categoria");
        }
    }

    [TestFixture]
    public class CasosInvalidos
    {
        // Los records derivados generan su propio ToString (con formato
        // "Tipo { Message = ... }"), que oculta el declarado en DomainError.
        // Llamando a base.ToString() desde un record de prueba se ejecuta
        // la implementación de la clase base.
        private sealed record ErrorDePrueba(string Message) : DomainError(Message)
        {
            public string ToStringDeLaBase() => base.ToString();
        }

        [Test]
        public void DomainError_ToString_UsaElTipoConcretoYElMensaje()
        {
            // Arrange
            var error = new ErrorDePrueba("fallo");

            // Act
            var result = error.ToStringDeLaBase();

            // Assert
            result.Should().Be("ErrorDePrueba: fallo");
        }
    }
}
