using Core.Constants;

namespace Core.Entities;

/// <summary>
/// Tabla oferta (HU-07.2): cada fila es una ronda de la negociación, encadenada a la anterior con OfertaPadreId.
/// La ronda vigente está Pendiente; al contraofertar pasa a Contraofertada y nace una fila hija.
/// </summary>
public class Oferta
{
    private Oferta() { }

    public Guid Id { get; private set; }
    public Guid ConversacionId { get; private set; }
    public Guid AutorId { get; private set; }
    public decimal Monto { get; private set; }
    public string Estado { get; private set; } = EstadosOferta.Pendiente;
    public Guid? OfertaPadreId { get; private set; }
    public DateTimeOffset CreadaEn { get; private set; }
    public DateTimeOffset? RespondidaEn { get; private set; }

    public static Oferta Crear(Guid conversacionId, Guid autorId, decimal monto, Guid? ofertaPadreId, DateTimeOffset ahora) => new()
    {
        Id = Guid.NewGuid(),
        ConversacionId = conversacionId,
        AutorId = autorId,
        Monto = monto,
        Estado = EstadosOferta.Pendiente,
        OfertaPadreId = ofertaPadreId,
        CreadaEn = ahora
    };

    public void MarcarContraofertada(DateTimeOffset ahora) => Resolver(EstadosOferta.Contraofertada, ahora);

    public void Aceptar(DateTimeOffset ahora) => Resolver(EstadosOferta.Aceptada, ahora);

    public void Rechazar(DateTimeOffset ahora) => Resolver(EstadosOferta.Rechazada, ahora);

    public void Vencer(DateTimeOffset ahora) => Resolver(EstadosOferta.Vencida, ahora);

    private void Resolver(string estado, DateTimeOffset ahora)
    {
        Estado = estado;
        RespondidaEn = ahora;
    }
}
