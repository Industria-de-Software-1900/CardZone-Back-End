using Application.Common.DTOs;
using Core.Constants;
using Core.Entities;

namespace CardZone.Tests.Application.Pagos;

/// <summary>Datos compartidos por los tests de HU-10.1.</summary>
public static class PagosDePrueba
{
    public static readonly Guid PedidoId = Guid.Parse("c0000000-0000-0000-0000-000000000101");
    public static readonly Guid CompradorId = Guid.Parse("a0000000-0000-0000-0000-000000000101");
    public static readonly Guid VendedorId = Guid.Parse("a0000000-0000-0000-0000-000000000102");
    public static readonly Guid AjenoId = Guid.Parse("a0000000-0000-0000-0000-000000000103");
    public static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    public static readonly byte[] BytesJpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01];
    public static readonly byte[] BytesPdf = "%PDF-1.7\n%âãÏÓ\n"u8.ToArray();

    public static Pedido Pedido(
        string estado = EstadosPedido.Pendiente,
        string metodoPago = MetodosPagoPublicacion.Transferencia) => new()
    {
        Id = PedidoId,
        PublicacionId = Guid.NewGuid(),
        CompradorId = CompradorId,
        VendedorId = VendedorId,
        Estado = estado,
        MetodoPago = metodoPago,
        Total = 2500m,
        CreadoEn = Ahora.AddDays(-3),
        ActualizadoEn = Ahora.AddDays(-3)
    };

    /// <summary>Pago con comprobante en revisión subido en <paramref name="subidoEn"/>.</summary>
    public static Transaccion PagoEnRevision(DateTimeOffset? subidoEn = null) =>
        Transaccion.CrearPagoConComprobante(
            Pedido(), $"https://media.cardzone.hn/comprobantes/{PedidoId}/viejo.jpg", subidoEn ?? Ahora.AddHours(-1));

    public static ArchivoSubido Jpeg(string nombre = "Comprobante.JPG") =>
        new(new MemoryStream(BytesJpeg), nombre, "image/jpeg", BytesJpeg.Length);

    public static ArchivoSubido Pdf(string nombre = "transferencia.pdf") =>
        new(new MemoryStream(BytesPdf), nombre, "application/pdf", BytesPdf.Length);
}
