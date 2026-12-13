using Core.Constants;
using Core.Exceptions;

namespace Core.Entities;

/// <summary>
/// Tabla destacado ([DB] HU-11.1): una publicación destacada por un paquete pagado. Nace PorConfirmar
/// y se activa cuando un administrador confirma su transacción (HU-15.1).
/// </summary>
public class Destacado
{
    private Destacado() { }

    public Guid Id { get; private set; }
    public Guid PublicacionId { get; private set; }
    public short PaqueteId { get; private set; }
    public Guid TransaccionId { get; private set; }
    public DateTimeOffset? Inicio { get; private set; }
    public DateTimeOffset? Fin { get; private set; }
    public int Vistas { get; private set; }
    public int Contactos { get; private set; }
    public string Estado { get; private set; } = EstadosDestacado.PorConfirmar;

    public static Destacado Crear(Guid publicacionId, short paqueteId, Guid transaccionId) => new()
    {
        Id = Guid.NewGuid(),
        PublicacionId = publicacionId,
        PaqueteId = paqueteId,
        TransaccionId = transaccionId,
        Estado = EstadosDestacado.PorConfirmar
    };

    /// <summary>Empieza a contar desde la confirmación por los días del paquete.</summary>
    public void Activar(DateTimeOffset ahora, int dias)
    {
        if (Estado != EstadosDestacado.PorConfirmar)
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.EstadoInvalido,
                $"El destacado no está por confirmar; está en estado {Estado}.");
        }

        if (dias <= 0)
            throw new DomainException("El paquete de destacado debe durar al menos un día.");

        Estado = EstadosDestacado.Activo;
        Inicio = ahora;
        Fin = ahora.AddDays(dias);
    }
}
