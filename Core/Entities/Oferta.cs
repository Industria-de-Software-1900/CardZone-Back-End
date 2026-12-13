using Core.Constants;
using Core.Exceptions;

namespace Core.Entities;

/// <summary>
/// Tabla oferta ([DB] HU-07.2). Cada monto es una fila: una contraoferta crea una oferta hija
/// (oferta_padre_id) y cierra la anterior como Contraofertada. Solo la última fila de la cadena sigue abierta.
/// </summary>
public class Oferta
{
    public const int HorasParaResponder = 48;

    public Guid Id { get; set; }
    public Guid ConversacionId { get; set; }
    public Guid AutorId { get; set; }
    public decimal Monto { get; set; }
    public string Estado { get; set; } = string.Empty;
    public Guid? OfertaPadreId { get; set; }
    public DateTimeOffset CreadaEn { get; set; }
    public DateTimeOffset? RespondidaEn { get; set; }

    public static Oferta Crear(Guid conversacionId, Guid autorId, decimal monto, Guid? ofertaPadreId, DateTimeOffset ahora)
    {
        if (monto <= 0)
            throw new DomainException("El monto de la oferta debe ser mayor que cero.");

        return new Oferta
        {
            Id = Guid.NewGuid(),
            ConversacionId = conversacionId,
            AutorId = autorId,
            Monto = monto,
            Estado = EstadosOferta.Pendiente,
            OfertaPadreId = ofertaPadreId,
            CreadaEn = ahora
        };
    }

    /// <summary>La otra parte tiene 48 h desde que se hizo esta oferta.</summary>
    public DateTimeOffset VenceEn => CreadaEn.AddHours(HorasParaResponder);

    public bool EstaPendiente => Estado == EstadosOferta.Pendiente;

    public bool EstaVencida(DateTimeOffset ahora) => EstaPendiente && ahora >= VenceEn;

    public void Aceptar(DateTimeOffset ahora) => Responder(EstadosOferta.Aceptada, ahora);

    public void Rechazar(DateTimeOffset ahora) => Responder(EstadosOferta.Rechazada, ahora);

    public void CerrarPorContraoferta(DateTimeOffset ahora) => Responder(EstadosOferta.Contraofertada, ahora);

    public void Vencer(DateTimeOffset ahora) => Responder(EstadosOferta.Vencida, ahora);

    private void Responder(string nuevoEstado, DateTimeOffset ahora)
    {
        if (!EstaPendiente)
            throw new InvalidOperationException($"La oferta ya está {Estado}; valida con NegociacionOferta antes de responder.");

        Estado = nuevoEstado;
        RespondidaEn = ahora;
    }
}
