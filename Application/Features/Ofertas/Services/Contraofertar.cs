using Application.Common.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Core.Entities;
using Core.Rules;
using FluentValidation;

namespace Application.Features.Ofertas.Services;

/// <summary>HU-07.2: crea una oferta hija con el nuevo monto (R7) y cierra la anterior como Contraofertada.</summary>
public class Contraofertar : ResponderOferta, IContraofertar
{
    private readonly IValidator<MontoOfertaRequest> _validator;
    private readonly IOfertaRepository _repository;

    public Contraofertar(
        IValidator<MontoOfertaRequest> validator,
        IOfertaRepository repository,
        IOperadorNegociacion operador,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
        : base(operador, currentUser, unitOfWork, timeProvider)
    {
        _validator = validator;
        _repository = repository;
    }

    public async Task<OfertaDto> EjecutarAsync(Guid ofertaId, MontoOfertaRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        return await ResponderAsync(ofertaId, async (negociacion, publicacion, usuarioId, ahora, ct) =>
        {
            ReglasPublicacionOferta.ValidarAbierta(publicacion);
            ReglasPublicacionOferta.LanzarSiHayErrorDeMonto(negociacion.ErrorContraoferta(request.Monto));

            var anterior = negociacion.Actual;
            anterior.CerrarPorContraoferta(ahora);
            var hija = Oferta.Crear(anterior.ConversacionId, usuarioId, request.Monto, anterior.Id, ahora);
            _repository.Agregar(hija);
            await UnitOfWork.SaveChangesAsync(ct);

            var resultado = new NegociacionOferta(
                negociacion.Conversacion, [.. negociacion.Rondas, hija], negociacion.PrecioPublicado);
            return new RespuestaAplicada(resultado, hija, TextosOfertaChat.Contraoferto(request.Monto));
        }, cancellationToken);
    }
}
