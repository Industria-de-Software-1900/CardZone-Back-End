using Application.Common.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using Core.Entities;
using Core.Exceptions;
using FluentValidation;
using FluentValidation.Results;

namespace Application.Features.Publicaciones.Services;

public class EditarPublicacion : IEditarPublicacion
{
    private readonly IValidator<EditarPublicacionRequest> _validator;
    private readonly IObtenedorPublicacionPropia _obtenedor;
    private readonly IPedidoReadRepository _pedidoRepository;
    private readonly IPublicacionWriteRepository _writeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public EditarPublicacion(
        IValidator<EditarPublicacionRequest> validator,
        IObtenedorPublicacionPropia obtenedor,
        IPedidoReadRepository pedidoRepository,
        IPublicacionWriteRepository writeRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _validator = validator;
        _obtenedor = obtenedor;
        _pedidoRepository = pedidoRepository;
        _writeRepository = writeRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task EjecutarAsync(
        Guid publicacionId,
        EditarPublicacionRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var publicacion = await _obtenedor.ObtenerAsync(publicacionId, cancellationToken);

        if (request.CategoriaId != publicacion.CategoriaId)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.CategoriaId), "La categoría de una publicación no se puede cambiar.")
            ]);
        }

        await PedidoEnCurso.ValidarSinPedidoAsync(_pedidoRepository, publicacionId, "editar", cancellationToken);
        publicacion.ValidarEditable();

        MapeoPublicacion.AplicarDatosGenerales(publicacion, request);
        MapeoPublicacion.AplicarDetalle(publicacion, request);
        SincronizarFotos(publicacion, request.Fotos ?? []);
        publicacion.ActualizadoEn = _timeProvider.GetUtcNow();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Empareja por orden: actualiza las que siguen, borra las que sobran y agrega las nuevas,
    /// para no chocar con UNIQUE (publicacion_id, orden).
    /// </summary>
    private void SincronizarFotos(Publicacion publicacion, IReadOnlyList<FotoPublicacionRequest> solicitadas)
    {
        var existentes = publicacion.Fotos.ToList();

        foreach (var existente in existentes)
        {
            var solicitada = solicitadas.FirstOrDefault(f => f.Orden == existente.Orden);
            if (solicitada is null)
            {
                _writeRepository.EliminarFoto(existente);
                continue;
            }

            existente.Url = solicitada.Url;
            existente.EsReverso = solicitada.EsReverso;
        }

        var ordenesExistentes = existentes.Select(f => f.Orden).ToHashSet();
        foreach (var nueva in solicitadas.Where(f => !ordenesExistentes.Contains(f.Orden)))
            _writeRepository.AgregarFoto(MapeoPublicacion.CrearFoto(publicacion.Id, nueva));
    }
}
