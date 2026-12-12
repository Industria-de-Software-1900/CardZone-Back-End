namespace Application.Features.Pagos.Interfaces;

public interface IAlertarPagosSinRespuesta
{
    /// <summary>
    /// Avisa a moderación de los comprobantes sin respuesta del vendedor tras 48 h. Cada comprobante se
    /// alerta una sola vez. Devuelve cuántos comprobantes se alertaron.
    /// </summary>
    Task<int> EjecutarAsync(CancellationToken cancellationToken = default);
}
