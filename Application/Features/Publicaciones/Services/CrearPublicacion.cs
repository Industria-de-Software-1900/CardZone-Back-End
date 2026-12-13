using Application.Common.Interfaces;
using Application.Features.Catalogos.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using Core.Constants;
using Core.Entities;
using Core.Events;
using Core.Exceptions;
using Core.Rules;
using FluentValidation;

namespace Application.Features.Publicaciones.Services;

public class CrearPublicacion : ICrearPublicacion
{
    private readonly IValidator<CrearPublicacionRequest> _validator;
    private readonly IObtenerCatalogosPublicacion _catalogos;
    private readonly IPublicacionWriteRepository _writeRepository;
    private readonly ICupoPublicacionesReadRepository _cupoRepository;
    private readonly IIdentityService _identityService;
    private readonly IAsignadorRolesUsuario _asignadorRoles;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _timeProvider;
    private readonly IPublicadorEventos _eventos;

    public CrearPublicacion(
        IValidator<CrearPublicacionRequest> validator,
        IObtenerCatalogosPublicacion catalogos,
        IPublicacionWriteRepository writeRepository,
        ICupoPublicacionesReadRepository cupoRepository,
        IIdentityService identityService,
        IAsignadorRolesUsuario asignadorRoles,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        TimeProvider timeProvider,
        IPublicadorEventos eventos)
    {
        _eventos = eventos;
        _validator = validator;
        _catalogos = catalogos;
        _writeRepository = writeRepository;
        _cupoRepository = cupoRepository;
        _identityService = identityService;
        _asignadorRoles = asignadorRoles;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<CrearPublicacionResponse> EjecutarAsync(
        CrearPublicacionRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var vendedorId = _currentUser.ObtenerUsuarioIdObligatorio();
        var usuario = await _identityService.ObtenerPorIdAsync(vendedorId, cancellationToken)
            ?? throw new UnauthorizedException("El usuario autenticado no existe.");

        var tipoCategoria = await ObtenerTipoCategoriaAsync(request.CategoriaId, cancellationToken);
        var publicacion = ConstruirPublicacion(request, vendedorId, tipoCategoria);

        var debeSerVendedor = usuario.Roles.Contains(RolesUsuario.Comprador)
                              && !usuario.Roles.Contains(RolesUsuario.Vendedor);

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var cupo = await _cupoRepository.ObtenerCupoAsync(vendedorId, ct)
                ?? throw new UnauthorizedException("El usuario autenticado no existe.");
            LimitePublicaciones.ValidarNuevaActiva(cupo.Plan, cupo.Activas);

            if (debeSerVendedor)
                await _asignadorRoles.AgregarRolAsync(vendedorId, RolesUsuario.Vendedor, ct);

            _writeRepository.Agregar(publicacion);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        // HU-03.4: tras confirmar la transacción, avisa a las alertas de búsqueda que coincidan.
        await _eventos.PublicarAsync(
            new PublicacionActivada(publicacion.Id, vendedorId, publicacion.Titulo, publicacion.CreadoEn), cancellationToken);

        return new CrearPublicacionResponse(publicacion.Id);
    }

    private async Task<string> ObtenerTipoCategoriaAsync(short categoriaId, CancellationToken cancellationToken)
    {
        var catalogos = await _catalogos.EjecutarAsync(cancellationToken);
        return catalogos.Categorias.FirstOrDefault(c => c.Id == categoriaId)?.Tipo
            ?? throw new DomainException("La categoría seleccionada no existe.");
    }

    private Publicacion ConstruirPublicacion(CrearPublicacionRequest request, Guid vendedorId, string tipoCategoria)
    {
        var ahora = _timeProvider.GetUtcNow();

        var publicacion = new Publicacion
        {
            Id = Guid.NewGuid(),
            VendedorId = vendedorId,
            CategoriaId = request.CategoriaId,
            TipoCondicion = tipoCategoria,
            CreadoEn = ahora,
            ActualizadoEn = ahora
        };

        MapeoPublicacion.AplicarDatosGenerales(publicacion, request);
        MapeoPublicacion.AplicarDetalle(publicacion, request);

        foreach (var foto in request.Fotos ?? [])
            publicacion.Fotos.Add(MapeoPublicacion.CrearFoto(publicacion.Id, foto));

        return publicacion;
    }
}
