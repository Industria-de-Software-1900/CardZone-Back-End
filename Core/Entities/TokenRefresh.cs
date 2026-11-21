using System;
using Core.Entities;
namespace Core.Entities;

public class TokenRefresh : BaseEntity
{
    public Guid UsuarioId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public string? Dispositivo { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }
    public DateTimeOffset ExpiraEn { get; private set; }
    public DateTimeOffset? RevocadoEn { get; private set; }

    public bool EstaRevocado => RevocadoEn.HasValue;

    private TokenRefresh(){  }

    public static TokenRefresh Crear(
        Guid usuarioId,
        string tokenHash,
        TimeSpan vigencia,
        string? dispositivo =null)
    {
        var ahora = DateTimeOffset.UtcNow;
        var dispositivoLimpio = string.IsNullOrWhiteSpace(dispositivo)
        ? null
        : dispositivo.Trim()[..Math.Min(dispositivo.Trim().Length, 120)];
        return new TokenRefresh
        {
            UsuarioId = usuarioId,
            TokenHash = tokenHash,
            Dispositivo = dispositivoLimpio,
            CreadoEn = ahora,
            ExpiraEn = ahora.Add(vigencia),
        };
    }

    public bool EstaActivo(DateTimeOffset? ahora = null)
    {
        var referencia = ahora ?? DateTimeOffset.UtcNow;
        return !EstaRevocado && ExpiraEn > referencia;
    }

    public void Revocar()
    {
        RevocadoEn = DateTimeOffset.UtcNow;
    }
}
