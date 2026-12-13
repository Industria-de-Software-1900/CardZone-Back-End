using Application.Common.Interfaces;
using Application.Features.Alertas.DTOs;
using Application.Features.Alertas.Interfaces;
using Application.Features.Catalogos.Interfaces;
using Core.Entities;
using Core.Exceptions;
using Core.Rules;
using FluentValidation;

namespace Application.Features.Alertas.Services;

/// <summary>HU-03.4: crea una alerta de búsqueda activa (máximo 10 activas por usuario).</summary>
public class CrearAlerta : ICrearAlerta
{
    private readonly IAlertaBusquedaRepository _repository;
    private readonly IObtenerCatalogosPublicacion _catalogos;
    private readonly IValidator<CrearAlertaRequest> _validator;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CrearAlerta(
        IAlertaBusquedaRepository repository,
        IObtenerCatalogosPublicacion catalogos,
        IValidator<CrearAlertaRequest> validator,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _catalogos = catalogos;
        _validator = validator;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<AlertaDto> EjecutarAsync(CrearAlertaRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        var filtros = await NormalizarFiltrosAsync(request, cancellationToken);

        LimiteAlertas.ValidarNuevaActiva(await _repository.ContarActivasAsync(usuarioId, cancellationToken));

        var alerta = AlertaBusqueda.Crear(
            usuarioId, request.Texto, filtros.ToJson(), request.PrecioMaximo, _timeProvider.GetUtcNow());

        _repository.Agregar(alerta);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapeoAlertas.ADto(alerta);
    }

    /// <summary>La categoría debe existir y las condiciones ser de la guía de su tipo (EP-04: sin valores libres).</summary>
    private async Task<FiltrosAlerta> NormalizarFiltrosAsync(CrearAlertaRequest request, CancellationToken cancellationToken)
    {
        string? categoria = null;
        List<string>? condiciones = null;

        if (!string.IsNullOrWhiteSpace(request.Categoria))
        {
            var catalogos = await _catalogos.EjecutarAsync(cancellationToken);
            var encontrada = catalogos.Categorias.FirstOrDefault(c =>
                    string.Equals(c.Codigo, request.Categoria.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw new DomainException("La categoría seleccionada no existe.");
            categoria = encontrada.Codigo;

            if (request.Condicion is { Count: > 0 })
            {
                var guia = catalogos.GuiaCondiciones.TryGetValue(encontrada.Tipo, out var lista) ? lista : [];
                condiciones = [];
                foreach (var solicitada in request.Condicion.Select(c => c.Trim()).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    var codigo = guia.FirstOrDefault(g => string.Equals(g.Codigo, solicitada, StringComparison.OrdinalIgnoreCase))?.Codigo
                        ?? throw new DomainException($"La condición '{solicitada}' no existe para la categoría {encontrada.Nombre}.");
                    condiciones.Add(codigo);
                }
            }
        }

        var ciudad = string.IsNullOrWhiteSpace(request.Ciudad) ? null : request.Ciudad.Trim();
        return new FiltrosAlerta(categoria, condiciones, ciudad);
    }
}
