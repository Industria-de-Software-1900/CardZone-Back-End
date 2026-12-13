namespace Core.Entities;

/// <summary>
/// Tabla dispositivo_usuario: token de Firebase Cloud Messaging de un teléfono (HU-14.2).
/// El token es único en toda la tabla: si otra persona inicia sesión en el mismo teléfono, el token pasa a ella.
/// </summary>
public class DispositivoUsuario
{
    public const int TokenMaximo = 400;

    // Constructor privado requerido por EF Core
    private DispositivoUsuario() { }

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Token { get; private set; } = string.Empty;
    public string Plataforma { get; private set; } = string.Empty;
    public DateTimeOffset UltimaVezVisto { get; private set; }

    public static DispositivoUsuario Crear(Guid usuarioId, string token, string plataforma, DateTimeOffset ahora) => new()
    {
        Id = Guid.NewGuid(),
        UsuarioId = usuarioId,
        Token = token,
        Plataforma = plataforma,
        UltimaVezVisto = ahora
    };

    /// <summary>El teléfono volvió a registrarse (misma o distinta persona): se actualiza dueño, plataforma y última vez visto.</summary>
    public void Registrar(Guid usuarioId, string plataforma, DateTimeOffset ahora)
    {
        UsuarioId = usuarioId;
        Plataforma = plataforma;
        UltimaVezVisto = ahora;
    }
}
