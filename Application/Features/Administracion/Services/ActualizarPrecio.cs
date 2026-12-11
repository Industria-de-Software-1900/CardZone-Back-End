using Application.Common.Interfaces;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using CardZone.Contracts.Administracion;
using Core.Entities;
using Core.Exceptions;
using FluentValidation;

namespace Application.Features.Administracion.Services;

/// <summary>
/// HU-15.5: crea el nuevo valor de un precio (fila nueva, queda historial), lo audita (HU-15.1) en el mismo guardado
/// y limpia la caché para que los servicios usen el valor al instante.
/// </summary>
public class ActualizarPrecio : IActualizarPrecio
{
    public const string AccionAuditoria = "ActualizarPrecio";
    public const string EntidadAuditoria = "configuracion_precio";

    private readonly IConfiguracionPrecioRepository _repository;
    private readonly IRegistroAuditoriaAdmin _auditoria;
    private readonly IInvalidadorCachePrecios _invalidadorCache;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IValidator<ActualizarPrecioRequest> _validator;
    private readonly TimeProvider _timeProvider;

    public ActualizarPrecio(
        IConfiguracionPrecioRepository repository,
        IRegistroAuditoriaAdmin auditoria,
        IInvalidadorCachePrecios invalidadorCache,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IValidator<ActualizarPrecioRequest> validator,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _auditoria = auditoria;
        _invalidadorCache = invalidadorCache;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _validator = validator;
        _timeProvider = timeProvider;
    }

    public async Task<PrecioActualizadoResponse> EjecutarAsync(
        string clave, ActualizarPrecioRequest request, CancellationToken cancellationToken = default)
    {
        var adminId = _currentUser.ObtenerUsuarioIdObligatorio();
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        // Las claves vienen del seed (paquetes, planes): la API no crea claves nuevas.
        if (!await _repository.ExisteClaveAsync(clave, cancellationToken))
            throw new NotFoundException($"No existe la clave de precio '{clave}'.");

        var ahora = _timeProvider.GetUtcNow();
        var vigenteDesde = (request.VigenteDesde ?? ahora).ToUniversalTime();

        if (await _repository.ExisteVigenciaAsync(clave, vigenteDesde, cancellationToken))
            throw new ConflictException("vigenteDesde", $"Ya hay un precio de '{clave}' con vigencia desde {vigenteDesde:O}.");

        var anterior = await _repository.ObtenerVigenteAsync(clave, ahora, cancellationToken);
        var nuevo = ConfiguracionPrecio.Crear(clave, request.Monto, vigenteDesde, adminId);

        _repository.Agregar(nuevo);
        _auditoria.Registrar(
            AccionAuditoria,
            EntidadAuditoria,
            clave,
            anterior is null ? null : new { anterior.Monto, anterior.Moneda, anterior.VigenteDesde },
            new { nuevo.Monto, nuevo.Moneda, nuevo.VigenteDesde });

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Después de guardar: si el guardado falla, la caché sigue siendo correcta.
        _invalidadorCache.Invalidar(clave);

        return new PrecioActualizadoResponse(clave, nuevo.Monto, nuevo.Moneda, nuevo.VigenteDesde, vigenteDesde > ahora);
    }
}
