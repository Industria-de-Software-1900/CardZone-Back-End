using Application.Common.Interfaces;
using Application.Features.Vendedor.Interfaces;
using CardZone.Contracts.Vendedor;
using Core.Rules;

namespace Application.Features.Vendedor.Services;

/// <summary>HU-10.2: ventas del mes hondureño en curso, pedidos por cobrar y acciones pendientes.</summary>
public class ObtenerResumenVendedor : IObtenerResumenVendedor
{
    private const string Moneda = "HNL";

    private readonly IResumenVendedorReadRepository _repository;
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _timeProvider;

    public ObtenerResumenVendedor(
        IResumenVendedorReadRepository repository,
        ICurrentUserService currentUser,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<ResumenVendedorResponse> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var vendedorId = _currentUser.ObtenerUsuarioIdObligatorio();
        var ahora = _timeProvider.GetUtcNow();
        var (inicio, fin) = MesHonduras.RangoUtc(ahora);

        var totales = await _repository.ObtenerTotalesAsync(vendedorId, inicio, fin, cancellationToken);

        return new ResumenVendedorResponse(
            new VentasMesDto(MesHonduras.Etiqueta(ahora), totales.VentasCantidad, totales.VentasMonto, Moneda),
            new PorCobrarDto(totales.PorCobrarCantidad, totales.PorCobrarMonto, Moneda),
            [
                new AccionPendienteDto(TiposAccionPendiente.ComprobantesPorConfirmar, totales.ComprobantesPorConfirmar),
                new AccionPendienteDto(TiposAccionPendiente.PedidosPorEnviar, totales.PedidosPorEnviar),
                new AccionPendienteDto(TiposAccionPendiente.OfertasSinResponder, totales.OfertasSinResponder)
            ]);
    }
}
