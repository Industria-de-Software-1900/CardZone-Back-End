using Core.Exceptions;

namespace Core.Entities;

public class CodigoVerificacion
{
    public const int MinutosVigenciaPorDefecto = 10;
    public const short MaximoIntentosPermitidos = 5;

    // Constructor privado requerido por EF Core
    private CodigoVerificacion() { }

    private CodigoVerificacion(
        Guid usuarioId,
        string canal,
        string codigoHash,
        DateTimeOffset creadoEn,
        int minutosVigencia)
    {
        if (usuarioId == Guid.Empty)
            throw new DomainException("El identificador del usuario es obligatorio.");

        if (string.IsNullOrWhiteSpace(codigoHash))
            throw new DomainException("El hash del código de verificación es obligatorio.");

        if (minutosVigencia <= 0)
            throw new DomainException("La vigencia del código debe ser mayor a cero.");

        Id = Guid.NewGuid();
        UsuarioId = usuarioId;
        Canal = canal;
        CodigoHash = codigoHash;
        Intentos = 0;
        CreadoEn = creadoEn;
        ExpiraEn = creadoEn.AddMinutes(minutosVigencia);
        UsadoEn = null;
    }

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Canal { get; private set; } = string.Empty;
    public string CodigoHash { get; private set; } = string.Empty;
    public short Intentos { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }
    public DateTimeOffset ExpiraEn { get; private set; }
    public DateTimeOffset? UsadoEn { get; private set; }

    // --- Factory Methods ---

    public static CodigoVerificacion CrearParaCorreo(Guid usuarioId, string codigoHash)
        => CrearParaCorreo(usuarioId, codigoHash, DateTimeOffset.UtcNow, MinutosVigenciaPorDefecto);

    public static CodigoVerificacion CrearParaCorreo(
        Guid usuarioId,
        string codigoHash,
        DateTimeOffset ahora,
        int minutosVigencia = MinutosVigenciaPorDefecto)
        => new(usuarioId, "Correo", codigoHash, ahora, minutosVigencia);

    public static CodigoVerificacion CrearParaTelefono(Guid usuarioId, string codigoHash)
        => CrearParaTelefono(usuarioId, codigoHash, DateTimeOffset.UtcNow, MinutosVigenciaPorDefecto);

    public static CodigoVerificacion CrearParaTelefono(
        Guid usuarioId,
        string codigoHash,
        DateTimeOffset ahora,
        int minutosVigencia = MinutosVigenciaPorDefecto)
        => new(usuarioId, "Telefono", codigoHash, ahora, minutosVigencia);

    // --- Consultas y Comportamiento de Dominio ---

    public bool EstaUsado => UsadoEn.HasValue;

    public bool EstaExpirado(DateTimeOffset ahora) => ExpiraEn <= ahora;

    public bool SuperoMaximoIntentos(short maxIntentos = MaximoIntentosPermitidos)
        => Intentos >= maxIntentos;

    public void RegistrarIntentoFallido(short maxIntentos = MaximoIntentosPermitidos)
    {
        if (Intentos < maxIntentos)
        {
            Intentos++;
        }
    }

    public void MarcarComoUsado(DateTimeOffset ahora)
    {
        if (UsadoEn.HasValue)
            throw new DomainException("Este código de verificación ya fue utilizado.");

        UsadoEn = ahora;
    }

    public void Invalidar(DateTimeOffset ahora)
    {
        UsadoEn ??= ahora;
    }
}
