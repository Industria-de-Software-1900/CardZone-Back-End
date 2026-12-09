using Application.Common.Interfaces;
using Application.Features.Catalogos.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using Core.Constants;
using Core.Entities;
using Core.Enums;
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

    public CrearPublicacion(
        IValidator<CrearPublicacionRequest> validator,
        IObtenerCatalogosPublicacion catalogos,
        IPublicacionWriteRepository writeRepository,
        ICupoPublicacionesReadRepository cupoRepository,
        IIdentityService identityService,
        IAsignadorRolesUsuario asignadorRoles,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        TimeProvider timeProvider)
    {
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
            Titulo = request.Titulo.Trim(),
            Descripcion = string.IsNullOrWhiteSpace(request.Descripcion) ? null : request.Descripcion.Trim(),
            CondicionDeclarada = request.CondicionDeclarada,
            Precio = request.Precio,
            Modalidad = request.Modalidad,
            MetodosPago = request.MetodosPago?.ToArray() ?? [],
            TipoEntrega = request.TipoEntrega?.ToArray() ?? [],
            CostoEnvio = request.CostoEnvio,
            Ciudad = request.Ciudad.Trim(),
            CreadoEn = ahora,
            ActualizadoEn = ahora
        };

        foreach (var foto in request.Fotos ?? [])
        {
            publicacion.Fotos.Add(new FotoPublicacion
            {
                Id = Guid.NewGuid(),
                PublicacionId = publicacion.Id,
                Url = foto.Url,
                Orden = foto.Orden,
                EsReverso = foto.EsReverso
            });
        }

        if (tipoCategoria == nameof(TipoCategoria.Carta) && request.DetalleTcg is { } tcg)
        {
            publicacion.DetalleTcg = new DetalleTcg
            {
                PublicacionId = publicacion.Id,
                JuegoId = tcg.JuegoId,
                SetEdicion = tcg.SetEdicion.Trim(),
                NumeroCarta = string.IsNullOrWhiteSpace(tcg.NumeroCarta) ? null : tcg.NumeroCarta.Trim(),
                Idioma = tcg.Idioma,
                Graduada = tcg.Graduada
            };
        }
        else if (tipoCategoria == nameof(TipoCategoria.Videojuego) && request.DetalleVideojuego is { } videojuego)
        {
            publicacion.DetalleVideojuego = new DetalleVideojuego
            {
                PublicacionId = publicacion.Id,
                PlataformaId = videojuego.PlataformaId,
                Region = videojuego.Region,
                ContenidoCaja = string.IsNullOrWhiteSpace(videojuego.ContenidoCaja) ? null : videojuego.ContenidoCaja.Trim()
            };
        }

        return publicacion;
    }
}
