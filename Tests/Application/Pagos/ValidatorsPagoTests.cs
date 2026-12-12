using Application.Common.DTOs;
using Application.Features.Pagos.DTOs;
using Application.Features.Pagos.Validators;
using FluentAssertions;
using static CardZone.Tests.Application.Pagos.PagosDePrueba;

namespace CardZone.Tests.Application.Pagos;

/// <summary>HU-10.1: comprobante imagen o PDF de máx. 5 MB; motivo de rechazo acotado.</summary>
public class ValidatorsPagoTests
{
    private static readonly byte[] BytesPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D];
    private static readonly byte[] BytesWebp = "RIFF\0\0\0\0WEBPVP8 "u8.ToArray();
    private static readonly byte[] BytesExe = [0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0, 4, 0, 0, 0];

    private readonly SubirComprobanteRequestValidator _validator = new();

    private static SubirComprobanteRequest Request(byte[] bytes, string nombre, string tipo, long? tamano = null) =>
        new(PedidoId, new ArchivoSubido(new MemoryStream(bytes), nombre, tipo, tamano ?? bytes.Length));

    public static TheoryData<byte[], string, string> ArchivosValidos => new()
    {
        { BytesPdf, "transferencia.pdf", "application/pdf" },
        { BytesJpeg, "foto.jpeg", "image/jpeg" },
        { BytesPng, "captura.PNG", "image/png" },
        { BytesWebp, "captura.webp", "image/webp" }
    };

    [Theory]
    [MemberData(nameof(ArchivosValidos))]
    public async Task Validar_ImagenOPdf_EsValido(byte[] bytes, string nombre, string tipo)
    {
        // Act
        var resultado = await _validator.ValidateAsync(Request(bytes, nombre, tipo));

        // Assert
        resultado.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validar_Exactamente5MB_EsValido()
    {
        // Act
        var resultado = await _validator.ValidateAsync(
            Request(BytesPdf, "c.pdf", "application/pdf", ValidadorArchivoComprobante.TamanoMaximoBytes));

        // Assert
        resultado.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validar_DespuesDeValidar_ElStreamQuedaAlInicio()
    {
        // Arrange
        var request = Request(BytesPdf, "c.pdf", "application/pdf");

        // Act
        await _validator.ValidateAsync(request);

        // Assert
        request.Archivo!.Contenido.Position.Should().Be(0);
    }

    public static TheoryData<byte[], string, string, long?, string> ArchivosInvalidos => new()
    {
        { BytesPdf, "c.pdf", "application/pdf", ValidadorArchivoComprobante.TamanoMaximoBytes + 1, "5 MB" },
        { BytesPdf, "c.pdf", "application/pdf", 0L, "Debes adjuntar" },
        { BytesExe, "programa.exe", "application/octet-stream", null, "Formato no permitido" },
        { BytesJpeg, "foto.heic", "image/heic", null, "Formato no permitido" },
        { BytesJpeg, "foto.jpg", "text/plain", null, "Tipo de contenido" },
        { BytesExe, "falso.pdf", "application/pdf", null, "dañado" },
        { BytesJpeg, "foto.pdf", "application/pdf", null, "no corresponde" },
        { BytesPdf, "doc.jpg", "image/jpeg", null, "no corresponde" }
    };

    [Theory]
    [MemberData(nameof(ArchivosInvalidos))]
    public async Task Validar_ArchivoInvalido_DevuelveError(
        byte[] bytes, string nombre, string tipo, long? tamano, string mensaje)
    {
        // Act
        var resultado = await _validator.ValidateAsync(Request(bytes, nombre, tipo, tamano));

        // Assert
        resultado.Errors.Should().ContainSingle()
            .Which.ErrorMessage.Should().Contain(mensaje);
    }

    [Fact]
    public async Task Validar_SinArchivoNiPedido_DevuelveAmbosErrores()
    {
        // Act
        var resultado = await _validator.ValidateAsync(new SubirComprobanteRequest(Guid.Empty, null));

        // Assert
        resultado.Errors.Select(e => e.PropertyName).Should().BeEquivalentTo(["PedidoId", "Archivo"]);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("El monto no coincide", true)]
    public async Task ValidarRechazo_MotivoOpcional_EsValido(string? motivo, bool esValido)
    {
        // Act
        var resultado = await new RechazarPagoRequestValidator().ValidateAsync(new RechazarPagoRequest(motivo));

        // Assert
        resultado.IsValid.Should().Be(esValido);
    }

    [Fact]
    public async Task ValidarRechazo_MotivoQueNoCabeEnLaNota_EsInvalido()
    {
        // Act
        var cabe = await new RechazarPagoRequestValidator().ValidateAsync(new RechazarPagoRequest(new string('x', 277)));
        var noCabe = await new RechazarPagoRequestValidator().ValidateAsync(new RechazarPagoRequest(new string('x', 278)));

        // Assert
        cabe.IsValid.Should().BeTrue();
        noCabe.IsValid.Should().BeFalse();
    }
}
