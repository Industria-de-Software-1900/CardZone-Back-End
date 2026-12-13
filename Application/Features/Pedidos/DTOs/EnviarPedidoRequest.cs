namespace Application.Features.Pedidos.DTOs;

/// <summary>Cuerpo de POST /pedidos/{id}/enviar. NumeroGuia es obligatorio con encomienda; en persona se ignora.</summary>
public record EnviarPedidoRequest(string? NumeroGuia, string? GuiaEnvioUrl);
