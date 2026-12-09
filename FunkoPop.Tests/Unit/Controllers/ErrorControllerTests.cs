using System.Diagnostics;
using FluentAssertions;
using FunkoPop.Mvc.Controllers;
using FunkoPop.Mvc.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;

namespace FunkoPop.Tests.Unit.Controllers;

[TestFixture]
[Category("Unit")]
public class ErrorControllerTests
{
    [TestCase(false)]
    [TestCase(true)]
    public void Index_ConYSinActividad_DevuelveLaVistaYElIdentificador(bool conActividad)
    {
        // Arrange
        var anterior = Activity.Current;
        Activity.Current = null;
        using var actividad = conActividad ? new Activity("prueba").Start() : null;
        using var controlador = new ErrorController
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { TraceIdentifier = "peticion-prueba" } }
        };
        try
        {
            // Act
            var resultado = controlador.Index();
            // Assert
            var vista = resultado.Should().BeOfType<ViewResult>().Subject;
            vista.ViewName.Should().Be("Error");
            var modelo = vista.Model.Should().BeOfType<ErrorViewModel>().Subject;
            modelo.RequestId.Should().Be(actividad?.Id ?? "peticion-prueba");
            modelo.ShowRequestId.Should().BeTrue();
        }
        finally
        {
            actividad?.Stop();
            Activity.Current = anterior;
        }
    }

    [TestCase(null, false)]
    [TestCase("", false)]
    [TestCase("peticion", true)]
    public void ShowRequestId_Identificador_SeMuestraSoloSiExiste(string? id, bool esperado)
    {
        // Arrange
        var modelo = new ErrorViewModel { RequestId = id };
        // Act
        var resultado = modelo.ShowRequestId;
        // Assert
        resultado.Should().Be(esperado);
    }
}
