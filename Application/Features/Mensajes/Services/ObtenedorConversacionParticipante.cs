using Application.Features.Mensajes.Interfaces;
using Core.Entities;
using Core.Exceptions;

namespace Application.Features.Mensajes.Services;

/// <summary>Solo el comprador y el vendedor ven la conversación; a cualquier otro se le responde 404.</summary>
internal static class ObtenedorConversacionParticipante
{
    public static async Task<Conversacion> ObtenerAsync(
        IConversacionRepository repository, Guid conversacionId, Guid usuarioId, CancellationToken cancellationToken)
    {
        var conversacion = await repository.ObtenerAsync(conversacionId, cancellationToken);
        if (conversacion is null || !conversacion.EsParticipante(usuarioId))
            throw NoEncontrada(conversacionId);
        return conversacion;
    }

    public static NotFoundException NoEncontrada(Guid conversacionId) =>
        new($"No se encontró la conversación '{conversacionId}'.");
}
