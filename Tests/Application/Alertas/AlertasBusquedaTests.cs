using Application.Common.Interfaces;
using Application.Features.Alertas.DTOs;
using Application.Features.Alertas.Interfaces;
using Application.Features.Alertas.Services;
using Application.Features.Alertas.Validators;
using CardZone.Tests.Application.Publicaciones;
using Core.Entities;
using Core.Exceptions;
using Core.Rules;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Alertas;

/// <summary>HU-03.4: alertas de búsqueda con filtros del catálogo y máximo de 10 activas.</summary>
public class AlertasBusquedaTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000007");
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    private readonly Mock<IAlertaBusquedaRepository> _repository = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private AlertaBusqueda? _agregada;

    public AlertasBusquedaTests()
    {
        _currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(UsuarioId);
        _repository.Setup(r => r.Agregar(It.IsAny<AlertaBusqueda>())).Callback<AlertaBusqueda>(a => _agregada = a);
    }

    private CrearAlerta Crear() => new(
        _repository.Object, CatalogosDePrueba.CrearMock().Object, new CrearAlertaRequestValidator(),
        _currentUser.Object, _unitOfWork.Object, new FakeTimeProvider(Ahora));

    private void ConActivas(int activas) =>
        _repository.Setup(r => r.ContarActivasAsync(UsuarioId, It.IsAny<CancellationToken>())).ReturnsAsync(activas);

    [Fact]
    public async Task Crear_ConTextoYFiltros_GuardaFiltrosConLasClavesDelSeed()
    {
        var alerta = await Crear().EjecutarAsync(
            new CrearAlertaRequest("  charizard ", "CARTAS-TCG", ["nm", "LP", "NM"], " Tegucigalpa ", 3000m));

        _agregada!.Filtros.Should().Be("""{"categoria":"cartas-tcg","condicion":["NM","LP"],"ciudad":"Tegucigalpa"}""");
        _agregada.Texto.Should().Be("charizard");
        _agregada.PrecioMaximo.Should().Be(3000m);
        _agregada.Activa.Should().BeTrue();
        alerta.Should().Be(new AlertaDto(_agregada.Id, "charizard", "cartas-tcg", alerta.Condicion, "Tegucigalpa", 3000m, true, Ahora));
        alerta.Condicion.Should().Equal("NM", "LP");
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Crear_SoloTexto_GuardaFiltrosVacios()
    {
        await Crear().EjecutarAsync(new CrearAlertaRequest("zelda", null, null, null, null));

        _agregada!.Filtros.Should().Be("{}");
    }

    [Fact]
    public async Task Crear_SinNingunCriterio_LanzaValidationException()
    {
        var accion = () => Crear().EjecutarAsync(new CrearAlertaRequest(" ", null, [], null, null));

        await accion.Should().ThrowAsync<ValidationException>().WithMessage("*al menos un criterio*");
    }

    [Fact]
    public async Task Crear_CondicionSinCategoria_LanzaValidationException()
    {
        var accion = () => Crear().EjecutarAsync(new CrearAlertaRequest(null, null, ["NM"], null, null));

        await accion.Should().ThrowAsync<ValidationException>().WithMessage("*indica también la categoría*");
    }

    [Fact]
    public async Task Crear_CondicionDeOtraGuia_LanzaDomainException()
    {
        var accion = () => Crear().EjecutarAsync(new CrearAlertaRequest(null, "videojuegos", ["NM"], null, null));

        await accion.Should().ThrowAsync<DomainException>().WithMessage("*'NM' no existe*");
        _repository.Verify(r => r.Agregar(It.IsAny<AlertaBusqueda>()), Times.Never);
    }

    [Fact]
    public async Task Crear_CategoriaInexistente_LanzaDomainException()
    {
        var accion = () => Crear().EjecutarAsync(new CrearAlertaRequest(null, "no-existe", null, null, null));

        await accion.Should().ThrowAsync<DomainException>().WithMessage("*categoría*no existe*");
    }

    [Fact]
    public async Task Crear_ConDiezActivas_LanzaLimiteAlertasSinGuardar()
    {
        ConActivas(LimiteAlertas.MaximoActivas);

        var accion = () => Crear().EjecutarAsync(new CrearAlertaRequest("zelda", null, null, null, null));

        (await accion.Should().ThrowAsync<ReglaNegocioException>()).Which.Codigo.Should().Be(LimiteAlertas.CodigoError);
        _repository.Verify(r => r.Agregar(It.IsAny<AlertaBusqueda>()), Times.Never);
    }

    [Fact]
    public async Task CambiarEstado_ActivarConDiezActivas_LanzaLimite()
    {
        var alerta = AlertaBusqueda.Crear(UsuarioId, "zelda", "{}", null, Ahora);
        alerta.CambiarActiva(false);
        _repository.Setup(r => r.ObtenerPropiaAsync(alerta.Id, UsuarioId, It.IsAny<CancellationToken>())).ReturnsAsync(alerta);
        ConActivas(LimiteAlertas.MaximoActivas);

        var accion = () => new CambiarEstadoAlerta(_repository.Object, _currentUser.Object, _unitOfWork.Object)
            .EjecutarAsync(alerta.Id, new CambiarEstadoAlertaRequest(true));

        await accion.Should().ThrowAsync<ReglaNegocioException>();
        alerta.Activa.Should().BeFalse();
    }

    [Fact]
    public async Task CambiarEstado_Pausar_GuardaInactivaSinRevisarElLimite()
    {
        var alerta = AlertaBusqueda.Crear(UsuarioId, "zelda", "{}", null, Ahora);
        _repository.Setup(r => r.ObtenerPropiaAsync(alerta.Id, UsuarioId, It.IsAny<CancellationToken>())).ReturnsAsync(alerta);

        var dto = await new CambiarEstadoAlerta(_repository.Object, _currentUser.Object, _unitOfWork.Object)
            .EjecutarAsync(alerta.Id, new CambiarEstadoAlertaRequest(false));

        dto.Activa.Should().BeFalse();
        _repository.Verify(r => r.ContarActivasAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CambiarEstado_AlertaDeOtroUsuario_LanzaNotFound()
    {
        var accion = () => new CambiarEstadoAlerta(_repository.Object, _currentUser.Object, _unitOfWork.Object)
            .EjecutarAsync(Guid.NewGuid(), new CambiarEstadoAlertaRequest(false));

        await accion.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Eliminar_AlertaPropia_LaBorra()
    {
        var alerta = AlertaBusqueda.Crear(UsuarioId, "zelda", "{}", null, Ahora);
        _repository.Setup(r => r.ObtenerPropiaAsync(alerta.Id, UsuarioId, It.IsAny<CancellationToken>())).ReturnsAsync(alerta);

        await new EliminarAlerta(_repository.Object, _currentUser.Object, _unitOfWork.Object).EjecutarAsync(alerta.Id);

        _repository.Verify(r => r.Eliminar(alerta), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Listar_DeserializaLosFiltrosDelSeed()
    {
        var alerta = AlertaBusqueda.Crear(UsuarioId, "charizard", """{"categoria": "cartas-tcg", "condicion": ["NM", "LP"]}""", 3000m, Ahora);
        _repository.Setup(r => r.ListarAsync(UsuarioId, It.IsAny<CancellationToken>())).ReturnsAsync([alerta]);

        var lista = await new ListarAlertas(_repository.Object, _currentUser.Object).EjecutarAsync();

        var dto = lista.Should().ContainSingle().Subject;
        dto.Categoria.Should().Be("cartas-tcg");
        dto.Condicion.Should().Equal("NM", "LP");
        dto.Ciudad.Should().BeNull();
    }
}
