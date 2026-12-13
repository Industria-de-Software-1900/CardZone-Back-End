namespace Application.Features.Ofertas.DTOs;

/// <summary>Cuerpo de POST /api/v1/ofertas: abre (o reutiliza) la conversación de esa publicación.</summary>
public record CrearOfertaRequest(Guid PublicacionId, decimal Monto);
