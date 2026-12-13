using Application.Common.Interfaces;
using Application.Features.Ofertas.Interfaces;
using Core.Entities;
using Core.Rules;

namespace Application.Features.Ofertas.Services;

/// <summary>
/// HU-07.2 (R8): marca Vencida las ofertas sin respuesta en 48 h y lo publica en el chat a nombre de quien
/// debía responder.
/// </summary>
public class VencerOfertas : IVencerOfertas
{
    public const int MaximoPorVuelta = 500;

    private readonly IOfertaRepository _repository;
    private readonly IOperadorNegociacion _operador;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public VencerOfertas(IOfertaRepository repository, IOperadorNegociacion operador, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _repository = repository;
        _operador = operador;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<int> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var ahora = _timeProvider.GetUtcNow();
        var vencidas = await _repository.ListarPendientesAntesDeAsync(
            ahora.AddHours(-Oferta.HorasParaResponder), MaximoPorVuelta, cancellationToken);
        if (vencidas.Count == 0)
            return 0;

        foreach (var oferta in vencidas)
            oferta.Vencer(ahora);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var oferta in vencidas)
        {
            var conversacion = await _repository.ObtenerConversacionAsync(oferta.ConversacionId, cancellationToken);
            if (conversacion is null)
                continue;

            var debiaResponder = oferta.AutorId == conversacion.CompradorId ? conversacion.VendedorId : conversacion.CompradorId;
            await _operador.PublicarEnChatAsync(oferta, debiaResponder, TextosOfertaChat.Vencio, cancellationToken);
        }

        return vencidas.Count;
    }
}
