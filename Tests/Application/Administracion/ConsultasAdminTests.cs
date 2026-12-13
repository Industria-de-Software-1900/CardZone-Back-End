using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using Application.Features.Administracion.Services;
using Application.Features.Administracion.Validators;
using Core.Constants;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace CardZone.Tests.Application.Administracion;

/// <summary>HU-15.1: consultas de administración (validación de filtros y paso al repositorio).</summary>
public class ConsultasAdminTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    // ---------- Reglas comunes de paginación y fechas ----------

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task FiltroPaginado_PaginaOTamanoFueraDeRango_EsInvalido(int pagina, int tamano)
    {
        // Act
        var resultado = await new FiltroAuditoriaAdminValidator()
            .ValidateAsync(new FiltroAuditoriaAdmin { Pagina = pagina, TamanoPagina = tamano });

        // Assert
        resultado.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task FiltroPaginado_HastaAntesDeDesde_EsInvalido()
    {
        // Act
        var resultado = await new FiltroAuditoriaAdminValidator()
            .ValidateAsync(new FiltroAuditoriaAdmin { Desde = Fecha, Hasta = Fecha.AddDays(-1) });

        // Assert
        resultado.IsValid.Should().BeFalse();
        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(FiltroAuditoriaAdmin.Hasta));
    }

    [Fact]
    public async Task FiltroPaginado_ValoresPorDefectoYRangoCorrecto_EsValido()
    {
        // Act
        var resultado = await new FiltroAuditoriaAdminValidator()
            .ValidateAsync(new FiltroAuditoriaAdmin { AdminId = Guid.NewGuid(), Desde = Fecha, Hasta = Fecha.AddDays(1) });

        // Assert
        resultado.IsValid.Should().BeTrue();
    }

    // ---------- Valores de catálogo ----------

    [Fact]
    public async Task FiltroUsuarios_RolYPlanDelCatalogo_EsValido()
    {
        // Act
        var resultado = await new FiltroUsuariosAdminValidator()
            .ValidateAsync(new FiltroUsuariosAdmin { Texto = "poke", Rol = RolesUsuario.SuperAdministrador, Plan = "Pro" });

        // Assert
        resultado.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("Root", null)]
    [InlineData(null, "Premium")]
    public async Task FiltroUsuarios_RolOPlanDesconocido_EsInvalido(string? rol, string? plan)
    {
        // Act
        var resultado = await new FiltroUsuariosAdminValidator().ValidateAsync(new FiltroUsuariosAdmin { Rol = rol, Plan = plan });

        // Assert
        resultado.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task FiltroUsuarios_TextoMuyLargo_EsInvalido()
    {
        // Act
        var resultado = await new FiltroUsuariosAdminValidator()
            .ValidateAsync(new FiltroUsuariosAdmin { Texto = new string('a', FiltroUsuariosAdminValidator.LongitudMaximaTexto + 1) });

        // Assert
        resultado.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task FiltroPublicaciones_EstadoDesconocido_EsInvalido()
    {
        // Act
        var resultado = await new FiltroPublicacionesAdminValidator().ValidateAsync(new FiltroPublicacionesAdmin { Estado = "Borrada" });

        // Assert
        resultado.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task FiltroPedidos_EstadoDesconocido_EsInvalido()
    {
        // Act
        var resultado = await new FiltroPedidosAdminValidator().ValidateAsync(new FiltroPedidosAdmin { Estado = "Perdido" });

        // Assert
        resultado.IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("Propina", null, false)]
    [InlineData(null, "Anulada", false)]
    [InlineData(EstadosTransaccion.ConceptoDestacado, EstadosTransaccion.ComprobanteEnviado, true)]
    public async Task FiltroTransacciones_ConceptoYEstado_SeValidanContraElCatalogo(string? concepto, string? estado, bool valido)
    {
        // Act
        var resultado = await new FiltroTransaccionesAdminValidator()
            .ValidateAsync(new FiltroTransaccionesAdmin { Concepto = concepto, Estado = estado });

        // Assert
        resultado.IsValid.Should().Be(valido);
    }

    // ---------- Casos de uso ----------

    [Fact]
    public async Task ListarUsuarios_FiltroValido_DevuelveLaPaginaDelRepositorio()
    {
        // Arrange
        var filtro = new FiltroUsuariosAdmin { Rol = RolesUsuario.Administrador };
        var pagina = new PaginadoResponse<UsuarioAdminDto>([], 1, 20, 0);
        var repo = new Mock<IUsuariosAdminReadRepository>();
        repo.Setup(r => r.ListarAsync(filtro, It.IsAny<CancellationToken>())).ReturnsAsync(pagina);

        // Act
        var resultado = await new ListarUsuariosAdmin(new FiltroUsuariosAdminValidator(), repo.Object).EjecutarAsync(filtro);

        // Assert
        resultado.Should().BeSameAs(pagina);
    }

    [Fact]
    public async Task ListarUsuarios_FiltroInvalido_LanzaValidationExceptionSinConsultar()
    {
        // Arrange
        var repo = new Mock<IUsuariosAdminReadRepository>();

        // Act
        var act = () => new ListarUsuariosAdmin(new FiltroUsuariosAdminValidator(), repo.Object)
            .EjecutarAsync(new FiltroUsuariosAdmin { Pagina = 0 });

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        repo.Verify(r => r.ListarAsync(It.IsAny<FiltroUsuariosAdmin>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ListarPublicaciones_FiltroValido_DevuelveLaPaginaDelRepositorio()
    {
        // Arrange
        var filtro = new FiltroPublicacionesAdmin { Estado = EstadosPublicacion.Activa, IncluirEliminadas = true };
        var pagina = new PaginadoResponse<PublicacionAdminDto>([], 1, 20, 0);
        var repo = new Mock<IPublicacionesAdminReadRepository>();
        repo.Setup(r => r.ListarAsync(filtro, It.IsAny<CancellationToken>())).ReturnsAsync(pagina);

        // Act
        var resultado = await new ListarPublicacionesAdmin(new FiltroPublicacionesAdminValidator(), repo.Object).EjecutarAsync(filtro);

        // Assert
        resultado.Should().BeSameAs(pagina);
    }

    [Fact]
    public async Task ListarPedidos_FiltroInvalido_LanzaValidationException()
    {
        // Arrange
        var repo = new Mock<IPedidosAdminReadRepository>();

        // Act
        var act = () => new ListarPedidosAdmin(new FiltroPedidosAdminValidator(), repo.Object)
            .EjecutarAsync(new FiltroPedidosAdmin { Estado = "Perdido" });

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        repo.Verify(r => r.ListarAsync(It.IsAny<FiltroPedidosAdmin>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ListarPedidos_FiltroValido_DevuelveLaPaginaDelRepositorio()
    {
        // Arrange
        var filtro = new FiltroPedidosAdmin { UsuarioId = Guid.NewGuid() };
        var pagina = new PaginadoResponse<PedidoAdminDto>([], 1, 20, 0);
        var repo = new Mock<IPedidosAdminReadRepository>();
        repo.Setup(r => r.ListarAsync(filtro, It.IsAny<CancellationToken>())).ReturnsAsync(pagina);

        // Act
        var resultado = await new ListarPedidosAdmin(new FiltroPedidosAdminValidator(), repo.Object).EjecutarAsync(filtro);

        // Assert
        resultado.Should().BeSameAs(pagina);
    }

    [Fact]
    public async Task ListarTransacciones_FiltroValido_DevuelveLaPaginaDelRepositorio()
    {
        // Arrange
        var filtro = new FiltroTransaccionesAdmin { Concepto = EstadosTransaccion.ConceptoDestacado };
        var pagina = new PaginadoResponse<TransaccionAdminDto>([], 1, 20, 0);
        var repo = new Mock<ITransaccionesAdminReadRepository>();
        repo.Setup(r => r.ListarAsync(filtro, It.IsAny<CancellationToken>())).ReturnsAsync(pagina);

        // Act
        var resultado = await new ListarTransaccionesAdmin(new FiltroTransaccionesAdminValidator(), repo.Object).EjecutarAsync(filtro);

        // Assert
        resultado.Should().BeSameAs(pagina);
    }

    [Fact]
    public async Task ListarAuditoria_RangoInvertido_LanzaValidationException()
    {
        // Arrange
        var repo = new Mock<IAuditoriaAdminReadRepository>();

        // Act
        var act = () => new ListarAuditoriaAdmin(new FiltroAuditoriaAdminValidator(), repo.Object)
            .EjecutarAsync(new FiltroAuditoriaAdmin { Desde = Fecha, Hasta = Fecha });

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        repo.Verify(r => r.ListarAsync(It.IsAny<FiltroAuditoriaAdmin>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ListarAuditoria_FiltroValido_DevuelveLaPaginaDelRepositorio()
    {
        // Arrange
        var filtro = new FiltroAuditoriaAdmin { AdminId = Guid.NewGuid(), Desde = Fecha };
        var pagina = new PaginadoResponse<AccionAdminDto>([], 1, 20, 0);
        var repo = new Mock<IAuditoriaAdminReadRepository>();
        repo.Setup(r => r.ListarAsync(filtro, It.IsAny<CancellationToken>())).ReturnsAsync(pagina);

        // Act
        var resultado = await new ListarAuditoriaAdmin(new FiltroAuditoriaAdminValidator(), repo.Object).EjecutarAsync(filtro);

        // Assert
        resultado.Should().BeSameAs(pagina);
    }
}
