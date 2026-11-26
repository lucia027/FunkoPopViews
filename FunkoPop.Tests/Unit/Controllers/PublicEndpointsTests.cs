using FluentAssertions;
using FunkoApi.Back.Controllers;
using FunkoApi.Back.Hub;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Routing;
using NUnit.Framework;

namespace FunkoApi.Tests.Controllers;

[TestFixture]
[Category("Unit")]
public class PublicEndpointsTests {
    [TestCase(typeof(CategoriasController))]
    [TestCase(typeof(FunkosController))]
    [TestCase(typeof(ProveedoresController))]
    [TestCase(typeof(FunkoHub))]
    public void Endpoints_Publicos_NoExigenAutorizacion(Type tipo) {
        // Arrange
        var metodos = tipo.GetMethods().Where(m =>
            m.GetCustomAttributes(typeof(HttpMethodAttribute), true).Length > 0 ||
            m.DeclaringType == typeof(FunkoHub));

        // Act
        var permisosClase = tipo.GetCustomAttributes(typeof(AuthorizeAttribute), true);
        var permisosMetodos = metodos.SelectMany(m =>
            m.GetCustomAttributes(typeof(AuthorizeAttribute), true)).ToList();

        // Assert
        permisosClase.Should().BeEmpty();
        permisosMetodos.Should().BeEmpty();
    }
}
