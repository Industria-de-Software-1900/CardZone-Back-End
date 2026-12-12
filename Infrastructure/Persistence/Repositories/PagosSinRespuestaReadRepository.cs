using Application.Features.Pagos.DTOs;
using Application.Features.Pagos.Interfaces;
using Application.Features.Pagos.Services;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>
/// HU-10.1: comprobantes vencidos sin alertar. Un comprobante ya se alertó si existe una notificación
/// PagoSinRespuesta con el enlace de su pedido creada después de subirlo (un pedido tiene a lo sumo
/// un comprobante en revisión a la vez).
/// </summary>
public class PagosSinRespuestaReadRepository : IPagosSinRespuestaReadRepository
{
    private readonly AppDbContext _dbContext;

    public PagosSinRespuestaReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<PagoSinRespuesta>> ListarAsync(
        DateTimeOffset subidosHasta,
        CancellationToken cancellationToken = default)
    {
        var limite = subidosHasta.ToUniversalTime();
        const string prefijo = AlertarPagosSinRespuesta.PrefijoEnlacePedido;

        return await _dbContext.Transacciones
            .AsNoTracking()
            .Where(t => t.Concepto == EstadosTransaccion.ConceptoPedido
                        && t.Estado == EstadosTransaccion.ComprobanteEnviado
                        && t.PedidoId != null
                        && t.CreadaEn <= limite)
            .Where(t => !_dbContext.Notificaciones.Any(n =>
                n.Tipo == TiposNotificacion.PagoSinRespuesta
                && n.Enlace == prefijo + t.PedidoId.ToString()
                && n.CreadaEn > t.CreadaEn))
            .OrderBy(t => t.CreadaEn)
            .Select(t => new PagoSinRespuesta(t.Id, t.PedidoId!.Value, t.CreadaEn))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> ListarModeradoresAsync(CancellationToken cancellationToken = default)
    {
        string[] rolesModeracion = [RolesUsuario.Administrador, RolesUsuario.SuperAdministrador];

        return await _dbContext.UserRoles
            .AsNoTracking()
            .Join(_dbContext.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
            .Where(x => rolesModeracion.Contains(x.Name!))
            .Select(x => x.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
