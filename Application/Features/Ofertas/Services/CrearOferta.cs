using Application.Common.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Core.Entities;
using Core.Exceptions;
using Core.Rules;
using FluentValidation;

namespace Application.Features.Ofertas.Services;

/// <summary>
/// HU-07.2: el comprador ofrece otro precio (R1 a R5). La conversación se abre o se reutiliza y queda bloqueada
/// mientras se comprueba que no haya otra oferta abierta: de dos ofertas simultáneas, la segunda recibe 409.
/// </summary>
public class CrearOferta : ICrearOferta
{
    private readonly IValidator<CrearOfertaRequest> _validator;
    private readonly IValidator<MontoOfertaRequest> _montoValidator;
    private readonly IOfertaRepository _repository;
    private readonly IOperadorNegociacion _operador;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CrearOferta(
        IValidator<CrearOfertaRequest> validator,
        IValidator<MontoOfertaRequest> montoValidator,
        IOfertaRepository repository,
        IOperadorNegociacion operador,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _validator = validator;
        _montoValidator = montoValidator;
        _repository = repository;
        _operador = operador;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<OfertaDto> EjecutarAsync(CrearOfertaRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var compradorId = _currentUser.ObtenerUsuarioIdObligatorio();
        var publicacion = await ObtenerPublicacionAsync(request.PublicacionId, cancellationToken);
        ValidarNoEsElVendedor(publicacion, compradorId);

        return await OfertarAsync(publicacion, conversacion: null, compradorId, request.Monto, cancellationToken);
    }

    public async Task<OfertaDto> EjecutarEnConversacionAsync(
        Guid conversacionId, MontoOfertaRequest request, CancellationToken cancellationToken = default)
    {
        await _montoValidator.ValidateAndThrowAsync(request, cancellationToken);
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        var conversacion = await _repository.ObtenerConversacionAsync(conversacionId, cancellationToken)
            ?? throw new NotFoundException("La conversación no existe.");
        if (!conversacion.EsParticipante(usuarioId))
            throw new ForbiddenException("No participas en esta conversación.");

        var publicacion = await ObtenerPublicacionAsync(conversacion.PublicacionId, cancellationToken);
        ValidarNoEsElVendedor(publicacion, usuarioId);

        return await OfertarAsync(publicacion, conversacion, usuarioId, request.Monto, cancellationToken);
    }

    private async Task<PublicacionParaOferta> ObtenerPublicacionAsync(Guid publicacionId, CancellationToken cancellationToken) =>
        await _repository.ObtenerPublicacionAsync(publicacionId, cancellationToken)
            ?? throw new NotFoundException("La publicación no existe.");

    /// <summary>R2: el vendedor no oferta en su propio anuncio (responde con contraofertas).</summary>
    private static void ValidarNoEsElVendedor(PublicacionParaOferta publicacion, Guid usuarioId)
    {
        if (publicacion.VendedorId == usuarioId)
            throw new ForbiddenException("No puedes ofertar en tu propio anuncio.");
    }

    private async Task<OfertaDto> OfertarAsync(
        PublicacionParaOferta publicacion, Conversacion? conversacion, Guid compradorId, decimal monto,
        CancellationToken cancellationToken)
    {
        var precio = ReglasPublicacionOferta.ValidarAbierta(publicacion);
        ReglasPublicacionOferta.LanzarSiHayErrorDeMonto(NegociacionOferta.ErrorMontoInicial(monto, precio));

        var ahora = _timeProvider.GetUtcNow();
        var vencidas = new List<Oferta>();
        Oferta? nueva = null;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            conversacion ??= await _repository.AbrirConversacionAsync(
                Conversacion.Crear(publicacion.Id, compradorId, publicacion.VendedorId, ahora), ct);

            var existentes = await _operador.CargarAsync(conversacion, precio, bloquear: true, ct);

            // Las abiertas que ya vencieron se cierran aquí, por si el worker aún no pasó (R8).
            foreach (var vencida in existentes.Select(n => n.Actual).Where(o => o.EstaVencida(ahora)))
            {
                vencida.Vencer(ahora);
                vencidas.Add(vencida);
            }

            if (existentes.Any(n => n.EstaAbierta(ahora)))
            {
                throw new ConflictoEstadoException(
                    NegociacionOferta.CodigoOfertaActivaExistente,
                    "Ya tienes una oferta en curso para esta publicación.",
                    new Dictionary<string, object?> { ["conversacionId"] = conversacion.Id });
            }

            nueva = Oferta.Crear(conversacion.Id, compradorId, monto, ofertaPadreId: null, ahora);
            _repository.Agregar(nueva);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        foreach (var vencida in vencidas)
            await _operador.PublicarEnChatAsync(vencida, DebeResponder(conversacion!, vencida), TextosOfertaChat.Vencio, cancellationToken);
        await _operador.PublicarEnChatAsync(nueva!, compradorId, TextosOfertaChat.Ofrecio(monto), cancellationToken);

        var negociacion = new NegociacionOferta(conversacion!, [nueva!], precio);
        return (await _operador.ADtosAsync([negociacion], publicacion, cancellationToken))[0];
    }

    private static Guid DebeResponder(Conversacion conversacion, Oferta oferta) =>
        oferta.AutorId == conversacion.CompradorId ? conversacion.VendedorId : conversacion.CompradorId;
}
