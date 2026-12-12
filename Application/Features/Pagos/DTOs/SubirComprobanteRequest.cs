using Application.Common.DTOs;

namespace Application.Features.Pagos.DTOs;

public record SubirComprobanteRequest(Guid PedidoId, ArchivoSubido? Archivo);
