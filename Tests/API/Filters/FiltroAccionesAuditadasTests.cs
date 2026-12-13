using Application.Common.Interfaces;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using CardZone.API.Filters;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Moq;

namespace CardZone.Tests.API.Filters;

/// <summary>HU-15.1: el filtro de [Auditar] escribe accion_admin solo cuando la acción termina bien.</summary>
public class FiltroAccionesAuditadasTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IRegistroAuditoriaAdmin> _registroMock = new();
    private readonly Mock<IContextoAuditoriaAdmin> _contextoMock = new();
    private readonly FiltroAccionesAuditadas _filtro;
    private readonly List<string> _secuencia = [];

    public FiltroAccionesAuditadasTests()
    {
        _unitOfWorkMock
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>(async (operacion, ct) =>
            {
                _secuencia.Add("abrir");
                await operacion(ct);
                _secuencia.Add("confirmar");
            });
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => _secuencia.Add("guardar")).ReturnsAsync(1);
        _filtro = new FiltroAccionesAuditadas(_unitOfWorkMock.Object, _registroMock.Object, _contextoMock.Object);
    }

    private sealed record CuerpoPrueba(decimal Monto);

    private static (ActionExecutingContext Antes, ActionContext Accion) Contexto(
        string metodo, bool conAtributo = true, object? cuerpo = null)
    {
        var http = new DefaultHttpContext();
        http.Request.Method = metodo;
        var ruta = new RouteData();
        ruta.Values["id"] = "d0000000-0000-0000-0000-000000000003";

        var descriptor = new ControllerActionDescriptor
        {
            EndpointMetadata = conAtributo ? [new AuditarAttribute("transaccion", "ConfirmarDestacado")] : [],
            Parameters =
            [
                new ParameterDescriptor
                {
                    Name = "request", ParameterType = typeof(CuerpoPrueba),
                    BindingInfo = new BindingInfo { BindingSource = BindingSource.Body }
                }
            ]
        };
        var accion = new ActionContext(http, ruta, descriptor);
        var argumentos = new Dictionary<string, object?>();
        if (cuerpo is not null)
            argumentos["request"] = cuerpo;
        return (new ActionExecutingContext(accion, [], argumentos, new object()), accion);
    }

    private static ActionExecutionDelegate Resultado(ActionContext accion, IActionResult? resultado = null, Exception? error = null) =>
        () => Task.FromResult(new ActionExecutedContext(accion, [], new object()) { Result = resultado, Exception = error });

    private void VerificarSinRegistro() =>
        _registroMock.Verify(r => r.Registrar(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<object?>(), It.IsAny<object?>()), Times.Never);

    [Fact]
    public async Task Post_ConDetalleDelCasoDeUso_RegistraElDetalleDentroDeLaTransaccion()
    {
        // Arrange
        var (antes, accion) = Contexto("POST");
        var estadoAntes = new { Estado = "ComprobanteEnviado" };
        var estadoDespues = new { Estado = "Confirmada" };
        _contextoMock.Setup(c => c.Detalle).Returns(new DetalleAuditoria("tx-1", estadoAntes, estadoDespues));
        _registroMock.Setup(r => r.Registrar(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<object?>(), It.IsAny<object?>())).Callback(() => _secuencia.Add("registrar"));

        // Act
        await _filtro.OnActionExecutionAsync(antes, Resultado(accion, new OkObjectResult(new { })));

        // Assert
        _registroMock.Verify(r => r.Registrar("ConfirmarDestacado", "transaccion", "tx-1", estadoAntes, estadoDespues), Times.Once);
        _secuencia.Should().Equal("abrir", "registrar", "guardar", "confirmar");
    }

    [Fact]
    public async Task Put_SinDetalle_UsaElIdDeLaRutaYElCuerpoComoDespues()
    {
        // Arrange
        var cuerpo = new CuerpoPrueba(75m);
        var (antes, accion) = Contexto("PUT", cuerpo: cuerpo);

        // Act
        await _filtro.OnActionExecutionAsync(antes, Resultado(accion, new NoContentResult()));

        // Assert
        _registroMock.Verify(r => r.Registrar("ConfirmarDestacado", "transaccion",
            "d0000000-0000-0000-0000-000000000003", null, cuerpo), Times.Once);
    }

    [Fact]
    public async Task Post_AccionLanzaExcepcion_LaRelanzaSinAuditar()
    {
        // Arrange
        var (antes, accion) = Contexto("POST");
        var error = new InvalidOperationException("falló");

        // Act
        var act = () => _filtro.OnActionExecutionAsync(antes, Resultado(accion, error: error));

        // Assert
        (await act.Should().ThrowAsync<InvalidOperationException>()).Which.Should().BeSameAs(error);
        VerificarSinRegistro();
        _secuencia.Should().NotContain("confirmar");
    }

    [Fact]
    public async Task Delete_RespuestaDeError_NoAudita()
    {
        // Arrange
        var (antes, accion) = Contexto("DELETE");

        // Act
        await _filtro.OnActionExecutionAsync(antes, Resultado(accion, new NotFoundResult()));

        // Assert
        VerificarSinRegistro();
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("GET", true)]
    [InlineData("POST", false)]
    public async Task Lecturas_OAccionesSinAtributo_NoAbrenTransaccionNiAuditan(string metodo, bool conAtributo)
    {
        // Arrange
        var (antes, accion) = Contexto(metodo, conAtributo);
        var ejecutada = false;

        // Act
        await _filtro.OnActionExecutionAsync(antes, () =>
        {
            ejecutada = true;
            return Resultado(accion, new OkResult())();
        });

        // Assert
        ejecutada.Should().BeTrue();
        VerificarSinRegistro();
        _unitOfWorkMock.Verify(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }
}
