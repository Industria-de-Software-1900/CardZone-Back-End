using Core.Exceptions;

namespace Core.Entities;

/// <summary>Tabla bloqueo (HU-07.3): UsuarioId bloqueó a BloqueadoId. Mientras exista, ninguno puede escribirle al otro.</summary>
public class Bloqueo
{
    private Bloqueo() { }

    public Guid UsuarioId { get; private set; }
    public Guid BloqueadoId { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    public static Bloqueo Crear(Guid usuarioId, Guid bloqueadoId, DateTimeOffset ahora)
    {
        if (usuarioId == bloqueadoId)
            throw new DomainException("No puedes bloquearte a ti mismo.");

        return new Bloqueo { UsuarioId = usuarioId, BloqueadoId = bloqueadoId, CreadoEn = ahora };
    }
}
