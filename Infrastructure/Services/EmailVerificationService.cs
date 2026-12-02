using System.Security.Cryptography;
using System.Text;
using Application.Common.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Infrastructure.Persistence;
using Microsoft.Extensions.Logging;

namespace CardZone.Infrastructure.Services;

public class EmailVerificationService : IVerificationService
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<EmailVerificationService> _logger;

    public EmailVerificationService(
        AppDbContext dbContext,
        ILogger<EmailVerificationService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task GenerarYEnviarCodigoCorreoAsync(
        Guid usuarioId,
        string correo,
        CancellationToken cancellationToken = default)
    {
        var codigoPlano = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(codigoPlano))).ToLowerInvariant();

        var entidad = CodigoVerificacion.CrearParaCorreo(usuarioId, hash, DateTimeOffset.UtcNow, 15);
        _dbContext.CodigosVerificacion.Add(entidad);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Integración SMTP / proveedor de correo (HU-01.4)
        _logger.LogInformation("Código de verificación (HU-01.4) enviado a {Correo}: {Codigo}", correo, codigoPlano);
    }
}