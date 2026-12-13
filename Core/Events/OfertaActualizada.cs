namespace Core.Events;

/// <summary>HU-07.2: alguien ofertó, contraofertó, aceptó o rechazó; avisa a la otra parte.</summary>
public record OfertaActualizada(
    Guid OfertaId,
    Guid ConversacionId,
    Guid AutorId,
    Guid DestinatarioId,
    string Accion,
    decimal Monto,
    DateTimeOffset OcurridoEn) : IEventoDominio
{
    public const string Ofrecida = "Ofrecida";
    public const string Contraofertada = "Contraofertada";
    public const string Aceptada = "Aceptada";
    public const string Rechazada = "Rechazada";
}
