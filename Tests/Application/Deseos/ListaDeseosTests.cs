using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Features.Deseos.DTOs;
using Application.Features.Deseos.Interfaces;
using Application.Features.Deseos.Services;
using Application.Features.Deseos.Validators;
using Core.Entities;
using Core.Exceptions;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Deseos;

/// <summary>HU-03.4: la lista de deseos se guarda en el servidor; agregar y quitar son idempotentes.</summary>
public class ListaDeseosTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000006");
    private static readonly Guid VendedorId = Guid.Parse("a0000000-0000-0000-0000-000000000004");
    private static readonly Guid PublicacionId = Guid.Parse("b0000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    private readonly Mock<IListaDeseosRepository> _repository = new();
    private readonly Mock<IListaDeseosReadRepository> _readRepository = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    public ListaDeseosTests()
    {
        _currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(UsuarioId);
        _repository.Setup(r => r.ObtenerVendedorPublicacionVigenteAsync(PublicacionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(VendedorId);
    }

    private AgregarDeseo Agregar() => new(_repository.Object, _currentUser.Object, _unitOfWork.Object, new FakeTimeProvider(Ahora));
    private QuitarDeseo Quitar() => new(_repository.Object, _currentUser.Object, _unitOfWork.Object);

    [Fact]
    public async Task Agregar_PublicacionDeOtro_GuardaElDeseo()
    {
        ListaDeseo? agregado = null;
        _repository.Setup(r => r.Agregar(It.IsAny<ListaDeseo>())).Callback<ListaDeseo>(d => agregado = d);

        await Agregar().EjecutarAsync(PublicacionId);

        agregado.Should().BeEquivalentTo(new { UsuarioId, PublicacionId, CreadoEn = Ahora });
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Agregar_YaEstabaEnLaLista_NoFallaNiDuplica()
    {
        _repository.Setup(r => r.ExisteAsync(UsuarioId, PublicacionId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Agregar().EjecutarAsync(PublicacionId);

        _repository.Verify(r => r.Agregar(It.IsAny<ListaDeseo>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Agregar_PublicacionPropia_LanzaDomainException()
    {
        _repository.Setup(r => r.ObtenerVendedorPublicacionVigenteAsync(PublicacionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(UsuarioId);

        var accion = () => Agregar().EjecutarAsync(PublicacionId);

        await accion.Should().ThrowAsync<DomainException>().WithMessage("*propia publicación*");
        _repository.Verify(r => r.Agregar(It.IsAny<ListaDeseo>()), Times.Never);
    }

    [Fact]
    public async Task Agregar_PublicacionInexistenteOEliminada_LanzaNotFound()
    {
        var otra = Guid.NewGuid();

        var accion = () => Agregar().EjecutarAsync(otra);

        await accion.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Quitar_DeseoExistente_LoElimina()
    {
        var deseo = ListaDeseo.Crear(UsuarioId, PublicacionId, Ahora);
        _repository.Setup(r => r.ObtenerAsync(UsuarioId, PublicacionId, It.IsAny<CancellationToken>())).ReturnsAsync(deseo);

        await Quitar().EjecutarAsync(PublicacionId);

        _repository.Verify(r => r.Eliminar(deseo), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Quitar_NoEstabaEnLaLista_NoFalla()
    {
        await Quitar().EjecutarAsync(PublicacionId);

        _repository.Verify(r => r.Eliminar(It.IsAny<ListaDeseo>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Listar_TamanoFueraDeRango_LanzaValidationException()
    {
        var listar = new ListarDeseos(_readRepository.Object, _currentUser.Object, new ListarDeseosQueryValidator());

        var accion = () => listar.EjecutarAsync(new ListarDeseosQuery { TamanoPagina = 100 });

        await accion.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Listar_ConsultaLosDeseosDelUsuarioAutenticado()
    {
        var query = new ListarDeseosQuery();
        var esperado = new PaginadoResponse<DeseoDto>([], 1, 20, 0);
        _readRepository.Setup(r => r.ListarAsync(UsuarioId, query, It.IsAny<CancellationToken>())).ReturnsAsync(esperado);
        var listar = new ListarDeseos(_readRepository.Object, _currentUser.Object, new ListarDeseosQueryValidator());

        (await listar.EjecutarAsync(query)).Should().BeSameAs(esperado);
    }
}
